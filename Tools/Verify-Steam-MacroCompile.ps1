param([string]$RunName=(Get-Date -Format 'yyyyMMdd-HHmmss'))
$ErrorActionPreference='Stop'
$taskRoot=Split-Path $PSScriptRoot -Parent
$settings=Join-Path $taskRoot 'ProjectSettings/ProjectSettings.asset'
$original=[IO.File]::ReadAllBytes($settings)
$source=[Text.Encoding]::UTF8.GetString($original)
$destination=Join-Path $taskRoot ('Artifacts/steam-p2p-validation/macros-'+$RunName)
if(Test-Path -LiteralPath $destination){throw 'Choose a fresh RunName'}
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$symbolLine=([regex]::Matches($source,'(?m)^    Standalone: ([^\r\n]*)') | Where-Object {$_.Groups[1].Value.Contains('ENABLE_')} | Select-Object -First 1).Value
$base=@($symbolLine.Substring('    Standalone: '.Length).Split(';') | Where-Object {$_ -notin @('ENABLE_XLUA','ENABLE_MIRROR','ENABLE_STEAMWORKS','ENABLE_FIZZY_STEAMWORKS')})
$configs=@(
 @{name='all-on';symbols=@('ENABLE_XLUA','ENABLE_MIRROR','ENABLE_STEAMWORKS','ENABLE_FIZZY_STEAMWORKS')},
 @{name='steam-off';symbols=@('ENABLE_XLUA','ENABLE_MIRROR')},
 @{name='steam-only';symbols=@('ENABLE_XLUA','ENABLE_MIRROR','ENABLE_STEAMWORKS')},
 @{name='fizzy-only';symbols=@('ENABLE_XLUA','ENABLE_MIRROR','ENABLE_FIZZY_STEAMWORKS')},
 @{name='mirror-off';symbols=@('ENABLE_XLUA','ENABLE_STEAMWORKS','ENABLE_FIZZY_STEAMWORKS')},
 @{name='xlua-off';symbols=@('ENABLE_MIRROR','ENABLE_STEAMWORKS','ENABLE_FIZZY_STEAMWORKS')},
 @{name='all-off';symbols=@()}
)
$results=@()
try{
 foreach($config in $configs){
  $text=$source.Replace($symbolLine,('    Standalone: '+(($base+$config.symbols)-join ';')))
  [IO.File]::WriteAllText($settings,$text,[Text.UTF8Encoding]::new($false))
  $log=Join-Path $destination ($config.name+'.log')
  $arguments='-batchmode -quit -projectPath "'+$taskRoot+'" -executeMethod ArenaAnimals.Editor.SteamIntegrationAudit.VerifyCompilation -logFile "'+$log+'"'
  $process=Start-Process 'E:\Unity\6000.3.29f1\Editor\Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
  $process.WaitForExit()
  $diagnostics=@(Select-String -LiteralPath $log -Pattern '(error|warning) CS[0-9]+' | ForEach-Object Line | Select-Object -Unique)
  $results+=@{name=$config.name;exitCode=$process.ExitCode;diagnostics=$diagnostics;passed=$process.ExitCode -eq 0 -and $diagnostics.Count -eq 0}
  $results | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $destination 'summary.json')
  Write-Output ($config.name+': exit='+$process.ExitCode+' diagnostics='+$diagnostics.Count)
 }
}finally{[IO.File]::WriteAllBytes($settings,$original)}
if(@($results|Where-Object {-not $_.passed}).Count){throw ('Macro compilation failed; inspect '+$destination)}
