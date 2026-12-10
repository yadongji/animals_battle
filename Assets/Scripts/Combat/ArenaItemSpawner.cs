using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Combat
{
    public sealed class ArenaItemSpawner : MonoBehaviour
    {
        private readonly Vector3[] _anchors = new Vector3[8];
        private ArenaWorld _world;
        private float _timer, _pendingTimer;
        private float _chestnutInitial,_chestnutTimer;private bool _chestnutsSeeded;
        private readonly DamageContext _chestnutSlip=new();
        internal int ChestnutQuotaCount{get{int n=0;foreach(var item in _world.Items)if(item&&item.ItemConfigId==2205&&!item.IsHeld)n++;return n;}}
        public int GroundChestnutCount{get{int n=0;foreach(var item in _world.Items)if(item is FoodItemBase food&&food.IsGroundChestnut)n++;return n;}}
        private int _pendingId;
        private Vector3 _pendingPosition;
        private LineRenderer _telegraph;
        private float _foodTimer,_foodPending;private int _foodId;private Vector3 _foodPosition;private GameObject _foodWarning;
        private PaperItemVisualCatalog _foodCatalog;private PaperSceneProp _foodPaper;private LineRenderer _foodRing;
        public float EffectiveSpawnMultiplier=>CombatGuidanceSource.SpawnMultiplier; public bool FoodWarningActive=>_foodId!=0;public int GroundFoodCount{get{int n=0;foreach(var item in _world.Items)if(item is FoodItemBase food&&food.ItemConfigId!=2205&&!item.IsHeld)n++;return n;}}
        public int FoodQuotaCount{get{int n=0;foreach(var item in _world.Items)if(item is FoodItemBase food&&food.ItemConfigId!=2205)n++;return n;}}
        // A still-flying weapon reserves its slot: refilling that slot before it
        // lands would oversubscribe the ground cap as soon as the throw finishes.
        internal int UnheldItemQuotaCount{get{int n=0;foreach(var item in _world.Items)if(item&&item is not FoodItemBase&&!item.IsHeld)n++;return n;}}
        public int GroundCount
        {
            get { int count = 0; foreach (var item in _world.Items) if (item && !(item is FoodItemBase)&&item.IsAvailable) count++; return count; }
        }
        public void Initialize(ArenaWorld world)
        {
            _world = world; _timer = 1f;
            _chestnutInitial=AllStarCombatTuning.Current.ChestnutInitialDelay;_chestnutTimer=AllStarCombatTuning.Current.ChestnutSpawnInterval;_chestnutsSeeded=false;
            _foodTimer=Mathf.Max(0,P0BGameplayTuning.Current.FoodInterval-P0BGameplayTuning.Current.FoodTelegraph);
            for (int i = 0; i < _anchors.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _anchors.Length;
                _anchors[i] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (world.Radius * .55f) + Vector3.up * .12f;
            }
            _telegraph = ArenaVisuals.Line("高价值掉落预告", transform, new Color(1f, .72f, .16f), .12f);
            _telegraph.enabled = false;
            // One warning per round. Activation only swaps cached texture/position;
            // neither a countdown nor the next warning constructs/destroys objects.
            _foodCatalog=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
            _foodWarning=new GameObject("专属食物 · 1.5秒预告");_foodWarning.transform.SetParent(transform,false);
            _foodWarning.SetActive(false);
            _foodPaper=_foodWarning.AddComponent<PaperSceneProp>();_foodPaper.FaceCamera=true;_foodPaper.Width=_foodPaper.Height=1;
            if(_foodCatalog){_foodPaper.PaperMaterial=_foodCatalog.PaperMaterial;_foodPaper.QuadMesh=_foodCatalog.QuadMesh;}
            _foodPaper.ApplyPreview();
            _foodRing=ArenaVisuals.Line("开饭预告",_foodWarning.transform,new Color(.4f,1,.5f),.13f);
            ArenaVisuals.SetCircle(_foodRing,Vector3.zero,1);
        }
        public void Tick(float dt)
        {
            if (!isActiveAndEnabled || !_world.InCombat || !ArenaWorld.IsAuthoritative) return;
            TickChestnuts(dt);
            TickFood(dt);
            if (_pendingId != 0)
            {
                _pendingTimer -= dt;
                if (_pendingTimer <= 0)
                {
                    if (UnheldItemQuotaCount < _world.Map.max_ground_items && IsSpaced(_pendingPosition,_pendingId) && !HasHighValue(_pendingId))
                        ArenaFactory.CreateItem(_pendingId, _pendingPosition + Vector3.up * AllStarCombatTuning.Current.SupplyDropHeight);
                    _pendingId = 0; _telegraph.enabled = false;
                }
                return;
            }
            _timer -= dt*EffectiveSpawnMultiplier;
            if (_timer > 0 || UnheldItemQuotaCount >= _world.Map.max_ground_items) return;
            _timer = ConfigTables.Tuning.SpawnInterval;
            int start = Random.Range(0, _anchors.Length);
            for (int i = 0; i < _anchors.Length; i++)
            {
                var position = _anchors[(start + i) % _anchors.Length];
                var flat=Vector3.ClampMagnitude(new Vector3(position.x,0,position.z),_world.Radius*.65f);
                position=new Vector3(flat.x,position.y,flat.z);
                if (!IsSpaced(position)) continue;
                int id = SelectWeightedItem();
                if (HasHighValue(id)) continue;
                if (ConfigTables.Items[id].is_high_value)
                {
                    _pendingId = id; _pendingPosition = position; _pendingTimer = ConfigTables.Tuning.SpawnTelegraph;
                    ArenaVisuals.SetCircle(_telegraph, position, .85f); _telegraph.enabled = true;
                }
                else ArenaFactory.CreateItem(id, position + Vector3.up * AllStarCombatTuning.Current.SupplyDropHeight);
                return;
            }
        }
        private bool HasHighValue(int id)
        {
            if(id==2504&&ItemBattleWorldController.TntReserved())return true;
            if (!ConfigTables.Items[id].is_high_value) return false;
            foreach (var item in _world.Items) if (item && item.ItemConfigId == id) return true;
            return false;
        }
        internal void TickChestnuts(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||!_world||!_world.InCombat)return;var t=AllStarCombatTuning.Current;
            if(!_chestnutsSeeded)
            {
                _chestnutInitial-=dt;if(_chestnutInitial>0)return;_chestnutsSeeded=true;bool squirrel=false;
                foreach(var actor in _world.Animals)if(actor&&actor.AnimalConfigId==1003)squirrel=true;
                int count=squirrel?t.ChestnutInitialWithSquirrel:t.ChestnutInitialCount;
                for(int i=0;i<count&&ChestnutQuotaCount<t.ChestnutGroundCap;i++)SpawnChestnut(false);
                return;
            }
            _chestnutTimer-=dt;if(_chestnutTimer>0)return;_chestnutTimer=Mathf.Max(.1f,t.ChestnutSpawnInterval);
            int amount=Random.Range(Mathf.Max(1,t.ChestnutSpawnMin),Mathf.Max(t.ChestnutSpawnMin,t.ChestnutSpawnMax)+1);
            for(int i=0;i<amount&&ChestnutQuotaCount<t.ChestnutGroundCap;i++)SpawnChestnut(true);
        }
        private void SpawnChestnut(bool cluster)
        {
            var tuning=AllStarCombatTuning.Current;float radius=Mathf.Max(.5f,_world.Radius-1.4f);
            for(int attempt=0;attempt<16;attempt++)
            {
                var random=Random.insideUnitCircle*radius;var p=new Vector3(random.x,.22f,random.y);
                if(cluster&&Random.value<tuning.ChestnutClusterChance)
                {
                    // Reservoir sampling: every eligible pile has an equal chance,
                    // without an allocating candidate list or a first-item bias.
                    FoodItemBase seed=null;int seen=0;
                    foreach(var existing in _world.Items)if(existing is FoodItemBase nut&&nut.IsGroundChestnut&&Random.Range(0,++seen)==0)seed=nut;
                    if(seed){var offset=Random.insideUnitCircle*.85f;p=seed.transform.position+new Vector3(offset.x,0,offset.y);p.y=.22f;}
                }
                if(Vector3.ProjectOnPlane(p,Vector3.up).sqrMagnitude>radius*radius||Physics.CheckSphere(p+Vector3.up*.3f,.23f,(1<<0)|(1<<ArenaBoundaryComp.WallLayer),QueryTriggerInteraction.Ignore))continue;
                bool clear=true;foreach(var actor in _world.Animals)if(actor&&actor.IsAlive&&(Vector3.ProjectOnPlane(actor.transform.position-p,Vector3.up).sqrMagnitude<Mathf.Pow(actor.CollisionRadius+tuning.ChestnutPickupExtraRadius+.18f,2))){clear=false;break;}
                if(clear&&IsChestnutSpaced(p)){ArenaFactory.CreateItem(2205,p);return;}
            }
        }
        internal void ScanChestnutSlips()
        {
            if(!ArenaWorld.IsAuthoritative||!_world||!_world.InCombat)return;var t=AllStarCombatTuning.Current;float radius=t.ChestnutSlipRadius*t.ChestnutSlipRadius;
            foreach(var actor in _world.Animals)
            {
                if(!actor||actor.AnimalConfigId==1003||!actor.CanAct||actor.IsCarried||actor.Body.isKinematic||actor.IsRestingAtChair||actor.Movement.IsAbilityHopping||!actor.Movement.IsGrounded||Mathf.Abs(actor.Body.linearVelocity.y)>1||actor.HasStatus(EAnimalStatus.Slipping)||actor.HasStatus(EAnimalStatus.Thrown))continue;
                var velocity=Vector3.ProjectOnPlane(actor.Body.linearVelocity,Vector3.up);if(velocity.sqrMagnitude<=t.ChestnutSlipMinSpeed*t.ChestnutSlipMinSpeed)continue;
                int count=0;foreach(var item in _world.Items)if(item is FoodItemBase food&&food.CanTriggerChestnutSlip&&Vector3.ProjectOnPlane(food.transform.position-actor.transform.position,Vector3.up).sqrMagnitude<=radius)count++;
                if(count<Mathf.Max(1,t.ChestnutSlipCount)||!BananaPeelItem.ApplySlip(null,actor,velocity,_chestnutSlip,2205))continue;
                float scatter=t.ChestnutScatterRadius*t.ChestnutScatterRadius;
                foreach(var item in _world.Items)if(item is FoodItemBase food&&food.CanTriggerChestnutSlip&&Vector3.ProjectOnPlane(food.transform.position-actor.transform.position,Vector3.up).sqrMagnitude<=scatter)food.ScatterChestnut(actor.transform.position);
                AnimalEffects.Cue(actor,ComedyCueKinds.ChestnutSlip,"踩松果滑倒!",actor.AnimalConfigId==1001?actor.Movement.Profile.PandaBananaStunDuration:ConfigTables.Tuning.BananaSlipDuration);
            }
        }
        private void TickFood(float dt)
        {
            var t=P0BGameplayTuning.Current;
            if(_foodId!=0)
            {
                _foodPending-=dt;if(_foodPending>0)return;
                if(FoodQuotaCount<t.FoodGroundCap&&IsSpaced(_foodPosition,_foodId))ArenaFactory.CreateItem(_foodId,_foodPosition+Vector3.up*AllStarCombatTuning.Current.SupplyDropHeight);
                _foodId=0;_foodWarning.SetActive(false);_foodTimer=Mathf.Max(.1f,t.FoodInterval-t.FoodTelegraph);return;
            }
            _foodTimer-=dt*EffectiveSpawnMultiplier;if(_foodTimer>0||FoodQuotaCount>=t.FoodGroundCap)return;
            int start=Random.Range(0,_anchors.Length);
            for(int i=0;i<_anchors.Length;i++)
            {
                var flat=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(_anchors[(start+i)%_anchors.Length],Vector3.up),_world.Radius*.65f);
                var pos=flat+Vector3.up*.12f;if(!IsSpaced(pos))continue;
                _foodId=SelectWeightedItem(true);_foodPosition=pos;_foodPending=t.FoodTelegraph;
                _foodWarning.transform.position=pos+Vector3.up*1.1f;
                var entry=_foodCatalog?_foodCatalog.Find(_foodId):null;
                _foodPaper.DecorationTexture=entry?.Texture;
                _foodWarning.SetActive(true); // PaperSceneProp refreshes its existing standee on enable.
                _foodPaper.Standee.Renderer.enabled=entry?.Texture;
                ArenaVisuals.SetCircle(_foodRing,pos,1);return;
            }
            _foodTimer=1;
        }
        private int SelectWeightedItem(bool food=false)
        {
            var weights=food?_world.Map.food_spawn_weights:_world.Map.spawn_weights;
            int total = 0;
            foreach (var entry in weights)if(ItemBattleRules.Enabled||!ItemBattleRules.IsProp(entry.item_id)) total += entry.weight;
            int roll = Random.Range(0, total);
            foreach (var entry in weights)
            {
                if(!ItemBattleRules.Enabled&&ItemBattleRules.IsProp(entry.item_id))continue;
                roll -= entry.weight;
                if (roll < 0) return entry.item_id;
            }
            return weights[0].item_id;
        }
        private bool IsSpaced(Vector3 position,int completingId=0)
        {
            float distance = _world.Map.min_spawn_distance;
            foreach (var item in _world.Items)
                if (item && item.IsAvailable && Vector3.ProjectOnPlane(item.transform.position - position, Vector3.up).sqrMagnitude < (item.ItemConfigId==2205?AllStarCombatTuning.Current.ChestnutItemSpacing*AllStarCombatTuning.Current.ChestnutItemSpacing:distance*distance)) return false;
            if(_pendingId!=0&&_pendingId!=completingId&&Vector3.ProjectOnPlane(_pendingPosition-position,Vector3.up).sqrMagnitude<distance*distance)return false;
            if(_foodId!=0&&_foodId!=completingId&&Vector3.ProjectOnPlane(_foodPosition-position,Vector3.up).sqrMagnitude<distance*distance)return false;
            return true;
        }
        private bool IsChestnutSpaced(Vector3 position)
        {
            var t=AllStarCombatTuning.Current;
            foreach(var item in _world.Items)
            {
                if(!item||!item.IsAvailable)continue;
                float spacing=item.ItemConfigId==2205?t.ChestnutMinSpacing:t.ChestnutItemSpacing;
                if(Vector3.ProjectOnPlane(item.transform.position-position,Vector3.up).sqrMagnitude<spacing*spacing)return false;
            }
            if(_pendingId!=0&&Vector3.ProjectOnPlane(_pendingPosition-position,Vector3.up).sqrMagnitude<t.ChestnutItemSpacing*t.ChestnutItemSpacing)return false;
            if(_foodId!=0&&Vector3.ProjectOnPlane(_foodPosition-position,Vector3.up).sqrMagnitude<t.ChestnutItemSpacing*t.ChestnutItemSpacing)return false;
            return true;
        }
    }
}
