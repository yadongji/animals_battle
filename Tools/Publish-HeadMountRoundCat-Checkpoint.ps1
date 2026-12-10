param([Parameter(Mandatory=$true)][string]$CheckpointRoot,[string]$MainRoot='E:/大乱斗')
$ErrorActionPreference='Stop'
$stageRoot=[IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent));$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$CheckpointRoot=(Resolve-Path -LiteralPath $CheckpointRoot).Path
$overview=Get-Content -LiteralPath (Join-Path $CheckpointRoot 'verification-overview.json') -Raw|ConvertFrom-Json
if(-not$overview.passed){throw 'A fully passed checkpoint is required before publication'}
foreach($relative in @('regression/summary.json','kcp-lobby/summary.json','kcp-battle/summary.json','kcp-cat/summary.json','kcp-chaos/summary.json','macro-compile/summary.json')){
 $results=@(Get-Content -LiteralPath (Join-Path $CheckpointRoot $relative) -Raw|ConvertFrom-Json)
 if(-not$results.Count-or@($results|Where-Object {-not$_.passed-or($_.PSObject.Properties.Name-contains'warnings'-and$_.warnings-ne0)}).Count){throw ('Unverified checkpoint: '+$relative)}
}
$fallback=Get-Content -LiteralPath (Join-Path $CheckpointRoot 'steam-fallback/steam-fallback-result.json') -Raw|ConvertFrom-Json
if(-not$fallback.passed-or$fallback.warnings.Count){throw 'Steam fallback must be green'}
$source=@(Get-Content -LiteralPath (Join-Path $CheckpointRoot 'source-manifest.json') -Raw|ConvertFrom-Json)
$builds=@(Get-Content -LiteralPath (Join-Path $CheckpointRoot 'build-manifest.json') -Raw|ConvertFrom-Json)
foreach($entry in $source+$builds){if((Get-FileHash -LiteralPath (Join-Path $stageRoot $entry.path)).Hash-ne$entry.hash){throw ('Validated staging file changed: '+$entry.path)}}
foreach($entry in $source){
 $target=[IO.Path]::GetFullPath((Join-Path $MainRoot $entry.path))
 if(-not$target.StartsWith($MainRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Source target escaped the intended project'}
 if($entry.existed){if(-not(Test-Path -LiteralPath $target)-or((Get-FileHash -LiteralPath $target).Hash-ne$entry.beforeHash-and(Get-FileHash -LiteralPath $target).Hash-ne$entry.hash)){throw ('Concurrent source edit: '+$entry.path)}}
 elseif(Test-Path -LiteralPath $target){if((Get-FileHash -LiteralPath $target).Hash-ne$entry.hash){throw ('New file conflicts with user content: '+$entry.path)}}
}
$pendingSource=@($source|Where-Object {$candidate=Join-Path $MainRoot $_.path;-not(Test-Path -LiteralPath $candidate)-or(Get-FileHash -LiteralPath $candidate).Hash-ne$_.hash})
$shader=Get-Content -LiteralPath (Join-Path $CheckpointRoot 'shader-audit/result.json') -Raw|ConvertFrom-Json
if(-not $shader.passed -or $shader.checks.Count -ne 2){throw 'Both pipeline shader passes must have real GPU evidence'}
$backupRoot=Join-Path $MainRoot 'Artifacts/head-mount-round-cat-20261208/source-backup'
if(Test-Path -LiteralPath $backupRoot){throw 'Source rollback checkpoint already exists'}
New-Item -ItemType Directory -Path $backupRoot|Out-Null
foreach($entry in $pendingSource){
 $target=Join-Path $MainRoot $entry.path
 if($entry.existed){$backup=Join-Path $backupRoot $entry.path;New-Item -ItemType Directory -Path (Split-Path -Parent $backup) -Force|Out-Null;Copy-Item -LiteralPath $target -Destination $backup}
 New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force|Out-Null
 Copy-Item -LiteralPath (Join-Path $stageRoot $entry.path) -Destination $target -Force
}
# Replace the latest packages directly. Never create or move any *-before-* build folders.
foreach($entry in $builds){
 $target=[IO.Path]::GetFullPath((Join-Path $MainRoot $entry.path))
 if(-not $target.StartsWith((Join-Path $MainRoot 'Builds')+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Build target escaped Builds'}
 New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force|Out-Null
 Copy-Item -LiteralPath (Join-Path $stageRoot $entry.path) -Destination $target -Force
}
foreach($entry in $source+$builds){if((Get-FileHash -LiteralPath (Join-Path $MainRoot $entry.path)).Hash-ne$entry.hash){throw ('Published hash mismatch: '+$entry.path)}}
$targetEvidence=Join-Path $MainRoot 'Artifacts/head-mount-round-cat-20261208/checkpoint'
New-Item -ItemType Directory -Path $targetEvidence -Force|Out-Null
foreach($entry in Get-ChildItem -LiteralPath $CheckpointRoot){Copy-Item -LiteralPath $entry.FullName -Destination $targetEvidence -Recurse -Force}
$result=[ordered]@{passed=$true;task='head-mount-round-cat';publishedSourceFiles=$pendingSource.Count;alreadyPresentSourceFiles=$source.Count-$pendingSource.Count;publishedPaths=@($pendingSource|ForEach-Object {$_.path});verifiedBuildFiles=$builds.Count;sourceBackup=$backupRoot;buildBackups=@();zipHash=(Get-FileHash -LiteralPath (Join-Path $MainRoot 'Builds/SteamFriendsTest-480.zip')).Hash}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $targetEvidence 'published-integrity.json') -Encoding utf8
$result|ConvertTo-Json -Depth 5 -Compress
