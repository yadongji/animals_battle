param([switch]$NoPlugins)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$settings=Join-Path $root 'ProjectSettings/ProjectSettings.asset'
$bytes=[IO.File]::ReadAllBytes($settings)
$name=if($NoPlugins){'visual-polish-no-plugins'}else{'visual-polish-no-xlua'}
try{
 $text=[Text.Encoding]::UTF8.GetString($bytes)
 $match=[regex]::Match($text,'(?m)^    Standalone: ([^\r\n]*ENABLE_XLUA[^\r\n]*)')
 if(-not $match.Success){throw 'Expected ENABLE_XLUA in Standalone symbols'}
 $symbols=@($match.Groups[1].Value.Split(';')|Where-Object {$_ -ne 'ENABLE_XLUA' -and (-not $NoPlugins -or $_ -ne 'ENABLE_MIRROR')})
 $replacement='    Standalone: '+($symbols -join ';')
 if($symbols.Count -eq 0){$replacement="    Standalone: ''"}
 [IO.File]::WriteAllText($settings,$text.Replace($match.Value,$replacement),[Text.UTF8Encoding]::new($false))
 $args='-batchmode -nographics -quit -projectPath "'+$root+'" -executeMethod ArenaAnimals.Editor.ComedyLabAuthoring.VerifyStubCompilation -logFile "'+(Join-Path $root ('Artifacts/'+$name+'.log'))+'"'
 $process=Start-Process -FilePath 'E:/Unity/6000.3.29f1/Editor/Unity.exe' -ArgumentList $args -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit(180000)){Stop-Process -Id $process.Id;throw 'Macro compilation timeout'}
 if($process.ExitCode -ne 0){throw 'Macro compilation failed'}
 $result=[IO.File]::ReadAllText((Join-Path $root 'Artifacts/comedy-lab-compile.txt'))
 if($result -notmatch 'ENABLE_XLUA=false' -or ($NoPlugins -and $result -notmatch 'ENABLE_MIRROR=false')){throw 'The intended macro branches were not compiled'}
 Copy-Item -LiteralPath (Join-Path $root 'Artifacts/comedy-lab-compile.txt') -Destination (Join-Path $root ('Artifacts/'+$name+'.txt')) -Force
 Write-Output $result
}finally{[IO.File]::WriteAllBytes($settings,$bytes)}
