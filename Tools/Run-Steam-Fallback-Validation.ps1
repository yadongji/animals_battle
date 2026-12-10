param([string]$RunName=(Get-Date -Format 'yyyyMMdd-HHmmss'),[switch]$SkipSteamInit,[switch]$MultiplayerBuild)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path $PSScriptRoot -Parent
$folder=if($MultiplayerBuild){'Builds/MultiplayerTest'}else{'Builds/Windows'}
$exe=(Get-ChildItem -LiteralPath (Join-Path $taskRoot $folder) -Filter '*.exe' | Where-Object Name -NotLike 'UnityCrash*' | Select-Object -First 1).FullName
$output=Join-Path $taskRoot ('Artifacts/steam-p2p-validation/fallback-'+$RunName)
if(Test-Path -LiteralPath $output){throw 'Choose a fresh RunName'}
New-Item -ItemType Directory -Path $output -Force | Out-Null
$arguments='-batchmode -screen-width 1440 -screen-height 900 -arenaSteamFallbackSmoke "'+$output+'" -arenaAchievementTestPath "'+(Join-Path $output 'achievements.json')+'" -logFile "'+(Join-Path $output 'player.log')+'"'
if($SkipSteamInit){$arguments+=' -arenaNoSteam'}
$process=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
if(-not $process.WaitForExit(120000)){Stop-Process -Id $process.Id;throw 'Fallback smoke timed out'}
$result=Get-Content -Raw -LiteralPath (Join-Path $output 'steam-fallback-result.json') | ConvertFrom-Json
if($process.ExitCode -ne 0 -or -not $result.passed -or $result.warnings.Count){throw ('Fallback smoke failed: '+$result.error)}
Write-Output ('PASS fallback checks='+$result.checks.Count+' warnings='+$result.warnings.Count)
