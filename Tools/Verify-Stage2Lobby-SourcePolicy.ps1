$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent;$suffix='-commercial-panda-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/stage2-lobby-baseline/file-hashes.json') -Raw|ConvertFrom-Json
$allowed=@('Assets/LuaScripts/UI/UI_GreyboxHUD.lua','Assets/Resources/LuaScripts/UI/UI_GreyboxHUD.lua.txt','Assets/Scripts/Core/GameEntry.cs','Assets/Scripts/GameMode/ArenaMapManager.cs','Assets/Scripts/GameMode/ArenaWorld.cs','Assets/Scripts/GameMode/MatchFlowController.cs','Assets/Scripts/Network/ClientWorldReplicator.cs','Assets/Scripts/Network/LocalLoopbackNetService.cs','Assets/Scripts/Network/MirrorSteamNetService.cs','Assets/Scripts/Network/NetContracts.cs','Assets/Scripts/UI/ArenaMapSelectionView.cs','Assets/Scripts/UI/MultiplayerLobbyView.cs','ProjectSettings/ProjectSettings.asset','Assets/Scripts/Tests/SpectatorSmokeCheck.cs')
$failures=[Collections.Generic.List[string]]::new();$protected=0;$wraps=0;$signatures=0
function Original([string]$path){$backup=Join-Path $main ('Artifacts/stage2-lobby-backup/'+$path);if(Test-Path -LiteralPath $backup){return [IO.File]::ReadAllText($backup)};return [IO.File]::ReadAllText((Join-Path $main $path))}
$pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
foreach($entry in $baseline){
 $path=$entry.path;$file=Join-Path $root $path
 if($path -notin $allowed){$protected++;if($path -like 'Assets/XLua/Gen/*'){$wraps++};if(-not(Test-Path -LiteralPath $file)-or(Get-FileHash -LiteralPath $file).Hash -ne $entry.hash){$failures.Add('Unrelated protected source changed: '+$path)};continue}
 if($path -notmatch '\.cs$'){continue};$before=Original $path;$after=[IO.File]::ReadAllText($file)
 $afterMethods=@([regex]::Matches($after,$pattern)|ForEach-Object{[regex]::Replace($_.Value,'\s+',' ').Trim()})
 foreach($method in [regex]::Matches($before,$pattern)){$signatures++;$signature=[regex]::Replace($method.Value,'\s+',' ').Trim();if($signature -notin $afterMethods){$failures.Add('Old public signature changed: '+$path+' '+$signature)}}
}
$before=Original 'Assets/Scripts/Network/NetContracts.cs';$after=[IO.File]::ReadAllText((Join-Path $root 'Assets/Scripts/Network/NetContracts.cs'))
$body=$before.Substring($before.IndexOf('public interface INetService'));foreach($line in $body.Split("`n")){$clean=$line.Trim();if($clean -and $clean -ne '{' -and $clean -ne '}' -and -not $after.Contains($clean)){$failures.Add('Old network interface member changed: '+$clean)}}
$settings=[IO.File]::ReadAllText((Join-Path $root 'ProjectSettings/ProjectSettings.asset'))
if($settings.Replace(';ENABLE_MIRROR','') -ne (Original 'ProjectSettings/ProjectSettings.asset').Replace(';ENABLE_MIRROR','')){$failures.Add('Settings changed beyond enabling Mirror')}
if($settings -notmatch '(?m)^    Standalone: [^\r\n]*ENABLE_XLUA[^\r\n]*ENABLE_MIRROR'){$failures.Add('Interactive default must enable both xLua and Mirror')}
foreach($name in @('UI_GreyboxHUD','UI_MultiplayerLobby')){if((Get-FileHash -LiteralPath (Join-Path $root ('Assets/LuaScripts/UI/'+$name+'.lua'))).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root ('Assets/Resources/LuaScripts/UI/'+$name+'.lua.txt'))).Hash){$failures.Add('Stale packed Lua: '+$name)}}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Scripts') -Recurse -Filter '*.cs'){
 $relative=$file.FullName.Substring($root.Length+1).Replace('\','/');$entry=$baseline|Where-Object path -eq $relative|Select-Object -First 1
 if($entry -and (Get-FileHash -LiteralPath $file.FullName).Hash -eq $entry.hash){continue}
 $text=[IO.File]::ReadAllText($file.FullName)
 if($text -match 'Time\.timeScale\s*[+*/-]?=(?!=)|\[CSharpCallLua\]|UnityEngine\.Input\.|\bInput\.(GetKey|GetAxis|GetMouseButton)'){$failures.Add('Forbidden clock/input/Lua delegate change: '+$relative)}
}
foreach($path in @('Assets/Scripts/GameMode/MultiplayerSessionController.cs','Assets/Scripts/UI/MultiplayerLobbyView.cs','Assets/Scripts/UI/NetworkStatusHudView.cs')){if([IO.File]::ReadAllText((Join-Path $root $path)) -match '\b(using Mirror|using kcp2k|using Steamworks|Mirror\.|kcp2k\.)'){$failures.Add('Transport dependency leaked into business/view: '+$path)}}
$report=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedBindingFiles=$wraps;preservedPublicSignatures=$signatures;oldNetworkInterfacePreserved=$true;failures=$failures.ToArray()}
$output=Join-Path $root 'Artifacts/stage2-lobby-validation';New-Item -ItemType Directory -Path $output -Force|Out-Null;$report|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'source-policy.json') -Encoding UTF8
$report|ConvertTo-Json -Depth 4;if($failures.Count){throw ($failures -join "`n")}
