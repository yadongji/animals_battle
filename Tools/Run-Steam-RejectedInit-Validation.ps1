param([Parameter(Mandatory=$true)][string]$RunName)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$output=Join-Path $root ('Artifacts/steam-p2p-validation/rejected-init-'+$RunName)
if(Test-Path -LiteralPath $output){throw 'Use a fresh run name; existing evidence is preserved'}
New-Item -ItemType Directory -Path $output -Force|Out-Null
$runtime=Join-Path $output 'isolated-runtime'
Copy-Item -LiteralPath (Join-Path $root 'Builds/Windows') -Destination $runtime -Recurse
$exe=(Get-ChildItem -LiteralPath $runtime -Filter '*.exe'|Where-Object Name -NotLike 'UnityCrash*'|Select-Object -First 1).FullName
# Only the private copied runtime receives invalid metadata. The release remains AppID 480,
# and the user's Steam client is left running. Test the real native rejection path.
[IO.File]::WriteAllText((Join-Path $runtime 'steam_appid.txt'),'0',[Text.Encoding]::ASCII)
$arguments='-batchmode -screen-width 1440 -screen-height 900 -arenaSteamFallbackSmoke "'+$output+'" -arenaAchievementTestPath "'+(Join-Path $output 'achievements.json')+'" -logFile "'+(Join-Path $output 'player.log')+'"'
@{releaseAppId=480;isolatedAppId=0;processEnvironment=@{SteamAppId='0';SteamGameId='0'};releaseUnmodified=$true}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'launch-parameters.json') -Encoding UTF8
$p=Start-Process -FilePath $exe -WorkingDirectory $runtime -ArgumentList $arguments -Environment @{SteamAppId='0';SteamGameId='0'} -WindowStyle Hidden -PassThru
if(-not $p.WaitForExit(120000)){Stop-Process -Id $p.Id;throw 'Rejected-init test timed out'}
$r=Get-Content -LiteralPath (Join-Path $output 'steam-fallback-result.json') -Raw|ConvertFrom-Json
if($p.ExitCode -ne 0 -or -not $r.passed -or $r.warnings.Count){throw ('Rejected-init fallback failed: '+$r.error)}
Write-Output ('PASS rejected-init checks='+$r.checks.Count+' warnings='+$r.warnings.Count)
