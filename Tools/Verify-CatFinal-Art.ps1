param([Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$baseline=@(Get-Content -LiteralPath $BaselinePath -Raw|ConvertFrom-Json);$hashes=@{};foreach($e in $baseline){$hashes[$e.path]=$e.hash}
$edit=Get-Content -LiteralPath (Join-Path $root 'ArtReferences/Cat/Cat_FinalExpressionEditAudit.json') -Raw|ConvertFrom-Json
if(-not$edit.passed-or$edit.lockedCells-ne6-or-not$edit.earsAndOuterSilhouettesUnchanged-or$edit.laserRedPixels-lt3000){throw 'Two-cell pixel/ear/red-eye audit failed'}
$checked=@()
foreach($name in @('Head_Blank','HairTuft','Belly','ArmL','ArmR','LegL','LegR','Tail','Head_SlapAttack','Head_Exhausted','Head_HissSpike','Head_DizzyHollow','Head_HeadacheSquint','Head_CrushedBlank')){
 $path='Assets/GameAssets/Paper/CommercialCat/'+$name+'.png';$actual=(Get-FileHash -LiteralPath (Join-Path $root $path)).Hash
 if($actual-ne$hashes[$path]){throw ('A locked default body/expression changed: '+$path)}
 $checked+=@{path=$path;hash=$actual}
}
foreach($e in $baseline|Where-Object {($_.path.StartsWith('Assets/GameAssets/Paper/CommercialCatFat/')-or$_.path.StartsWith('ArtReferences/Cat/Skins/FatOrange/'))-and$_.path.EndsWith('.png')}){
 if((Get-FileHash -LiteralPath (Join-Path $root $e.path)).Hash-ne$e.hash){throw ('Archived Fat Orange artwork changed: '+$e.path)}
 $checked+=@{path=$e.path;hash=$e.hash}
}
foreach($name in @('Head_Normal','Head_LaserHypnosis')){$path='Assets/GameAssets/Paper/CommercialCat/'+$name+'.png';if((Get-FileHash -LiteralPath (Join-Path $root $path)).Hash-eq$hashes[$path]){throw ('The requested face was not refreshed: '+$name)}}
$rawBody='ArtReferences/Cat/Cat_Cel_CharacterSheet_v2.png';if((Get-FileHash -LiteralPath (Join-Path $root $rawBody)).Hash-ne$hashes[$rawBody]){throw 'The approved v2 body drawing was changed'}
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
@{passed=$true;lockedSourceCells=6;lockedRuntimeExpressions=6;lockedDefaultBodyParts=8;untouchedArchivedPngs=$checked.Count-14;laserRedPixels=$edit.laserRedPixels;earAndOuterSilhouettePixelsUnchanged=$true;verifiedImages=$checked;builtInImageGen=$true;promptRecord='ArtReferences/Cat/Generation_Prompts_FinalWildSprintRest_20261208.txt'}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $OutputDirectory 'art-preservation.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $root 'ArtReferences/Cat/Cat_FinalExpressionEditAudit.json') -Destination $OutputDirectory
