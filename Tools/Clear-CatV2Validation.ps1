param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop'
$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$evidence=Join-Path $MainRoot 'Artifacts/cat-v2-stencil-20261208'
$published=Get-Content -LiteralPath (Join-Path $evidence 'checkpoint/published-integrity.json') -Raw|ConvertFrom-Json
if(-not $published.passed){throw 'Delete validation data only after verified publication'}
$manifest=@(Get-Content -LiteralPath (Join-Path $evidence 'checkpoint/build-manifest.json') -Raw|ConvertFrom-Json)
foreach($entry in $manifest){if((Get-FileHash -LiteralPath (Join-Path $MainRoot $entry.path)).Hash-ne$entry.hash){throw ('Published build changed: '+$entry.path)}}
$temporary='E:\大乱斗-validation-tmp'
if(Test-Path -LiteralPath $temporary){
 $resolved=(Resolve-Path -LiteralPath $temporary).Path
 if($resolved -ne 'E:\大乱斗-validation-tmp' -or -not((Get-Content -LiteralPath (Join-Path $resolved '.codex-validation-owner.txt') -Raw).StartsWith('cat-v2-stencil-20261208;'))){throw 'Unexpected temporary project ownership'}
 $users=@(Get-CimInstance Win32_Process|Where-Object {$_.ExecutablePath -and $_.ExecutablePath.StartsWith($resolved+'\',[StringComparison]::OrdinalIgnoreCase) -or ($_.Name -eq 'Unity.exe' -and $_.CommandLine -like ('*'+$resolved+'*'))})
 if($users.Count){throw 'A validation player or Editor is still using the temporary project'}
 $diagnostics=Join-Path $evidence 'diagnostics';New-Item -ItemType Directory -Path $diagnostics -Force|Out-Null
 foreach($run in @('cat-v2-stencil-release-regression','cat-v2-final-regression','cat-v2-oblique-probe')){
  $source=Join-Path $resolved ('Artifacts/overnight-validation/'+$run)
  if(Test-Path -LiteralPath $source){
   $target=Join-Path $diagnostics $run;New-Item -ItemType Directory -Path $target -Force|Out-Null
   Copy-Item -LiteralPath (Join-Path $source 'summary.json') -Destination $target
   foreach($file in Get-ChildItem -LiteralPath $source -Recurse -Filter '*result.json'){Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $target ($file.Directory.Name+'-'+$file.Name))}
   foreach($file in Get-ChildItem -LiteralPath $source -Recurse -Filter 'player.log'){Get-Content -LiteralPath $file.FullName -Tail 65|Set-Content -LiteralPath (Join-Path $target ($file.Directory.Name+'-exit.log')) -Encoding utf8}
  }
 }
 foreach($name in @('cat-v2-d3d11','cat-v2-d3d12')){Copy-Item -LiteralPath (Join-Path $resolved ('Artifacts/diagnostics/'+$name)) -Destination (Join-Path $diagnostics $name) -Recurse}
 Remove-Item -LiteralPath $resolved -Recurse -Force
}
# Prior task's disposable clone is already represented by its published checkpoint.
$oldClone=[IO.Path]::GetFullPath((Join-Path $MainRoot 'Artifacts/CatMobilityValidationProject'))
if(Test-Path -LiteralPath $oldClone){
 $oldProof=Get-Content -LiteralPath (Join-Path $MainRoot 'Artifacts/cat-mobility-skins-20261208/checkpoint/published-integrity.json') -Raw|ConvertFrom-Json
 if(-not$oldProof.passed -or (Split-Path -Parent $oldClone) -ne (Join-Path $MainRoot 'Artifacts') -or -not(Test-Path -LiteralPath (Join-Path $oldClone 'Tools/Collect-CatMobility-Checkpoint.ps1'))){throw 'Unexpected previous clone; refusing deletion'}
 if(@(Get-CimInstance Win32_Process|Where-Object {$_.CommandLine -like ('*'+$oldClone+'*')}).Count){throw 'The previous validation clone is still in use'}
 Remove-Item -LiteralPath $oldClone -Recurse -Force
}
$buildRoot=(Resolve-Path -LiteralPath (Join-Path $MainRoot 'Builds')).Path
$removed=@()
foreach($name in @('Windows-before-cat-mobility-20261208','MultiplayerTest-before-cat-mobility-20261208','SteamFriendsTest-before-cat-mobility-20261208','SteamFriendsTest-480-before-cat-mobility-20261208.zip')){
 $target=[IO.Path]::GetFullPath((Join-Path $buildRoot $name))
 if((Split-Path -Parent $target) -ne $buildRoot){throw 'Build cleanup target escaped Builds'}
 if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Recurse -Force;$removed+=$name}
}
@{passed=$true;temporaryProjectRemoved=(-not(Test-Path -LiteralPath $temporary));previousCloneRemoved=(-not(Test-Path -LiteralPath $oldClone));removedOldBuildBackups=$removed;mainEditorStillRunning=[bool](Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"|Where-Object {$_.CommandLine -like ('*-projectpath '+$MainRoot+' *')});completedAt=[DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('o')}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $evidence 'cleanup.json') -Encoding utf8
