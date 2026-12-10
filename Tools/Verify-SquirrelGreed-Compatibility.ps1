param([string]$Evidence='Artifacts/squirrel-greedy-feast-20261209')
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot -Parent
$output=Join-Path $project $Evidence
Add-Type -Path 'E:/Unity/6000.3.29f1/Editor/Data/Managed/Unity.Cecil.dll'
function Read-PublicApi([string]$path){
 $assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path)
 try{
  $api=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
  foreach($type in $assembly.MainModule.Types){
   if(-not $type.IsPublic -or -not $type.Namespace.StartsWith('ArenaAnimals.')){continue}
   foreach($method in $type.Methods){
    if(-not $method.IsPublic){continue}
    $parameters=@($method.Parameters|ForEach-Object {$_.ParameterType.FullName}) -join ','
    $signature=$type.FullName+'::'+$method.Name+'`'+$method.GenericParameters.Count+'('+ $parameters+') -> '+$method.ReturnType.FullName+' static='+$method.IsStatic
    [void]$api.Add($signature)
   }
   foreach($property in $type.Properties){
    if(($property.GetMethod -and $property.GetMethod.IsPublic) -or ($property.SetMethod -and $property.SetMethod.IsPublic)){
     [void]$api.Add($type.FullName+'::property '+$property.Name+' -> '+$property.PropertyType.FullName)
    }
   }
  }
  return ,$api
 }finally{$assembly.Dispose()}
}
$before=Read-PublicApi (Join-Path $output 'Assembly-CSharp-before.dll')
$after=Read-PublicApi (Join-Path $project 'Library/ScriptAssemblies/Assembly-CSharp.dll')
$missing=@($before|Where-Object {-not $after.Contains($_)})
$baseline=Get-Content -LiteralPath (Join-Path $output 'baseline.json') -Raw -Encoding utf8|ConvertFrom-Json
$protected=@($baseline|Where-Object {$_.path.StartsWith('Assets/XLua/Gen/') -or $_.path -eq 'Assets/Scripts/Combat/ArenaBoundaryComp.cs' -or $_.path -eq 'ProjectSettings/DynamicsManager.asset'})
$changed=@($protected|Where-Object {(Get-FileHash -LiteralPath (Join-Path $project $_.path)).Hash -ne $_.hash})
$result=[ordered]@{passed=($missing.Count-eq0 -and $changed.Count-eq0);publicMethodsAndPropertiesPreserved=$before.Count;missingPublicApi=$missing;protectedFiles=$protected.Count;unchangedGeneratedBindings=@($protected|Where-Object {$_.path.StartsWith('Assets/XLua/Gen/')}).Count;changedProtectedFiles=@($changed|ForEach-Object {$_.path})}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'compatibility.json') -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not $result.passed){throw 'Public API / generated binding / snapshot compatibility failed'}

$assemblyBefore=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $output 'Assembly-CSharp-before.dll'))
$assemblyAfter=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $project 'Library/ScriptAssemblies/Assembly-CSharp.dll'))
$contractReport=@()
try{
 foreach($name in @('ArenaAnimals.Combat.PlayerInputCommand','ArenaAnimals.Network.ClientInputMsg','ArenaAnimals.Network.EntitySnapshot','ArenaAnimals.Network.WorldSnapshot','ArenaAnimals.Network.HostWorldSnapshotMsg')){
  $typeBefore=$assemblyBefore.MainModule.GetType($name);$typeAfter=$assemblyAfter.MainModule.GetType($name)
  if(-not $typeBefore -or -not $typeAfter){throw ('Missing network/input contract: '+$name)}
  $fieldsBefore=@($typeBefore.Fields|Where-Object IsPublic);$fieldsAfter=@($typeAfter.Fields|Where-Object IsPublic)
  for($i=0;$i-lt$fieldsBefore.Count;$i++){if($i-ge$fieldsAfter.Count -or $fieldsBefore[$i].Name-cne$fieldsAfter[$i].Name -or $fieldsBefore[$i].FieldType.FullName-cne$fieldsAfter[$i].FieldType.FullName){throw ('Contract was not append-only: '+$name+' / '+$fieldsBefore[$i].Name)}}
  $contractReport+=[pscustomobject]@{type=$name;preservedFields=$fieldsBefore.Count;appendedFields=$fieldsAfter.Count-$fieldsBefore.Count;passed=$true}
 }
}finally{$assemblyBefore.Dispose();$assemblyAfter.Dispose()}
$contractReport|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'append-only-contracts.json') -Encoding utf8
$contractReport|Format-Table -AutoSize








$preservePaths=@('Assets/Scripts/UI/LambStyleUiTheme.cs','Assets/Scripts/UI/CardDraftView.cs','Assets/Scripts/UI/ActivePropHudView.cs','Assets/Scripts/UI/GameModeHubView.cs','Assets/Scripts/UI/MultiplayerLobbyView.cs','Assets/Scripts/UI/AchievementWallView.cs','Assets/Scripts/Combat/AnimalAttackComp.cs','Assets/Scripts/Presentation/LayeredPaperRig.cs','Assets/Scripts/Config/ArenaTuning.cs','Assets/Resources/ArenaTuning.asset')
$preservation=@();foreach($path in $preservePaths){$old=@($baseline|Where-Object path -eq $path);$same=$old.Count-eq1 -and (Get-FileHash -LiteralPath (Join-Path $project $path)).Hash-eq$old[0].hash;$preservation+=[pscustomobject]@{path=$path;unchanged=$same};if(-not $same){throw ('Protected latest UI/squirrel/rig source changed: '+$path)}}
$preservation|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $output 'latest-ui-squirrel-rig.json') -Encoding utf8
$protocol=@();foreach($path in @('Assets/Scripts/Network/NetContracts.cs','Assets/Scripts/Network/MirrorSteamNetService.cs','Assets/Scripts/Combat/CombatTypes.cs')){$old=@($baseline|Where-Object path -eq $path);$same=$old.Count-eq1-and(Get-FileHash -LiteralPath (Join-Path $project $path)).Hash-eq$old[0].hash;$protocol+=[pscustomobject]@{path=$path;byteIdentical=$same};if(-not$same){throw ('Protocol changed: '+$path)}}
$protocol|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $output 'network-unchanged.json') -Encoding utf8