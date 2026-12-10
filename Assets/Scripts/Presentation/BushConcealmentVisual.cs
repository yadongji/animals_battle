using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(350)]public sealed class BushConcealmentVisual:MonoBehaviour
    {
        private AnimalEntity _owner;private PaperBillboardVisual _paper;private GameObject _held;
        private readonly List<Renderer> _body=new List<Renderer>(1024),_item=new List<Renderer>(512);
        private readonly bool[] _leaks=new bool[1024];private MaterialPropertyBlock _block;private float _lastOpacity=1;private bool _wasHidden;
        private static readonly int VisibilityId=Shader.PropertyToID("_BushVisibility");
        internal float Opacity{get;private set;}=1;internal bool HiddenForLocalViewer{get;private set;}
        public void Initialize(AnimalEntity owner){_owner=owner;_block=new MaterialPropertyBlock();CacheBody();}
        private void CacheBody()
        {
            _paper=_owner.VisualRig.PaperVisual;_owner.GetComponentsInChildren(true,_body);
            for(int i=0;i<_body.Count;i++){bool leak=false;var p=_body[i].transform;while(p&&p!=transform){var n=p.name;if(n.Contains("NoseBubble")||n.Contains("SleepBubble")||n.Contains("Stink")||n.Contains("Smell")){leak=true;break;}p=p.parent;}_leaks[i]=leak;}
        }
        private void LateUpdate()=>TickPresentation();
        public void TickPresentation()
        {
            if(!_owner||!_owner.VisualRig)return;if(_paper!=_owner.VisualRig.PaperVisual)CacheBody();
            var held=_owner.HeldItem?.GameObject;if(held!=_held){Apply(_item,1,false,false);_held=held;_item.Clear();if(held)held.GetComponentsInChildren(true,_item);}
            bool hidden=ItemBattleWorldController.IsHiddenInBush(_owner.EntityId);int local=GameEntry.Instance&&GameEntry.Instance.NetService!=null?GameEntry.Instance.NetService.LocalEntityId:1;
            HiddenForLocalViewer=hidden&&local!=_owner.EntityId;Opacity=hidden?HiddenForLocalViewer?0:ItemBattleTuning.Current.BushSelfOpacity:1;
            if(hidden||_wasHidden||_lastOpacity!=Opacity){Apply(_body,Opacity,HiddenForLocalViewer,true);Apply(_item,Opacity,HiddenForLocalViewer,false);}
            _lastOpacity=Opacity;_wasHidden=hidden;
        }
        private void Apply(List<Renderer> list,float opacity,bool hide,bool allowLeaks)
        {
            for(int i=0;i<list.Count;i++){var r=list[i];if(!r)continue;bool leak=allowLeaks&&_leaks[i];r.forceRenderingOff=hide&&!leak;r.GetPropertyBlock(_block);_block.SetFloat(VisibilityId,leak?1:opacity);r.SetPropertyBlock(_block);}
        }
        private void OnDisable(){Apply(_body,1,false,false);Apply(_item,1,false,false);}
    }
}
