using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
using ArenaAnimals.Network;
namespace ArenaAnimals.GameMode
{
    public sealed class ArenaMapManager:MonoBehaviour
    {
        public static ArenaMapManager Instance{get;private set;}
        public int CurrentMapId{get;private set;}
        public string CurrentMapName=>CurrentMapId==1?"魔鬼学习桌":"经典圆盘";
        public readonly TopplingBookTower[] Towers=new TopplingBookTower[2];public DeskHairdryerVent Vent{get;private set;}
        private GameObject _mechanisms;private StudyDeskMapVisual _visual;
        private readonly PaperStandeeRenderer[] _puddles=new PaperStandeeRenderer[8];private readonly float[] _puddleTime=new float[8];private int _nextPuddle;
        public void Initialize()
        {
            Instance=this;_visual=gameObject.AddComponent<StudyDeskMapVisual>();_visual.Initialize();_mechanisms=new GameObject("StudyDeskMechanisms");_mechanisms.transform.SetParent(transform,false);
            for(int i=0;i<2;i++){var root=new GameObject("TopplingBookTower_"+i);root.transform.SetParent(_mechanisms.transform,false);root.transform.position=new Vector3(i==0?-8:8,0,1.5f);Towers[i]=root.AddComponent<TopplingBookTower>();Towers[i].Build(i);}
            var vent=new GameObject("DeskHairdryerVent");vent.transform.SetParent(_mechanisms.transform,false);vent.transform.position=new Vector3(-4,0,-5);Vent=vent.AddComponent<DeskHairdryerVent>();Vent.Build();
            var resources=StudyDeskPresentationResources.Current;for(int i=0;i<8;i++){var go=new GameObject("PooledDeskPaintPuddle");go.transform.SetParent(transform,false);_puddles[i]=go.AddComponent<PaperStandeeRenderer>();_puddles[i].PaperMaterial=resources.PaperMaterial;_puddles[i].QuadMesh=resources.QuadMesh;_puddles[i].Width=_puddles[i].Height=1.8f;_puddles[i].EnsureGeometry();_puddles[i].Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;go.SetActive(false);}
            _mechanisms.SetActive(false);EventBus.Instance.Subscribe<ArenaMapSelectionRequest>(OnSelection);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRound);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);Publish();
        }
        private void OnSelection(ArenaMapSelectionRequest request){if(GameEntry.Instance.NetService.IsMultiplayerSession)return;SelectMap(request.MapId,true);}
        public bool SelectMap(int mapId,bool restart)
        {
            if(!ArenaWorld.IsAuthoritative||mapId<0||mapId>1)return false;ApplyMap(mapId);
            if(restart&&!ComedyLabController.IsActive){var world=ArenaWorld.Instance;int species=world.LocalPlayer?world.LocalPlayer.AnimalConfigId:1001;world.StartRound(species,Mathf.Max(1,world.Animals.Count-1));}
            return true;
        }
        private void ApplyMap(int mapId)
        {
            CurrentMapId=mapId;var config=ConfigTables.Maps[mapId==1?4005:4000];ArenaWorld.Instance.ApplyMapConfig(config);ArenaBoundaryComp.Instance.SetRadius(config.disc_radius);_mechanisms.SetActive(mapId==1);_visual.SetStudyDesk(mapId==1);foreach(var tower in Towers)tower.ResetTower();Publish();
        }
        public void ApplyRemote(int mapId,StudyDeskSnapshot state)
        {
            if(ArenaWorld.IsAuthoritative)return;if(mapId!=CurrentMapId)ApplyMap(mapId);
            for(int i=0;i<2;i++)Towers[i].ApplyRemote(i==0?state.HitsA:state.HitsB,i==0?state.AgeA:state.AgeB,i==0?state.DirectionA:state.DirectionB);
            Publish();
        }
        public StudyDeskSnapshot Snapshot()=>Towers[0]&&Towers[1]?new(){HitsA=Towers[0].Hits,HitsB=Towers[1].Hits,AgeA=Towers[0].IsFallen?Towers[0].FallAge:-1,AgeB=Towers[1].IsFallen?Towers[1].FallAge:-1,DirectionA=Towers[0].FallDirection,DirectionB=Towers[1].FallDirection}:new(){AgeA=-1,AgeB=-1};
        public void SweepTowers(AnimalEntity actor,float reach,float angle)
        {if(CurrentMapId!=1)return;var direction=actor.AnimalConfigId==1005&&actor.HeldItem==null?-actor.transform.right:actor.transform.forward;foreach(var tower in Towers){var d=tower.transform.position-actor.transform.position;if(Vector3.ProjectOnPlane(d,Vector3.up).magnitude<=reach+1&&Vector3.Angle(direction,d)<=angle)tower.ReceiveHit(actor,d);}}
        private void OnRound(WorldPresentationResetEvent e){foreach(var tower in Towers)if(tower)tower.ResetTower();for(int i=0;i<8;i++){_puddleTime[i]=0;if(_puddles[i])_puddles[i].gameObject.SetActive(false);}Publish();}
        private void Publish()=>EventBus.Instance.Publish(new ArenaMapPresentationEvent{MapId=CurrentMapId,Name=CurrentMapName,CanChange=ArenaWorld.IsAuthoritative});
        public void PublishPresentation()=>Publish();
        private void OnCue(AnimalAbilityCue cue){if(cue.Kind>=29&&cue.Kind<=31)ShowPaintPuddle(cue.Position,cue.Kind);else if(cue.Kind==34)ShowPaintPuddle(cue.Position,29);}
        public void ShowPaintPuddle(Vector3 point,int kind)
        {
            if(CurrentMapId!=1)return;int i=_nextPuddle++%8;_puddleTime[i]=2.5f;var paper=_puddles[i];paper.gameObject.SetActive(true);paper.transform.position=new Vector3(point.x,.015f,point.z);paper.transform.rotation=Quaternion.Euler(90,0,0);
            paper.SetAppearance(StudyDeskPresentationResources.Current.PaintSplash,kind==29?Color.cyan:kind==30?Color.magenta:Color.yellow,0,Color.white);
        }
        private void Update(){for(int i=0;i<8;i++){if(_puddleTime[i]<=0)continue;_puddleTime[i]=Mathf.Max(0,_puddleTime[i]-ComedyLabController.VisualDeltaTime);if(_puddleTime[i]<=0)_puddles[i].gameObject.SetActive(false);}}
        private void OnDestroy(){EventBus.Instance.Unsubscribe<ArenaMapSelectionRequest>(OnSelection);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRound);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);if(Instance==this)Instance=null;}
    }
}
