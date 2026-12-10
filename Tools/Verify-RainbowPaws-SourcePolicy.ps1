$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-rainbow-paws-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/rainbow-paws-baseline/file-hashes.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0;$lua=0
foreach($entry in $baseline.PSObject.Properties){
 $path=$entry.Name
 if($path -match '^Assets/(LuaScripts/|XLua/Gen/|Scripts/LuaBridge/)' -or $path -match '^Assets/Scripts/Combat/(ArenaBoundaryComp|AnimalThrownImpactComp|AnimalStaminaComp|AnimalAttackComp|AnimalCarryComp|DamagePipeline)\.cs$' -or $path -match '^Assets/Resources/(ArenaTuning|AnimalComedyMotionTuning|ArenaAudioMixProfile)\.asset$' -or $path -match '^Assets/Scripts/Presentation/(ArenaDynamicMusicDirector|PaperFaceLayer|FaceExpressionSet)\.cs$' -or $path -match '\.physics?Material$' -or $path -match '^(ConfigData/|Assets/Resources/ConfigData/)' -or $path -eq 'Assets/Scenes/Phase1Greybox.unity'){
  $protected++;if($path -match '^Assets/XLua/Gen/'){$wraps++};if($path -match '^Assets/LuaScripts/'){$lua++}
  $file=Join-Path $root $path
  if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $entry.Value){$failures.Add('Protected file changed: '+$path)}
 }
}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Scripts') -Filter '*.cs' -Recurse){
 $relative=$file.FullName.Substring($root.Length+1).Replace('\','/')
 if($relative -match '/Editor/|/Tests/' -or $file.Name -eq 'ComedyLabController.cs'){continue}
 $entry=$baseline.PSObject.Properties[$relative]
 if($entry -and (Get-FileHash -LiteralPath $file.FullName).Hash -eq $entry.Value){continue}
 $code=[IO.File]::ReadAllText($file.FullName)
 if($code -match 'Time\.timeScale\s*=(?!=)'){$failures.Add('New global clock write: '+$relative)}
 if($code -match '\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('Legacy input API: '+$relative)}
}
$publicSignatures=0
foreach($relative in @('Assets/Scripts/GameMode/ArenaWorld.cs','Assets/Scripts/Combat/DurianItem.cs','Assets/Scripts/Network/ClientWorldReplicator.cs','Assets/Scripts/Presentation/PaperBillboardVisual.cs','Assets/Scripts/Presentation/PaperWeaponOrbit.cs','Assets/Scripts/Presentation/AnimalComedyPropAttachComp.cs','Assets/Scripts/Presentation/ComedyLabController.cs')){
 $backup=Join-Path $main ('Artifacts/rainbow-paws-backup/'+$relative)
 $before=if(Test-Path -LiteralPath $backup){[IO.File]::ReadAllText($backup)}else{[IO.File]::ReadAllText((Join-Path $main $relative))}
 $after=[IO.File]::ReadAllText((Join-Path $root $relative))
 $pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
 foreach($method in [regex]::Matches($before,$pattern)){
  $publicSignatures++;$sig=[regex]::Replace($method.Value,'\s+',' ').Trim();$found=$false
  foreach($candidate in [regex]::Matches($after,$pattern)){if([regex]::Replace($candidate.Value,'\s+',' ').Trim() -eq $sig){$found=$true;break}}
  if(-not $found){$failures.Add('Existing signature changed: '+$relative+' '+$sig)}
 }
}
$result=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedWrapFiles=$wraps;unchangedLuaFiles=$lua;preservedPublicSignatures=$publicSignatures;failures=$failures.ToArray()}
$artifact=Join-Path $root 'Artifacts/rainbow-paws-validation';New-Item -ItemType Directory -Path $artifact -Force|Out-Null
$result|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $artifact 'source-policy.json') -Encoding UTF8
$result|Format-List
if($failures.Count){throw ($failures -join "`n")}
