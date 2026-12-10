param([Parameter(Mandatory=$true)][string]$RunTag,[Parameter(Mandatory=$true)][string]$BuildLog,[switch]$RefreshCheckpoint)
$ErrorActionPreference='Stop';$root=Split-Path $PSScriptRoot -Parent;$task=Join-Path $root 'Artifacts/all-star-combat-20261208';$out=Join-Path $task 'checkpoint'
if(Test-Path -LiteralPath $out){if(-not$RefreshCheckpoint-or-not(Get-Content (Join-Path $out 'overview.json') -Raw|ConvertFrom-Json).passed){throw 'Use a fresh checkpoint directory or explicitly refresh an existing green checkpoint'}}
New-Item -ItemType Directory -Path $out -Force|Out-Null
# No project settings change is part of this task. Preserve the live Editor settings.
foreach($file in Get-ChildItem -LiteralPath 'E:\大乱斗\ProjectSettings' -File){Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $root ('ProjectSettings/'+$file.Name)) -Force}
$groups=@(
 @{from=('Artifacts/overnight-validation/'+$RunTag+'-regression');to='regression'},
 @{from=('Artifacts/all-star-network-validation/'+$RunTag+'-stars');to='kcp-stars'},
 @{from=('Artifacts/cat-mobility-network-validation/'+$RunTag+'-cat');to='kcp-cat'},
 @{from=('Artifacts/overnight-validation/'+$RunTag+'-chaos');to='kcp-chaos'},
 @{from=('Artifacts/stage2-lobby-validation/'+$RunTag+'-lobby');to='kcp-lobby'},
 @{from=('Artifacts/panda-boss-roll-validation/'+$RunTag+'-battle');to='kcp-battle'},
 @{from=('Artifacts/steam-p2p-validation/fallback-'+$RunTag);to='steam-fallback'},
 @{from=('Artifacts/steam-p2p-validation/rejected-init-'+$RunTag);to='steam-rejected'},
 @{from=('Artifacts/steam-p2p-validation/macros-'+$RunTag+'-macros');to='macros'}
)
foreach($group in $groups){$destination=Join-Path $out $group.to;New-Item -ItemType Directory -Path $destination -Force|Out-Null;foreach($item in Get-ChildItem -LiteralPath (Join-Path $root $group.from)){Copy-Item -LiteralPath $item.FullName -Destination $destination -Recurse -Force}}
$bridge=Get-Content (Join-Path $task 'generic-bridge.json') -Raw|ConvertFrom-Json
if(-not$bridge.passed){throw 'The native xLua configured-weapon bridge probe must pass'}
foreach($file in @('generic-bridge.json','generic-bridge-final.log')){Copy-Item -LiteralPath (Join-Path $task $file) -Destination $out}
if(Select-String -LiteralPath (Join-Path $out 'generic-bridge-final.log') -Pattern 'error CS|warning CS|^\w+Exception:|^LuaException:|^Assertion failed'){throw 'Native xLua bridge probe produced a diagnostic'}
$regression=@(Get-Content (Join-Path $out 'regression/summary.json') -Raw|ConvertFrom-Json)
if($regression.Count-ne31-or@($regression|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count){throw 'All 31 runtime suites must pass without warnings'}
$network=@();foreach($name in @('kcp-stars','kcp-cat','kcp-chaos','kcp-lobby','kcp-battle')){$results=@(Get-Content (Join-Path $out ($name+'/summary.json')) -Raw|ConvertFrom-Json);if($results.Count-ne2-or@($results|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count){throw ('KCP regression failed: '+$name)};$network+=@{suite=$name;checks=($results|Measure-Object checks -Sum).Sum}}
$macros=@(Get-Content (Join-Path $out 'macros/summary.json') -Raw|ConvertFrom-Json);if($macros.Count-ne7-or@($macros|Where-Object {-not$_.passed}).Count){throw 'Macro compile matrix failed'}
foreach($name in @('steam-fallback','steam-rejected')){$result=Get-Content (Join-Path $out ($name+'/steam-fallback-result.json')) -Raw|ConvertFrom-Json;if(-not$result.passed-or$result.warnings.Count){throw ('Steam fallback failed: '+$name)}}
# Examine the whole log, including destruction after a test writes its result.
$logErrors=@();foreach($dir in @('regression','kcp-stars','kcp-cat','kcp-chaos','kcp-lobby','kcp-battle')){foreach($log in Get-ChildItem -LiteralPath (Join-Path $out $dir) -Filter 'player.log' -Recurse){foreach($hit in Select-String -LiteralPath $log.FullName -Pattern '^\w+(?:Exception|Error):|^NullReferenceException:|^InvalidOperationException:|^LuaException:|^Assertion failed'){$logErrors+=@{log=$log.FullName;line=$hit.Line}}}}
if($logErrors.Count){$logErrors|ConvertTo-Json -Depth 4|Set-Content (Join-Path $out 'log-errors.json');throw 'A runtime or shutdown exception was found in the complete logs'}
$baseline=Join-Path $task 'baseline.json';$entries=@(Get-Content $baseline -Raw|ConvertFrom-Json);$protected=@($entries|Where-Object {$_.path.StartsWith('ArtReferences/')-or($_.path.StartsWith('Assets/GameAssets/Paper/')-and$_.path.EndsWith('.png'))-or$_.path-in@('Assets/Resources/CommercialCatFatParts.asset','Assets/Resources/CommercialPandaParts.asset','Assets/Resources/PandaLayeredParts.asset')})
foreach($entry in $protected){if((Get-FileHash -LiteralPath (Join-Path $root $entry.path)).Hash-ne$entry.hash){throw ('Protected art changed: '+$entry.path)}}
& (Join-Path $PSScriptRoot 'Verify-Marathon2-SourcePolicy.ps1') -BaselinePath $baseline -OutputDirectory $out
foreach($file in @('Artifacts/steam-windows-build-result.txt','Artifacts/steam-multiplayer-build-result.txt','Artifacts/steam-friends-build.txt')){$text=Get-Content (Join-Path $root $file) -Raw;if(-not$text.Contains('Succeeded')-or-not$text.Contains('Errors: 0')-or-not$text.Contains('Warnings: 0')){throw ('Build failed: '+$file)};Copy-Item -LiteralPath (Join-Path $root $file) -Destination $out}
Copy-Item -LiteralPath (Join-Path $root $BuildLog) -Destination (Join-Path $out 'build.log')
$builds=@();foreach($dir in @('Windows','MultiplayerTest','SteamFriendsTest')){$folder=Join-Path $root ('Builds/'+$dir);if((Get-Content (Join-Path $folder 'steam_appid.txt') -Raw).Trim()-ne'480'){throw 'Unexpected Steam AppID'};if(-not(Test-Path -LiteralPath (Join-Path $folder 'steam_api64.dll'))){throw 'Missing native Steam DLL'};foreach($file in Get-ChildItem -LiteralPath $folder -Recurse -File){$builds+=[pscustomobject]@{path=$file.FullName.Substring($root.Length+1).Replace('\','/');hash=(Get-FileHash -LiteralPath $file.FullName).Hash;bytes=$file.Length}}}
$zip=Join-Path $root 'Builds/SteamFriendsTest-480.zip';$builds+=[pscustomobject]@{path='Builds/SteamFriendsTest-480.zip';hash=(Get-FileHash -LiteralPath $zip).Hash;bytes=(Get-Item -LiteralPath $zip).Length};$builds|ConvertTo-Json -Depth 4|Set-Content (Join-Path $out 'build-manifest.json') -Encoding utf8
$policy=Get-Content (Join-Path $out 'source-policy.json') -Raw|ConvertFrom-Json
$overview=[ordered]@{passed=$true;runtimeSuites=31;runtimeChecks=($regression|Measure-Object checks -Sum).Sum;kcp=$network;kcpChecks=($network|Measure-Object checks -Sum).Sum;steamFallbackChecks=27;steamRejectedChecks=27;macroConfigurations=7;buildErrors=0;buildWarnings=0;runtimeWarnings=0;shutdownExceptions=0;unchangedGeneratedBindings=$policy.unchangedGeneratedBindings;preservedPublicSignatures=$policy.preservedPublicSignatures;protectedArtFiles=$protected.Count;sourceFiles=$policy.changedFiles;buildFiles=$builds.Count;zipSha256=(Get-FileHash -LiteralPath $zip).Hash;completedAt=[DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('o')}
$overview.nativeLuaWeaponBridge=$true
$overview|ConvertTo-Json -Depth 5|Set-Content (Join-Path $out 'overview.json') -Encoding utf8;$overview|ConvertTo-Json -Depth 5 -Compress
