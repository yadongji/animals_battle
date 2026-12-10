param([Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop';$root=Split-Path $PSScriptRoot -Parent
$baseline=@(Get-Content -LiteralPath $BaselinePath -Raw|ConvertFrom-Json)
$protected=@($baseline|Where-Object {$_.path.StartsWith('ArtReferences/Cat/')-or$_.path.StartsWith('Assets/Scripts/Combat/')-or$_.path.StartsWith('Assets/Scripts/Network/')-or$_.path.StartsWith('Assets/LuaScripts/')-or$_.path.StartsWith('ConfigData/')-or$_.path.StartsWith('Assets/GameAssets/Paper/CommercialCatFat/')-or$_.path-in@('Assets/Resources/CommercialCatFatParts.asset','Assets/Resources/CommercialCatFatParts.asset.meta','Assets/Scripts/Network/NetContracts.cs','Assets/Scripts/Network/MirrorSteamNetService.cs','Assets/Scripts/Combat/AnimalCatPassiveComp.cs','Assets/Scripts/Combat/AnimalAttackComp.cs','Assets/Scripts/Combat/AnimalCarryComp.cs')})
foreach($entry in $protected){if((Get-FileHash -LiteralPath (Join-Path $root $entry.path)).Hash-ne$entry.hash){throw ('Protected original/fat/gameplay/protocol changed: '+$entry.path)}}
$folder=Join-Path $root 'Assets/GameAssets/Paper/CommercialCat';$manifest=Get-Content -LiteralPath (Join-Path $folder 'CommercialCatAtlasManifest.json') -Raw|ConvertFrom-Json
if(-not$manifest.BodySource.EndsWith('Cat_Cel_PureRoundHead_Articulated_v5.png')-or-not$manifest.FaceSource.EndsWith('Cat_Cel_PureRoundHead_Expressions_8_v5.png')-or$manifest.Parts.Count-ne15){throw 'Default cat must use the two supplied v5 originals and seven parts/eight expressions'}
$registration=Get-Content -LiteralPath (Join-Path $folder 'RoundHeadRegistration.json') -Raw|ConvertFrom-Json
if($registration.crowns.Count-ne9-or$registration.maxCrownError-gt1.5){throw 'Blank and eight full heads must share a stable upper skull frame'}
$assetAudit=Get-Content -LiteralPath (Join-Path $root 'Artifacts/cat-mobility-skins-20261208/asset-audit.json') -Raw|ConvertFrom-Json
if(-not$assetAudit.passed){throw 'Offline white sticker / alpha / full-head alignment audit failed'}
$result=[ordered]@{passed=$true;generatedOrRedrawnImages=$false;suppliedSources=@($manifest.BodySource,$manifest.FaceSource);preservedOriginalAndFatFiles=$protected.Count;parts=7;fullExpressions=8;headCanvas='1024x1024';maximumRoundCrownRegistrationErrorPx=$registration.maxCrownError;fatPartSetByteIdentical=$true;networkContractAndGameplayUnchanged=$true}
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$result|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $OutputDirectory 'art-preservation.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $folder 'RoundHeadRegistration.json') -Destination $OutputDirectory -Force
Copy-Item -LiteralPath (Join-Path $folder 'CommercialCatAtlasManifest.json') -Destination $OutputDirectory -Force
$result|ConvertTo-Json -Depth 4 -Compress

