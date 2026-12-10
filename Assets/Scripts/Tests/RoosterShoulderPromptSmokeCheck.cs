using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;

namespace ArenaAnimals.Tests
{
    // Opt-in player regression. Normal play never runs the fixture or its allocations.
    public sealed class RoosterShoulderPromptSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private AnimalAbilityCue _cue;private AnimalAttackEvent _attack;private InteractionPromptSnapshot _prompt;private int _jInputs,_attacks;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[SHOULDER PROMPT PASS] "+text);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void OnCue(AnimalAbilityCue cue){if(cue.EntityId==1&&cue.Kind==47)_cue=cue;}
        private void OnAttack(AnimalAttackEvent attack){if(attack.EntityId==1){_attack=attack;_attacks++;}}
        private void OnPrompt(InteractionPromptSnapshot prompt)=>_prompt=prompt;
        private void OnInput(PlayerInputCommand command){if(command.EntityId==1&&command.AttackPressed)_jInputs++;}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaShoulderPromptTest");if(index<0)yield break;
            _output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Subscribe<InteractionPromptSnapshot>(OnPrompt);
            yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}
            Finish(true,"");
        }
        private void Finish(bool passed,string error)
        {
            Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Unsubscribe<InteractionPromptSnapshot>(OnPrompt);
            File.WriteAllText(Path.Combine(_output,"shoulder-prompt-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);
        }
        private static void Stand(AnimalEntity actor,Vector3 position)=>AllStarCombatSmokeCheck.Stand(actor,position);
        private static float Z(Transform node)=>Mathf.DeltaAngle(0,node.localEulerAngles.z);
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var input=GetComponent<ArenaPlayerInput>();input.enabled=false;
            world.StartRound(1005,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var actor in world.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);Stand(actor,new Vector3(-10+actor.EntityId*4,0,8));}
            world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();
            yield return null;
            foreach(var actor in world.Animals)Check(actor.ComedyProps&&actor.ComedyProps==actor.GetComponent<AnimalComedyPropAttachComp>(),"The live prop/held-state bridge survives model preview cleanup on the stable root: "+actor.AnimalConfigId);
            var rooster=world.LocalPlayer;var victim=world.Animals.Find(a=>a.AnimalConfigId==1001);Stand(rooster,Vector3.zero);Stand(victim,Vector3.forward*1.25f);
            var paper=rooster.GetComponentInChildren<PaperBillboardVisual>();var rig=paper.LayeredRig;
            var palm=FindFirstObjectByType<PaperPalmSwingVFX>();int palmFansBefore=palm.EmittedCount;
            Check(rooster.AnimalConfigId==1005&&rig&&rig.IsActive,"The production rooster uses its real layered rig");
            var balls=ItemBattleWorldController.FindHost();balls.enabled=false;
            for(int shot=1;shot<=3;shot++)
            {
                Stand(rooster,Vector3.zero);Stand(victim,Vector3.forward*5);victim.ApplyHpDelta(10000);rooster.Attack.Tick(10);float hp=victim.CurrentHp;
                Check(rooster.Attack.TryAttack()&&_attack.IsWeapon&&_attack.ComboIndex==0,"Left/J uses the ranged shot event without an empty-hand melee sweep");for(int i=0;i<40;i++)balls.TickWorld(.02f);
                Check(Mathf.Abs(hp-victim.CurrentHp-9)<.001f,"A five-metre target receives the new nine-damage basic shot");rooster.Seagull.TriggerRoosterFootKick(shot);rig.TickRig(.01f);
                Check(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.001f&&Quaternion.Angle(rig.Belly.localRotation,Quaternion.identity)<.001f,"Existing shoulder combo pose stays welded through the whole-body root");
            }
            Stand(victim,new Vector3(-10,0,8));Stand(rooster,Vector3.zero);Check(rooster.Seagull.SummonOrEquipBasketball(true),"Default signature ball is available before Space");Check(rooster.Attack.TryDefend()&&rooster.Seagull.IsCasting,"Full-stamina Space begins a ranged return combo");rooster.Seagull.Cancel();            Stand(rooster,Vector3.zero);rooster.Seagull.ApplyRemote(0,0,0,0);rooster.Attack.Tick(10);world.ClearInputs();
            foreach(var item in world.Items.ToArray())if(item)DestroyImmediate(item.gameObject);
            var camera=Camera.main;var controller=camera.GetComponent<ArenaThirdPersonCamera>();controller.Mode=EArenaCameraMode.LowAngleFollow;controller.ReadPlayerCameraInput=false;controller.enabled=false;
            camera.transform.position=rooster.transform.position+new Vector3(0,6,-9);camera.transform.LookAt(rooster.transform.position+Vector3.up*.8f);
            var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();GameEntry.Instance.NetService.OnHostReceiveInput+=OnInput;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.6f,Screen.height*.55f)});yield return null;yield return null;int attacksBefore=_attacks;input.enabled=true;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.J));yield return new WaitForSeconds(.07f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSeconds(.05f);
            input.enabled=false;world.ClearInputs();GameEntry.Instance.NetService.OnHostReceiveInput-=OnInput;
            Check(_jInputs>0&&_attacks>attacksBefore,"New Input System J reaches the same authoritative basic shoulder attack");InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
            Check(paper.CurrentAttackLunge==0&&palm.EmittedCount==palmFansBefore,"Ranged shots do not emit the removed side-melee fan or palm lunge");
            Stand(rooster,Vector3.zero);rooster.Seagull.ApplyRemote(0,0,0,0);paper.ResetComedyPresentation();
            var source=GetComponent<InteractionPromptSource>();var view=FindFirstObjectByType<WorldInteractionPromptView>();
            Text label=null;foreach(var refs in view.GetComponents<UIReferenceCollector>()){var candidate=refs.Get<Text>("InteractionPrompt");if(candidate)label=candidate;}var badge=(RectTransform)view.transform.Find("InteractionKeyBadge");var key=(RectTransform)badge.Find("Keycap");
            ItemBattleBatch1SmokeCheck.ClearItems();var pickup=ArenaFactory.CreateItem(2005,rooster.transform.position+Vector3.right*.9f);pickup.Body.isKinematic=true;
            rig.TickRig(.01f);source.TickPresentation();view.TickPresentation(Time.unscaledTime+.2f);
            Check(_prompt.Visible&&_prompt.IsPickupCandidate&&ReferenceEquals(rooster.Carry.GetInteractionCandidate(),pickup),"The unchanged carry resolver marks the nearby basketball as a pickup candidate");
            Check(label.text==_prompt.Text&&label.gameObject.activeSelf&&badge.gameObject.activeSelf&&key.GetComponentInChildren<Text>().text=="E","Legacy InteractionPrompt text registration coexists with the new visible E keycap");
            Check(Vector3.Distance(_prompt.PlayerHeadPosition,paper.ComedyHeadPosition)<.001f&&Vector3.Distance(_prompt.Position,pickup.InteractionPoint)<.001f,"The additive head field follows the player while the legacy position still describes the target");
            Vector3 p=camera.WorldToViewportPoint(_prompt.PlayerHeadPosition);var canvas=(RectTransform)view.transform;
            Check(Mathf.Abs(badge.anchoredPosition.x-(p.x-.5f)*canvas.rect.width)<.01f,"The badge horizontally follows the player's head instead of the pickup object");
            float phase=Time.unscaledTime+.27f;view.TickPresentation(phase);float firstAngle=Z(key);view.TickPresentation(phase+.18f);
            Check(Mathf.Abs(Z(key)-firstAngle)>1&&Mathf.Abs(Z(key))<=12.01f&&badge.localScale.x>.93f&&badge.localScale.x<1.07f,"The cached badge animates sway and breathing from unscaled time");
            var head=_prompt.PlayerHeadPosition;head.y+=.4f;EventBus.Instance.Publish(new WorldActorPresentationEvent{EntityId=1,Alive=true,HeadPosition=head});view.TickPresentation(phase+.2f);
            var bar=camera.WorldToViewportPoint(head);float badgeBottom=badge.anchoredPosition.y-badge.rect.height*.55f;
            Check(badgeBottom>(bar.y-.5f)*canvas.rect.height+50,"The entire keycap and caption clear even an elevated health/name anchor");
            rooster.transform.position+=Vector3.left*.25f;rooster.Body.position=rooster.transform.position;source.TickPresentation();view.TickPresentation(phase+.21f);
            Check(Vector3.Distance(_prompt.PlayerHeadPosition,paper.ComedyHeadPosition)<.001f,"The player's moving head is refreshed on every presentation tick");
            yield return Capture("01-overhead-E-badge.png");
            if(rooster.HeldItem is BasketballWeapon cached)cached.ParkSignature();rooster.EquipItem(pickup);source.TickPresentation();Check(!_prompt.Visible&&!label.gameObject.activeSelf&&!badge.gameObject.activeSelf,"Picking up the sole item hides the prompt immediately");
            rooster.Carry.DropAll();pickup.transform.position=new Vector3(10,2,0);pickup.Body.position=pickup.transform.position;source.TickPresentation();Check(!_prompt.Visible,"Leaving interaction range hides the prompt");
            Stand(victim,Vector3.right*1.1f);victim.SetStatus(EAnimalStatus.Sleep,3);source.TickPresentation();Check(_prompt.Visible&&_prompt.IsPickupCandidate&&ReferenceEquals(rooster.Carry.GetInteractionCandidate(),victim),"Sleeping opponents keep the original grab priority and pickup badge");
            Check(rooster.Carry.TryLift(victim),"The unchanged one-second lift still succeeds");source.TickPresentation();Check(!_prompt.Visible,"Holding an opponent immediately hides the interaction badge");rooster.Carry.Tick(1.01f);Stand(victim,new Vector3(-10,0,8));
            var rest=FindFirstObjectByType<RestChairInteractable>();Stand(rooster,rest.transform.position+rest.transform.forward);source.TickPresentation();Check(_prompt.Visible&&!_prompt.IsPickupCandidate&&ReferenceEquals(rooster.Carry.GetInteractionCandidate(),rest),"Scene interactions retain their candidate stage and use the cream scene badge");
            Stand(rooster,Vector3.zero);pickup.transform.position=rooster.transform.position+Vector3.right*.8f;pickup.Body.position=pickup.transform.position;rooster.Seagull.ApplyRemote(.25f,0,0,0);
            for(int i=0;i<50;i++){rig.TickRig(.001f);source.TickPresentation();view.TickPresentation(phase);}
            long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){rig.TickRig(.001f);source.TickPresentation();view.TickPresentation(phase+i*.001f);}long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Check(allocated==0,"Warmed shoulder rig, prompt selection, EventBus delivery and badge rendering allocate zero bytes across 500 ticks");
            Check(Time.timeScale==1&&_warnings.Count==0,"The complete integration preserves the global clock and reports zero runtime warnings");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
    }
}
