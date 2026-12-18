param([ValidateSet('Setup','Test','Build')][string]$Action='Setup', [string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.3.6f1\Editor\Unity.exe')
$project = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force (Join-Path $project 'Logs') | Out-Null
$arguments = @('-batchmode','-nographics','-projectPath',$project,'-logFile',(Join-Path $project "Logs/$Action.log"))
if ($Action -eq 'Test') {
    $arguments += @('-runTests','-testPlatform','EditMode','-testResults',(Join-Path $project 'Logs/EditMode.xml'))
} else {
    $method = if ($Action -eq 'Build') { 'Tidebreak.Editor.ProjectTools.BuildAndroid' } else { 'Tidebreak.Editor.ProjectTools.Setup' }
    $arguments += @('-executeMethod',$method,'-quit')
}
& $Unity @arguments
exit $LASTEXITCODE
