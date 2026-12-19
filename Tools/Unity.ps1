param(
    [ValidateSet('Setup','Test','Build')]
    [string]$Action = 'Setup',
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.6f1\Editor\Unity.exe'
)

$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$trigger = Join-Path $PSScriptRoot 'verify-in-editor.trigger'

if (-not (Test-Path -LiteralPath $Unity)) {
    throw "Unity Editor not found at '$Unity'. Install Unity 6000.3.6f1 or pass -Unity with its path."
}

Set-Content -LiteralPath $trigger -Value $Action.ToLowerInvariant() -NoNewline -Encoding ascii
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) {
    Write-Host "Queued $Action for the open Unity Editor. Keep it open while the request runs."
} else {
    Start-Process -FilePath $Unity -ArgumentList @('-projectPath', "`"$project`"")
    Write-Host "Opened Unity Editor for $Action. Keep it open while the request runs."
}
Write-Host "Progress: $project\Logs\EditorVerification.log"
if ($Action -eq 'Build') {
    Write-Host 'Build runs the EditMode tests first, then writes Builds\Android\Tidebreak-V2.apk.'
}
