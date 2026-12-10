using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.Config;
namespace ArenaAnimals.Tests
{
    public sealed class OvernightNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private bool _host;private DraftSnapshot _draft;private int _submitted;
#if ENABLE_MIRROR
        private bool _emote,_roll;
        private bool _catRigSeen,_catLaserSeen,_catSkidSeen,_catOverloadSeen,_catKickSeen,_catLaserItemSeen;
        private bool _hatSeen;private float _laserInputStart=-1;private bool _balloonSeen,_blastSeen,_faceSeen,_dragSeen;
#endif
        private bool _gripSeen,_liftSeen,_chairStretchSeen;
        private bool _durianEffortSeen,_bandageSeen,_rainbowSeen;
        private bool _deskSeen,_towerSeen,_paletteSeen,_weakSeen,_layeredSeen;
        private bool _commercialHeadSeen,_bossBrokenSeen,_bossResetSeen;
        private bool _rollBallSeen,_briefcaseSeen,_brokenBriefcaseSeen,_smugBossSeen;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[NET MILESTONE PASS] "+message);}
        private void OnLog(string message,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(message);}
        private void OnDraft(DraftSnapshot d)=>_draft=d;
        private void OnEmote(AnimalEmoteEvent e){
#if ENABLE_MIRROR
            if(e.EntityId==2&&e.EmoteId==5002)_emote=true;
#endif
        }
        private void OnAbility(AnimalAbilityCue e){
#if ENABLE_MIRROR
            if(e.EntityId==1&&e.Kind==23)_roll=true;if(e.Kind==40)_blastSeen=true;
#endif
        }
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaOvernightNetHost"),c=Array.IndexOf(args,"-arenaOvernightNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<DraftSnapshot>(OnDraft);EventBus.Instance.Subscribe<AnimalEmoteEvent>(OnEmote);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void DisableAI(){foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;GetComponent<ArenaPlayerInput>().enabled=false;}
        private void SubmitDraft(){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId&&GameEntry.Instance.NetService.IsConnected){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            Application.runInBackground=true;Check(ArenaWardrobeSystem.Instance.TryPurchaseAndEquip(1),"The real network role equips its free crown before connecting");var transport=FindFirstObjectByType<kcp2k.KcpTransport>();Check(transport,"The real KCP transport is present");transport.port=17779;DisableAI();var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;
            if(_host)
            {
                entry.StartMultiplayerHost();File.WriteAllText(Path.Combine(Directory.GetParent(_output).FullName,"host-ready.txt"),"17779");float until=Time.unscaledTime+25;while(net.ConnectedHumanCount<2&&Time.unscaledTime<until)yield return null;Check(net.ConnectedHumanCount==2&&net.IsHumanSlot(2),"A real remote connection takes human slot two");
                var world=ArenaWorld.Instance;Check(world.Animals.Count==5,"The host retains all five distinct animals");int bots=0;foreach(var actor in world.Animals)if(actor.GetComponent<ArenaAnimals.AI.ArenaAIController>() is {enabled:true})bots++;Check(bots==3,"Exactly three remaining slots are controlled by host AI");
                for(int round=1;round<=3;round++)
                {
                    XLuaManager.Instance.AutoConfirmDraft();until=Time.unscaledTime+12;while(entry.Match.CurrentPhase!=EMatchPhase.Combat&&Time.unscaledTime<until)yield return null;Check(entry.Match.CurrentPhase==EMatchPhase.Combat&&entry.Match.CurrentRound==round,"Both humans confirm the synchronized round "+round+" draft");DisableAI();
                    foreach(var a in world.Animals)ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);
                    if(round==1)
                    {
                        var start=world.Animals[1].transform.position;yield return new WaitForSeconds(1);Check((world.Animals[1].transform.position-start).sqrMagnitude>.04f,"Unreliable remote input moves the authoritative second animal");
                        Check(world.LocalPlayer.Panda&&world.LocalPlayer.Panda.TryRoll(),"The real host executes the new panda space ability");yield return new WaitForSeconds(.2f);
                        var large=new List<BeetleBallSnapshot>();for(int i=0;i<40;i++)large.Add(new BeetleBallSnapshot{RuntimeId=10000+i,Position=new Vector3(i%8,1,i/8),Rotation=Quaternion.identity,Size=1});var actors=new List<EntitySnapshot>();foreach(var a in world.Animals)actors.Add(new EntitySnapshot{EntityId=a.EntityId,AnimalConfigId=a.AnimalConfigId,Position=a.transform.position,Rotation=a.transform.rotation,Hp=a.CurrentHp,MaxHp=a.MaxHp,Stamina=3});
                        net.BroadcastWorldSnapshot(new WorldSnapshot{Tick=1000,Round=1,TotalRounds=3,DraftId=entry.Match.DraftId,Phase=EMatchPhase.Combat,PhaseTimer=100,ArenaRadius=14,Entities=actors,BeetleBalls=large});Check(net.LastSnapshotBytes>Mirror.NetworkMessages.MaxMessageSize(Mirror.Channels.Unreliable)&&net.LastSnapshotChannel==Mirror.Channels.Reliable,"A real oversized ball snapshot switches to reliable fragmentation instead of being dropped");yield return new WaitForSeconds(.5f);
                        var cat=world.Animals[3];var pointerHolder=world.Animals[1];Check(cat.AnimalConfigId==1004,"The real KCP fixture includes the commercial cat in slot four");
                        bool instinct=CatCombatTuning.Current.EnableInstinctSlaps;CatCombatTuning.Current.EnableInstinctSlaps=false;
                        StandFixture(cat,Vector3.zero);StandFixture(pointerHolder,new Vector3(4,0,4));
                        var pointer=(LaserPointerItem)ArenaFactory.CreateItem(LaserPointerItem.ConfigId,pointerHolder.transform.position);pointerHolder.EquipItem(pointer);
                        until=Time.unscaledTime+5;while(!pointer.IsLaserActive&&Time.unscaledTime<until)yield return null;Check(pointer.IsLaserActive,"The remote client's actual held-left-button message activates the authoritative laser");
                        yield return new WaitForSeconds(1.1f);Check(cat.Cat.LaserSkids>0,"A real remote aim-point reversal causes an authoritative cat skid");pointerHolder.Carry.DropAll();world.ClearInputs();
                        StandFixture(cat,Vector3.zero);StandFixture(pointerHolder,new Vector3(0,0,1.3f));
                        for(int hit=0;hit<3;hit++){cat.Attack.Tick(.12f);Check(cat.Attack.TryAttack(),"The real host settles rapid cat slap "+(hit+1));yield return new WaitForSeconds(.12f);}
                        Check(cat.Cat.IsOverloaded,"The live third palm snapshots its exhausted state");yield return new WaitForSeconds(.35f);
                        StandFixture(cat,Vector3.zero);StandFixture(pointerHolder,new Vector3(0,0,3.6f));Check(cat.Cat.TryAbility(),"The authoritative cat starts a face-kick inside twice its melee reach");yield return new WaitForSeconds(.5f);Check(cat.Cat.KickHits>0,"The real KCP world resolves the cat kick through the host pipeline");CatCombatTuning.Current.EnableInstinctSlaps=instinct;
                        var strong=world.LocalPlayer;StandFixture(strong,Vector3.zero);StandFixture(pointerHolder,new Vector3(1.7f,0,0));var balloon=(MagneticBalloonItem)ArenaFactory.CreateItem(2402,strong.transform.position);strong.EquipItem(balloon);yield return new WaitForSeconds(.4f);Check(balloon&&balloon.Armed,"Real KCP host snapshots an armed balloon before contact");balloon.Explode();yield return new WaitForSeconds(.35f);
                        StandFixture(strong,Vector3.zero);StandFixture(pointerHolder,new Vector3(0,0,3));var suction=(PlungerWeapon)ArenaFactory.CreateItem(2403,strong.transform.position);suction.OnThrown(strong,Vector3.forward*4);suction.OnHitEntity(pointerHolder,pointerHolder.VisualRig.HeadAnchor.position);yield return new WaitForSeconds(.4f);Check(pointerHolder.Chaos.FaceRemaining>0,"The real host resolves thrown face suction");
                        StandFixture(strong,Vector3.zero);StandFixture(pointerHolder,new Vector3(0,0,1.3f));strong.EquipItem(ArenaFactory.CreateItem(2403,strong.transform.position));strong.Attack.Tick(10);Check(strong.Attack.TryAttack()&&pointerHolder.Chaos.FaceRemaining>2.3f&&!pointerHolder.Chaos.IsDragged,"Real melee suction attaches to the remote crown without dragging");yield return new WaitForSeconds(.5f);
                    }
                    if(round==2)
                    {
                        Check(ArenaMapManager.Instance.SelectMap(1,false),"The real host switches to the study desk without restarting its multiplayer round");
                        var coloured=world.Animals[1];var deskHit=new DamageContext();
                        for(int i=0;i<3;i++){deskHit.Reset(world.LocalPlayer,coloured,2302,3,EDamageTag.Physical,Vector3.zero,0);deskHit.CanBeBlocked=false;DamagePipeline.Resolve(deskHit);}
                        deskHit.Reset(world.LocalPlayer,coloured,2301,6,EDamageTag.Physical,Vector3.zero,0);deskHit.CanBeBlocked=false;DamagePipeline.Resolve(deskHit);
                        AnimalEffects.Action(coloured,13);var tower=ArenaMapManager.Instance.Towers[0];for(int i=0;i<3;i++)tower.ReceiveHit(world.LocalPlayer,Vector3.left);
                        yield return new WaitForSeconds(.4f);
                        var holder=world.LocalPlayer;holder.SetStatus(EAnimalStatus.Normal,0);holder.Stamina.Restore(3);
                        var bossHit=new DamageContext();bossHit.Reset(coloured,holder,2001,2,EDamageTag.Physical,Vector3.zero,0,true);bossHit.FeedbackKind=EHitFeedbackKind.Weapon;bossHit.CanBeBlocked=false;DamagePipeline.Resolve(bossHit);
                        Check(holder.BossAccessoryState==2,"A real authoritative chair hit breaks the commercial panda boss props");
                        // The real 2001 Lua reaction flattens its victim. Restore the fixture before testing its own held-chair attack.
                        holder.SetStatus(EAnimalStatus.Normal,0);
                        holder.EquipItem(ArenaFactory.CreateItem(2001,holder.transform.position));yield return new WaitForSeconds(.8f);
                        holder.Attack.Tick(10);Check(holder.Attack.TryAttack(),"The real host swings a held chair for remote grip/body presentation");yield return new WaitForSeconds(.8f);
                        holder.Carry.DropAll();holder.Stamina.Restore(3);var lifted=world.Animals[3];lifted.Carry.DropAll();lifted.SetStatus(EAnimalStatus.Stun,2);
                        lifted.Body.position=holder.transform.position+holder.transform.forward*.8f;lifted.transform.position=lifted.Body.position;Physics.SyncTransforms();
                        Check(holder.Carry.TryLift(lifted),"The real host supplies a carried-opponent ID in its live snapshot");yield return new WaitForSeconds(.65f);holder.Carry.DropAll();
                        holder.SetStatus(EAnimalStatus.Normal,0);holder.ApplyHpDelta(1000);var pinnedFruit=(DurianItem)ArenaFactory.CreateItem(2102,holder.transform.position);
                        pinnedFruit.OnThrown(world.Animals[1],Vector3.forward*8);pinnedFruit.OnHitEntity(holder,holder.VisualRig.HeadAnchor.position);yield return new WaitForSeconds(1.7f);
                        Check(ReferenceEquals(holder.HeldItem,pinnedFruit)&&holder.ComedyProps.BandageRemaining>0,"The real host automatically pulls the fruit and snapshots its forehead bandage");
                        EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=1,Kind=3,Duration=1.2f});yield return new WaitForSeconds(.5f);
                    }
                    if(round==3)
                    {
                        yield return new WaitForSeconds(.45f);
                        var paintHit=new DamageContext();for(int i=0;i<3;i++){paintHit.Reset(world.Animals[1],world.LocalPlayer,2302,3,EDamageTag.Physical,Vector3.zero,0);paintHit.CanBeBlocked=false;DamagePipeline.Resolve(paintHit);}paintHit.Reset(world.Animals[1],world.LocalPlayer,2301,6,EDamageTag.Physical,Vector3.zero,0);paintHit.CanBeBlocked=false;DamagePipeline.Resolve(paintHit);
                        var player=world.LocalPlayer;player.SetStatus(EAnimalStatus.Normal,0);player.ApplyHpDelta(1000);var fruit=(DurianItem)ArenaFactory.CreateItem(2102,player.transform.position);fruit.OnThrown(world.Animals[1],Vector3.forward*8);fruit.OnHitEntity(player,player.VisualRig.HeadAnchor.position);player.SetStatus(EAnimalStatus.Crushed,6);EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=1,Kind=22,Duration=DurianComedyTuning.Current.BrokenChairDuration});yield return new WaitForSeconds(.1f);
                        paintHit.Reset(world.Animals[1],player,2001,2,EDamageTag.Physical,Vector3.zero,0,true);paintHit.FeedbackKind=EHitFeedbackKind.Weapon;paintHit.CanBeBlocked=false;DamagePipeline.Resolve(paintHit);
                    }
                    // Deterministic fixture: keep the cosmetic subject in the visible top three, rather than letting paint/durian damage rank it fourth.
                    if(round==3)world.LocalPlayer.Chaos.AttachFace();
                    world.LocalPlayer.ApplyHpDelta(10000);foreach(var other in world.Animals)if(other!=world.LocalPlayer)other.ApplyHpDelta(1-other.CurrentHp);
                    world.FinishByHealth();if(round<3)entry.Match.AdvanceRound();
                }
                Check(_emote,"The remote client's reliable emote reaches the host");Check(entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&MatchPodiumPresenter.Instance.IsActive,"The actual host reaches its preserved-cosmetic podium");until=Time.unscaledTime+12;string done=Path.Combine(Directory.GetParent(_output).FullName,"client-done.txt");while(!File.Exists(done)&&Time.unscaledTime<until)yield return null;Check(File.Exists(done),"The real client receives summary, cosmetics and podium music");
            }
            else
            {
                entry.JoinMultiplayerRoom("127.0.0.1");float until=Time.unscaledTime+25;while((!net.IsConnected||entry.Replicator.ReplicatedAnimalCount<5)&&Time.unscaledTime<until){SubmitDraft();yield return null;}Check(net.IsConnected&&net.LocalEntityId==2&&entry.Replicator.ReplicatedAnimalCount==5,"The real client receives slot two and five interpolated proxies");Check(!ArenaWorld.IsAuthoritative&&ArenaWorld.Instance.LocalPlayer.Body.isKinematic,"The remote world never enables authoritative client physics");
                net.RequestEmote(5002);float started=-1;until=Time.unscaledTime+50;
                while(entry.Match.CurrentPhase!=EMatchPhase.MatchSummary&&Time.unscaledTime<until)
                {
                    SubmitDraft();if(entry.Match.CurrentPhase==EMatchPhase.Combat)
                    {
                        var ownHat=entry.Replicator.GetProxy(2);var hostHat=entry.Replicator.GetProxy(1);_hatSeen|=ownHat&&hostHat&&ownHat.HatId==1&&hostHat.HatId==1;
                        var pandaProxy=entry.Replicator.GetProxy(1);var pandaPaper=pandaProxy?pandaProxy.GetComponentInChildren<PaperBillboardVisual>():null;
                        var catProxy=entry.Replicator.GetProxy(4);var catPaper=catProxy?catProxy.GetComponentInChildren<PaperBillboardVisual>():null;
                        if(catProxy&&catProxy.Cat&&catPaper&&catPaper.LayeredRig){_catRigSeen|=catPaper.LayeredRig.IsActive&&!catPaper.LayeredRig.Parts.Quadruped&&!catPaper.LayeredRig.Parts.UseArticulatedCat&&catPaper.LayeredRig.RenderPartCount==8;_catLaserSeen|=catProxy.Cat.IsLaserChasing&&catPaper.LayeredRig.CurrentHeadTexture==catPaper.LayeredRig.Parts.FullHeads.LaserHypnosis;_catSkidSeen|=catProxy.Cat.IsLaserSkidding;_catOverloadSeen|=catProxy.Cat.IsOverloaded&&catPaper.LayeredRig.CurrentHeadTexture==catPaper.LayeredRig.Parts.FullHeads.Exhausted;_catKickSeen|=catProxy.Cat.IsKicking;}
                        foreach(var item in ArenaWorld.Instance.Items)if(item is MagneticBalloonItem balloon&&balloon.Armed)_balloonSeen=true;var suctionVictim=entry.Replicator.GetProxy(2);if(suctionVictim&&suctionVictim.Chaos){_faceSeen|=suctionVictim.Chaos.FaceRemaining>0;_dragSeen|=suctionVictim.Chaos.FaceRemaining>0&&!suctionVictim.Chaos.IsDragged&&suctionVictim.Chaos.HeadProp.parent==suctionVictim.VisualRig.HeadAttachMount;}
                        foreach(var item in ArenaWorld.Instance.Items)if(item is LaserPointerItem laser&&laser.IsLaserActive)_catLaserItemSeen=true;
                        if(pandaPaper&&pandaPaper.RollBallVisual)_rollBallSeen|=pandaPaper.RollBallVisual.IsShowing&&!pandaPaper.LayeredRig.IsActive;
                        if(pandaProxy&&pandaProxy.BossAccessories){var boss=pandaProxy.BossAccessories;_briefcaseSeen|=boss.BriefcaseVisible;_brokenBriefcaseSeen|=boss.State==2&&boss.Briefcase.CurrentTexture==pandaPaper.LayeredRig.Parts.BossBriefcaseBroken;_smugBossSeen|=boss.State==1&&pandaPaper.LayeredRig.CurrentHeadTexture==pandaPaper.LayeredRig.Parts.FullHeads.AttackOrSmug;}
                        if(entry.Match.CurrentRound==3){var fresh=entry.Replicator.GetProxy(1);if(fresh&&fresh.BossAccessoryState==1)_bossResetSeen=true;}
                        if(started<0)started=Time.unscaledTime;var local=entry.Replicator.GetProxy(2);bool aiming=local&&local.ComedyProps&&local.ComedyProps.IsHoldingLaser;if(aiming&&_laserInputStart<0)_laserInputStart=Time.unscaledTime;
                        net.SendInputToHost(new PlayerInputCommand{EntityId=2,MoveAxis=Time.unscaledTime-started<1.3f?Vector2.right*.7f:Vector2.zero,AimDirection=Vector3.forward,AttackHeld=aiming,HasAimPoint=aiming,AimWorldPoint=Time.unscaledTime-_laserInputStart<.4f?new Vector3(2,0,0):new Vector3(-2,0,0)});
                        if(entry.Match.CurrentRound==2)
                        {
                            var manager=ArenaMapManager.Instance;_deskSeen|=manager.CurrentMapId==1;_towerSeen|=manager.Towers[0].IsFallen;
                            var coloured=entry.Replicator.GetProxy(2);if(coloured){_paletteSeen|=coloured.Stains.StainMask==15;_weakSeen|=coloured.StudyStatus.IsWeak;}
                            var holder=entry.Replicator.GetProxy(1);var lifted=entry.Replicator.GetProxy(4);
                            if(holder&&holder.ComedyProps&&holder.ComedyProps.CarryHoldPaws.gameObject.activeSelf){_gripSeen=true;if(lifted&&lifted.IsCarried)_liftSeen=true;}
                            var paper=holder?holder.GetComponentInChildren<PaperBillboardVisual>():null;if(paper&&paper.PoseRoot.localScale.y>1.28f)_chairStretchSeen=true;if(paper&&paper.LayeredRig&&paper.LayeredRig.IsActive)_layeredSeen=true;
                            if(paper&&paper.LayeredRig){_commercialHeadSeen|=paper.LayeredRig.FullHeadActive&&paper.LayeredRig.HairTuft&&!paper.FaceLayer.Front.Renderer.enabled;_bossBrokenSeen|=holder.BossAccessoryState==2&&paper.LayeredRig.BossAccessories&&paper.LayeredRig.BossAccessories.State==2;}
                            if(holder&&holder.ComedyProps){if(holder.ComedyProps.PawPose==EPawPose.PullingDurian)_durianEffortSeen=true;if(holder.ComedyProps.BandageRemaining>0)_bandageSeen=true;}
                            if(paper&&paper.IsRetchPerforming)_rainbowSeen=true;
                        }
                    }
                    yield return null;
                }
                Check(_hatSeen,"Real reliable lobby selection and host world snapshots synchronize both human crowns");
                Check(_balloonSeen&&_blastSeen,"Real KCP delivers armed balloon state and the reliable explosion cue");Check(_faceSeen&&_dragSeen,"Pure clients render crown suction beneath HeadAttachMount and never drag physics");
                Check(_gripSeen&&_chairStretchSeen,"Real KCP held-item snapshots and reliable attack cues show gripping paws and chair body stretch on the client");
                Check(_catRigSeen&&_catLaserItemSeen,"The pure client renders the commercial quadruped and replicated live laser point");Check(_catLaserSeen&&_catSkidSeen,"Real KCP cat snapshots preserve black-pupil hypnosis and the turn-skid phase");Check(_catOverloadSeen&&_catKickSeen,"The client sees both third-palm exhaustion and the face-kick without executing authority");
                Check(_liftSeen,"The client raises its visual paws under the actual remotely carried opponent without running carry physics");
                Check(_durianEffortSeen&&_bandageSeen,"Real KCP pin-age snapshots and pull cues show the effort beat and timed bandage on the pure client");
                Check(_rainbowSeen,"The remote stink cue starts the client's seven-colour retching performance");
                Check(_deskSeen&&_towerSeen,"Real KCP snapshots synchronize the selected study map and collapsed tower without client authority");
                Check(_paletteSeen&&_weakSeen&&_layeredSeen,"The pure client renders the persistent paint/red-cross mask, weakness and layered panda from host state");
                Check(_commercialHeadSeen&&_bossBrokenSeen,"Real KCP snapshots and impact events render the commercial full head, independent tuft and broken boss props on the pure client");
                Check(_rollBallSeen,"The pure client renders the actual 3D cel meat ball from the existing replicated roll cue and velocity");
                Check(_briefcaseSeen&&_brokenBriefcaseSeen&&_smugBossSeen,"Existing KCP boss-state bytes render the intact smug face and intact/broken hand-drawn briefcase without a protocol change");
                Check(_bossResetSeen,"A reused client panda proxy resets intact boss props at the next round boundary");
                Check(entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&MatchPodiumPresenter.Instance.IsActive,"Reliable picks and world snapshots carry the client through all three rounds to its podium");Check(_emote&&_roll,"The client consumes both the LoL emote and new panda-roll presentation events");var remains=MatchPodiumPresenter.Instance.GetRemains(1);Check((remains.Flags&13)==13,"Head durian, biscuit and broken chair survive real KCP snapshot transmission");yield return new WaitForSeconds(.3f);Check(ArenaDynamicMusicDirector.Instance.CurrentState==EArenaMusicState.Podium,"The pure client automatically selects podium BGM from remote state");
                Check((remains.Flags&128)!=0,"The face plunger survives authoritative KCP podium serialization");bool faceProp=false;foreach(var node in MatchPodiumPresenter.Instance.PodiumRoot.GetComponentsInChildren<Transform>())faceProp|=node.name=="PlungerFace_Podium";Check(faceProp,"The remote frozen podium reconstructs the physical-looking face plunger");
                Check(remains.HatId==1,"The authoritative crown byte survives final remains serialization");bool crown=false;foreach(var node in MatchPodiumPresenter.Instance.PodiumRoot.GetComponentsInChildren<Transform>())crown|=node.name=="PodiumHat_1"||(CosmeticLoadout.Damage(remains.Cosmetics.HeadTopSlot)==2&&node.name=="PodiumFallenAccessory_HeadTopSlot");Check(crown,"The pure client preserves its chosen crown as worn or knocked off on the actual remains podium");
                Check(remains.StainMask==15,"The full paint palette and red cross survive KCP podium remains serialization");
                bool brokenBoss=false;foreach(var boss in MatchPodiumPresenter.Instance.PodiumRoot.GetComponentsInChildren<BossAccessoryLayer>())brokenBoss|=boss.State==2;
                Check(remains.BossState==2,"The authoritative broken-boss byte survives reliable summary serialization (actual "+remains.BossState+")");
                Check(brokenBoss,"The visible client podium reconstructs the authoritative broken boss props");
                var actor=ArenaWorld.Instance.LocalPlayer;float hp=actor.CurrentHp;var damage=new DamageContext();damage.Reset(actor,actor,0,999,EDamageTag.Physical,Vector3.forward,0);DamagePipeline.Resolve(damage);Check(actor.CurrentHp==hp,"A direct damage attempt is rejected on the pure client");File.WriteAllText(Path.Combine(Directory.GetParent(_output).FullName,"client-done.txt"),"PASS");
            }
            yield return new WaitForSeconds(.35f);Check(ArenaWardrobeSystem.Instance.EarnedThisMatch>=50,"The real host/client final summary credits its local offline wallet");
            Check(_warnings.Count==0,"The real network role has no runtime warnings or errors");
#else
            Check(false,"The real network smoke requires ENABLE_MIRROR");yield break;
#endif
        }
        private void Complete(bool passed,string error){EventBus.Instance.Unsubscribe<DraftSnapshot>(OnDraft);EventBus.Instance.Unsubscribe<AnimalEmoteEvent>(OnEmote);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"overnight-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"Host":"Client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void StandFixture(AnimalEntity actor,Vector3 point){actor.Chaos?.ResetState();actor.Carry.DropAll();actor.Cat?.ResetCombatState();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Stamina.Restore(3);actor.SpecialGauge=0;actor.ApplyHpDelta(1000);point.y=actor.StandingHeight;actor.transform.SetPositionAndRotation(point,Quaternion.identity);actor.Body.position=point;actor.Body.rotation=Quaternion.identity;if(!actor.Body.isKinematic)actor.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();}
    }
}

