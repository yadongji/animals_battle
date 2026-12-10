using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    public sealed class ModularAccessoriesSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[ACCESSORY PASS] "+text);}
        private void Log(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaAccessoriesTest");if(index<0)yield break;_output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool more;object current;try{more=run.MoveNext();current=more?run.Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more)break;yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"accessories-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Field(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
        private static float Timer(ArenaItemSpawner s)=>(float)typeof(ArenaItemSpawner).GetField("_timer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(s);
        private static void Hit(AnimalEntity attacker,AnimalEntity target,EHitFeedbackKind kind,float damage)
        {var c=new DamageContext();c.Reset(attacker,target,0,damage,EDamageTag.Physical,Vector3.right,0);c.CanBeBlocked=false;c.FeedbackKind=kind;DamagePipeline.Resolve(c);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);ArenaAnimals.LuaBridge.XLuaManager.Instance.AutoConfirmDraft();
            foreach(var actor in world.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(actor,new Vector3(-10+actor.EntityId*4,0,-7));}
            world.ClearInputs();
            var loadout=new CosmeticLoadout{HeadTopSlot=1,FaceEyeSlot=1,NeckCollarSlot=1,BackPropSlot=1};
            Check(Marshal.SizeOf<CosmeticLoadout>()==4,"All four independent slots occupy exactly four bytes");Check(CosmeticLoadout.FromPacked(loadout.Packed).Equals(loadout),"Four-byte payload round trips without arrays or strings");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get()){writer.Write(loadout);Check(writer.Position==4,"The real Mirror generated serializer writes exactly four bytes");using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment()))Check(reader.Read<CosmeticLoadout>().Equals(loadout),"Mirror reads all four slot bytes unchanged");}
#endif
            var store=ArenaWardrobeSystem.Instance;File.WriteAllText(store.PersistencePath,"{\"version\":2,\"coins\":333,\"ownedMask\":30,\"hatId\":4,\"catSkinOwnedMask\":2,\"catSkinId\":1}");store.Reload();Check(store.Balance==333&&store.EquippedHat==4&&store.EquippedCatSkin==1&&store.EquippedCosmetics.FaceEyeSlot==0,"A genuine v2 wallet migrates without losing coins, headwear or the fat-cat skin");store.AwardMatch("four-slot-fixture",true,11);store.AwardMatch("four-slot-fixture-2",true,11);
            for(int i=0;i<4;i++)Check(store.TryPurchaseAndEquipAccessory((ECosmeticSlot)i,1),"All animals can equip the free sample for slot "+i);
            store.Reload();Check(store.EquippedCosmetics.Equals(loadout),"Atomic wardrobe JSON preserves all four independent selections");
            var view=WardrobeView.Instance;view.Open();for(int i=0;i<4;i++){view.SelectSlot(i);Check(view.IsOpen,"The real wardrobe opens slot tab "+i);}view.Close();
            var room=new LobbyRoomState();room.Create("localhost",true);room.Connect(2,1);Check(room.PickCosmetics(2,loadout)&&room.State.Slot2.Cosmetics.Equals(loadout),"Room ownership synchronizes a complete client loadout");var forged=loadout;forged.FaceEyeSlot|=128;Check(!room.PickCosmetics(2,forged)&&!room.PickCosmetics(3,loadout),"Clients cannot forge damage bits or dress an AI slot");room.Disconnect(2);Check(room.State.Slot2.Cosmetics.Packed==0,"Disconnected slots clear every accessory before AI replacement");
            foreach(var actor in world.Animals)
            {
                actor.SetCosmetics(loadout);var paper=actor.GetComponentInChildren<PaperBillboardVisual>();var layers=paper.LayeredRig;
                for(int step=0;step<24;step++)
                {
                    if(layers)layers.TickRig(.017f);actor.Hat.TickPresentation(.017f);
                    Check(actor.Hat.SlotMount(ECosmeticSlot.HeadTopSlot).parent==actor.VisualRig.HeadAttachMount,"Head-top patch follows the real moving head mount: "+actor.AnimalConfigId);
                    if(layers&&layers.IsActive){Check(actor.Hat.SlotMount(ECosmeticSlot.FaceEyeSlot).parent==layers.Head&&actor.Hat.SlotMount(ECosmeticSlot.NeckCollarSlot).parent==layers.Belly&&actor.Hat.SlotMount(ECosmeticSlot.BackPropSlot).parent==layers.Belly,"Face, collar and back remain parented to their bones: "+actor.AnimalConfigId);Check(Quaternion.Angle(layers.Belly.localRotation,Quaternion.identity)<.001f,"Accessories never independently rotate the belly");}
                }
                Check(actor.Hat.SlotMount(ECosmeticSlot.NeckCollarSlot).GetComponentsInChildren<Collider>(true).Length==0&&actor.transform.localScale==Vector3.one,"Cosmetics add no physics and keep the root scale unchanged");
            }
            var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var rest=FindFirstObjectByType<RestChairInteractable>();AllStarCombatSmokeCheck.Stand(cat,rest.transform.position);rest.OnInteract(cat);yield return null;cat.Hat.TickPresentation(0);var catPaper=cat.GetComponentInChildren<PaperBillboardVisual>();Check(catPaper.IsCatRestBallVisible&&cat.Hat.SlotMount(ECosmeticSlot.FaceEyeSlot).parent==catPaper.CatRestVisual.Standee.transform,"A curled resting cat keeps accessories on the visible rest body instead of the hidden standing skeleton");rest.Leave();yield return null;cat.Hat.TickPresentation(0);Check(cat.Hat.SlotMount(ECosmeticSlot.FaceEyeSlot).parent==catPaper.LayeredRig.Head,"Standing up restores the original head bone without orphaned accessories");
            var panda=world.Animals[0];var target=world.Animals[1];panda.GetComponent<AnimalModelSwapper>().ApplyModel();yield return null;panda.Hat.TickPresentation(0);for(int i=0;i<4;i++)Check(panda.Hat.SlotMount((ECosmeticSlot)i),"Model replacement preserves modular accessory slot "+i);Hit(target,panda,EHitFeedbackKind.LightMelee,1);Check(panda.Cosmetics.Equals(loadout),"A light attack does not break any accessory");
            foreach(var kind in new[]{EHitFeedbackKind.HeavyMelee,EHitFeedbackKind.Weapon,EHitFeedbackKind.WallSlam})
            {
                panda.SetCosmetics(loadout);Hit(target,panda,kind,1);for(int i=0;i<4;i++)Check(CosmeticLoadout.Damage(panda.Cosmetics.Get((ECosmeticSlot)i))>0,"Real resolved heavy contact damages slot "+i+" / "+kind);
                Check(!panda.Hat.IsVisible&&panda.Hat.SlotMount(ECosmeticSlot.FaceEyeSlot).localRotation!=Quaternion.identity,"The hat flies off and glasses remain visibly crooked");
            }
            var broken=panda.Cosmetics;panda.Hat.ApplySnapshot(loadout);Check(panda.Cosmetics.Equals(broken),"An old unreliable snapshot cannot repair a newer reliable break");var changed=loadout;changed.BackPropSlot=2;panda.Hat.EquipSelection(changed);Check(panda.Cosmetics.FaceEyeSlot==broken.FaceEyeSlot&&panda.Cosmetics.BackPropSlot==2,"Changing one slot preserves damage on every unchanged slot");panda.SetCosmetics(broken);
            if(XLuaManager.Instance.IsLuaActive){panda.SetCosmetics(loadout);panda.ApplyHpDelta(1-panda.CurrentHp);ArenaWorldApi.EquipActorCards(1,3001,0,0);Hit(target,panda,EHitFeedbackKind.HeavyMelee,1);Check(panda.IsAlive&&panda.CurrentHp==1&&panda.Cosmetics.Equals(broken),"A native Lua PDD zero-damage lock still allows a real heavy impact to break cosmetics");ArenaWorldApi.EquipActorCards(1,0,0,0);}
            EventBus.Instance.Publish(new ActorFinalAppearanceEvent{EntityId=panda.EntityId});Check(MatchPodiumPresenter.Instance.GetRemains(1).Cosmetics.Equals(broken),"The final remains snapshot retains all four damage states");
            var frozen=new GameObject("FourSlotPodiumFixture");var parts=world.Animals.Find(a=>a.AnimalConfigId==1004).GetComponentInChildren<PaperBillboardVisual>();if(parts.LayeredRig)parts.LayeredRig.CreateFrozenCopy(frozen.transform,Color.white);
            var set=parts.LayeredRig?parts.LayeredRig.Parts:null;var factor=set?new Vector2(parts.Width/set.ReferenceSize.x,parts.Height/set.ReferenceSize.y):Vector2.one;
            AnimalHatVisual.CreateFrozenLoadout(frozen.transform,broken,set,factor,parts.Width,parts.Height,parts.PaperMaterial,parts.QuadMesh);Check(frozen.transform.Find("Head/PodiumAccessory_FaceEyeSlot")&&frozen.transform.Find("Belly/PodiumAccessory_NeckCollarSlot"),"Frozen podium patches use the same head and belly parenting");Check(frozen.transform.Find("PodiumFallenAccessory_HeadTopSlot"),"A flown-off hat remains as a fallen prop beside the podium animal");Destroy(frozen);
            panda.SetCosmetics(loadout);panda.ApplyHpDelta(1-panda.CurrentHp);Hit(target,panda,EHitFeedbackKind.HeavyMelee,100);Check(!panda.IsAlive&&MatchPodiumPresenter.Instance.GetRemains(1).Cosmetics.Packed==broken.Packed,"A fatal hit captures broken cosmetics before the bench teleport");
            world.StartRound(1001,4);ArenaAnimals.LuaBridge.XLuaManager.Instance.AutoConfirmDraft();foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;AllStarCombatSmokeCheck.Stand(a,new Vector3(-10+a.EntityId*4,0,-7));}world.ClearInputs();panda=world.LocalPlayer;Check(panda.Cosmetics.Equals(loadout),"The next round restores selected intact cosmetics without editing the save");
            var guidance=GetComponent<CombatGuidanceSource>();var hud=GetComponent<CombatGuidanceView>();var h=new HudSnapshot{AnimalConfigId=1001,Phase=(int)EMatchPhase.Combat,Round=1,Remaining=ConfigTables.Tuning.RoundDuration,LocalPosition=panda.transform.position};guidance.OnHud(h);Check(hud.HintVisible&&hud.HintCaption=="左键攻击 / E 拾取","The first ten seconds show the empty-hand context");
            h.HeldItemId=2001;guidance.OnHud(h);Check(hud.HintCaption=="左键拍打 / 右键蓄力扔出","Equipping a weapon immediately changes the dynamic key line");h.HeldItemId=0;h.AnimalConfigId=1005;guidance.OnHud(h);Check(hud.HintCaption.Contains("快速投篮"),"Empty-handed rooster receives its signature controls");
            h.AnimalConfigId=1001;target=world.Animals[1];AllStarCombatSmokeCheck.Stand(target,panda.transform.position+Vector3.right);target.SetStatus(EAnimalStatus.Stun,1);guidance.OnHud(h);Check(hud.HintCaption=="E 举起扔出场外","A nearby liftable opponent takes priority over generic pickup tips");
            h.Remaining=ConfigTables.Tuning.RoundDuration-10.01f;guidance.OnHud(h);Check(!hud.HintVisible,"The beginner strip disappears after ten combat seconds");h.Round=2;h.Remaining=ConfigTables.Tuning.RoundDuration;guidance.OnHud(h);Check(!hud.HintVisible,"Later rounds do not repeat the beginner strip");
            var match=GameEntry.Instance.Match;var spawner=world.RoundRoot.GetComponent<ArenaItemSpawner>();Field(match,"<PhaseTimer>k__BackingField",31f);Field(spawner,"_pendingId",0);Field(spawner,"_timer",10f);spawner.Tick(.1f);float normal=10-Timer(spawner);
            Field(match,"<PhaseTimer>k__BackingField",30f);Field(spawner,"_timer",10f);spawner.Tick(.1f);float frenzy=10-Timer(spawner);Check(Mathf.Abs(frenzy/normal-1.6f)<.001f,"The real authoritative spawn timer runs exactly 1.6 times faster in the last thirty seconds");
            Field(spawner,"_pendingId",2001);Field(spawner,"_pendingTimer",1f);spawner.Tick(.1f);float pending=(float)typeof(ArenaItemSpawner).GetField("_pendingTimer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(spawner);Check(Mathf.Abs(pending-.9f)<.001f,"Faster spawning preserves the full readable drop-warning duration");Field(spawner,"_pendingId",0);
            h.Remaining=30;guidance.OnHud(h);Check(hud.FrenzyActive&&!hud.HintVisible,"Frenzy light warning appears without reviving beginner hints");
            panda.Hat.TickPresentation(1);for(int i=0;i<30;i++){panda.Hat.TickPresentation(.001f);hud.TickPresentation(.001f);guidance.OnHud(h);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){panda.Hat.TickPresentation(.001f);hud.TickPresentation(.001f);guidance.OnHud(h);}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warm four-slot attachment, guidance and edge-animation loops allocate zero bytes in 500 ticks");
            h.Phase=(int)EMatchPhase.RoundEnd;guidance.OnHud(h);Check(!hud.FrenzyActive&&!hud.HintVisible,"Round end clears every contextual warning");Check(Time.timeScale==1&&_warnings.Count==0,"All new presentation preserves the global clock and emits no warnings");yield return null;
        }
    }
}
