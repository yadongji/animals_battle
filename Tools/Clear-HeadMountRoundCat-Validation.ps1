param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop'
$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
if($MainRoot-ne'E:\大乱斗'){throw 'Unexpected main project'}
$evidence=Join-Path $MainRoot 'Artifacts/head-mount-round-cat-20261208';$checkpoint=Join-Path $evidence 'checkpoint'
$proof=Get-Content -LiteralPath (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json
if(-not$proof.passed){throw 'Only delete the task clone after a verified publication'}
foreach($entry in @(Get-Content -LiteralPath (Join-Path $checkpoint 'build-manifest.json') -Raw|ConvertFrom-Json)){if((Get-FileHash -LiteralPath (Join-Path $MainRoot $entry.path)).Hash-ne$entry.hash){throw ('Published package hash differs: '+$entry.path)}}
$temporary='E:\大乱斗-validation-tmp';$retained=@()
if(Test-Path -LiteralPath $temporary){
 $resolved=(Resolve-Path -LiteralPath $temporary).Path
 if($resolved-ne'E:\大乱斗-validation-tmp'-or-not((Get-Content -LiteralPath (Join-Path $resolved '.codex-validation-owner.txt') -Raw).StartsWith('head-mount-round-cat-20261208;'))){throw 'Unexpected temporary ownership'}
 $active=@(Get-CimInstance Win32_Process|Where-Object {($_.ExecutablePath -and $_.ExecutablePath.StartsWith($resolved+'\',[StringComparison]::OrdinalIgnoreCase))-or($_.Name-eq'Unity.exe'-and$_.CommandLine-like('*'+$resolved+'*'))})
 if($active.Count){throw 'A validation player or Editor is still active'}
 $diagnostics=Join-Path $evidence 'diagnostics';New-Item -ItemType Directory -Path $diagnostics -Force|Out-Null
 foreach($relative in @('Artifacts/head-mount-round-cat-20261208/first-smoke','Artifacts/overnight-validation/round-cat-first-full','Artifacts/cat-mobility-network-validation/round-cat-first-kcp')){ $from=Join-Path $resolved $relative;if(Test-Path -LiteralPath $from){$to=Join-Path $diagnostics (Split-Path $from -Leaf);foreach($file in Get-ChildItem -LiteralPath $from -Recurse -File|Where-Object {$_.Extension-in@('.json','.log')}){$destination=Join-Path $to $file.FullName.Substring($from.Length+1);New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force|Out-Null;Copy-Item -LiteralPath $file.FullName -Destination $destination}}}
 try{Remove-Item -LiteralPath $resolved -Recurse -Force -ErrorAction Stop}
 catch{
  # A mapped native diagnostic image may deny deletion. Retain only those denied
  # files by ordinary same-volume renames; never elevate or stop the main Editor.
  foreach($file in Get-ChildItem -LiteralPath $resolved -Recurse -File -Force){
   $source=[IO.Path]::GetFullPath($file.FullName);if(-not$source.StartsWith($resolved+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Cleanup escaped its checked root'}
   try{Remove-Item -LiteralPath $source -Force -ErrorAction Stop}
   catch{if($_.CategoryInfo.Category-notin@('PermissionDenied','WriteError','ResourceBusy')){throw};$relative=$source.Substring($resolved.Length+1);$target=[IO.Path]::GetFullPath((Join-Path $diagnostics ('retained-'+$relative.Replace('\','__'))));if((Split-Path -Parent $target)-ne$diagnostics-or(Test-Path -LiteralPath $target)){throw 'Unsafe diagnostic retention target'};Move-Item -LiteralPath $source -Destination $target;$retained+=@{original=$relative;retained=$target;bytes=$file.Length}}
  }
  Remove-Item -LiteralPath $resolved -Recurse -Force
 }
}
$editor=@(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"|Where-Object {$_.CommandLine-match('(?i)-projectpath\s+"?'+[regex]::Escape($MainRoot)+'"?(\s|$)')})
@{passed=(-not(Test-Path -LiteralPath $temporary));temporaryProjectRemoved=(-not(Test-Path -LiteralPath $temporary));mainEditorStillRunning=$editor.Count-gt0;mainEditorPids=@($editor|ForEach-Object ProcessId);retainedMappedFiles=$retained;buildBackupCount=@(Get-ChildItem -LiteralPath (Join-Path $MainRoot 'Builds')|Where-Object Name -like '*-before-*').Count;completedAt=[DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('o')}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $evidence 'cleanup.json') -Encoding utf8
