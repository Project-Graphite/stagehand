param([string]$WebView2)
$ErrorActionPreference = "Stop"

$root = Split-Path $PSScriptRoot -Parent
$obj = Join-Path $root "obj"
if (-not $WebView2) {
    $WebView2 = Get-ChildItem $obj -Directory -Filter "webview2-*" -ErrorAction SilentlyContinue | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $WebView2 -or -not (Test-Path (Join-Path $WebView2 "Microsoft.Web.WebView2.Core.dll"))) { throw "No WebView2 libraries found. Run build.ps1 first or pass -WebView2 <folder>." }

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
$references += "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Wpf.dll" | ForEach-Object { "-reference:" + (Join-Path $WebView2 $_) }

$out = Join-Path $obj "tests"
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out "Stagehand.Tests.exe"
& $csc -nologo -noconfig -nostdlib -langversion:latest -optimize+ -platform:x64 -target:exe -warnaserror -main:Stagehand.Tests.Runner "-out:$exe" `
    @references (Get-ChildItem (Join-Path $root "src") -Filter *.cs -Recurse | ForEach-Object FullName) (Get-ChildItem $PSScriptRoot -Filter *.cs | ForEach-Object FullName)
if ($LASTEXITCODE) { throw "The tests didn't compile." }
& $exe
if ($LASTEXITCODE) { throw "Tests failed." }
