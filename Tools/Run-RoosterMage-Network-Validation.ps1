param([string]$RunName='rooster-ranged-mage',[switch]$MultiplayerBuild,[string]$PlayerPath='',[switch]$AllowSteamRuntime)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$folder=if($MultiplayerBuild){'Builds/MultiplayerTest'}else{'Builds/Windows'}
$player=if($PlayerPath){[IO.Path]::GetFullPath($PlayerPath)}else{(Get-ChildItem -LiteralPath (Join-Path $root $folder) -Filter '*.exe'|Where-Object Name -NotLike 'UnityCrash*'|Select-Object -First 1).FullName}
$output=Join-Path $root ('Artifacts/rooster-ranged-mage-network-validation/'+$RunName)
if(Test-Path -LiteralPath $output){throw 'Choose a fresh RunName; previous evidence is preserved'}
$roles=@('host','client');$processes=@()
foreach($role in $roles){New-Item -ItemType Directory -Path (Join-Path $output $role) -Force|Out-Null}
try{
 foreach($role in $roles){
  if($role -eq 'client'){
   $until=[DateTime]::UtcNow.AddSeconds(30)
   while(-not(Test-Path -LiteralPath (Join-Path $output 'host-ready.txt')) -and [DateTime]::UtcNow -lt $until){if($processes[0].HasExited){throw 'Lobby host exited before ready; inspect host report'};Start-Sleep -Milliseconds 100}
   if(-not(Test-Path -LiteralPath (Join-Path $output 'host-ready.txt'))){throw 'Lobby host did not become ready'}
  }
  $dir=Join-Path $output $role;$flag=if($role -eq 'host'){'-arenaItemBattleRoosterMageNetHost'}else{'-arenaItemBattleRoosterMageNetClient'}
  $args='-batchmode -arenaNoSteam -arenaForceKcp -screen-width 1600 -screen-height 900 '+$flag+' "'+$dir+'" -arenaAchievementTestPath "'+(Join-Path $dir 'arena_achievements.json')+'" -logFile "'+(Join-Path $dir 'player.log')+'"'
  if($AllowSteamRuntime){$args=$args.Replace(' -arenaNoSteam','')+' -arenaExpectSteamNames'}
  $processes+=Start-Process -FilePath $player -ArgumentList $args -WindowStyle Hidden -PassThru
 }
 $summary=@();for($i=0;$i -lt 2;$i++){
  $process=$processes[$i];if(-not $process.WaitForExit(180000)){throw ('Lobby network timeout: '+$roles[$i])}
  $report=Get-Content -LiteralPath (Join-Path $output ($roles[$i]+'/rooster-ranged-mage-network-result.json')) -Raw -Encoding UTF8|ConvertFrom-Json
  $summary+=[pscustomobject]@{role=$roles[$i];passed=$report.passed -and $process.ExitCode -eq 0;exitCode=$process.ExitCode;checks=$report.checks.Count;warnings=$report.warnings.Count;error=$report.error}
 }
 $summary|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $output 'summary.json') -Encoding UTF8
 $summary|Format-Table -AutoSize
 if(@($summary|Where-Object {-not $_.passed -or $_.warnings}).Count){throw 'Lobby KCP validation failed; see both role reports'}
}finally{foreach($process in $processes){$process.Refresh();if(-not $process.HasExited){Stop-Process -Id $process.Id -Force}}}






