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
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class SceneHierarchySmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[SCENE HIERARCHY PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaSceneHierarchyTest");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"scene-hierarchy-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-9+a.EntityId*3,0,8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
            Check(LayerMask.LayerToName(0)=="Default"&&LayerMask.LayerToName(8)=="Character"&&LayerMask.LayerToName(9)=="Interactable"&&LayerMask.LayerToName(10)=="ArenaWall"&&LayerMask.LayerToName(11)=="Environment","Stable layer indices map to their standardized names");
            foreach(string name in new[]{ArenaSceneLayers.SystemContainer,ArenaSceneLayers.EnvironmentContainer,ArenaSceneLayers.CharacterContainer,ArenaSceneLayers.InteractableContainer}){var t=GameObject.Find(name).transform;Check(t.parent==null&&t.position==Vector3.zero&&t.rotation==Quaternion.identity&&t.localScale==Vector3.one,"Identity top-level container: "+name);}
            var root=world.RoundRoot;var actors=root.Find("Characters");var items=root.Find("Interactables");Check(root&&actors&&items&&root.name=="本轮角色与道具"&&root.parent.name=="03_Characters","Legacy RoundRoot retains both child groups within one cleanup and visibility scope");
            Check(root.GetComponent<ArenaItemSpawner>(),"Existing RoundRoot.GetComponent spawner access remains compatible");
            foreach(var actor in world.Animals)Check(actor.transform.parent==actors&&actor.gameObject.layer==8&&actor.CompareTag(ArenaSceneLayers.TagCharacter)&&actor.transform.localScale==Vector3.one,"Actor has the character group, stable physics root and tag: "+actor.EntityId);
            int[] ids={2001,2101,2102,2103,2201,2204,2205,2005,2401,2402,2403};foreach(int id in ids){var item=ArenaFactory.CreateItem(id,new Vector3(8,1,-8));Check(item.transform.parent==items&&item.gameObject.layer==9&&item.CompareTag(ArenaSceneLayers.TagInteractable),"Factory item uses the round interactable group/tag/layer: "+id);}
            var gas=SmellZone.CreatePreview(new Vector3(3,0,-5),2);Check(gas.transform.parent==items&&gas.gameObject.layer==9&&gas.CompareTag(ArenaSceneLayers.TagInteractable),"Gas presentation zones share the interactable scope");
            var chair=root.GetComponentInChildren<RestChairInteractable>();Check(chair&&chair.transform.parent==items&&chair.gameObject.layer==9&&chair.CompareTag(ArenaSceneLayers.TagInteractable),"The rest chair is grouped as an interactable without changing its geometry");
            var ground=GameObject.Find("圆盘_半径14米");Check(ground&&ground.layer==0&&ground.CompareTag(ArenaSceneLayers.TagEnvironment),"Named ground remains a Default layer collider");
            Check(Physics.Raycast(Vector3.up*2,Vector3.down,out var floorHit,5,1<<0)&&floorHit.collider.gameObject==ground,"The existing Default-only landing ray still hits the original ground");
            var boundary=ArenaBoundaryComp.Instance;Check(boundary.gameObject.layer==10&&boundary.CompareTag("ArenaWall")&&boundary.transform.parent.name=="02_Environment","ArenaWall retains its tag/layer under the environment container");
            var art=GameObject.Find("PaperSceneArtwork");Check(art&&art.transform.parent.name=="02_Environment"&&(Camera.main.cullingMask&(1<<11))!=0,"Artwork parent and camera culling retain the complete environment");
            foreach(var renderer in art.GetComponentsInChildren<Renderer>(true))Check(renderer.gameObject.layer==11&&renderer.CompareTag(ArenaSceneLayers.TagEnvironment),"Decoration rendering layer/tag: "+renderer.name);
            var held=world.Items.Find(i=>i&&i.ItemConfigId==2001);world.LocalPlayer.EquipItem(held);Check(held.IsHeld&&held.transform.IsChildOf(root),"Holding an item keeps it within the common round scope");
            root.gameObject.SetActive(false);Check(!world.LocalPlayer.gameObject.activeInHierarchy&&!held.gameObject.activeInHierarchy&&!chair.gameObject.activeInHierarchy&&!gas.gameObject.activeInHierarchy&&ground.activeInHierarchy,"One RoundRoot toggle hides every actor/item/chair/gas without hiding scenery");root.gameObject.SetActive(true);
            var oldRoot=root;world.StartRound(1005,4);XLuaManager.Instance.AutoConfirmDraft();yield return null;
            Check(!oldRoot&&world.RoundRoot&&world.RoundRoot!=oldRoot&&world.Animals.Count==5,"Starting a new round destroys the old scope and creates exactly five new actors");
            Check(world.RoundRoot.GetComponentsInChildren<AnimalEntity>(true).Length==5&&world.RoundRoot.Find("Characters")&&world.RoundRoot.Find("Interactables"),"Round cleanup leaves no orphaned actors and recreates both groups");
            Check(_warnings.Count==0,"Hierarchy and landing checks produce zero runtime warnings or errors");
        }
    }
}
