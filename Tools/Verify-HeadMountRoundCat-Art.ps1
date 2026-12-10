param([Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$baseline=@(Get-Content -LiteralPath $BaselinePath -Raw|ConvertFrom-Json);$byPath=@{};foreach($entry in $baseline){$byPath[$entry.path]=$entry.hash}
$protected=@($baseline|Where-Object {$_.path.StartsWith('ArtReferences/Cat/Skins/FatOrange/')-or($_.path.StartsWith('Assets/GameAssets/Paper/CommercialCatFat/')-and$_.path.EndsWith('.png'))-or$_.path-in@('ArtReferences/Cat/Cat_Cel_CharacterSheet_v1.png','ArtReferences/Cat/Cat_Cel_CharacterSheet_v2.png','ArtReferences/Cat/Cat_Cel_HeadExpressions_8_v1.png')})
foreach($entry in $protected){if((Get-FileHash -LiteralPath (Join-Path $root $entry.path)).Hash-ne$entry.hash){throw ('Legacy/fat source art changed: '+$entry.path)}}
foreach($name in @('Cat_Cel_CharacterSheet_v2.png','Cat_Cel_HeadExpressions_8_v1.png','Cat_RestBall_v1.png')){if((Get-FileHash -LiteralPath (Join-Path $root ('ArtReferences/Cat/Archive/PreRoundHead/'+$name))).Hash-ne$byPath[('ArtReferences/Cat/'+$name)]){throw 'The pre-round-head archive must preserve exact original bytes'}}
if((Get-FileHash -LiteralPath (Join-Path $root 'Assets/GameAssets/Paper/CommercialCatFat/Cat_RestBall.png')).Hash-ne$byPath['Assets/GameAssets/Paper/CommercialCat/Cat_RestBall.png']){throw 'The fat skin must retain the previous curled-cat art independently'}
$audit=Get-Content -LiteralPath (Join-Path $root 'ArtReferences/Cat/RoundCatHollowCompositeAudit.json') -Raw|ConvertFrom-Json
if($audit.editedCell-ne5-or$audit.changedPixels.Count-ne8-or$audit.changedPixels[5]-lt1000){throw 'Missing precise generated hollow-cheek refinement'}
for($i=0;$i-lt8;$i++){if($i-ne5-and$audit.changedPixels[$i]-ne0){throw 'Hollow-cheek refinement modified a locked expression'}}
$assetAudit=Get-Content -LiteralPath (Join-Path $root 'Artifacts/cat-mobility-skins-20261208/asset-audit.json') -Raw|ConvertFrom-Json
if(-not$assetAudit.passed){throw 'Offline cut/alpha/ear audit failed'}
$earErrors=@($assetAudit.checks|Where-Object {$_-like'*registered lateral airplane ears*'-and$_-match'error ([0-9.]+)px'}|ForEach-Object {[double]::Parse([regex]::Match($_,'error ([0-9.]+)px').Groups[1].Value,[Globalization.CultureInfo]::InvariantCulture)})
if($earErrors.Count-ne9-or($earErrors|Measure-Object -Maximum).Maximum-gt15){throw 'The nine blank/expression heads must share registered airplane ears'}
Add-Type -AssemblyName System.Drawing
$sourceImages=@();foreach($name in @('Cat_Cel_RoundHead_Expressions_8_v2.png','Cat_Cel_ArticulatedParts_v3.png','Cat_RestBall_v1.png')){$file=Join-Path $root ('ArtReferences/Cat/'+$name);$bitmap=[Drawing.Bitmap]::new($file);try{foreach($point in @(@(0,0),@(($bitmap.Width-1),0),@(0,($bitmap.Height-1)),@(($bitmap.Width-1),($bitmap.Height-1)))){$c=$bitmap.GetPixel($point[0],$point[1]);if($c.R-ne251-or$c.G-ne231-or$c.B-ne208-or$c.A-ne255){throw 'The source exterior must be one flat opaque warm-beige matte'}};$sourceImages+=@{path=('ArtReferences/Cat/'+$name);width=$bitmap.Width;height=$bitmap.Height;hash=(Get-FileHash -LiteralPath $file).Hash}}finally{$bitmap.Dispose()}}
$manifest=Get-Content -LiteralPath (Join-Path $root 'Assets/GameAssets/Paper/CommercialCat/CommercialCatAtlasManifest.json') -Raw|ConvertFrom-Json
if(-not$manifest.BodySource.EndsWith('Cat_Cel_ArticulatedParts_v3.png')-or-not$manifest.FaceSource.EndsWith('Cat_Cel_RoundHead_Expressions_8_v2.png')){throw 'The default part set is not cut from the new final sources'}
foreach($file in @('Assets/Scripts/Network/NetContracts.cs','Assets/Scripts/Network/MirrorSteamNetService.cs')){if((Get-FileHash -LiteralPath (Join-Path $root $file)).Hash-ne$byPath[$file]){throw 'The established networking contract or service changed'}}
$result=[ordered]@{passed=$true;builtInImageGen=$true;sourceImages=$sourceImages;preservedLegacyImages=$protected.Count;archivedOriginals=3;fatRestArtPreserved=$true;hollowRefinementLockedCells=7;maximumAirplaneEarErrorPx=($earErrors|Measure-Object -Maximum).Maximum;flatMatte='FBE7D0';networkContractAndServiceUnchanged=$true;promptRecords=@('ArtReferences/Cat/Generation_Prompts_RoundHeadArticulated_20261208.txt','ArtReferences/Cat/Generation_Prompts_RoundHead_HollowRefinement_20261208.txt')}
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $OutputDirectory 'art-preservation.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $root 'ArtReferences/Cat/RoundCatHollowCompositeAudit.json') -Destination $OutputDirectory -Force
$result|ConvertTo-Json -Depth 5 -Compress
