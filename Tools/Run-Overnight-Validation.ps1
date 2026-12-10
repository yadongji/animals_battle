param([string]$Only='', [string]$RunName='', [ValidateSet('A','B','C')][string]$Milestone='C',[string]$PlayerPath='')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
$player=if($PlayerPath){[IO.Path]::GetFullPath($PlayerPath)}else{(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Builds/Windows') -Filter '*.exe'|Where-Object Name -NotLike 'UnityCrash*'|Select-Object -First 1).FullName}
if(-not $player){throw 'Build the Windows player first'}
if(-not $RunName){$RunName=Get-Date -Format 'yyyyMMdd-HHmmss'}
$artifact=Join-Path $projectRoot 'Artifacts/overnight-validation'
$runRoot=Join-Path $artifact $RunName
if(Test-Path -LiteralPath $runRoot){throw 'Choose a new RunName; previous evidence is preserved'}
New-Item -ItemType Directory -Path $runRoot -Force|Out-Null
$cases=@(
 @('accessories','-arenaAccessoriesTest','accessories-result.json'),
 @('all-star','-arenaAllStarTest','all-star-result.json'),
 @('cat-v2-stencil','-arenaCatV2StencilTest','cat-v2-stencil-result.json'),
 @('cat-mobility-skin','-arenaCatMobilitySkinTest','cat-mobility-skin-result.json'),
 @('wardrobe','-arenaWardrobeTest','wardrobe-result.json'),
 @('chaos-props','-arenaChaosPropsTest','chaos-props-result.json'),
 @('commercial-cat','-arenaCommercialCatTest','commercial-cat-result.json'),
 @('panda-boss-roll','-arenaPandaBossRollTest','panda-boss-roll-result.json'),
 @('commercial-panda','-arenaCommercialPandaTest','commercial-panda-result.json'),
 @('study-desk','-arenaStudyDeskTest','study-desk-result.json'),
 @('rainbow-paws','-arenaRainbowPawsTest','rainbow-paws-result.json'),
 @('carry-grip-slam','-arenaCarryGripSlamTest','carry-grip-slam-result.json'),
 @('overnight','-arenaOvernightTest','overnight-runtime-result.json'),
 @('visual-polish','-arenaVisualPolishTest','visual-polish-runtime-result.json'),
 @('durian-chair','-arenaDurianChairTest','durian-chair-runtime-result.json'),
 @('cat-bury','-arenaCatBuryTest','cat-bury-runtime-result.json'),
 @('comedy-lab','-arenaComedyLabTest','comedy-lab-runtime-result.json'),
 @('camera-iron','-arenaCameraIronTest','camera-iron-runtime-result.json'),
 @('progressive','-arenaProgressionTest','progressive-runtime-result.json'),
 @('charge','-arenaChargeTest','charge-runtime-result.json'),
 @('p0b','-arenaP0BTest','p0b-runtime-result.json'),
 @('spectator','-arenaSpectatorTest','spectator-runtime-result.json'),
 @('pdd-palm','-arenaPddPalmTest','pdd-palm-runtime-result.json'),
 @('juice','-arenaJuiceTest','juice-runtime-result.json'),
 @('p0a','-arenaP0ATest','p0a-runtime-result.json'),
 @('soak','-arenaP0ASoak','p0a-soak-result.json'),
 @('runtime','-arenaSmokeTest','smoke-result.json'),
 @('wall','-arenaV11Test','v11-smoke-result.json'),
 @('visual','-arenaVisualTest','visual-runtime-result.json'),
 @('camera','-arenaCameraTest','camera-runtime-result.json'),
 @('paper','-arenaPaperTest','paper-runtime-result.json'),
 @('comedy','-arenaComedyTest','comedy-runtime-result.json')
)
$summary=@()
foreach($case in $cases){
 if($Only -and $Only -ne $case[0]){continue}
 $output=Join-Path $runRoot $case[0];New-Item -ItemType Directory -Path $output -Force|Out-Null
 $args='-batchmode -arenaNoSteam -arenaForceKcp -screen-width 1440 -screen-height 900 -arenaMilestone '+$Milestone+' -arenaAchievementTestPath '+[char]34+(Join-Path $output 'arena_achievements.json')+[char]34+' '+$case[1]+' "'+$output+'" -logFile "'+(Join-Path $output 'player.log')+'"'
 $process=Start-Process -FilePath $player -ArgumentList $args -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit(240000)){Stop-Process -Id $process.Id;throw ('Timeout: '+$case[0])}
 $reportPath=Join-Path $output $case[2]
 if(-not(Test-Path -LiteralPath $reportPath)){throw ('Missing fresh report: '+$reportPath)}
 $report=Get-Content -LiteralPath $reportPath -Raw -Encoding UTF8|ConvertFrom-Json
 $summary+=[pscustomobject]@{suite=$case[0];passed=$report.passed -and $process.ExitCode -eq 0;exitCode=$process.ExitCode;checks=$report.checks.Count;warnings=$report.warnings.Count;error=$report.error}
 $summary|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $runRoot 'summary.json') -Encoding UTF8
 $summary|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $artifact 'summary.json') -Encoding UTF8
 $RunName|Set-Content -LiteralPath (Join-Path $artifact 'latest-run.txt') -Encoding UTF8
}
$summary|Format-Table -AutoSize
if(@($summary|Where-Object {-not $_.passed -or $_.warnings -gt 0}).Count -gt 0){throw 'One or more suites failed or reported warnings; see summary.json'}
