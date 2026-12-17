param([string]$Version)
$ErrorActionPreference = "Stop"

if (-not $Version) {
    $ErrorActionPreference = "Continue"
    $tag = git -C $PSScriptRoot describe --tags --abbrev=0 2>$null
    $ErrorActionPreference = "Stop"
    $Version = if ($tag -match '^v(\d+\.\d+\.\d+)$') { $Matches[1] } else { "0.0.0" }
}
$obj = Join-Path $PSScriptRoot "obj"
New-Item -ItemType Directory -Force $obj | Out-Null
$stamp = Join-Path $obj "Version.g.cs"
Set-Content $stamp -Encoding utf8 -Value @(
    "[assembly: System.Reflection.AssemblyVersion(`"$Version`")]",
    "[assembly: System.Reflection.AssemblyFileVersion(`"$Version`")]",
    "[assembly: System.Reflection.AssemblyInformationalVersion(`"$Version`")]"
)

$ui = Join-Path $PSScriptRoot "ui"
Push-Location $ui
try {
    npm ci --no-fund --no-audit
    if ($LASTEXITCODE) { throw "npm ci failed." }
    npm run build
    if ($LASTEXITCODE) { throw "The settings UI build failed." }
}
finally { Pop-Location }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$uiZip = Join-Path $obj "ui.zip"
if (Test-Path $uiZip) { Remove-Item $uiZip }
[IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $ui "dist"), $uiZip)

$webView2Version = "1.0.4370.26"
$webView2Hash = "1C0DACAC84B70109B3FD42F90C53A0BA942ABC3A87590D7A4E0CCD86E4A06CF4"
$webView2 = Join-Path $obj "webview2-$webView2Version"
if (-not (Test-Path (Join-Path $webView2 "WebView2Loader.dll"))) {
    $package = Join-Path $obj "microsoft.web.webview2.$webView2Version.nupkg"
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$webView2Version/microsoft.web.webview2.$webView2Version.nupkg" -OutFile $package
    if ((Get-FileHash $package -Algorithm SHA256).Hash -ne $webView2Hash) { throw "The WebView2 package doesn't match its pinned hash." }
    New-Item -ItemType Directory -Force $webView2 | Out-Null
    $zip = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($entry in "lib/net462/Microsoft.Web.WebView2.Core.dll", "lib/net462/Microsoft.Web.WebView2.Wpf.dll", "runtimes/win-x64/native/WebView2Loader.dll") {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry($entry), (Join-Path $webView2 (Split-Path $entry -Leaf)), $true)
        }
    }
    finally { $zip.Dispose() }
    Remove-Item $package
}
$webView2Libraries = "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Wpf.dll", "WebView2Loader.dll" | ForEach-Object { Join-Path $webView2 $_ }

$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
$csc = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\Roslyn\csc.exe" | Select-Object -First 1
if (-not $csc) { throw "No C# compiler found. Install Visual Studio Build Tools with the MSBuild component." }

$unionMetadata = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\UnionMetadata"
$winmd = Get-ChildItem $unionMetadata -Directory | Where-Object { $_.Name -match '^\d+\.' } | Sort-Object { [version]$_.Name } -Descending |
    ForEach-Object { Join-Path $_.FullName "Windows.winmd" } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $winmd) { throw "No Windows SDK metadata found. Install a Windows 10 or 11 SDK." }

$framework = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$references = @(
    "mscorlib.dll", "System.dll", "System.Core.dll", "System.Drawing.dll", "System.Windows.Forms.dll",
    "System.Net.Http.dll", "System.Web.Extensions.dll", "System.Xaml.dll", "System.IO.Compression.dll", "System.IO.Compression.FileSystem.dll",
    "System.Runtime.dll", "System.Threading.Tasks.dll", "System.ObjectModel.dll",
    "System.Runtime.WindowsRuntime.dll", "System.Runtime.InteropServices.WindowsRuntime.dll",
    "WPF\PresentationCore.dll", "WPF\PresentationFramework.dll", "WPF\WindowsBase.dll"
) | ForEach-Object { "-reference:" + (Join-Path $framework $_) }
$references += "-reference:$winmd"
$references += $webView2Libraries | Select-Object -First 2 | ForEach-Object { "-reference:$_" }
$resources = @($webView2Libraries | ForEach-Object { "-resource:$_,$(Split-Path $_ -Leaf)" }) + "-resource:$uiZip,ui.zip"

$out = Join-Path $PSScriptRoot "bin"
New-Item -ItemType Directory -Force $out | Out-Null
& $csc -nologo -noconfig -nostdlib -langversion:latest -optimize+ -platform:x64 -target:winexe -warnaserror `
    "-win32icon:$(Join-Path $PSScriptRoot 'assets\app.ico')" "-resource:$(Join-Path $PSScriptRoot 'assets\kanji-readings.gz'),kanji-readings.gz" "-resource:$(Join-Path $PSScriptRoot 'spicetify\stagehand.js'),stagehand.js" "-out:$(Join-Path $out 'Stagehand.exe')" `
    @references @resources (Get-ChildItem (Join-Path $PSScriptRoot "src") -Filter *.cs -Recurse | ForEach-Object FullName) $stamp
if ($LASTEXITCODE) { throw "Build failed." }
Write-Output "Built $(Join-Path $out 'Stagehand.exe') $Version"
