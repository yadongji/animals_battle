$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$suffix='-commercial-panda-validation'
$main=if($root.EndsWith($suffix)){$root.Substring(0,$root.Length-$suffix.Length)}else{$root}
$baseline=Get-Content -LiteralPath (Join-Path $main 'Artifacts/steam-p2p-baseline/file-hashes.json') -Raw | ConvertFrom-Json
$allowed=@(
 'Assets/Scripts/Core/GameEntry.cs','Assets/Scripts/Network/ArenaTransportBootstrap.cs','Assets/Scripts/Network/MirrorSteamNetService.cs',
 'Assets/Scripts/Network/MirrorLobbyProtocol.cs','Assets/Scripts/Network/LobbyRoomState.cs','Assets/Scripts/Network/LocalLoopbackNetService.cs',
 'Assets/Scripts/UI/MultiplayerLobbyView.cs','Assets/Scripts/LuaBridge/XLuaManager.cs',
 'Assets/Scripts/Editor/MultiplayerTestBuilder.cs','Assets/Scripts/Editor/Phase1ProjectBuilder.cs','Assets/Scripts/Combat/FoodItemBase.cs',
 'Assets/Scripts/Tests/ChargeCombatSmokeCheck.cs','Assets/Scripts/Tests/P0BSmokeCheck.cs','Assets/Scripts/Tests/SpectatorSmokeCheck.cs','Assets/Scripts/Tests/OvernightNetworkSmokeCheck.cs',
 'Assets/Scripts/Tests/MultiplayerLobbySmokeCheck.cs',
 'Assets/LuaScripts/UI/UI_MultiplayerLobby.lua','Assets/Resources/LuaScripts/UI/UI_MultiplayerLobby.lua.txt',
 'Packages/com.unity.inputsystem/InputSystem/InputManager.cs','ProjectSettings/ProjectSettings.asset','docs/GDD_and_Architecture_v1.0.md',
 'Tools/Run-Overnight-Validation.ps1','Tools/Run-LobbyNetwork-Validation.ps1','Tools/Run-PandaBossRoll-Network-Validation.ps1'
)
$failures=[Collections.Generic.List[string]]::new();$protected=0;$bindings=0;$signatures=0
function Original([string]$path){$backup=Join-Path $main ('Artifacts/steam-p2p-backup/'+$path);if(Test-Path -LiteralPath $backup){return [IO.File]::ReadAllText($backup)};return [IO.File]::ReadAllText((Join-Path $main $path))}
$pattern='(?m)^\s*public\s+(?:(?:static|virtual|override|sealed|async)\s+)*[\w<>\[\],.?]+\s+\w+\([^)]*\)'
foreach($entry in $baseline){
 $path=$entry.path;$file=Join-Path $root $path
 if($path -notin $allowed){$protected++;if($path -like 'Assets/XLua/Gen/*'){$bindings++};if(-not(Test-Path -LiteralPath $file)-or(Get-FileHash -LiteralPath $file).Hash -ne $entry.hash){$failures.Add('Unrelated protected source changed: '+$path)};continue}
 if($path -notmatch '\.cs$'){continue};$before=Original $path;$after=[IO.File]::ReadAllText($file)
 $afterMethods=@([regex]::Matches($after,$pattern)|ForEach-Object{[regex]::Replace($_.Value,'\s+',' ').Trim()})
 foreach($method in [regex]::Matches($before,$pattern)){$signatures++;$signature=[regex]::Replace($method.Value,'\s+',' ').Trim();if($signature -notin $afterMethods){$failures.Add('Old public signature changed: '+$path+' '+$signature)}}
}
$settings=[IO.File]::ReadAllText((Join-Path $root 'ProjectSettings/ProjectSettings.asset'))
if($settings.Replace(';ENABLE_STEAMWORKS','').Replace(';ENABLE_FIZZY_STEAMWORKS','') -ne (Original 'ProjectSettings/ProjectSettings.asset')){$failures.Add('Settings changed beyond enabling Steam/Fizzy')}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Scripts') -Recurse -Filter '*.cs'){
 $relative=[IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/');$entry=$baseline|Where-Object path -eq $relative|Select-Object -First 1
 if($entry -and (Get-FileHash -LiteralPath $file.FullName).Hash -eq $entry.hash){continue}
 $text=[IO.File]::ReadAllText($file.FullName)
 if($text -match 'Time\.timeScale\s*[+*/-]?=(?!=)|\[CSharpCallLua\]|UnityEngine\.Input\.|\bInput\.(GetKey|GetAxis|GetMouseButton)'){$failures.Add('Forbidden global clock/input/Lua delegate change: '+$relative)}
}
foreach($path in @('Assets/Scripts/GameMode/MultiplayerSessionController.cs','Assets/Scripts/UI/MultiplayerLobbyView.cs','Assets/Scripts/UI/NetworkStatusHudView.cs')){if([IO.File]::ReadAllText((Join-Path $root $path)) -match '\b(using Mirror|using kcp2k|using Steamworks|Mirror\.|kcp2k\.)'){$failures.Add('Transport dependency leaked into business/view: '+$path)}}
if((Get-FileHash (Join-Path $root 'Assets/LuaScripts/UI/UI_MultiplayerLobby.lua')).Hash -ne (Get-FileHash (Join-Path $root 'Assets/Resources/LuaScripts/UI/UI_MultiplayerLobby.lua.txt')).Hash){$failures.Add('Packed lobby Lua is stale')}
$report=[pscustomobject]@{passed=$failures.Count -eq 0;protectedFiles=$protected;unchangedBindingFiles=$bindings;preservedPublicSignatures=$signatures;failures=$failures.ToArray()}
$output=Join-Path $root 'Artifacts/steam-p2p-validation';New-Item -ItemType Directory -Path $output -Force|Out-Null
$report|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $output 'source-policy.json') -Encoding UTF8
$report|ConvertTo-Json -Depth 4;if($failures.Count){throw ($failures -join "`n")}
