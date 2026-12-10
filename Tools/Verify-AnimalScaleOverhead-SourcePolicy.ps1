$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent;$suffix='-commercial-panda-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$base=Get-Content -LiteralPath (Join-Path $main 'Artifacts/animal-scale-overhead-baseline/file-hashes.json') -Raw|ConvertFrom-Json
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0;$signatures=0
function Original([string]$relative){$saved=Join-Path $main ('Artifacts/animal-scale-overhead-backup/'+$relative);if(Test-Path -LiteralPath $saved){return [IO.File]::ReadAllText($saved)};return [IO.File]::ReadAllText((Join-Path $main $relative))}
foreach($entry in $base.PSObject.Properties){
 $path=$entry.Name
 $stable=$path -match '^Assets/(XLua/Gen/|LuaScripts/|Scripts/LuaBridge/)' -or ($path -match '^Assets/Scripts/Combat/' -and $path -notin @('Assets/Scripts/Combat/AnimalCarryComp.cs','Assets/Scripts/Combat/DurianItem.cs')) -or ($path -match '^Assets/Scripts/Network/' -and $path -ne 'Assets/Scripts/Network/ClientWorldReplicator.cs') -or $path -match '\.physics?Material$' -or $path -eq 'Assets/Scenes/Phase1Greybox.unity'
 if($stable){$protected++;if($path -match '^Assets/XLua/Gen/'){$wraps++};if((Get-FileHash -LiteralPath (Join-Path $root $path)).Hash -ne $entry.Value){$failures.Add('Protected file changed: '+$path)}}
}
$pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
foreach($entry in $base.PSObject.Properties){
 $path=$entry.Name;if($path -notmatch '^Assets/Scripts/.+\.cs$' -or $path -match '/(Editor|Tests)/' -or $path -like '*SmokeCheck.cs'){continue}
 $file=Join-Path $root $path;if((Get-FileHash -LiteralPath $file).Hash -eq $entry.Value){continue}
 $before=Original $path;$after=[IO.File]::ReadAllText($file)
 foreach($m in [regex]::Matches($before,$pattern)){$signatures++;$signature=[regex]::Replace($m.Value,'\s+',' ').Trim();$found=$false;foreach($n in [regex]::Matches($after,$pattern)){if([regex]::Replace($n.Value,'\s+',' ').Trim() -eq $signature){$found=$true;break}};if(-not $found){$failures.Add('Existing method signature changed: '+$path+' '+$signature)}}
 if($after -match 'Time\.timeScale\s*=(?!=)|\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)'){$failures.Add('Forbidden clock/input write: '+$path)}
}
# The edited combat class keeps every damage/pickup/lifetime method byte-for-byte.
$path='Assets/Scripts/Combat/DurianItem.cs';$before=(Original $path).Replace("`r",'');$after=[IO.File]::ReadAllText((Join-Path $root $path)).Replace("`r",'')
foreach($markers in @(@('public override void OnPickedUp','private void LateUpdate'),@('// Snapshot-only visual state:','protected override void OnLanded'))){$a0=$before.IndexOf($markers[0]);$a1=$before.IndexOf($markers[1]);$b0=$after.IndexOf($markers[0]);$b1=$after.IndexOf($markers[1]);if($a0 -lt 0 -or $b0 -lt 0 -or $before.Substring($a0,$a1-$a0) -ne $after.Substring($b0,$b1-$b0)){$failures.Add('Durian gameplay/snapshot section changed')}}
if((Get-FileHash -LiteralPath (Join-Path $root 'ProjectSettings/ProjectSettings.asset')).Hash -ne $base.'ProjectSettings/ProjectSettings.asset'){$failures.Add('Original build macros not restored')}
$output=Join-Path $root 'Artifacts/animal-scale-overhead-validation';New-Item -ItemType Directory -Path $output -Force|Out-Null
$report=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedBindingFiles=$wraps;preservedPublicSignatures=$signatures;failures=$failures.ToArray()}
$report|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'source-policy.json') -Encoding UTF8
$report|ConvertTo-Json -Depth 4
if($failures.Count){throw ($failures -join "`n")}
