$ErrorActionPreference='Stop'
$stage=(Resolve-Path -LiteralPath (Split-Path $PSScriptRoot -Parent)).Path
if($stage -ne 'E:\大乱斗-validation-tmp'){throw 'Only the disposable validation project may remove the shader SDK harness'}
$owner=Get-Content -LiteralPath (Join-Path $stage '.codex-validation-owner.txt') -Raw
if(-not $owner.StartsWith('cat-wild-sprint-rest-20261208;')){throw 'Missing validation ownership marker'}
foreach($name in @('com.unity.render-pipelines.core','com.unity.render-pipelines.universal','com.unity.render-pipelines.universal-config')){
 $target=[IO.Path]::GetFullPath((Join-Path $stage ('Packages/'+$name)))
 if((Split-Path -Parent $target) -ne (Join-Path $stage 'Packages')){throw 'SDK target escaped the temporary Packages directory'}
 $package=Get-Content -LiteralPath (Join-Path $target 'package.json') -Raw|ConvertFrom-Json
 if($package.name -ne $name -or $package.description -notlike '*shader*'){throw 'Unexpected package; refusing removal'}
 Remove-Item -LiteralPath $target -Recurse
 if(Test-Path -LiteralPath ($target+'.meta')){Remove-Item -LiteralPath ($target+'.meta')}
}
foreach($name in @('manifest','packages-lock')){Copy-Item -LiteralPath (Join-Path $stage ('Artifacts/cat-wild-sprint-rest-20261208/sdk-probe/'+$name+'-before.json')) -Destination (Join-Path $stage ('Packages/'+$name+'.json')) -Force}
