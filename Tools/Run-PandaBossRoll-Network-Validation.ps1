param([string]$RunName='panda-boss-roll-real-network-final',[string]$PlayerPath='')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$output=Join-Path $root ('Artifacts/panda-boss-roll-validation/'+$RunName)
if(Test-Path -LiteralPath $output){throw 'Preserve previous network evidence; choose a new RunName'}
$player=if($PlayerPath){[IO.Path]::GetFullPath($PlayerPath)}else{Join-Path $root 'Builds/MultiplayerTest/ArenaAnimals.exe'}
$roles=@('host','client');foreach($role in $roles){New-Item -ItemType Directory -Path (Join-Path $output $role) -Force|Out-Null}
$processes=@()
try{
 foreach($role in $roles){
  if($role -eq 'client'){$until=[DateTime]::UtcNow.AddSeconds(20);while(-not(Test-Path -LiteralPath (Join-Path $output 'host-ready.txt')) -and [DateTime]::UtcNow -lt $until){Start-Sleep -Milliseconds 100};if(-not(Test-Path -LiteralPath (Join-Path $output 'host-ready.txt'))){throw 'Host did not become ready'}}
  $dir=Join-Path $output $role;$flag=if($role -eq 'host'){'-arenaOvernightNetHost'}else{'-arenaOvernightNetClient'}
  $args='-batchmode -arenaNoSteam -arenaForceKcp -screen-width 1280 -screen-height 720 '+$flag+' "'+$dir+'" -arenaAchievementTestPath "'+(Join-Path $dir 'arena_achievements.json')+'" -logFile "'+(Join-Path $dir 'player.log')+'"'
  $processes+=Start-Process -FilePath $player -ArgumentList $args -WindowStyle Hidden -PassThru
 }
 $summary=@();for($i=0;$i -lt 2;$i++){
  $process=$processes[$i];if(-not $process.WaitForExit(75000)){throw ('Network timeout: '+$roles[$i])}
  $r=Get-Content -LiteralPath (Join-Path $output ($roles[$i]+'/overnight-network-result.json')) -Raw -Encoding UTF8|ConvertFrom-Json
  $summary+=[pscustomobject]@{role=$roles[$i];passed=$r.passed -and $process.ExitCode -eq 0;checks=$r.checks.Count;warnings=$r.warnings.Count;error=$r.error}
 }
 $summary|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'summary.json') -Encoding UTF8
 $summary|Format-Table -AutoSize
 if(@($summary|Where-Object {-not $_.passed -or $_.warnings -gt 0}).Count){throw 'Real KCP smoke failed'}
}finally{foreach($process in $processes){$process.Refresh();if(-not $process.HasExited){Stop-Process -Id $process.Id -Force}}}
