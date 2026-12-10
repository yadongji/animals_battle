using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class CharacterFeelNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;private AnimalEntity _movingSquirrel;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[CHARACTER FEEL KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Draft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text){float until=Time.unscaledTime+20;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaCharacterFeelNetHost"),c=Array.IndexOf(args,"-arenaCharacterFeelNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"character-feel-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"host":"client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Reset(AnimalEntity a,Vector3 p){AllStarCombatSmokeCheck.Stand(a,p);a.ApplyHpDelta(10000);a.Cat?.ResetCombatState();a.SpecialGauge=0;a.Stains.ApplySnapshot(0,0);a.VisualRig.PaperVisual.ResetComedyPresentation();}
        private void FixedUpdate(){if(_host&&_movingSquirrel&&ArenaWorld.IsAuthoritative&&!_movingSquirrel.Body.isKinematic)_movingSquirrel.Body.linearVelocity=Vector3.right*_movingSquirrel.MoveSpeed;}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17804;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1005);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1004&&net.Lobby.Slot2.IsReady,"Rooster host and cat guest prepare through real KCP");Check(net.StartLobbyMatch(),"Host starts the unchanged shared draft");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans finish drafting");
                CatCombatTuning.Current.EnableInstinctSlaps=false;foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Reset(a,new Vector3(-9+a.EntityId*3,0,8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();
                var rooster=world.Animals[0];var cat=world.Animals[1];var squirrel=world.Animals[2];var target=world.Animals[4];Reset(rooster,Vector3.zero);rooster.EquipItem(BasketballWeapon.Create(rooster,rooster.transform.position));
                yield return Wait(()=>Seen("idle-client.txt"),"Guest sees the held ball at the waist with no overhead pose");net.SendInputToHost(new PlayerInputCommand{EntityId=1,MoveAxis=Vector2.right,AimDirection=Vector3.right});yield return Wait(()=>Seen("dribble-client.txt"),"Guest independently animates floor-to-palm dribbles and cached bounce audio");net.SendInputToHost(new PlayerInputCommand{EntityId=1,AimDirection=Vector3.forward});
                Reset(rooster,new Vector3(8,0,8));Reset(squirrel,Vector3.zero);_movingSquirrel=squirrel;yield return Wait(()=>Seen("squirrel-client.txt"),"Guest smooths real squirrel velocity with the slower .19m gait");_movingSquirrel=null;Reset(squirrel,new Vector3(8,0,-8));
                Reset(cat,Vector3.zero);Reset(target,Vector3.forward*1.7f);float hp=target.CurrentHp;CatCombatTuning.Current.EnableInstinctSlaps=true;
                yield return Wait(()=>cat.Cat.IsOverloaded&&(target.Stains.StainMask&112)==112,"Host automatically lands three slaps with no attack input and enters overload");CatCombatTuning.Current.EnableInstinctSlaps=false;
                Check(target.CurrentHp<hp&&Vector3.ProjectOnPlane(target.Body.linearVelocity,Vector3.up).sqrMagnitude<.001f,"Three real hits deal damage without knockback");yield return Wait(()=>Seen("scratch-client.txt"),"All three scratch groups and overload reach the pure client");
                AnimalEffects.Cue(target,132,null,3);yield return Wait(()=>Seen("erase-client.txt"),"Existing reliable eraser clears remote scratches");for(int kind=28;kind<=31;kind++)target.Stains.AddMark(kind);for(int kind=33;kind<=35;kind++)target.Stains.AddMark(kind);yield return Wait(()=>Seen("mask-client.txt"),"The existing integer snapshot carries all seven stain bits");Signal("done.txt");yield return new WaitForSeconds(.25f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Guest connects over KCP");net.PickLobbyAnimal(1004);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five non-authoritative proxies arrive");var rooster=entry.Replicator.GetProxy(1);var cat=entry.Replicator.GetProxy(2);var target=entry.Replicator.GetProxy(5);
                yield return Wait(()=>rooster.ComedyProps.HeldBasketball&&rooster.ComedyProps.PawPose==EPawPose.Idle,"Replicated basketball bypasses overhead hands");var ball=rooster.ComedyProps.HeldBasketball;Check(ball.IsHeld&&ball.Holder==rooster&&ball.BallVisual.position.y<rooster.VisualRig.PaperVisual.LayeredRig.Head.position.y+.08f,"Remote held ball remains below the head at the correct owner waist");Signal("idle-client.txt");
                yield return Wait(()=>ball.IsDribbling,"Remote presentation velocity activates dribbling");float min=100,max=-100;int count=ball.DribbleBounces;float end=Time.unscaledTime+.7f;while(Time.unscaledTime<end){float h=ball.BallVisual.position.y-(rooster.transform.position.y-rooster.StandingHeight);min=Mathf.Min(min,h);max=Mathf.Max(max,h);yield return null;}
                Check(min<.34f&&max>.60f&&ball.DribbleBounces>count&&GetComponent<ArenaCombatAudio>().DribblePlayCount>0,"Client sees real low/high bounces and quiet per-contact sound");var rig=rooster.VisualRig.PaperVisual.LayeredRig;Check(Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.001f&&rooster.Body.isKinematic,"Remote right-paw shoulder remains welded and physics stays disabled");Signal("dribble-client.txt");
                var squirrel=entry.Replicator.GetProxy(3);yield return Wait(()=>squirrel.PresentationVelocity.sqrMagnitude>4,"Authoritative squirrel movement reaches its proxy");var paper=squirrel.VisualRig.PaperVisual;float phase=paper.WalkPhase;yield return new WaitForSeconds(.45f);Check(paper.WalkPhase>phase&&paper.CurrentHop<=.205f&&float.IsFinite(paper.CurrentHop),"Client squirrel keeps a smooth bounded low-frequency hop");Signal("squirrel-client.txt");
                yield return Wait(()=>(target.Stains.StainMask&112)==112&&cat.Cat.IsOverloaded,"Automatic host slaps replicate scratches and existing overload state");target.Stains.TickPresentation(0);Check(target.Stains.StainLayer(16).gameObject.activeSelf&&target.Stains.StainLayer(20).gameObject.activeSelf&&target.Stains.StainLayer(24).gameObject.activeSelf,"Both remote cheeks and chest show their cached scratch layers");Check(!ArenaWorld.IsAuthoritative&&target.Body.isKinematic&&cat.Body.isKinematic,"Client never runs authoritative attacks or collision forces");Signal("scratch-client.txt");
                yield return Wait(()=>target.Stains.StainMask==0&&target.Stains.EraseRemaining>0,"Eraser clears all remote scratch bits");Signal("erase-client.txt");yield return Wait(()=>target.Stains.StainMask==127&&target.Stains.ColourCount==3,"No four-bit truncation remains in the live Mirror snapshot path");Signal("mask-client.txt");yield return Wait(()=>Seen("done.txt"),"Host completes the three-feature scenario");
            }
            Check(_warnings.Count==0,"Character feel KCP completes with zero runtime warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}
