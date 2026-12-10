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
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class PandaSpinNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[PANDA SPIN KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Draft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text){float until=Time.unscaledTime+20;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaPandaSpinNetHost"),c=Array.IndexOf(args,"-arenaPandaSpinNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"panda-spin-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"host":"client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17797;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1001&&net.Lobby.Slot2.IsReady,"Two human pandas prepare in the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts the existing five-slot match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both players finish draft");
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-10+a.EntityId*4,0,7));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
                var panda=world.LocalPlayer;AllStarCombatSmokeCheck.Stand(panda,Vector3.zero);
                for(int combo=1;combo<=3;combo++){yield return Wait(()=>Seen("ready-"+combo+".txt"),"Guest is ready for spin "+combo);panda.SpecialGauge=0;panda.Stamina.Restore(3);panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f);Check(panda.Attack.TryAttack()&&panda.Panda.SpinCombo==combo,"Authoritative unarmed combo executes "+combo);yield return Wait(()=>Seen("spin-"+combo+".txt"),"Guest renders and completes spin "+combo);}
                Signal("guest-input.txt");yield return Wait(()=>world.Animals[1].Panda.IsSpinAttacking,"A real guest attack command starts host-authoritative spin");yield return Wait(()=>Seen("guest-spin.txt"),"The guest sees its own confirmed spin");Signal("done.txt");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Guest joins the existing lobby protocol");net.PickLobbyAnimal(1001);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five pure-client proxies arrive");var panda=entry.Replicator.GetProxy(1);var paper=panda.GetComponentInChildren<PaperBillboardVisual>();var rig=paper.LayeredRig;var effects=GetComponent<AnimalAbilityPresentation>();var audio=GetComponent<ArenaCombatAudio>();int rings=effects.SpinRingCount,sounds=audio.PandaSpinPlayCount;
                Check(!ArenaWorld.IsAuthoritative&&panda.Body.isKinematic,"Guest remains a non-authoritative visual consumer");
                for(int combo=1;combo<=3;combo++)
                {
                    Signal("ready-"+combo+".txt");yield return Wait(()=>paper.IsPandaSpinVisual&&panda.Panda.SpinCombo==combo,"Reliable Cue 49 restores exact combo "+combo);float until=Time.unscaledTime+2,max=0;bool turned=false;var start=paper.FlipRoot.localRotation;
                    while(paper.IsPandaSpinVisual&&Time.unscaledTime<until){max=Mathf.Max(max,paper.PandaSpinVisualDegrees);turned|=Quaternion.Angle(start,paper.FlipRoot.localRotation)>15;yield return null;}
                    Check(turned&&paper.PandaSpinVisualDegrees>(combo==3?719:359),"Guest completes one/two turns from the event clock: "+combo);
                    Check(Quaternion.Angle(rig.Belly.localRotation,Quaternion.identity)<.001f&&Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.001f,"Remote belly and shoulder stay welded: "+combo);
                    Check(effects.SpinRingCount==rings+combo&&audio.PandaSpinPlayCount==sounds+combo&&Mathf.Abs(effects.LastSpinRadius-panda.MeleeReach*(combo==3?1.28f:1.18f))<.001f,"Guest ground ring and cached wind sound match the host radius: "+combo);Signal("spin-"+combo+".txt");
                }
                yield return Wait(()=>Seen("guest-input.txt"),"Host accepts a guest-issued attack");net.SendInputToHost(new PlayerInputCommand{EntityId=2,AttackPressed=true,AimDirection=Vector3.forward});var own=entry.Replicator.GetProxy(2);yield return Wait(()=>own.Panda.IsSpinAttacking&&own.GetComponentInChildren<PaperBillboardVisual>().IsPandaSpinVisual,"Guest input returns through the host and reliable spin presentation");Signal("guest-spin.txt");yield return Wait(()=>Seen("done.txt"),"Host completes the shared test");
            }
            Check(_warnings.Count==0,"Panda spin KCP integration emitted zero warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}
