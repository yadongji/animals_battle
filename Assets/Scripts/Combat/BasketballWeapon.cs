using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Config.Gen;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.Combat
{
    /// <summary>
    /// 1005 篮球鸡哥专属武器：卡通粗描边篮球。
    /// 左键转发至共享冷却的远程投篮；右键保留3连弹跳投掷，且不会损坏。
    /// </summary>
    [DefaultExecutionOrder(115)]public sealed class BasketballWeapon : ThrowableItemBase, IWeaponItem
    {
        public const int BasketballConfigId = 2005;
        public int CurrentDurability => 999;
        public int MaxDurability => 999;
        public void AddBonusDurability(int extra) { }
        public override void OnPickedUp(AnimalEntity holder)
        {if(!holder||holder.AnimalConfigId!=1005)return;base.OnPickedUp(holder);}
        public AnimalEntity SignatureOwner { get; private set; }
        internal bool PooledSignature;private float _flightAge;
        internal void ParkSignature()
        {
            if(!PooledSignature)return;
            if(Holder&&ReferenceEquals(Holder.HeldItem,this))Holder.ReleaseHeldItem();
            OnDropped(transform.position);Body.linearVelocity=Body.angularVelocity=Vector3.zero;Body.isKinematic=true;
            var collider=GetComponent<Collider>();if(collider)collider.enabled=false;
            ArenaWorld.Instance?.UnregisterItem(this);gameObject.SetActive(false);_flightAge=0;
        }

        private int _bouncesLeft;
        private float _lastBounceTime = -10f;
        private readonly float[] _hitAgain=new float[6];private bool _remoteHeld;
        public byte BouncesRemaining=>(byte)Mathf.Max(0,_bouncesLeft);
        public void ApplyRemoteMotion(bool held,bool flying,byte bounces){_remoteHeld=held;_bouncesLeft=bounces;IsFlying=flying;}
        private Transform _ballMesh;
        private int _dribbleBeat;private bool _wasDribbling;
        internal bool IsDribbling{get;private set;}
        internal int DribbleBounces{get;private set;}
        internal Transform BallVisual=>_ballMesh;
        internal Vector3 PalmPosition=>_ballMesh?_ballMesh.position+Vector3.up*.22f:transform.position;
        internal static Vector3 WaistPosition(AnimalEntity owner)
        {
            var t=AllStarCombatTuning.Current;var rig=owner.VisualRig;var paper=rig?rig.PaperVisual:null;
            var right=Vector3.ProjectOnPlane(paper&&paper.FlipRoot?paper.FlipRoot.right:owner.transform.right,Vector3.up).normalized;
            var forward=Vector3.ProjectOnPlane(paper&&paper.FacingRoot?-paper.FacingRoot.forward:owner.transform.forward,Vector3.up).normalized;
            float size=rig?rig.TotalVisualScale:1;
            return owner.transform.position-Vector3.up*owner.StandingHeight+(right*t.BallWaistRight+forward*t.BallWaistForward+Vector3.up*t.BallWaistHeight)*size;
        }
        private static double PresentationClock
        {
            get
            {
#if ENABLE_MIRROR
                if(Mirror.NetworkServer.active||Mirror.NetworkClient.active)return Mirror.NetworkTime.time;
#endif
                return Time.unscaledTimeAsDouble;
            }
        }
        private static Texture2D _sharedTexture;
        private static Material _sharedMaterial;

        public static BasketballWeapon Create(AnimalEntity owner, Vector3 position)
        {
            var go = new GameObject("RoosterBasketball_" + (owner ? owner.EntityId : 0));
            ArenaSceneLayers.StampInteractable(go);
            go.transform.position = position;
            if(ArenaWorld.Instance&&ArenaWorld.Instance.InteractableGroup)go.transform.SetParent(ArenaWorld.Instance.InteractableGroup);
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.27f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.55f;
            rb.linearDamping = 0.35f;
            rb.angularDamping = 0.6f;

            var ball = go.AddComponent<BasketballWeapon>();
            ball.SignatureOwner = owner;
            ball.BuildVisual();
            ball.ConfigureBasketball();
            return ball;
        }

        private void BuildVisual()
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "BasketballVisual";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * 0.54f;
            var sphereCol = sphere.GetComponent<Collider>();
            if (sphereCol) { sphereCol.enabled=false;Destroy(sphereCol); }

            var renderer = sphere.GetComponent<Renderer>();
            if (renderer)
            {
                renderer.sharedMaterial = GetBasketballMaterial();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            _ballMesh = sphere.transform;
        }

        internal static Material GetBasketballMaterial()
        {
            if (_sharedMaterial) return _sharedMaterial;
            if (!_sharedTexture)
            {
                const int w = 256, h = 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "LambStyleBasketballTex", wrapMode = TextureWrapMode.Repeat };
                var orange = new Color32(244, 128, 36, 255);
                var highlight = new Color32(252, 162, 74, 255);
                var ink = new Color32(20, 18, 22, 255);
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float lat = (v - 0.5f) * Mathf.PI;
                    for (int x = 0; x < w; x++)
                    {
                        float u = x / (float)w;
                        float lon = u * Mathf.PI * 2f;
                        // Bold Cult-of-the-Lamb style black basketball ribs
                        bool equator = Mathf.Abs(lat) < 0.085f;
                        bool meridian = Mathf.Abs(Mathf.Sin(lon)) < 0.085f;
                        float ribWave = Mathf.Cos(lon) * 0.62f;
                        bool sideRib = Mathf.Abs(Mathf.Abs(lat) - Mathf.Abs(ribWave) - 0.18f) < 0.075f && Mathf.Abs(Mathf.Cos(lon)) > 0.25f;
                        px[y * w + x] = (equator || meridian || sideRib) ? ink : (v > 0.62f ? highlight : orange);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                _sharedTexture = tex;
            }
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _sharedMaterial = new Material(shader) { name = "LambStyleBasketballMat", mainTexture = _sharedTexture };
            if (_sharedMaterial.HasProperty("_BaseMap")) _sharedMaterial.SetTexture("_BaseMap", _sharedTexture);
            if (_sharedMaterial.HasProperty("_Smoothness")) _sharedMaterial.SetFloat("_Smoothness", 0.25f);
            return _sharedMaterial;
        }

        private void ConfigureBasketball()
        {
            if (!ConfigTables.Items.ContainsKey(BasketballConfigId))
            {
                ConfigTables.Items[BasketballConfigId] = new ItemConfig
                {
                    id = BasketballConfigId,
                    display_name = "鸡哥篮球",
                    base_damage = 14f,
                    knockback_force = 12.5f,
                    stamina_throw_cost = 1,
                    durability = 999,
                    code = "rooster_basketball",
                    tags = System.Array.Empty<ArenaAnimals.Config.Gen.EDamageTag>()
                };
            }
            Configure(BasketballConfigId);
            Body.mass = 0.55f;
        }

        public bool TryMeleeAttack(AnimalEntity wielder)
        {
            if (!ArenaWorld.IsAuthoritative||!wielder||wielder.AnimalConfigId!=1005) return false;
            return wielder.Seagull&&wielder.Attack.TryAttack();
        }

        public bool TryBlock(AnimalEntity wielder, DamageContext incoming)
        {
            if (!wielder || !wielder.Attack.IsBlocking) return false;
            var direction = -Vector3.ProjectOnPlane(incoming.KnockbackDirection, Vector3.up);
            if (direction.sqrMagnitude < 0.001f || Vector3.Angle(wielder.transform.forward, direction) > ConfigTables.Tuning.BlockHalfAngle) return false;
            AnimalEffects.Cue(wielder, 46, "护球挡住!", 0.35f);
            return true;
        }

        public override void OnThrown(AnimalEntity thrower, Vector3 velocity)
        {
            _flightAge=0;
            base.OnThrown(thrower, velocity);
            _bouncesLeft = AllStarCombatTuning.Current.BallBounces;System.Array.Clear(_hitAgain,0,_hitAgain.Length);
            if (thrower) AnimalEffects.Cue(thrower, 46, "三分砸头!", 0.4f);
        }

        protected override void Update()
        {
            if(PooledSignature&&ArenaWorld.IsAuthoritative&&!IsHeld)
            {
                _flightAge+=Time.deltaTime;
                if(!SignatureOwner||!SignatureOwner.IsAlive||transform.position.y<-.8f||_flightAge>AllStarCombatTuning.Current.BallSignatureFlightLife){ParkSignature();return;}
            }
            base.Update();
        }
        private void LateUpdate()=>TickHeldPresentation(Time.unscaledDeltaTime,PresentationClock);
        internal void TickHeldPresentation(float dt,double clock)
        {
            if(!_ballMesh)return;
            var owner=Holder;
            bool casting=owner&&owner.Seagull&&owner.Seagull.IsCasting;_ballMesh.gameObject.SetActive(!casting);if(casting)return;
            if(!(IsHeld||_remoteHeld)||!owner||owner.AnimalConfigId!=1005||owner.CarriedOpponent)
            {IsDribbling=_wasDribbling=false;_ballMesh.localPosition=Vector3.zero;_ballMesh.localScale=Vector3.one*.54f;return;}
            var tuning=AllStarCombatTuning.Current;float size=owner.VisualRig?owner.VisualRig.TotalVisualScale:1;
            var p=WaistPosition(owner);transform.position=p;transform.rotation=Quaternion.identity;
            var velocity=owner.PresentationVelocity;IsDribbling=owner.IsAlive&&!owner.IsCarried&&!owner.IsRestingAtChair&&velocity.x*velocity.x+velocity.z*velocity.z>tuning.BallDribbleSpeedThreshold*tuning.BallDribbleSpeedThreshold;
            double phase=clock*Mathf.Max(.1f,tuning.BallDribbleFrequency)+owner.EntityId*.17;int beat=(int)System.Math.Floor(phase);float u=(float)(phase-System.Math.Floor(phase));
            float squash=IsDribbling?1-Mathf.SmoothStep(0,1,Mathf.Clamp01(u/.18f)):0;
            float low=tuning.BallDribbleGroundHeight*(1-squash*.18f);
            float height=IsDribbling?Mathf.Lerp(low,Mathf.Max(low+.1f,tuning.BallDribbleHandHeight*size),Mathf.Sin(u*Mathf.PI)):tuning.BallWaistHeight*size+Mathf.Sin((float)(clock%100)*2.5f)*.006f;
            _ballMesh.localPosition=Vector3.up*(height-tuning.BallWaistHeight*size);
            _ballMesh.localScale=new Vector3(1+squash*.12f,1-squash*.18f,1+squash*.12f)*.54f;
            if(IsDribbling)_ballMesh.Rotate(Vector3.right,250*dt,Space.Self);
            if(IsDribbling&&_wasDribbling&&beat!=_dribbleBeat){DribbleBounces++;ArenaAnimals.Presentation.ArenaCombatAudio.Current?.PlayBasketballDribble(_ballMesh.position);}
            _dribbleBeat=beat;_wasDribbling=IsDribbling;
        }

        public override void OnHitEntity(AnimalEntity target, Vector3 point)
        {
            if(!ArenaWorld.IsAuthoritative||!target||!target.IsAlive)return;
            var tuning=AllStarCombatTuning.Current;Context.Reset(Thrower, target, ItemConfigId, tuning.BallHeadDamage, EDamageTag.Physical,
                target.transform.position - transform.position, tuning.BallHeadForce);
            Context.StatusToApply = EAnimalStatus.Stun;
            Context.StatusDuration = 0.35f;
            Context.FeedbackKind = EHitFeedbackKind.Weapon;
            Context.HitPoint = point;
            Context.ChargeTier = ChargeTier;
            Context.ChargePowerMultiplier = ChargePowerMultiplier;
            DamagePipeline.Resolve(Context);

            // Rebound comically upward off the victim's head!
            if (Body && !Body.isKinematic)
            {
                var away = Vector3.ProjectOnPlane(transform.position - target.transform.position, Vector3.up);
                if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                Body.linearVelocity = away.normalized * 6.5f + Vector3.up * tuning.BallHeadLift;
            }
            ConsumeBounce();
            EventBus.Instance.Publish(new AnimalAbilityCue { EntityId = Thrower ? Thrower.EntityId : 0, Kind = 46, Position = point, Duration = 0.25f });
        }

        protected override void OnCollisionEnter(Collision collision)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat || IsHeld) return;

            var hitAnimal = collision.gameObject.GetComponentInParent<AnimalEntity>();
            if (hitAnimal)
            {
                int id=hitAnimal.EntityId;if(IsFlying&&id>0&&id<_hitAgain.Length&&Time.time>=_hitAgain[id]&&!IsOwnerImmune(hitAnimal)){
                    _hitAgain[id]=Time.time+.18f;OnHitEntity(hitAnimal,collision.GetContact(0).point);
                }
                return;
            }

            if(collision.collider.CompareTag(ArenaBoundaryComp.WallTag))return;

            // Lively 3-hop cartoon basketball bounce off the arena floor!
            if (IsFlying && _bouncesLeft > 0 && Time.time - _lastBounceTime > 0.08f)
            {
                var contact = collision.GetContact(0);
                if (contact.normal.y > 0.5f)
                {
                    BounceOnFloor(contact.point);
                    return;
                }
            }

            base.OnCollisionEnter(collision);
        }
        private void ConsumeBounce(){_bouncesLeft=Mathf.Max(0,_bouncesLeft-1);if(_bouncesLeft==0)IsFlying=false;}
        public void BounceOnFloor(Vector3 point)
        {
            if(!ArenaWorld.IsAuthoritative||!IsFlying||_bouncesLeft<=0||Body.isKinematic)return;
            _lastBounceTime=Time.time;var velocity=Body.linearVelocity;Body.linearVelocity=new Vector3(velocity.x,0,velocity.z)*.86f+Vector3.up*AllStarCombatTuning.Current.BallBounceLift;ConsumeBounce();
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=Thrower?Thrower.EntityId:0,Kind=46,Position=point,Duration=.2f});
        }
    }
}
