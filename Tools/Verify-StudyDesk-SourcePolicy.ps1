$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-study-desk-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/study-desk-baseline/file-hashes.json') -Raw -Encoding UTF8|ConvertFrom-Json
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0;$signatures=0;$records=0
function Original([string]$relative){
 $saved=Join-Path $main ('Artifacts/study-desk-backup/'+$relative)
 if(Test-Path -LiteralPath $saved){return [IO.File]::ReadAllText($saved)}
 return [IO.File]::ReadAllText((Join-Path $main $relative))
}
foreach($entry in $baseline.PSObject.Properties){
 $path=$entry.Name
 if($path -match '^Assets/(XLua/Gen/|Scripts/LuaBridge/|LuaScripts/Combat/Cards/)' -or
    ($path -match '^Assets/LuaScripts/' -and $path -notmatch '^Assets/LuaScripts/(Combat/AnimalRules\.lua|Config/Gen/(items|arena_maps)\.lua)$') -or
    $path -match '^Assets/Scripts/Combat/(ArenaBoundaryComp|AnimalThrownImpactComp|AnimalStaminaComp|AnimalCarryComp|AnimalMovementComp|AnimalPandaPassiveComp|AnimalBeetlePassiveComp|AnimalCatPassiveComp|AnimalSeagullPassiveComp|DurianItem)\.cs$' -or
    $path -match '^Assets/Scripts/Presentation/(ArenaThirdPersonCamera|ArenaDynamicMusicDirector|ComedyPropGeometry|PaperWeaponOrbit)\.cs$' -or
    $path -match '\.physics?Material$' -or $path -eq 'Assets/Scenes/Phase1Greybox.unity'){
  $protected++;if($path -match '^Assets/XLua/Gen/'){$wraps++}
  $file=Join-Path $root $path
  if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $entry.Value){$failures.Add('Protected file changed: '+$path)}
 }
}
$methodPattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
foreach($entry in $baseline.PSObject.Properties){
 $relative=$entry.Name
 if($relative -notmatch '^Assets/Scripts/.+\.cs$' -or $relative -match '/(Editor|Tests)/'){continue}
 $file=Join-Path $root $relative
 if((Get-FileHash -LiteralPath $file).Hash -eq $entry.Value){continue}
 $after=[IO.File]::ReadAllText($file);$before=Original $relative
 foreach($method in [regex]::Matches($before,$methodPattern)){
  $signatures++;$sig=[regex]::Replace($method.Value,'\s+',' ').Trim();$found=$false
  foreach($candidate in [regex]::Matches($after,$methodPattern)){if([regex]::Replace($candidate.Value,'\s+',' ').Trim() -eq $sig){$found=$true;break}}
  if(-not $found){$failures.Add('Existing signature changed: '+$relative+' '+$sig)}
 }
 if($relative -notmatch '/ComedyLabController.cs$' -and $after -match 'Time\.timeScale\s*=(?!=)'){$failures.Add('Global simulation clock write: '+$relative)}
 if($after -match '\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('Legacy input API: '+$relative)}
}
foreach($name in @('items','arena_maps')){
 $relative='ConfigData/Datas/'+$name+'.json'
 $before=@((Original $relative)|ConvertFrom-Json);$after=Get-Content -LiteralPath (Join-Path $root $relative) -Raw|ConvertFrom-Json
 foreach($record in $before){$records++;$next=@($after|Where-Object id -eq $record.id);if($next.Count -ne 1 -or ($record|ConvertTo-Json -Depth 30 -Compress) -ne ($next[0]|ConvertTo-Json -Depth 30 -Compress)){$failures.Add('Existing config record changed: '+$name+'/'+$record.id)}}
 $runtime=Get-Content -LiteralPath (Join-Path $root ('Assets/Resources/ConfigData/'+$name+'.json')) -Raw|ConvertFrom-Json
 if(($after|ConvertTo-Json -Depth 30 -Compress) -ne ($runtime.rows|ConvertTo-Json -Depth 30 -Compress)){$failures.Add('Runtime JSON differs from source data: '+$name)}
}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Scripts') -Filter '*.cs' -Recurse){
 $relative=$file.FullName.Substring($root.Length+1).Replace('\','/')
 if($baseline.PSObject.Properties[$relative] -or $relative -match '/(Editor|Tests)/'){continue}
 $code=[IO.File]::ReadAllText($file.FullName)
 if($code -match 'Time\.timeScale\s*=(?!=)'){$failures.Add('New global clock write: '+$relative)}
 if($code -match '\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('New legacy input API: '+$relative)}
}
$relative='Assets/Scripts/Combat/AnimalAttackComp.cs'
$after=[IO.File]::ReadAllText((Join-Path $root $relative)).Replace("            ArenaAnimals.GameMode.ArenaMapManager.Instance?.SweepTowers(_owner,radius,halfAngle);`r`n",'').Replace("            ArenaAnimals.GameMode.ArenaMapManager.Instance?.SweepTowers(_owner,radius,halfAngle);`n",'')
if($after -ne (Original $relative)){$failures.Add('Existing melee physics changed beyond the tower hook')}
$relative='Assets/Scripts/Combat/DamagePipeline.cs'
$after=[IO.File]::ReadAllText((Join-Path $root $relative)).Replace('if (ctx.SpeedDuration > 0){if(ctx.ActionId==13)ctx.Target.StudyStatus?.ApplyWeakness(ctx.SpeedMultiplier,ctx.SpeedDuration);else ctx.Target.ApplySpeed(ctx.SpeedMultiplier, ctx.SpeedDuration);}','if (ctx.SpeedDuration > 0) ctx.Target.ApplySpeed(ctx.SpeedMultiplier, ctx.SpeedDuration);')
if($after -ne (Original $relative)){$failures.Add('Damage pipeline changed beyond the isolated Lua weakness output')}
$relative='Assets/LuaScripts/Combat/AnimalRules.lua'
$after=[IO.File]::ReadAllText((Join-Path $root $relative)).Replace("local StudyDesk=require('Combat.StudyDeskRules')`r`n",'').Replace("local StudyDesk=require('Combat.StudyDeskRules')`n",'').Replace("    if StudyDesk.Apply(c) then return end`r`n",'').Replace("    if StudyDesk.Apply(c) then return end`n",'')
if($after -ne (Original $relative)){$failures.Add('Existing animal Lua rules changed beyond the desk dispatch')}
$result=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedWrapFiles=$wraps;preservedPublicSignatures=$signatures;unchangedOldConfigRecords=$records;failures=$failures.ToArray()}
$artifact=Join-Path $root 'Artifacts/study-desk-validation';New-Item -ItemType Directory -Path $artifact -Force|Out-Null
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $artifact 'source-policy.json') -Encoding UTF8
$result|Format-List
if($failures.Count){throw ($failures -join "`n")}
