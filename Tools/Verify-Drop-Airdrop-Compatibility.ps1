param([string]$Evidence='Artifacts/drop-airdrop-review-20261209')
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
$protected=@($baseline|Where-Object {$_.path.StartsWith('Assets/XLua/Gen/') -or $_.path -eq 'Assets/Scripts/Network/NetContracts.cs' -or $_.path -eq 'Assets/Scripts/Combat/ArenaBoundaryComp.cs' -or $_.path -eq 'ProjectSettings/DynamicsManager.asset'})
$changed=@($protected|Where-Object {(Get-FileHash -LiteralPath (Join-Path $project $_.path)).Hash -ne $_.hash})
$result=[ordered]@{passed=($missing.Count-eq0 -and $changed.Count-eq0);publicMethodsAndPropertiesPreserved=$before.Count;missingPublicApi=$missing;protectedFiles=$protected.Count;unchangedGeneratedBindings=@($protected|Where-Object {$_.path.StartsWith('Assets/XLua/Gen/')}).Count;entitySnapshotSourceUnchanged=($changed.path -notcontains 'Assets/Scripts/Network/NetContracts.cs');changedProtectedFiles=@($changed|ForEach-Object {$_.path})}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'compatibility.json') -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not $result.passed){throw 'Public API / generated binding / snapshot compatibility failed'}





