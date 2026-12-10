$ErrorActionPreference='Stop'
$stage=(Resolve-Path -LiteralPath (Split-Path $PSScriptRoot -Parent)).Path
if($stage -ne 'E:\大乱斗-validation-tmp' -or -not((Get-Content -LiteralPath (Join-Path $stage '.codex-validation-owner.txt') -Raw).StartsWith('cat-wild-sprint-rest-20261208;'))){throw 'SDK harness belongs only in the owned disposable validation project'}
$sdk='E:\Unity\6000.3.29f1\Editor\Data\Resources\PackageManager\BuiltInPackages'
$evidence=Join-Path $stage 'Artifacts/cat-wild-sprint-rest-20261208/sdk-probe'
New-Item -ItemType Directory -Path $evidence -Force|Out-Null
foreach($name in @('manifest','packages-lock')){Copy-Item -LiteralPath (Join-Path $stage ('Packages/'+$name+'.json')) -Destination (Join-Path $evidence ($name+'-before.json')) -Force}
$records=@()
foreach($name in @('com.unity.render-pipelines.core','com.unity.render-pipelines.universal','com.unity.render-pipelines.universal-config')){
 $source=Join-Path $sdk $name;$destination=Join-Path $stage ('Packages/'+$name)
 if(Test-Path -LiteralPath $destination){throw 'Do not overwrite an installed render pipeline package'}
 $package=Get-Content -LiteralPath (Join-Path $source 'package.json') -Raw|ConvertFrom-Json
 $files=@(& rg --files $source -g '*.hlsl' -g '*.cginc')
 foreach($file in $files){$target=Join-Path $destination $file.Substring($source.Length+1);New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force|Out-Null;Copy-Item -LiteralPath $file -Destination $target}
 @{name=$name;version=$package.version;displayName='Temporary SDK shader include harness';description='Unmodified Unity 6.3 SDK HLSL headers for isolated shader pass validation only';unity='6000.3';dependencies=@{}}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $destination 'package.json') -Encoding utf8
 $records+=@{name=$name;version=$package.version;source=$source;headerFiles=$files.Count}
}
$records|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $evidence 'sdk-headers.json') -Encoding utf8
