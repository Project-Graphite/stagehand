param([Parameter(Mandatory)][ValidateSet('lights', 'screens', 'everything')][string]$Shortcut)
try {
    $answer = Invoke-RestMethod 'http://localhost:47820/shortcut' -Method Post -Body $Shortcut -TimeoutSec 20
} catch [System.Net.WebException] {
    [Console]::Error.WriteLine('Open Stagehand first')
    exit 1
}
if ($answer.Error) {
    [Console]::Error.WriteLine($answer.Error)
    exit 1
}
$answer.Say
