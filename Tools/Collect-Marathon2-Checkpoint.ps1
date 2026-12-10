param([Parameter(Mandatory=$true)][ValidateSet('M1','M2','M3')][string]$Milestone,[Parameter(Mandatory=$true)][string]$RunTag,[Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$BuildLog)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent;$output=Join-Path $root ('Artifacts/overnight-marathon-2/'+$Milestone)
New-Item -ItemType Directory -Path $output -Force|Out-Null
$groups=@(
 @{source=('Artifacts/overnight-validation/'+$RunTag+'-regression');target='regression'},
 @{source=('Artifacts/stage2-lobby-validation/'+$RunTag+'-lobby');target='kcp-lobby'},
 @{source=('Artifacts/panda-boss-roll-validation/'+$RunTag+'-battle');target='kcp-battle'},
 @{source=('Artifacts/steam-p2p-validation/fallback-'+$RunTag);target='steam-fallback'},
 @{source=('Artifacts/steam-p2p-validation/macros-'+$RunTag+'-macros');target='macro-compile'}
)
foreach($group in $groups){$target=Join-Path $output $group.target;if(Test-Path -LiteralPath $target){throw ('Checkpoint evidence already exists: '+$target)};Copy-Item -LiteralPath (Join-Path $root $group.source) -Destination $target -Recurse}
$regression=@(Get-Content -LiteralPath (Join-Path $output 'regression/summary.json') -Raw|ConvertFrom-Json)
$lobby=@(Get-Content -LiteralPath (Join-Path $output 'kcp-lobby/summary.json') -Raw|ConvertFrom-Json)
$battle=@(Get-Content -LiteralPath (Join-Path $output 'kcp-battle/summary.json') -Raw|ConvertFrom-Json)
$fallback=Get-Content -LiteralPath (Join-Path $output 'steam-fallback/steam-fallback-result.json') -Raw|ConvertFrom-Json
$macros=@(Get-Content -LiteralPath (Join-Path $output 'macro-compile/summary.json') -Raw|ConvertFrom-Json)
$required=@{M1=26;M2=27;M3=28}[$Milestone]
if($regression.Count-ne$required-or@($regression+$lobby+$battle|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count-or$macros.Count-ne7-or@($macros|Where-Object {-not$_.passed}).Count-or-not$fallback.passed-or$fallback.warnings.Count){throw 'The complete runtime/network/macro checkpoint must pass before collecting a release'}
foreach($file in @('Artifacts/steam-windows-build-result.txt','Artifacts/steam-multiplayer-build-result.txt','Artifacts/steam-friends-build.txt')){$report=Get-Content -LiteralPath (Join-Path $root $file) -Raw;if(-not$report.Contains('Succeeded')-or-not$report.Contains('Errors: 0')-or-not$report.Contains('Warnings: 0')){throw ('Build report failed: '+$file)};Copy-Item -LiteralPath (Join-Path $root $file) -Destination $output}
Copy-Item -LiteralPath $BuildLog -Destination (Join-Path $output 'build.log')
& (Join-Path $PSScriptRoot 'Verify-Marathon2-SourcePolicy.ps1') -BaselinePath $BaselinePath -OutputDirectory $output
$policy=Get-Content -LiteralPath (Join-Path $output 'source-policy.json') -Raw|ConvertFrom-Json
$builds=@();$packages=@()
foreach($folder in @('Windows','MultiplayerTest','SteamFriendsTest')){
 $buildRoot=Join-Path $root ('Builds/'+$folder)
 foreach($file in Get-ChildItem -LiteralPath $buildRoot -Recurse -File){$builds += [pscustomobject]@{path=$file.FullName.Substring($root.Length+1).Replace('\','/');hash=(Get-FileHash -LiteralPath $file.FullName).Hash;bytes=$file.Length}}
 $appid=(Get-Content -LiteralPath (Join-Path $buildRoot 'steam_appid.txt') -Raw).Trim();$dll=Get-FileHash -LiteralPath (Join-Path $buildRoot 'steam_api64.dll')
 if($appid-ne'480'){throw ('Unexpected AppID in '+$folder)}
 foreach($copy in Get-ChildItem -LiteralPath $buildRoot -Recurse -Filter 'steam_api64.dll' -File){if((Get-FileHash -LiteralPath $copy.FullName).Hash-ne$dll.Hash){throw 'Native Steam DLL copies differ'}}
 $packages += [pscustomobject]@{package=$folder;appid=480;nativeDllHash=$dll.Hash}
}
$zip=Join-Path $root 'Builds/SteamFriendsTest-480.zip';$builds += [pscustomobject]@{path='Builds/SteamFriendsTest-480.zip';hash=(Get-FileHash -LiteralPath $zip).Hash;bytes=(Get-Item -LiteralPath $zip).Length}
$builds|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'build-manifest.json') -Encoding utf8
$packages|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'package-audit.json') -Encoding utf8
$overview=[ordered]@{passed=$true;milestone=$Milestone;completedAt=[DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('o');regressionSuites=$regression.Count;regressionChecks=($regression|Measure-Object -Property checks -Sum).Sum;kcpLobbyChecks=($lobby|Measure-Object -Property checks -Sum).Sum;kcpBattleChecks=($battle|Measure-Object -Property checks -Sum).Sum;steamFallbackChecks=$fallback.checks.Count;macroConfigurations=$macros.Count;buildErrors=0;buildWarnings=0;runtimeWarnings=0;unchangedGeneratedBindings=$policy.unchangedGeneratedBindings;preservedPublicSignatures=$policy.preservedPublicSignatures;sourceFiles=$policy.changedFiles;buildFiles=$builds.Count;sourceManifest='source-manifest.json';buildManifest='build-manifest.json';baseline=$BaselinePath;zip='Builds/SteamFriendsTest-480.zip'}
$overview|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'verification-overview.json') -Encoding utf8
$overview|ConvertTo-Json -Depth 5 -Compress
