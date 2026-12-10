using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class SmellZone : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<SmellZone> Active=new(16);
        private uint _catTriggered;private bool _buried;
        private static int _nextId;public int RuntimeId{get;private set;}public float Remaining=>_remaining;private bool _visualOnly;
        public static void AppendSnapshots(System.Collections.Generic.List<ArenaAnimals.Network.SmellZoneSnapshot> result)
        {foreach(var zone in Active)if(zone&&!zone._buried&&!zone._visualOnly&&zone._remaining>0)result.Add(new ArenaAnimals.Network.SmellZoneSnapshot{RuntimeId=zone.RuntimeId,Position=zone.transform.position,Remaining=zone._remaining});}
        public bool IsBuried=>_buried;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetZones()=>Active.Clear();
        private void OnEnable()=>Active.Add(this);
        private void OnDisable()=>Active.Remove(this);
        public bool HasTriggeredFor(AnimalEntity cat)=>cat&&cat.EntityId>0&&cat.EntityId<32&&(_catTriggered&(1u<<cat.EntityId))!=0;
        public void MarkCatTriggered(AnimalEntity cat){if(cat&&cat.EntityId>0&&cat.EntityId<32)_catTriggered|=1u<<cat.EntityId;}
        public static SmellZone FindAt(Vector3 point)
        {
            SmellZone best=null;float closest=ConfigTables.Tuning.GasRadius*ConfigTables.Tuning.GasRadius+1;
            for(int i=0;i<Active.Count;i++){var zone=Active[i];if(!zone||zone._buried||zone._remaining<=0)continue;var d=Vector3.ProjectOnPlane(zone.transform.position-point,Vector3.up).sqrMagnitude;if(d<closest){closest=d;best=zone;}}
            return best;
        }
        public void Bury(){if(_buried)return;_buried=true;gameObject.SetActive(false);Destroy(gameObject);}
        private AnimalEntity _thrower;
        private float _remaining, _tick;
        private readonly DamageContext _context = new();
        public static SmellZone Create(Vector3 position, AnimalEntity thrower)
        {
            var go = new GameObject("榴莲臭气圈");
            ArenaSceneLayers.StampInteractable(go);if (ArenaWorld.Instance) go.transform.SetParent(ArenaWorld.Instance.InteractableGroup);
            go.transform.position = new Vector3(position.x, .06f, position.z);
            var zone = go.AddComponent<SmellZone>(); zone._thrower = thrower;zone.RuntimeId=++_nextId;
            zone._remaining = ConfigTables.Tuning.GasDuration;
            ArenaAnimals.Presentation.ComedyPropGeometry.MakeBurstRemains(go.transform);
            go.AddComponent<ArenaAnimals.Presentation.DurianStinkCloudVisual>().Build();
            return zone;
        }
        public static SmellZone CreatePreview(Vector3 point,float duration,int candidateIndex=-1)
        {
            var go=new GameObject("DurianStinkCloud_VisualProxy");ArenaSceneLayers.StampInteractable(go);go.transform.position=new Vector3(point.x,.06f,point.z);if(ArenaWorld.Instance)go.transform.SetParent(ArenaWorld.Instance.InteractableGroup);
            var zone=go.AddComponent<SmellZone>();zone._visualOnly=true;zone._remaining=duration;ArenaAnimals.Presentation.ComedyPropGeometry.MakeBurstRemains(go.transform);go.AddComponent<ArenaAnimals.Presentation.DurianStinkCloudVisual>().Build(candidateIndex);return zone;
        }
        public void SetProxyRemaining(float duration)=>_remaining=Mathf.Max(.05f,duration);
        private void Update()
        {
            if(_visualOnly){_remaining-=Time.deltaTime;if(_remaining<=0)Destroy(gameObject);return;}
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance) return;
            if (!ArenaWorld.Instance.InCombat) { Destroy(gameObject); return; }
            _remaining -= Time.deltaTime; _tick -= Time.deltaTime;
            if (_remaining <= 0) { Destroy(gameObject); return; }
            if (_tick > 0) return;
            var tuning = ConfigTables.Tuning; _tick = tuning.GasTickInterval;
            foreach (var animal in ArenaWorld.Instance.Animals)
            {
                if((animal.Seagull&&animal.Seagull.IsGliding)||animal.Movement.IsAbilityHopping)continue;
                if (!animal.IsAlive || animal.IsCarried || (animal.transform.position - transform.position).sqrMagnitude > tuning.GasRadius * tuning.GasRadius + 1f) continue;
                if(animal.AnimalConfigId==1004&&animal.Cat)
                {
                    // One exposure per cat per zone lifetime (stronger than a five-second immunity).
                    if(!HasTriggeredFor(animal)&&animal.Cat.TryBeginBury(this,transform.position))MarkCatTriggered(animal);
                    continue;
                }
                _context.Reset(_thrower, animal, 2102, 0, EDamageTag.Smelly, Vector3.zero, 0);
                _context.FeedbackKind=EHitFeedbackKind.None; // A gas tick is not a physical impact.
                DamagePipeline.Resolve(_context);
            }
        }
    }
}
