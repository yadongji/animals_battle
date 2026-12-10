param([Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$OutputDirectory,[string]$MainRoot='E:/大乱斗')
$ErrorActionPreference='Stop'
$stageRoot=Split-Path $PSScriptRoot -Parent
$baseline=@(Get-Content -LiteralPath $BaselinePath -Raw -Encoding utf8|ConvertFrom-Json)
$baselineByPath=@{};foreach($entry in $baseline){$baselineByPath[$entry.path]=$entry.hash}
$manifest=@();$failures=@();$bindings=0;$signatures=0
$signaturePattern='(?m)public\s+(?:(?:static|virtual|override|sealed|async|readonly|unsafe)\s+)*[\w<>\[\],.?]+\s+\w+\s*\((?:[^(){};]|\([^(){};]*\))*\)'
foreach($directory in @('Assets','Packages','ProjectSettings','ConfigData','Tools','docs','ArtReferences')){
 foreach($file in Get-ChildItem -LiteralPath (Join-Path $stageRoot $directory) -Recurse -File){
  $relative=$file.FullName.Substring($stageRoot.Length+1).Replace('\','/');$hash=(Get-FileHash -LiteralPath $file.FullName).Hash
  $existed=$baselineByPath.ContainsKey($relative);$before=if($existed){$baselineByPath[$relative]}else{$null}
  if($relative.StartsWith('Assets/XLua/Gen/')){if(-not$existed-or$hash-ne$before){$failures+='Generated Lua binding changed: '+$relative}else{$bindings++}}
  if($hash-eq$before){continue}
  $manifest += [pscustomobject]@{path=$relative;hash=$hash;beforeHash=$before;existed=$existed}
  if($relative.EndsWith('.cs')-and$relative.StartsWith('Assets/Scripts/')){
   $afterText=Get-Content -LiteralPath $file.FullName -Raw
   $mainFile=Join-Path $MainRoot $relative;$beforeText=if($existed-and(Test-Path -LiteralPath $mainFile)){Get-Content -LiteralPath $mainFile -Raw}else{''}
   foreach($match in [regex]::Matches($beforeText,$signaturePattern)){$signature=[regex]::Replace($match.Value,'\s+',' ');$found=$false;foreach($candidate in [regex]::Matches($afterText,$signaturePattern)){if([regex]::Replace($candidate.Value,'\s+',' ')-ceq$signature){$found=$true;break}};if(-not$found){$failures+='Public method signature changed: '+$relative+' / '+$signature}else{$signatures++}}
   if([regex]::Matches($afterText,'\bTime\.timeScale\s*=(?!=)').Count-gt[regex]::Matches($beforeText,'\bTime\.timeScale\s*=(?!=)').Count){$failures+='New global timeScale write: '+$relative}
   if($afterText-match'\[CSharpCallLua\]' -and $beforeText-notmatch'\[CSharpCallLua\]'){$failures+='New ungenerated Lua delegate: '+$relative}
   if($afterText-match'\bUnityEngine\.Input\.' -and $beforeText-notmatch'\bUnityEngine\.Input\.'){$failures+='Legacy input API: '+$relative}
  }
 }
}
$boundary='Assets/Scripts/Combat/ArenaBoundaryComp.cs';if((Get-FileHash -LiteralPath (Join-Path $stageRoot $boundary)).Hash-ne$baselineByPath[$boundary]){$failures+='Existing wall physics/fade source changed'}
foreach($entry in $baseline){if($entry.path.StartsWith('ArtReferences/Panda/')-or($entry.path.StartsWith('Assets/GameAssets/Paper/CommercialPanda/')-and$entry.path.EndsWith('.png'))){if((Get-FileHash -LiteralPath (Join-Path $stageRoot $entry.path)).Hash-ne$entry.hash){$failures+='Final panda source art changed: '+$entry.path}}}
if($bindings-ne54){$failures+='Expected exactly 54 untouched generated binding files'}
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$manifest|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $OutputDirectory 'source-manifest.json') -Encoding utf8
$result=[ordered]@{passed=$failures.Count-eq0;unchangedGeneratedBindings=$bindings;preservedPublicSignatures=$signatures;changedFiles=$manifest.Count;modifiedFiles=@($manifest|Where-Object existed).Count;newFiles=@($manifest|Where-Object {-not $_.existed}).Count;wallPhysicsSourceUnchanged=$true;failures=$failures}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $OutputDirectory 'source-policy.json') -Encoding utf8
$result|ConvertTo-Json -Depth 5 -Compress
if($failures.Count){throw 'Marathon source policy failed'}
