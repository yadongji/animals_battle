$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-camera-iron-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/camera-iron-baseline/file-hashes.json') -Raw -Encoding UTF8|ConvertFrom-Json
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0
foreach($entry in $baseline){
 $path=$entry.Path
 if($path -match '^Assets\\XLua\\Gen\\' -or $path -match '^Assets\\Scripts\\LuaBridge\\(XLuaManager|ArenaLuaBindings|ArenaWorldApi)\.cs$' -or $path -match '^Assets\\Scripts\\Combat\\(AnimalAttackComp|AnimalCarryComp|AnimalThrownImpactComp|AnimalEntity|AnimalStaminaComp)\.cs$' -or $path -eq 'Assets\Resources\ArenaTuning.asset' -or $path -match '\.physics?Material$' -or $path -match '^(ConfigData\\|Assets\\Resources\\ConfigData\\|Assets\\LuaScripts\\Config\\Gen\\)'){
  $protected++;if($path -match '^Assets\\XLua\\Gen\\'){$wraps++}
  $file=Join-Path $root $path
  if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Hash){$failures.Add('Protected file changed: '+$path)}
 }
}
function OriginalFile([string]$relative){
 $backup=Join-Path $main ('Artifacts/camera-iron-backup/'+$relative)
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
foreach($relative in @('Assets/Scripts/Combat/ArenaBoundaryComp.cs','Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs','Assets/Scripts/UI/ArenaHudView.cs','Assets/Scripts/LuaBridge/ArenaWorldApi.cs','Assets/Scripts/LuaBridge/XLuaManager.cs','Assets/Scripts/GameMode/ArenaWorld.cs','Assets/Scripts/Network/ClientWorldReplicator.cs')){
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
$log=Join-Path $root 'Artifacts/camera-iron-build-final.log'
if(Test-Path -LiteralPath $log){if(Select-String -LiteralPath $log -Pattern 'error CS\d+' -Quiet){$failures.Add('C# compiler error in final build log')}}
$result=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedWrapFiles=$wraps;preservedPublicSignatures=$signatureCount;wallBuildAndSetRadiusUnchanged=$wallStable;scenePhysicsUnchanged=$sceneStable;failures=$failures.ToArray();hotPathEvidence='See camera-iron-runtime-result.json: 250 warmed camera/fade iterations, 0 managed bytes'}
$artifact=Join-Path $root 'Artifacts/camera-iron-validation';New-Item -ItemType Directory -Path $artifact -Force|Out-Null
$result|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $artifact 'source-policy.json') -Encoding UTF8
$result|Format-List
if($failures.Count -gt 0){throw ($failures -join "`n")}
