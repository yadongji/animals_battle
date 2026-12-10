param([Parameter(Mandatory=$true)][string]$RunName,[ValidateRange(1,4)][int]$Workers=1)
# Native rendering/PhysX jobs must not compete with several players and a batch Editor
# during the canonical warning-free run. Higher concurrency is an explicit stress option.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$runRoot=Join-Path $root ('Artifacts/overnight-validation/'+$RunName)
if(Test-Path -LiteralPath $runRoot){throw 'Use a fresh run name; existing evidence is preserved'}
New-Item -ItemType Directory -Path $runRoot -Force|Out-Null
$player=(Get-ChildItem -LiteralPath (Join-Path $root 'Builds/Windows') -Filter '*.exe'|Where-Object Name -NotLike 'UnityCrash*'|Select-Object -First 1).FullName
if(-not $player){throw 'Build the Windows player first'}
$catalog=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Run-Overnight-Validation.ps1'))
$cases=[regex]::Matches($catalog,"@\('([^']+)','(-arena[^']+)','([^']+)'\)")
if($cases.Count -lt 27){throw 'Missing regression catalog'}
$running=[Collections.Generic.List[object]]::new()
$summary=[Collections.Generic.List[object]]::new()
$next=0
try{
 while($next -lt $cases.Count -or $running.Count -gt 0){
  while($next -lt $cases.Count -and $running.Count -lt $Workers){
   $case=$cases[$next++];$name=$case.Groups[1].Value;$flag=$case.Groups[2].Value;$report=$case.Groups[3].Value
   $dir=Join-Path $runRoot $name;New-Item -ItemType Directory -Path $dir -Force|Out-Null
   $arguments='-batchmode -arenaNoSteam -arenaForceKcp -arenaMilestone C -screen-width 1440 -screen-height 900 '+$flag+' "'+$dir+'" -arenaAchievementTestPath "'+(Join-Path $dir 'arena_achievements.json')+'" -logFile "'+(Join-Path $dir 'player.log')+'"'
   $p=Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
   $running.Add([pscustomobject]@{process=$p;name=$name;dir=$dir;report=$report;started=[DateTime]::UtcNow})
  }
  for($i=$running.Count-1;$i -ge 0;$i--){
   $job=$running[$i];$job.process.Refresh()
   if(-not $job.process.HasExited){if(([DateTime]::UtcNow-$job.started).TotalSeconds -gt 240){Stop-Process -Id $job.process.Id;throw ('Timed out: '+$job.name)};continue}
   $path=Join-Path $job.dir $job.report
   if(-not(Test-Path -LiteralPath $path)){throw ('Missing report: '+$path)}
   $r=Get-Content -LiteralPath $path -Raw -Encoding UTF8|ConvertFrom-Json
   $summary.Add([pscustomobject]@{suite=$job.name;passed=$r.passed -and $job.process.ExitCode -eq 0;exitCode=$job.process.ExitCode;checks=$r.checks.Count;warnings=$r.warnings.Count;error=$r.error})
   $running.RemoveAt($i)
   $summary.ToArray()|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $runRoot 'summary.json') -Encoding UTF8
  }
  if($running.Count){Start-Sleep -Milliseconds 300}
 }
 $summary.ToArray()|Sort-Object suite|Format-Table -AutoSize
 if(@($summary|Where-Object {-not $_.passed -or $_.warnings -gt 0}).Count){throw 'Regression failed; inspect fresh summary and logs'}
}finally{foreach($job in $running){$job.process.Refresh();if(-not $job.process.HasExited){Stop-Process -Id $job.process.Id}}}
