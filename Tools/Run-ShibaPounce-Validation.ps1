param([string]$RunName='shiba-pounce',[string]$PlayerPath='',[switch]$IncludeNetwork)
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot -Parent
$player=if($PlayerPath){[IO.Path]::GetFullPath($PlayerPath)}else{Join-Path $project 'Builds/Windows/大乱斗.exe'}
$run=Join-Path $project ('Artifacts/shiba-pounce-validation/'+$RunName)
if(Test-Path -LiteralPath $run){throw 'Use a fresh RunName to preserve previous evidence'}
New-Item -ItemType Directory -Path $run -Force|Out-Null
$cases=@(
 @('shiba-pounce','-arenaItemBattleShibaTest','shiba-pounce-result.json'),
 @('p0b','-arenaP0BTest','p0b-runtime-result.json'),
 @('overnight','-arenaOvernightTest','overnight-runtime-result.json'),
 @('glue-liquid','-arenaItemBattleGlueTest','glue-liquid-result.json'),
 @('squirrel-greed','-arenaItemBattleSquirrelTest','squirrel-greed-result.json'),
 @('item-battle-batch2','-arenaItemBattleBatch2Test','item-battle-batch2-result.json'),
 @('item-battle-batch1','-arenaItemBattleBatch1Test','item-battle-batch1-result.json'),
 @('progressive','-arenaProgressionTest','progressive-runtime-result.json'),
 @('drop-airdrop','-arenaDropAirdropTest','drop-airdrop-result.json'),
 @('runtime','-arenaSmokeTest','smoke-result.json'),
 @('durian-chair','-arenaDurianChairTest','durian-chair-runtime-result.json'),
 @('specialized','-arenaSpecializedCombatTest','specialized-combat-result.json'),
 @('all-star','-arenaAllStarTest','all-star-result.json'),
 @('wall','-arenaV11Test','v11-smoke-result.json'),
 @('chestnut','-arenaChairChestnutTest','chair-chestnut-result.json'),
 @('camera-iron','-arenaCameraIronTest','camera-iron-runtime-result.json'),
 @('p0a','-arenaP0ATest','p0a-runtime-result.json')
)
$summary=@()
foreach($case in $cases){
 $dir=Join-Path $run $case[0];New-Item -ItemType Directory -Path $dir -Force|Out-Null
 $args='-batchmode -arenaNoSteam -arenaForceKcp '+$case[1]+' "'+$dir+'" -arenaAchievementTestPath "'+$dir+'/achievements.json" -logFile "'+$dir+'/player.log"'
 $process=Start-Process -FilePath $player -ArgumentList $args -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit(180000)){Stop-Process -Id $process.Id;throw ('Test timeout: '+$case[0])}
 $result=Get-Content -LiteralPath (Join-Path $dir $case[2]) -Raw -Encoding utf8|ConvertFrom-Json
 $summary+=[pscustomobject]@{suite=$case[0];passed=$result.passed -and $process.ExitCode-eq0;exitCode=$process.ExitCode;checks=$result.checks.Count;warnings=$result.warnings.Count;error=$result.error}
 $summary|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $run 'summary.json') -Encoding utf8
 $summary[-1]|ConvertTo-Json -Compress
}
if($IncludeNetwork){& (Join-Path $PSScriptRoot 'Run-ShibaPounce-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-SpecializedCombat-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-AllStar-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-GlueLiquid-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-SquirrelGreed-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-ItemBattleBatch2-Network-Validation.ps1') -RunName $RunName -PlayerPath $player; & (Join-Path $PSScriptRoot 'Run-ItemBattleBatch1-Network-Validation.ps1') -RunName $RunName -PlayerPath $player}
if(@($summary|Where-Object {-not $_.passed -or $_.warnings-gt0}).Count){throw 'Item-battle regression failed; inspect summary.json'}



