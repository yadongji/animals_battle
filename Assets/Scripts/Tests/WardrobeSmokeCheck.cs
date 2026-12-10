using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class WardrobeSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[WARDROBE PASS] "+message);}
        private void OnLog(string message,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-arenaWardrobeTest");if(i<0)yield break;_output=args[i+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");}
        private IEnumerator Run()
        {
            var store=ArenaWardrobeSystem.Instance;var view=WardrobeView.Instance;Check(store&&view,"Wardrobe persistence and UGUI containers initialize");Check(Path.GetDirectoryName(store.PersistencePath)==Path.GetFullPath(_output),"Smoke saves are isolated beside the existing achievement test save");
            Check(store.Balance==0&&store.Owns(1)&&!store.Owns(2),"A new local profile has the free paper crown and no paid cosmetics");Check(store.Price(1)==0&&store.Price(2)==120&&store.Price(3)==150&&store.Price(4)==200,"Lua prices match the four-item launch wardrobe");
            Check(!store.TryPurchaseAndEquip(2)&&store.Balance==0,"Insufficient funds never deduct coins or unlock a hat");Check(store.TryPurchaseAndEquip(1)&&store.EquippedHat==1,"The free crown can be equipped without a currency grant");
            Check(store.AwardMatch("smoke-champion",true,2)&&store.Balance==160,"Champion plus two awards grants 100 + 2 times 30 coins");Check(!store.AwardMatch("smoke-champion",true,2)&&store.Balance==160,"A repeated match receipt cannot double-credit the wallet");store.Reload();Check(store.Balance==160&&store.EquippedHat==1,"Atomic JSON reload preserves balance and equipped cosmetic");
            Check(store.TryPurchaseAndEquip(2)&&store.Balance==40&&store.Owns(2),"The cap unlock consumes 120 coins exactly once");Check(store.TryPurchaseAndEquip(2)&&store.Balance==40,"Re-equipping an owned cap is free");Check(store.AwardMatch("smoke-participant",false,0)&&store.Balance==90,"Participation grants 50 coins");Check(!store.TryPurchaseAndEquip(3)&&store.Balance==90,"The bow remains locked when the balance is below 150");
            Check(store.AwardMatch("smoke-palette",false,2)&&store.TryPurchaseAndEquip(3)&&store.Balance==50,"Two award bonuses can unlock the pink bow");Check(store.AwardMatch("smoke-fish",true,2)&&store.TryPurchaseAndEquip(4)&&store.Balance==10,"The salted fish costs 200 coins and unlocks permanently");store.Reload();Check(store.EquippedHat==4&&store.Owns(1)&&store.Owns(2)&&store.Owns(3)&&store.Owns(4),"Reload retains all purchased hats and the chosen fish");Check(File.Exists(store.PersistencePath+".bak")&&Directory.GetFiles(Path.GetDirectoryName(store.PersistencePath),"*.writing-*").Length==0,"Atomic replacement keeps a backup and leaves no temporary write files");
            view.Open();Check(view.IsOpen&&view.CurrencyCaption.Contains("10"),"The Chinese wardrobe shows the current balance and unlock state");yield return new WaitForSeconds(.12f);Capture("01-wardrobe-panel.png");view.Close();Check(!view.IsOpen,"Closing wardrobe releases its UI focus");
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"The comedy lab still enters with the wardrobe enabled");
            for(int species=1001;species<=1005;species++)
            {
                lab.SetSpecies(species);var actor=lab.Subject;yield return null;
                for(byte hat=1;hat<=4;hat++){actor.SetHat(hat);actor.Hat.TickPresentation(0);Check(actor.HatId==hat&&actor.Hat.IsVisible&&actor.transform.Find("WardrobeHatRoot"),"Hat "+hat+" follows species "+species+" real head top");}
                yield return new WaitForSeconds(.15f);Capture("02-hat-species-"+species+".png");actor.VisualRig.RefreshAnchors();Check(actor.VisualRig.HeadAnchor.position.y>actor.VisualRig.HeadTopPosition.y+actor.Hat.Clearance*.9f,"The name/health anchor clears the new headwear for species "+species);
            }
            lab.SetSpecies(1001);var panda=lab.Subject;panda.SetHat(4);yield return null;var root=panda.transform.Find("WardrobeHatRoot");Check(root.GetComponentsInChildren<Collider>(true).Length==0&&panda.transform.localScale==Vector3.one,"Cosmetic hats add no collision geometry and never scale the physical root");
            for(int n=0;n<40;n++)panda.Hat.TickPresentation(.001f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int n=0;n<500;n++)panda.Hat.TickPresentation(.001f);Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Active headwear follows the layered head with zero allocation across 500 ticks");
            panda.GetComponent<AnimalModelSwapper>().ApplyModel();yield return null;panda.Hat.TickPresentation(0);Check(panda.Hat.IsVisible,"A model preview replacement reconnects the hat without destroying it");
            panda.SyncFromRemoteSnapshot(new EntitySnapshot{EntityId=1,AnimalConfigId=1001,Hp=panda.CurrentHp,MaxHp=panda.MaxHp,HatId=3});Check(panda.HatId==3,"A compact entity snapshot selects the remote cosmetic");
            var frozen=new GameObject("WardrobeFrozenFixture");var hatCopy=AnimalHatVisual.CreateFrozen(frozen.transform,3);Check(hatCopy&&hatCopy.Find("BowLeft")&&hatCopy.Find("BowRight"),"Frozen podium geometry recreates the chosen hat");Destroy(frozen);
            var room=new LobbyRoomState();room.Create("local",true);Check(room.PickHat(1,4)&&room.State.GetSlot(1).HatId==4,"Lobby slots retain a byte-sized cosmetic selection");Check(!room.PickHat(2,4)&&!room.PickHat(1,255),"AI slots and invalid hat IDs cannot mutate the room");room.Connect(2,8);room.PickHat(2,2);room.Disconnect(2);Check(room.State.GetSlot(2).HatId==0,"Disconnecting a human clears its cosmetic from the AI replacement");
            lab.ExitLab();yield return null;var entry=GameEntry.Instance;var world=ArenaWorld.Instance;
            for(int round=1;round<=3;round++)
            {XLuaManager.Instance.AutoConfirmDraft();yield return new WaitForSeconds(.15f);foreach(var actor in world.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);}world.FinishByHealth();if(round<3)entry.Match.AdvanceRound();}
            yield return new WaitForSeconds(.4f);Check(entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&store.EarnedThisMatch>=100,"A real three-round match awards the local champion at final summary");Check(view.RewardVisible,"The podium HUD shows earned coins and the new balance");Capture("03-podium-coin-reward.png");int balance=store.Balance;yield return new WaitForSeconds(.5f);Check(store.Balance==balance,"Repeated summary HUD snapshots cannot grant a second reward");
            var remains=MatchPodiumPresenter.Instance.GetRemains(1);Check(remains.HatId==store.EquippedHat,"The final appearance snapshot retains the equipped hat");bool podiumHat=false;foreach(var node in MatchPodiumPresenter.Instance.PodiumRoot.GetComponentsInChildren<Transform>())podiumHat|=node.name=="PodiumHat_4";Check(podiumHat,"The actual three-dimensional remains podium retains the salted-fish headwear");
            Check(Mathf.Abs(Time.timeScale-1)<.001f,"The wardrobe never changes simulation speed");Check(_warnings.Count==0,"The complete wardrobe and reward flow emits no runtime warnings");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);
            var canvas=UIManager.Instance.GetLayerRoot(EUILayer.HUD).GetComponentInParent<Canvas>();var mode=canvas.renderMode;var worldCamera=canvas.worldCamera;float distance=canvas.planeDistance;
            camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);
            canvas.renderMode=mode;canvas.worldCamera=worldCamera;canvas.planeDistance=distance;camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Canvas.ForceUpdateCanvases();
        }
        private void Complete(bool passed,string error){Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"wardrobe-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
