using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class RoosterRangedMageNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted,_kindMask,_shoulders;private WorldSnapshot _snapshot;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[ROOSTER MAGE KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));private void Draft(DraftSnapshot s)=>_draft=s;
        private void Snapshot(WorldSnapshot s){_snapshot=s;for(int i=0;i<s.ActiveProps.Count;i++){var p=s.ActiveProps.Get(i);if(p.OwnerId==2&&p.Kind>=20&&p.Kind<=26)_kindMask|=1<<(p.Kind-20);}}
        private void Cue(AnimalAbilityCue c){if(c.EntityId==2&&c.Kind==47)_shoulders++;}
        private EntitySnapshot Actor(int id){if(_snapshot.Entities!=null)foreach(var a in _snapshot.Entities)if(a.EntityId==id)return a;return default;}
        private IEnumerator Wait(Func<bool> condition,string text){float deadline=Time.unscaledTime+25;while(!condition()&&Time.unscaledTime<deadline){if(!_host&&_draft.Active&&_submitted!=_draft.DraftId&&_draft.OfferA>0){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(condition(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaItemBattleRoosterMageNetHost"),c=Array.IndexOf(args,"-arenaItemBattleRoosterMageNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool pass,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);File.WriteAllText(Path.Combine(_output,"rooster-ranged-mage-network-result.json"),JsonUtility.ToJson(new Report{passed=pass&&_warnings.Count==0,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(pass&&_warnings.Count==0?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17812;net.OnClientReceiveSnapshot+=Snapshot;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1005&&net.Lobby.Slot2.IsReady,"Rooster guest joins the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts production draft and combat");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both human drafts complete");CatCombatTuning.Current.EnableInstinctSlaps=false;
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-9+a.EntityId*3,0,-8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
                var rooster=world.Animals[1];var target=world.Animals[0];AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*5);target.Body.constraints=RigidbodyConstraints.FreezeAll;float hp=target.CurrentHp;Signal("shot-ready");yield return Wait(()=>Mathf.Abs(hp-target.CurrentHp-9)<.001f,"A genuine client left-click hits the distant host for nine");yield return Wait(()=>Seen("shot-client"),"Client renders a pooled outgoing ball and authoritative damage");
                AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Stamina.TrySpend(1);Signal("partial-ready");yield return Wait(()=>Seen("partial-sent"),"Client sends Space with two segments");yield return new WaitForSeconds(.2f);Check(!rooster.Seagull.IsCasting,"Host rejects partial-stamina Space");
                AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);target.ApplyHpDelta(10000);hp=target.CurrentHp;Signal("combo-ready");yield return Wait(()=>rooster.Seagull.IsCasting,"Client full-stamina Space starts the authoritative combo");yield return Wait(()=>!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina<.01f,"Three-leg absorption drains host stamina");Check(Mathf.Abs(hp-target.CurrentHp-39)<.001f,"Production KCP skill resolves exactly 9 + 12 + 18 damage");yield return Wait(()=>Seen("combo-client"),"Guest sees all three legs, two shoulder cues and final zero stamina");
                AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*5);hp=target.CurrentHp;Signal("miss-ready");yield return Wait(()=>RoosterRangedMageSmokeCheck.BallKind(ItemBattleWorldController.FindHost(),2)==21,"First leg launches before a deliberate sidestep");target.Body.position=target.transform.position=new Vector3(5,target.StandingHeight,5);yield return Wait(()=>!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina<.01f,"Sidestepped first leg returns and clears stamina");Check(Mathf.Abs(hp-target.CurrentHp)<.001f,"A missed first leg ends without damage or follow-ups");yield return Wait(()=>Seen("miss-client"),"Miss return and absorption reach the guest");
                // Match the latest production policy and its single-player smoke:
                // once the first leg hits, the two shoulder follow-ups track that target.
                AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*5);hp=target.CurrentHp;Signal("follow-ready");yield return Wait(()=>RoosterRangedMageSmokeCheck.BallKind(ItemBattleWorldController.FindHost(),2)==22,"Locked second leg launches after the first hit");target.Body.position=target.transform.position=new Vector3(4,target.StandingHeight,4);yield return Wait(()=>!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina<.01f,"Locked follow-ups return and clear stamina");Check(Mathf.Abs(hp-target.CurrentHp-39)<.001f,"Latest production follow-ups retain the locked target after a sidestep");yield return Wait(()=>Seen("follow-client"),"Locked follow-ups and their resolved damage reach the guest");
                AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);Signal("interrupt-ready");yield return Wait(()=>rooster.Seagull.IsCasting,"New full-stamina cast begins");rooster.SetStatus(EAnimalStatus.Stun,1);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0,"Host stun returns the entire skill immediately");yield return Wait(()=>Seen("interrupt-client"),"Guest clears all pooled skill visuals on interruption");Check(net.ReturnToLobby(),"Return to the same connected lobby remains functional");Signal("done");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Pure client connects over KCP");net.PickLobbyAnimal(1005);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five client proxies enter combat");var rooster=entry.Replicator.GetProxy(2);Check(!ArenaWorld.IsAuthoritative&&rooster.Body.isKinematic&&!rooster.Seagull.TryAbility(),"Client cannot run ability physics or damage");
                yield return Wait(()=>Seen("shot-ready"),"Host prepares ranged lane");net.SendInputToHost(new PlayerInputCommand{EntityId=2,AttackPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>(_kindMask&1)!=0&&Actor(1).Hp<Actor(1).MaxHp,"Client receives outgoing shot and authoritative HP loss");Signal("shot-client");
                yield return Wait(()=>Seen("partial-ready")&&Actor(2).Stamina<2.9f,"Partial stamina arrives");net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});Signal("partial-sent");
                yield return Wait(()=>Seen("combo-ready")&&Actor(2).Stamina>=2.99f,"Host restores full stamina");_kindMask=0;net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).Stamina<.01f&&(_kindMask&62)==62&&_shoulders>=2,"Unchanged snapshots carry outbound legs, bounce/absorb states and two reliable shoulder cues");Check(!rooster.Seagull.IsCasting,"Client stops casting and hides its skill when the pool entry returns");Signal("combo-client");
                yield return Wait(()=>Seen("miss-ready")&&Actor(2).Stamina>=2.99f,"Prepare first-leg dodge");_kindMask=0;net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).Stamina<.01f&&(_kindMask&32)!=0,"Missed ball visibly returns and is absorbed");Check((_kindMask&12)==0,"Neither shoulder follow-up appears after dodging the first leg");Signal("miss-client");
                yield return Wait(()=>Seen("follow-ready")&&Actor(2).Stamina>=2.99f,"Prepare the latest locked-follow-up policy");_kindMask=0;float followHp=Actor(1).Hp;net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).Stamina<.01f&&(_kindMask&12)==12&&Mathf.Abs(followHp-Actor(1).Hp-39)<.001f,"Client receives both tracking follow-ups, all damage and absorption");Signal("follow-client");
                yield return Wait(()=>Seen("interrupt-ready")&&Actor(2).Stamina>=2.99f,"Prepare interruption");net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).Stamina<.01f&&Actor(2).Status==EAnimalStatus.Stun,"Stun and drained stamina arrive without local damage evaluation");Check(!rooster.Seagull.IsCasting,"Interruption leaves no remote skill ball");Signal("interrupt-client");yield return Wait(()=>Seen("done")&&net.Lobby.InLobby&&net.IsConnected,"Both processes return to the connected lobby");
            }
            net.OnClientReceiveSnapshot-=Snapshot;Check(_warnings.Count==0,"Real KCP ranged-mage test has zero runtime warnings/errors");
#else
            Check(false,"ENABLE_MIRROR required");yield break;
#endif
        }
    }
}
