param([Parameter(Mandatory=$true)][string]$RunTag,[Parameter(Mandatory=$true)][string]$BaselinePath,[Parameter(Mandatory=$true)][string]$BuildLog)
$ErrorActionPreference='Stop'
# Keep canonical native-job/physics checks sequential and leave the user's main Editor untouched.
& (Join-Path $PSScriptRoot 'Run-Marathon2-Regression.ps1') -RunName ($RunTag+'-regression') -Workers 1
& (Join-Path $PSScriptRoot 'Run-CatMobility-Network-Validation.ps1') -RunName ($RunTag+'-cat') -MultiplayerBuild
& (Join-Path $PSScriptRoot 'Run-Overnight-Network-Validation.ps1') -RunName ($RunTag+'-chaos')
& (Join-Path $PSScriptRoot 'Run-LobbyNetwork-Validation.ps1') -RunName ($RunTag+'-lobby') -MultiplayerBuild
& (Join-Path $PSScriptRoot 'Run-PandaBossRoll-Network-Validation.ps1') -RunName ($RunTag+'-battle')
& (Join-Path $PSScriptRoot 'Run-Steam-Fallback-Validation.ps1') -RunName $RunTag -SkipSteamInit
& (Join-Path $PSScriptRoot 'Run-Steam-RejectedInit-Validation.ps1') -RunName $RunTag
& (Join-Path $PSScriptRoot 'Verify-Steam-MacroCompile.ps1') -RunName ($RunTag+'-macros')
& (Join-Path $PSScriptRoot 'Collect-SeamlessCatJoints-Checkpoint.ps1') -RunTag $RunTag -BaselinePath $BaselinePath -BuildLog $BuildLog


