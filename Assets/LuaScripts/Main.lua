ItemBattleReactions=require('Combat.ItemBattleReactions')
local EventBus=require('Framework.LuaEventBus')
local Reactions=require('Combat.ReactionMatrix')
local Cards=require('Combat.CardRegistry')
local AnimalRules=require('Combat.AnimalRules')
local Hud=require('UI.UI_GreyboxHUD')
local Draft=require('UI.UI_CardDraft')
local Airdrops=require('GameMode.ArenaAirdrops')
local Toast=require('UI.UI_AirdropToast')
local Spectator=require('UI.UI_Spectator')
local EmoteWheel=require('UI.UI_EmoteWheel')
local animals=require('Config.Gen.animals')
assert(#animals==5,'Animal configuration was not generated')
CombatHooks={
 ApplyAnimalRules=AnimalRules.Apply,
 ApplyReactionMatrix=Reactions.Apply,OnDealDamage=Cards.DispatchDealDamage,OnTakeDamage=Cards.DispatchTakeDamage,OnItemCollide=Cards.DispatchItemCollide,
 RegisterActor=Cards.Register,RemoveActor=Cards.Remove,EquipCards=Cards.Equip,OnStatusChanged=Cards.StatusChanged,
 OnDodgeOrKnockback=Cards.DodgeOrKnockback,OnItemPickedUp=Cards.ItemPickedUp,OnWeaponBroken=Cards.WeaponBroken,BuffPickedUp=Cards.BuffPickedUp,
 OnDamageResolved=Cards.DispatchResolved,OnOpponentGrabbed=Cards.OpponentGrabbed }
UIHooks={OnHud=Hud.OnHud,OnAction=Hud.OnAction,OnDraft=Draft.OnSnapshot,OnDraftAction=Draft.OnAction,OnAirdrop=Toast.OnSnapshot,OnSpectator=Spectator.OnSnapshot,ResolveEmoteSlot=EmoteWheel.ResolveSlotByAngle}
SessionHooks={
 ResetRound=function() Cards.Reset();Airdrops.Reset() end,
 PrepareDraft=Draft.Prepare,AutoConfirm=Draft.AutoConfirm,CombatStarted=Airdrops.Start,RoundEnded=function() Airdrops.Stop();Cards.EndRound() end,
 OnEliminated=Airdrops.OnEliminated,
 Tick=function(dt) Cards.Tick(dt);Airdrops.Tick(dt) end }
Cards.Init()
EventBus.Emit('LuaBootstrapReady')
print('[Lua Main] Progressive: 3 choices / 1 pick per round / levels / elimination rewards ready')
