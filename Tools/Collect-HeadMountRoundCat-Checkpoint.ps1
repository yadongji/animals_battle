param([Parameter(Mandatory=$true)][string]$RunTag,[Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$BuildLog)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent;
# Builds/macros temporarily change PlayerSettings; preserve the live project settings before publication.
if([IO.Path]::GetFullPath($root)-ne[IO.Path]::GetFullPath("E:/大乱斗")){Copy-Item -LiteralPath "E:/大乱斗/ProjectSettings/ProjectSettings.asset" -Destination (Join-Path $root "ProjectSettings/ProjectSettings.asset") -Force}
$output=Join-Path $root 'Artifacts/head-mount-round-cat-20261208/checkpoint'
New-Item -ItemType Directory -Path $output -Force|Out-Null
$groups=@(
 @{source=('Artifacts/overnight-validation/'+$RunTag+'-regression');target='regression'},
 @{source=('Artifacts/stage2-lobby-validation/'+$RunTag+'-lobby');target='kcp-lobby'},
 @{source=('Artifacts/panda-boss-roll-validation/'+$RunTag+'-battle');target='kcp-battle'},
 @{source=('Artifacts/cat-mobility-network-validation/'+$RunTag+'-cat');target='kcp-cat'},
 @{source=('Artifacts/overnight-validation/'+$RunTag+'-chaos');target='kcp-chaos'},
 @{source=('Artifacts/steam-p2p-validation/rejected-init-'+$RunTag);target='steam-rejected-init'},
 @{source=('Artifacts/steam-p2p-validation/fallback-'+$RunTag);target='steam-fallback'},
 @{source=('Artifacts/steam-p2p-validation/macros-'+$RunTag+'-macros');target='macro-compile'}
)
foreach($group in $groups){$target=Join-Path $output $group.target;if(Test-Path -LiteralPath $target){throw ('Checkpoint evidence already exists: '+$target)};if($group.target-eq'steam-rejected-init'){New-Item -ItemType Directory -Path $target|Out-Null;Get-ChildItem -LiteralPath (Join-Path $root $group.source) -File|ForEach-Object {Copy-Item -LiteralPath $_.FullName -Destination $target}}else{Copy-Item -LiteralPath (Join-Path $root $group.source) -Destination $target -Recurse}}
$regression=@(Get-Content -LiteralPath (Join-Path $output 'regression/summary.json') -Raw|ConvertFrom-Json)
$lobby=@(Get-Content -LiteralPath (Join-Path $output 'kcp-lobby/summary.json') -Raw|ConvertFrom-Json)
$battle=@(Get-Content -LiteralPath (Join-Path $output 'kcp-battle/summary.json') -Raw|ConvertFrom-Json)
$fallback=Get-Content -LiteralPath (Join-Path $output 'steam-fallback/steam-fallback-result.json') -Raw|ConvertFrom-Json
$macros=@(Get-Content -LiteralPath (Join-Path $output 'macro-compile/summary.json') -Raw|ConvertFrom-Json)
$required=30
$catNetwork=@(Get-Content -LiteralPath (Join-Path $output 'kcp-cat/summary.json') -Raw|ConvertFrom-Json)
$rejected=Get-Content -LiteralPath (Join-Path $output 'steam-rejected-init/steam-fallback-result.json') -Raw|ConvertFrom-Json
if(-not$rejected.passed-or$rejected.warnings.Count-or@($catNetwork|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count){throw 'New cat KCP or rejected-init fallback failed'}
if($regression.Count-ne$required-or@($regression+$lobby+$battle|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count-or$macros.Count-ne7-or@($macros|Where-Object {-not$_.passed}).Count-or-not$fallback.passed-or$fallback.warnings.Count){throw 'The complete runtime/network/macro checkpoint must pass before collecting a release'}
foreach($file in @('Artifacts/steam-windows-build-result.txt','Artifacts/steam-multiplayer-build-result.txt','Artifacts/steam-friends-build.txt')){$report=Get-Content -LiteralPath (Join-Path $root $file) -Raw;if(-not$report.Contains('Succeeded')-or-not$report.Contains('Errors: 0')-or-not$report.Contains('Warnings: 0')){throw ('Build report failed: '+$file)};Copy-Item -LiteralPath (Join-Path $root $file) -Destination $output}
Copy-Item -LiteralPath $BuildLog -Destination (Join-Path $output 'build.log')
Copy-Item -LiteralPath (Join-Path $root 'Artifacts/cat-mobility-skins-20261208/asset-audit.json') -Destination $output
$shaderSource='E:/大乱斗/Artifacts/cat-wild-sprint-rest-20261208/checkpoint/shader-audit'
$shader=Get-Content -LiteralPath (Join-Path $shaderSource 'result.json') -Raw|ConvertFrom-Json
if(-not $shader.passed -or $shader.checks.Count -ne 2 -or -not($shader.checks[1].Contains('URP17.3-SDK'))){throw 'Both actual Built-in and URP shader passes must pass the GPU audit'}
if($shader.bodyShaderHash -ne (Get-FileHash -LiteralPath (Join-Path $root 'Assets/GameAssets/Shaders/URP_PaperStandee.shader')).Hash -or $shader.stainShaderHash -ne (Get-FileHash -LiteralPath (Join-Path $root 'Assets/GameAssets/Shaders/URP_PaperStainStencil.shader')).Hash){throw 'The tested shader source must match the release'}
if($shader.afterimageShaderHash-ne(Get-FileHash -LiteralPath (Join-Path $root 'Assets/GameAssets/Shaders/URP_PaperAfterimage.shader')).Hash){throw 'The tested afterimage shader must match the release'}
& (Join-Path $PSScriptRoot 'Verify-HeadMountRoundCat-Art.ps1') -BaselinePath $BaselinePath -OutputDirectory $output
Copy-Item -LiteralPath $shaderSource -Destination (Join-Path $output 'shader-audit') -Recurse
$chaosNetwork=@(Get-Content -LiteralPath (Join-Path $output 'kcp-chaos/summary.json') -Raw|ConvertFrom-Json)
if($chaosNetwork.Count-ne2-or@($chaosNetwork|Where-Object {-not$_.passed-or$_.warnings-ne0}).Count){throw 'The actual chaos/podium KCP regression must pass'}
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
$overview=[ordered]@{passed=$true;task='head-mount-round-cat';kcpCatChecks=($catNetwork|Measure-Object -Property checks -Sum).Sum;kcpChaosChecks=($chaosNetwork|Measure-Object -Property checks -Sum).Sum;rejectedSteamInitChecks=$rejected.checks.Count;completedAt=[DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('o');regressionSuites=$regression.Count;regressionChecks=($regression|Measure-Object -Property checks -Sum).Sum;kcpLobbyChecks=($lobby|Measure-Object -Property checks -Sum).Sum;kcpBattleChecks=($battle|Measure-Object -Property checks -Sum).Sum;steamFallbackChecks=$fallback.checks.Count;macroConfigurations=$macros.Count;buildErrors=0;buildWarnings=0;runtimeWarnings=0;unchangedGeneratedBindings=$policy.unchangedGeneratedBindings;preservedPublicSignatures=$policy.preservedPublicSignatures;sourceFiles=$policy.changedFiles;buildFiles=$builds.Count;sourceManifest='source-manifest.json';buildManifest='build-manifest.json';baseline=$BaselinePath;zip='Builds/SteamFriendsTest-480.zip'}
$overview|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'verification-overview.json') -Encoding utf8
$overview|ConvertTo-Json -Depth 5 -Compress
