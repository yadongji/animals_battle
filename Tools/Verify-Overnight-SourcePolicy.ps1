$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-overnight-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/overnight-baseline/file-hashes.json') -Raw -Encoding UTF8|ConvertFrom-Json
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0
foreach($entry in $baseline){
 $path=$entry.Path
 if($path -match '^Assets\\LuaScripts\\'){if((Get-FileHash -LiteralPath (Join-Path $root $path)).Hash -ne $entry.Hash){$failures.Add('Gameplay/Lua file changed: '+$path)}}
 if($path -match '^Assets\\XLua\\Gen\\' -or $path -match '^Assets\\Scripts\\LuaBridge\\(XLuaManager|ArenaLuaBindings|ArenaWorldApi)\.cs$' -or $path -match '^Assets\\Scripts\\Combat\\(ArenaBoundaryComp|AnimalThrownImpactComp|AnimalStaminaComp)\.cs$' -or $path -eq 'Assets\Resources\ArenaTuning.asset' -or $path -match '\.physics?Material$' -or $path -match '^(ConfigData\\|Assets\\Resources\\ConfigData\\|Assets\\LuaScripts\\Config\\Gen\\)'){
  $protected++;if($path -match '^Assets\\XLua\\Gen\\'){$wraps++}
  $file=Join-Path $root $path
  if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Hash){$failures.Add('Protected file changed: '+$path)}
 }
}
function OriginalFile([string]$relative){
 $backup=Join-Path $main ('Artifacts/overnight-backup/'+$relative)
 if(Test-Path -LiteralPath $backup){return $backup};return (Join-Path $main $relative)
}
function MethodBody([string]$text,[string]$signature){
 $start=$text.IndexOf($signature,[StringComparison]::Ordinal);if($start -lt 0){throw ('Method not found: '+$signature)}
 $open=$text.IndexOf('{',$start);$depth=0
 for($i=$open;$i -lt $text.Length;$i++){if($text[$i] -eq '{'){$depth++};if($text[$i] -eq '}'){$depth--;if($depth -eq 0){return $text.Substring($start,$i-$start+1).Replace("`r`n","`n")}}}
 throw ('Unbalanced method: '+$signature)
}
$boundary='Assets/Scripts/Combat/ArenaBoundaryComp.cs'
$old=[IO.File]::ReadAllText((OriginalFile $boundary));$new=[IO.File]::ReadAllText((Join-Path $root $boundary))
$wallStable=$true
foreach($signature in @('public void Build(','public void SetRadius(')){
 if((MethodBody $old $signature) -ne (MethodBody $new $signature)){$wallStable=$false;$failures.Add('Physical wall method changed: '+$signature)}
}
$scene='Assets/Scenes/Phase1Greybox.unity'
$oldScene=[IO.File]::ReadAllText((OriginalFile $scene)).Replace("`r`n","`n");$newScene=[IO.File]::ReadAllText((Join-Path $root $scene)).Replace("`r`n","`n")
$scenePattern='(?ms)^--- !u!(4|54|65) &\d+.*?(?=^--- !u!|\z)'
$oldPhysics=([regex]::Matches($oldScene,$scenePattern)|ForEach-Object {$_.Value.Trim()}|Sort-Object) -join "`n"
$newPhysics=([regex]::Matches($newScene,$scenePattern)|ForEach-Object {$_.Value.Trim()}|Sort-Object) -join "`n"
$sceneStable=$oldPhysics -eq $newPhysics
if(-not $sceneStable){$failures.Add('Serialized scene Transform/Rigidbody/BoxCollider data changed')}
$signatureCount=0
foreach($relative in @('Assets/Scripts/Combat/ArenaBoundaryComp.cs','Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs','Assets/Scripts/UI/ArenaHudView.cs','Assets/Scripts/LuaBridge/ArenaWorldApi.cs','Assets/Scripts/LuaBridge/XLuaManager.cs','Assets/Scripts/GameMode/ArenaWorld.cs','Assets/Scripts/Network/ClientWorldReplicator.cs','Assets/Scripts/Combat/AnimalEntity.cs','Assets/Scripts/Combat/AnimalAttackComp.cs','Assets/Scripts/Combat/AnimalCarryComp.cs','Assets/Scripts/Combat/AnimalEffects.cs','Assets/Scripts/Combat/FoldingChairWeapon.cs','Assets/Scripts/Combat/FoodItemBase.cs')){
 $before=[IO.File]::ReadAllText((OriginalFile $relative));$after=[IO.File]::ReadAllText((Join-Path $root $relative))
 $pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
 foreach($method in [regex]::Matches($before,$pattern)){
  $signatureCount++;$normalized=[regex]::Replace($method.Value,'\s+',' ').Trim()
  $found=$false;foreach($candidate in [regex]::Matches($after,$pattern)){if([regex]::Replace($candidate.Value,'\s+',' ').Trim() -eq $normalized){$found=$true;break}}
  if(-not $found){$failures.Add('Public signature changed: '+$relative+' : '+$normalized)}
 }
}
foreach($relative in @('Assets/Scripts/Combat/ArenaBoundaryComp.cs','Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs','Assets/Scripts/UI/ArenaCameraUiFocusOnSelect.cs')){
 $text=[IO.File]::ReadAllText((Join-Path $root $relative))
 if($text -match 'Time\.timeScale\s*=(?!=)'){$failures.Add('Global time write: '+$relative)}
 if($text -match '\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('Legacy input API: '+$relative)}
}
$log=Join-Path $root 'Artifacts/overnight-build-final.log'
if(Test-Path -LiteralPath $log){if(Select-String -LiteralPath $log -Pattern 'error CS\d+' -Quiet){$failures.Add('C# compiler error in final build log')}}
$cameraAndWallStable=$true
foreach($signature in @('private float SafeDistance(','private void UpdateWallFade(')){
 $relative='Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs';$before=[IO.File]::ReadAllText((OriginalFile $relative));$after=[IO.File]::ReadAllText((Join-Path $root $relative))
 if((MethodBody $before $signature) -ne (MethodBody $after $signature)){$cameraAndWallStable=$false;$failures.Add('Camera occlusion/fade method changed: '+$signature)}
}
foreach($relative in @('Assets/Scripts/Combat/ArenaBoundaryComp.cs')){
 if((Get-FileHash -LiteralPath (OriginalFile $relative)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $relative)).Hash){$cameraAndWallStable=$false;$failures.Add('Protected camera/wall implementation changed: '+$relative)}
}
foreach($file in (Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Scripts') -Filter '*.cs' -Recurse)){
 $relative=$file.FullName.Substring($root.Length+1)
 if($relative -match '\\Editor\\|\\Tests\\' -or $file.Name -eq 'ComedyLabController.cs'){continue}
 $oldFile=OriginalFile $relative
 if((Test-Path -LiteralPath $oldFile) -and (Get-FileHash -LiteralPath $oldFile).Hash -eq (Get-FileHash -LiteralPath $file.FullName).Hash){continue}
 $code=[IO.File]::ReadAllText($file.FullName)
 if($code -match 'Time\.timeScale\s*=(?!=)'){$failures.Add('Non-lab timeScale write: '+$relative)}
 if($code -match '\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('Legacy input API: '+$relative)}
}
foreach($lua in (Get-ChildItem -LiteralPath (Join-Path $root 'Assets/LuaScripts') -Filter '*.lua' -Recurse)){
 $relative=$lua.FullName.Substring((Join-Path $root 'Assets/LuaScripts').Length+1)
 $packed=Join-Path $root ('Assets/Resources/LuaScripts/'+$relative+'.txt')
 if(-not(Test-Path -LiteralPath $packed) -or (Get-FileHash -LiteralPath $packed).Hash -ne (Get-FileHash -LiteralPath $lua.FullName).Hash){$failures.Add('Stale packed Lua: '+$relative)}
}
$result=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedWrapFiles=$wraps;preservedPublicSignatures=$signatureCount;wallBuildAndSetRadiusUnchanged=$wallStable;scenePhysicsUnchanged=$sceneStable;cameraAndWallSourceUnchanged=$cameraAndWallStable;failures=$failures.ToArray();hotPathEvidence='See overnight-runtime-result.json and the retained visual-polish suite: 250 warmed gait/afterimage, podium/pupil/prop and dual-track music/duck/filter/warm-overlay iterations, 0 managed bytes'}
$artifact=Join-Path $root 'Artifacts/overnight-validation';New-Item -ItemType Directory -Path $artifact -Force|Out-Null
$result|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $artifact 'source-policy.json') -Encoding UTF8
$result|Format-List
if($failures.Count -gt 0){throw ($failures -join "`n")}
