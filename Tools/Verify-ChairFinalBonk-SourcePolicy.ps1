$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-commercial-panda-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/chair-final-bonk-baseline/file-hashes.json') -Raw|ConvertFrom-Json
$allowed=@(
 'Assets/LuaScripts/Combat/AnimalRules.lua',
 'Assets/Resources/LuaScripts/Combat/AnimalRules.lua.txt',
 'Assets/Scripts/Combat/AnimalEntity.cs',
 'Assets/Scripts/Presentation/ComedyPropGeometry.cs',
 'Assets/Scripts/Presentation/AnimalComedyPropAttachComp.cs',
 'Assets/Scripts/Presentation/MatchPodiumPresenter.cs',
 'Assets/Scripts/Tests/DurianChairSmokeCheck.cs',
 'Assets/Scripts/Tests/VisualPolishSmokeCheck.cs',
 'Assets/Scripts/Tests/OvernightMilestoneSmokeCheck.cs'
)
$failures=[Collections.Generic.List[string]]::new()
$protected=0;$wraps=0;$signatures=0
function Original([string]$relative){
 $backup=Join-Path $main ('Artifacts/chair-final-bonk-backup/'+$relative)
 if(Test-Path -LiteralPath $backup){return [IO.File]::ReadAllText($backup)}
 return [IO.File]::ReadAllText((Join-Path $main $relative))
}
$pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
foreach($entry in $baseline){
 $path=$entry.path.Replace('\','/');$file=Join-Path $root $path
 if($path -notin $allowed){
  $protected++;if($path -like 'Assets/XLua/Gen/*'){$wraps++}
  if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $entry.hash){$failures.Add('Unrelated source/asset changed: '+$path)}
  continue
 }
 if($path -notmatch '\.cs$' -or $path -match '/Tests/'){continue}
 $before=Original $path;$after=[IO.File]::ReadAllText($file)
 $afterSignatures=@([regex]::Matches($after,$pattern)|ForEach-Object{[regex]::Replace($_.Value,'\s+',' ').Trim()})
 foreach($method in [regex]::Matches($before,$pattern)){
  $signatures++;$signature=[regex]::Replace($method.Value,'\s+',' ').Trim()
  if($signature -notin $afterSignatures){$failures.Add('Existing public signature changed: '+$path+' '+$signature)}
 }
 if($after -match 'Time\.timeScale\s*=(?!=)|\bInput\.(GetAxis|GetKey|GetMouseButton|mousePosition)|\[CSharpCallLua\]'){$failures.Add('Forbidden clock/input/delegate change: '+$path)}
}
if((Get-FileHash -LiteralPath (Join-Path $root 'Assets/LuaScripts/Combat/AnimalRules.lua')).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root 'Assets/Resources/LuaScripts/Combat/AnimalRules.lua.txt')).Hash){$failures.Add('Packaged Lua is stale')}
$report=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedBindingFiles=$wraps;preservedPublicSignatures=$signatures;failures=$failures.ToArray()}
$output=Join-Path $root 'Artifacts/chair-final-bonk-validation';New-Item -ItemType Directory -Path $output -Force|Out-Null
$report|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'source-policy.json') -Encoding UTF8
$report|ConvertTo-Json -Depth 4
if($failures.Count){throw ($failures -join "`n")}
