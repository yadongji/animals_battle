using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.GameMode
{
    public sealed partial class ItemBattleWorldController
    {
        // Kind 27 reuses the existing wire: OwnerId=single occupant, Direction.x=flags
        // (1 wilted, 2 crowded, 4 concealed, 8 map disabled), y=5-bit inside mask,
        // z=rustle sequence, Remaining=scorch seconds, Age=rustle seconds.
        private sealed class Bush{public Slot Slot;public EdgeBushVisual Visual;public ActivePropSnapshot State;public Vector3 Center;public int Inside;public ushort Sequence;}
        private readonly Bush[] _bushes=new Bush[3];private readonly float[] _bushReveal=new float[6];private int _hiddenBushMask;
        internal ActivePropSnapshot BushState(int index)=>_bushes[index].State;
        internal EdgeBushVisual BushVisual(int index)=>_bushes[index].Visual;
        private static ItemBattleWorldController BushSystem=>ArenaWorld.IsAuthoritative?_host:_client;
        public static bool IsHiddenInBush(int entityId){var s=BushSystem;return entityId>=1&&entityId<=5&&s&&s.gameObject.activeInHierarchy&&(s._hiddenBushMask&(1<<entityId))!=0;}
        public static void RevealFromBush(int entityId)
        {var s=FindHost();if(!s||entityId<1||entityId>5)return;s._bushReveal[entityId]=ItemBattleTuning.Current.BushRevealDuration;s._hiddenBushMask&=~(1<<entityId);for(int i=0;i<3;i++){var b=s._bushes[i];if(b!=null&&b.State.OwnerId==entityId){var v=b.State;v.Direction.x=(int)v.Direction.x&~4;b.State=v;if(b.Slot!=null)b.Slot.State=v;}}}
        private void OnBushAttack(AnimalAttackEvent e)=>RevealFromBush(e.EntityId);
        private void OnBushThrow(ItemThrownEvent e)=>RevealFromBush(e.ThrowerId);
        private void OnBushCue(AnimalAbilityCue e){if(e.Kind==47||e.Kind==49)RevealFromBush(e.EntityId);}
        private void OnEnable(){EventBus.Instance.Subscribe<AnimalAttackEvent>(OnBushAttack);EventBus.Instance.Subscribe<ItemThrownEvent>(OnBushThrow);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnBushCue);}
        private void OnDisable(){EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnBushAttack);EventBus.Instance.Unsubscribe<ItemThrownEvent>(OnBushThrow);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnBushCue);}
        private void BuildBushes()
        {
            var t=ItemBattleTuning.Current;for(int i=0;i<3;i++)
            {
                float angle=i*Mathf.PI*2/3;var center=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*t.BushDistance;
                var go=new GameObject("EdgeBush_"+i);go.transform.SetParent(transform,false);ArenaSceneLayers.StampInteractable(go);go.transform.position=center;
                var visual=go.AddComponent<EdgeBushVisual>();visual.Initialize(i);
                var state=new ActivePropSnapshot{ItemId=i,Kind=27,Position=center,Rotation=Quaternion.identity,Direction=new Vector3(ArenaMapManager.Instance&&ArenaMapManager.Instance.CurrentMapId!=0?8:0,0,0)};
                var b=new Bush{Visual=visual,Center=center,State=state};if(!_visualOnly){b.Slot=Rent(i,27,null,center,state.Direction,0);b.State=b.Slot.State;}
                _bushes[i]=b;visual.TickPresentation(b.State,0);
            }
        }
        private void ClearBushConcealment(){_hiddenBushMask=0;for(int i=0;i<3;i++){var b=_bushes[i];if(b==null)continue;var v=b.State;v.Direction.x=(int)v.Direction.x&~4;b.State=v;if(b.Slot!=null)b.Slot.State=v;}}
        private void TickBushes(float dt)
        {
            var world=ArenaWorld.Instance;var t=ItemBattleTuning.Current;_hiddenBushMask=0;
            for(int id=1;id<=5;id++)_bushReveal[id]=Mathf.Max(0,_bushReveal[id]-dt);
            bool mapOff=ArenaMapManager.Instance&&ArenaMapManager.Instance.CurrentMapId!=0;
            for(int i=0;i<3;i++)
            {
                var b=_bushes[i];var s=b.State;s.Remaining=Mathf.Max(0,s.Remaining-dt);s.Age=Mathf.Max(0,s.Age-dt);int flags=mapOff?8:world.Radius<=b.Center.magnitude?1:0;
                int mask=0,count=0,occupant=0;bool moving=false;
                if(flags==0&&s.Remaining<=0)
                foreach(var a in world.Animals)
                {
                    if(!a||!a.IsAlive||a.IsCarried||a.IsRestingSpectator||Mathf.Abs(a.transform.position.y-a.StandingHeight)>1.6f)continue;
                    if(Vector3.ProjectOnPlane(a.transform.position-b.Center,Vector3.up).sqrMagnitude>t.BushRadius*t.BushRadius)continue;
                    count++;mask|=1<<a.EntityId;occupant=a.EntityId;moving|=Vector3.ProjectOnPlane(a.PresentationVelocity,Vector3.up).sqrMagnitude>.1f;
                }
                if(count>1){flags|=2;occupant=0;}
                bool rustle=mask!=b.Inside||(moving&&s.Age<=0);
                if(rustle&&mask!=0){s.Age=t.BushRustleDuration;b.Sequence=(ushort)((b.Sequence+1)%4096);}
                if(count==1&&_bushReveal[occupant]<=0)
                {
                    bool detected=false;float detect=t.BushRadius+t.BushDetectDistance;
                    foreach(var a in world.Animals)if(a&&a.EntityId!=occupant&&a.IsAlive&&!a.IsCarried&&!a.IsRestingSpectator&&Vector3.ProjectOnPlane(a.transform.position-b.Center,Vector3.up).sqrMagnitude<=detect*detect){detected=true;break;}
                    if(!detected){flags|=4;_hiddenBushMask|=1<<occupant;}
                }
                b.Inside=mask;s.OwnerId=occupant;s.Direction=new Vector3(flags,mask,b.Sequence);b.State=s;b.Slot.State=s;
            }
        }
        private void BurnBushes(Vector3 point,float radius)
        {
            var t=ItemBattleTuning.Current;for(int i=0;i<3;i++){var b=_bushes[i];if(b==null||((int)b.State.Direction.x&8)!=0)continue;float reach=radius+t.BushRadius;if(Vector3.ProjectOnPlane(point-b.Center,Vector3.up).sqrMagnitude>reach*reach)continue;var s=b.State;s.Remaining=t.BushScorchDuration;s.Direction.x=(int)s.Direction.x&~4;_hiddenBushMask&=~(1<<s.OwnerId);b.State=s;b.Slot.State=s;}
        }
        private void ApplyRemoteBushes(ActivePropSet set)
        {
            _hiddenBushMask=0;for(int i=0;i<set.Count;i++){var s=set.Get(i);if(s.Kind!=27||s.ItemId<0||s.ItemId>=3)continue;var b=_bushes[s.ItemId];b.State=s;if(((int)s.Direction.x&4)!=0&&s.OwnerId>0)_hiddenBushMask|=1<<s.OwnerId;}
        }
        private void PresentBushes(float dt){for(int i=0;i<3;i++)if(_bushes[i]!=null)_bushes[i].Visual.TickPresentation(_bushes[i].State,dt);}
    }
}
