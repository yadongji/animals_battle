param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$RunTag='final')
$ErrorActionPreference='Stop'
$taskRoot=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $taskRoot
$settings=Join-Path $taskRoot 'ProjectSettings/ProjectSettings.asset'
$bytes=[IO.File]::ReadAllBytes($settings)
$macroEvidence=Join-Path $taskRoot ('Artifacts/commercial-panda-validation/macros-'+$RunTag)
$output=Join-Path $taskRoot ('Artifacts/commercial-panda-validation/mirror-commercial-'+$RunTag)
if((Test-Path -LiteralPath $macroEvidence) -or (Test-Path -LiteralPath $output)){throw 'Choose a fresh RunTag; previous evidence is preserved'}
New-Item -ItemType Directory -Path $macroEvidence,$output -Force|Out-Null
try {
 $text=[Text.Encoding]::UTF8.GetString($bytes)
 $line=[regex]::Match($text,'(?m)^    Standalone: ([^\r\n]*ENABLE_XLUA[^\r\n]*)')
 if(-not $line.Success){throw 'Standalone symbols not found'}
 $symbols=$line.Groups[1].Value.Trim("'")
 if($symbols -notmatch 'ENABLE_MIRROR'){$symbols+=';ENABLE_MIRROR'}
 [IO.File]::WriteAllText($settings,$text.Replace($line.Value,'    Standalone: '+$symbols),[Text.UTF8Encoding]::new($false))
 $args='-batchmode -nographics -quit -projectPath "'+$taskRoot+'" -executeMethod ArenaAnimals.Editor.ComedyLabAuthoring.BuildMultiplayerTest -logFile "'+$taskRoot+'\Artifacts\commercial-panda-mirror-build-'+$RunTag+'.log"'
 $process=Start-Process -FilePath 'E:\Unity\6000.3.29f1\Editor\Unity.exe' -ArgumentList $args -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit(240000)){Stop-Process -Id $process.Id;throw 'Mirror build timeout'}
 if($process.ExitCode){throw 'Mirror build failed'}
 Copy-Item Artifacts/comedy-lab-multiplayer-build.txt,Artifacts/comedy-lab-editor-tools.txt -Destination $macroEvidence
 $args='-batchmode -screen-width 1440 -screen-height 900 -arenaCommercialPandaTest "'+$output+'" -arenaAchievementTestPath "'+$output+'\arena_achievements.json" -logFile "'+$output+'\player.log"'
 $process=Start-Process -FilePath (Join-Path $taskRoot 'Builds/MultiplayerTest/ArenaAnimals.exe') -ArgumentList $args -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit(60000)){Stop-Process -Id $process.Id;throw 'Mirror commercial panda smoke timeout'}
 if($process.ExitCode){throw 'Mirror commercial panda smoke failed'}
 & .\Tools\Run-CommercialPanda-Network-Validation.ps1 -RunName ('commercial-real-network-'+$RunTag)
 & .\Tools\Verify-Overnight-MacroCompile.ps1
 if(-not $?){throw 'Mirror-only macro compile failed'}
 Copy-Item Artifacts/overnight-no-xlua.log,Artifacts/overnight-no-xlua.txt -Destination $macroEvidence
 & .\Tools\Verify-Overnight-MacroCompile.ps1 -NoPlugins
 if(-not $?){throw 'No-plugin macro compile failed'}
 Copy-Item Artifacts/overnight-no-plugins.log,Artifacts/overnight-no-plugins.txt -Destination $macroEvidence
} finally {
 [IO.File]::WriteAllBytes($settings,$bytes)
}
'Mirror build, commercial panda smoke, real KCP and both fallback macros passed; original project symbols restored.'
