using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Presentation
{
    /// <summary>One warmed pool for paper effects and cached pools for optional prefab candidates. No per-frame allocations.</summary>
    public sealed class ComedyStatusVfxController:MonoBehaviour
    {
        public static ComedyStatusVfxController Instance{get;private set;}
        private sealed class Effect
        {
            public GameObject Root,PrefabKey;
            public Transform[] Pieces;
            public PaperStandeeRenderer[] Paper;
            public ParticleSystem[] Particles;
            public AnimalEntity Actor;
            public PaperBillboardVisual Visual;
            public EComedyVfxSlot Slot;
            public EVfxAttachPoint Anchor;
            public Vector3 Offset;
            public float Age,Duration,Scale,Strength;
            public int Variant;
            public bool Active,Loop;
            public bool WorldAnchored;public Transform WorldParent;
            public RainbowVomitVisual Rainbow;
        }
        private readonly List<Effect> _effects=new(96);
        private readonly HashSet<GameObject> _warmed=new();
        private ComedyVfxCatalog _catalog;private Camera _camera;
        private sealed class Mound{public GameObject Root;public PaperStandeeRenderer Paper;public float Remaining;}
        private readonly Mound[] _mounds=new Mound[8];private int _nextMound;
        public int MoundCount{get;private set;}
        public Vector3 LastMoundPoint{get;private set;}
        public int ActiveMoundCount{get{int n=0;foreach(var m in _mounds)if(m!=null&&m.Remaining>0)n++;return n;}}
        public int PlayCount{get;private set;}
        public EComedyVfxSlot LastSlot{get;private set;}
        public int ActiveCount{get{int n=0;for(int i=0;i<_effects.Count;i++)if(_effects[i].Active)n++;return n;}}
        private void Awake()
        {
            Instance=this;_catalog=ComedyVfxCatalog.Current;_camera=Camera.main;
            for(int i=0;i<32;i++)_effects.Add(CreatePaper(i));
            for(int i=0;i<_mounds.Length;i++)
            {
                var root=new GameObject("CatLitterMound_VisualOnly_"+i);root.transform.SetParent(transform,false);var paper=root.AddComponent<PaperStandeeRenderer>();paper.PaperMaterial=_catalog.PaperMaterial;paper.QuadMesh=_catalog.QuadMesh;paper.Texture=_catalog.CatLitterMoundTexture;paper.Width=1.15f;paper.Height=.6f;paper.EnsureGeometry();paper.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;paper.SetAppearance(paper.Texture,Color.white,0,Color.white);root.SetActive(false);_mounds[i]=new Mound{Root=root,Paper=paper};
            }
            for(int i=0;i<_catalog.Slots.Count;i++){var slot=_catalog.Slots[i];if(slot==null)continue;for(int j=0;j<slot.Candidates.Count;j++)WarmPrefab(slot.Candidates[j]?.CustomPrefab);}
        }
        private void OnEnable()
        {
            var b=EventBus.Instance;b.Subscribe<AnimalAbilityCue>(OnAbility);b.Subscribe<AnimalStatusEvent>(OnStatus);b.Subscribe<CardTriggeredEvent>(OnCard);
            b.Subscribe<HitFeedbackEvent>(OnHit);b.Subscribe<FoodMorphEvent>(OnMorph);b.Subscribe<WallBouncePresentationEvent>(OnBounce);b.Subscribe<WorldPresentationResetEvent>(OnReset);
        }
        private Effect CreatePaper(int index)
        {
            var root=new GameObject("ComedyPaperPool_"+index);root.transform.SetParent(transform,false);
            var e=new Effect{Root=root,Pieces=new Transform[4],Paper=new PaperStandeeRenderer[4]};
            for(int i=0;i<4;i++)
            {
                var node=new GameObject("PaperSymbol_"+i);node.transform.SetParent(root.transform,false);e.Pieces[i]=node.transform;
                var paper=node.AddComponent<PaperStandeeRenderer>();paper.PaperMaterial=_catalog.PaperMaterial;paper.QuadMesh=_catalog.QuadMesh;paper.Width=paper.Height=1;
                paper.EnsureGeometry();paper.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;paper.Renderer.receiveShadows=false;e.Paper[i]=paper;
            }
            var rainbow=new GameObject("SevenBandRainbowWaterfall");rainbow.transform.SetParent(root.transform,false);e.Rainbow=rainbow.AddComponent<RainbowVomitVisual>();e.Rainbow.Initialize(_catalog.RainbowMaterial);
            root.SetActive(false);return e;
        }
        public void WarmPrefab(GameObject prefab)
        {
            if(!prefab||!_warmed.Add(prefab))return;
            for(int i=0;i<5;i++)
            {
                var root=Instantiate(prefab,transform);root.name="ComedyPrefabPool_"+prefab.name;
                foreach(var c in root.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var body in root.GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.detectCollisions=false;}
                var particles=root.GetComponentsInChildren<ParticleSystem>(true);
                foreach(var p in particles){var main=p.main;main.stopAction=ParticleSystemStopAction.None;p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
                root.SetActive(false);_effects.Add(new Effect{Root=root,PrefabKey=prefab,Particles=particles});
            }
        }
        public void Play(AnimalEntity actor,EComedyVfxSlot slot,int candidateIndex=-1,float strength=1,bool loop=false)
        {
            if(!actor)return;
            if(slot==EComedyVfxSlot.DurianStinkCloud){PlayCount++;LastSlot=slot;SmellZone.CreatePreview(actor.VisualRig.VisualRoot.position,_catalog.Resolve(slot,candidateIndex)?.Duration??4,candidateIndex);return;}
            var actorVisual=actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();var skin=actorVisual?actorVisual.CurrentSkin:null;
            var candidate=candidateIndex<0&&skin?skin.FindOverride(slot):null;candidate??=_catalog.Resolve(slot,candidateIndex);if(candidate==null)return;
            if(slot==EComedyVfxSlot.SleepBubble&&actor.AnimalConfigId==1001&&actorVisual&&actorVisual.LayeredRig&&actorVisual.LayeredRig.IsActive&&actorVisual.LayeredRig.SleepBubble)
            {
                if(candidate.CustomPrefab)actorVisual.LayeredRig.SleepBubble.Suppress(candidate.Duration);
                else{PlayCount++;LastSlot=slot;if(!loop)actorVisual.LayeredRig.SleepBubble.Preview(candidate.Duration);return;}
            }
            WarmPrefab(candidate.CustomPrefab);
            // A repeated trigger refreshes one readable pulse rather than stacking four more symbols.
            for(int i=0;i<_effects.Count;i++)
            {
                var e=_effects[i];if(!e.Active||e.Actor!=actor||e.Slot!=slot)continue;
                if(loop&&e.Loop&&object.ReferenceEquals(e.PrefabKey,candidate.CustomPrefab)){e.Duration=Mathf.Max(.05f,candidate.Duration);return;}
                Release(e);
            }
            Effect chosen=null,oldest=null;
            for(int i=0;i<_effects.Count;i++)
            {
                var e=_effects[i];if(!e.Root||!object.ReferenceEquals(e.PrefabKey,candidate.CustomPrefab))continue;
                if(e.Active&&e.Actor==actor&&e.Slot==slot&&loop){e.Duration=Mathf.Max(.05f,candidate.Duration);return;}
                if(!e.Active){chosen=e;break;}if(oldest==null||e.Age>oldest.Age)oldest=e;
            }
            chosen??=oldest;if(chosen==null)return;
            chosen.Actor=actor;chosen.Visual=actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();chosen.Slot=slot;chosen.Anchor=candidate.AttachPoint;chosen.Offset=candidate.LocalOffset;chosen.Age=0;chosen.Duration=Mathf.Max(.05f,candidate.Duration);
            chosen.Scale=Mathf.Max(.05f,candidate.Scale);chosen.Strength=strength;chosen.Variant=candidateIndex<0?(_catalog.Find(slot)?.ActiveIndex??0):candidateIndex;
            chosen.Loop=loop;chosen.Active=true;chosen.Root.SetActive(true);
            if(chosen.Rainbow)chosen.Rainbow.SetVisible(slot==EComedyVfxSlot.StinkStun);
            if(chosen.Particles!=null)foreach(var p in chosen.Particles)if(p){p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);p.Play(true);}
            if(chosen.Paper!=null)
            {
                int tex=(int)slot*3+Mathf.Clamp(chosen.Variant,0,2);var texture=tex<_catalog.FallbackTextures.Length?_catalog.FallbackTextures[tex]:null;
                bool polished=slot==EComedyVfxSlot.BurpWave||slot==EComedyVfxSlot.StinkStun||slot==EComedyVfxSlot.CatHissSpike||slot==EComedyVfxSlot.DurianPullPop;
                for(int i=0;i<chosen.Paper.Length;i++){var paper=chosen.Paper[i];paper.PaperMaterial=polished&&_catalog.PolishPaperMaterial?_catalog.PolishPaperMaterial:_catalog.PaperMaterial;paper.Renderer.sharedMaterial=paper.PaperMaterial;paper.Texture=slot==EComedyVfxSlot.BurpWave&&i==3?_catalog.BurpBubblesTexture:slot==EComedyVfxSlot.StinkStun&&i<2?_catalog.StinkVomitTexture:texture;paper.SetAppearance(paper.Texture,Color.white,0,Color.white);}
                if(slot==EComedyVfxSlot.StinkStun){var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");for(int i=0;i<4;i++){var paper=chosen.Paper[i];paper.Texture=i<2?resources.StarTexture:_catalog.BurpBubblesTexture;paper.SetAppearance(paper.Texture,Color.white,0,Color.white);}}
            }
            var visual=actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
            if(visual&&slot!=EComedyVfxSlot.DurianPullPop)visual.PlayComedyPose(slot,chosen.Duration,candidate.PaperTint,candidate.PaperTintStrength);
            if(slot==EComedyVfxSlot.StinkStun&&actor.StudyStatus)actor.StudyStatus.QueueAfterRetch(chosen.Duration);
            PlayCount++;LastSlot=slot;Render(chosen);
        }
        private static Vector3 Anchor(Effect e)
        {
            var a=e.Actor;var rig=a.VisualRig;var paper=e.Visual;
            // Follow the presentation head/mouth even while the physical root is high above a flattened paper.
            Vector3 foot=paper&&paper.FacingRoot?paper.FacingRoot.position:rig.VisualRoot.position;
            float height=paper?paper.Height*a.GameplayScale:1.6f;
            if(paper&&paper.FlipRoot&&e.Anchor!=EVfxAttachPoint.Feet)
            {
                float fraction=e.Anchor==EVfxAttachPoint.Head?1:e.Anchor==EVfxAttachPoint.Mouth?.62f:e.Anchor==EVfxAttachPoint.Back?.4f:.48f;
                var local=new Vector3(0,paper.Height*fraction,e.Anchor==EVfxAttachPoint.Back?.15f:-.05f);
                return paper.FlipRoot.TransformPoint(local)+a.transform.TransformDirection(e.Offset);
            }
            Vector3 point=e.Anchor switch{EVfxAttachPoint.Head=>foot+Vector3.up*height,EVfxAttachPoint.Mouth=>foot+Vector3.up*(height*.62f)+a.transform.forward*.18f,
                EVfxAttachPoint.Feet=>foot,EVfxAttachPoint.Back=>foot+Vector3.up*height*.4f-a.transform.forward*.35f,_=>foot+Vector3.up*(height*.48f)};
            return point+a.transform.TransformDirection(e.Offset);
        }
        private void Render(Effect e)
        {
            if(!_camera||!e.Actor)return;
            float t=e.Age/e.Duration;if(e.Loop)t-=Mathf.Floor(t);
            float phase=e.Variant==2?Mathf.Floor(t*12)/12:t;
            e.Root.transform.position=Anchor(e);e.Root.transform.rotation=Quaternion.identity;e.Root.transform.localScale=Vector3.one*e.Scale;
            if(e.Paper==null)return;
            var rotation=_camera.transform.rotation;
            if(e.Rainbow&&e.Slot==EComedyVfxSlot.StinkStun)e.Rainbow.Tick(e.Visual?e.Visual.ComedyMouthPosition:e.Root.transform.position,e.Actor.VisualRig.VisualRoot.position.y,_camera,e.Age,e.Duration,e.Variant,e.Scale*e.Actor.GameplayScale);
            for(int i=0;i<4;i++)
            {
                bool show=e.Slot!=EComedyVfxSlot.SleepBubble||i==0;e.Pieces[i].gameObject.SetActive(show);if(!show)continue;
                e.Paper[i].Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;e.Paper[i].Renderer.receiveShadows=false;
                float delay=i*.16f,p=phase-delay;if(p<0)p+=1;
                Vector3 offset=new((i-1.5f)*.26f,0,0);float size=.65f,roll=0;
                switch(e.Slot)
                {
                    case EComedyVfxSlot.StinkStun:
                        e.Pieces[i].position=(e.Visual?e.Visual.ComedyMouthPosition:e.Root.transform.position)+_camera.transform.right*(.25f+p*(e.Variant==1?1.8f:1.3f))+Vector3.down*(p*p*.7f)+_camera.transform.up*(Mathf.Sin(p*9+i)*.16f)-_camera.transform.forward*.18f;
                        e.Pieces[i].rotation=rotation*Quaternion.Euler(0,0,p*180);e.Pieces[i].localScale=Vector3.one*(i<2?.15f:.18f)*(e.Variant==2?1.4f:1)*e.Scale;
                        e.Paper[i].SetAppearance(e.Paper[i].Texture,new Color(1,1,1,Mathf.Clamp01((1-t)*4)),0,Color.white);continue;
                    case EComedyVfxSlot.DurianPullPop:
                        e.Pieces[i].position=e.Root.transform.position+_camera.transform.right*((i-1.5f)*1.1f*t)+_camera.transform.up*(.06f+Mathf.Sin(t*Mathf.PI)*(.7f+i*.12f))-_camera.transform.forward*.6f;
                        e.Pieces[i].rotation=rotation*Quaternion.Euler(0,0,(i-1.5f)*t*70);e.Pieces[i].localScale=Vector3.one*.25f*(1-t*.7f);
                        e.Paper[i].SetAppearance(e.Paper[i].Texture,new Color(1,1,1,1-t),0,Color.white);continue;
                    case EComedyVfxSlot.SmellGoodHeal:offset+=new Vector3(Mathf.Sin(p*9+i)*.2f,p*.95f,0);size=.38f+Mathf.Sin(p*Mathf.PI)*.22f;roll=Mathf.Sin(p*10)*18;break;
                    case EComedyVfxSlot.FlattenSlam:offset=new Vector3(Mathf.Cos(i*1.57f)*t*1.2f,.12f,Mathf.Sin(i*1.57f)*t*1.2f);size=(.45f+t*.65f)*(1-.5f*t);break;
                    case EComedyVfxSlot.BurpWave:
                        float emerge=Mathf.SmoothStep(0,1,Mathf.Clamp01(e.Age/.12f));e.Pieces[i].position=(e.Visual?e.Visual.ComedyMouthPosition:e.Root.transform.position)+_camera.transform.right*((i<3?i-1:.35f)*(.18f+t*.6f))+Vector3.up*(.12f+emerge*.65f+t*.6f)-_camera.transform.forward*.12f;
                        e.Pieces[i].rotation=rotation*Quaternion.Euler(0,0,i<3?(i-1)*24:0);e.Pieces[i].localScale=(i<3?new Vector3(.85f+t*.35f,.3f,1):Vector3.one*.55f)*e.Scale;
                        e.Paper[i].SetAppearance(e.Paper[i].Texture,new Color(1,1,1,1-Mathf.SmoothStep(0,1,t)),0,Color.white);continue;
                    case EComedyVfxSlot.SleepBubble:offset=_camera.transform.right*.22f+Vector3.up*.05f;size=.28f+Mathf.Pow((1-Mathf.Cos(phase*Mathf.PI*2))*.5f,.65f)*.6f;break;
                    case EComedyVfxSlot.CatHissSpike:
                        if(e.Visual&&e.Visual.FlipRoot){e.Pieces[i].position=e.Visual.FlipRoot.TransformPoint(new Vector3(i<2?-.42f:.02f,i%2==0?.85f:1.12f,.05f));e.Pieces[i].rotation=e.Visual.FacingRoot.rotation*Quaternion.Euler(0,0,i<2?75:0);e.Pieces[i].localScale=new Vector3(i<2?.5f:.65f,.35f,1)*e.Scale;}continue;
                    case EComedyVfxSlot.WallBounceSpark:offset=new Vector3(Mathf.Cos(i*1.57f)*t*.9f,Mathf.Sin(i*1.57f)*t*.9f,0);size=(.55f+t*.45f)*e.Strength;roll=t*180+i*40;break;
                    case EComedyVfxSlot.IronStomachGlow:offset=new Vector3(Mathf.Cos(i*1.57f)*.55f,Mathf.Sin(i*1.57f)*.55f,0);size=.65f+Mathf.Sin(t*Mathf.PI)*.35f;roll=i*90;break;
                    case EComedyVfxSlot.CatBuryLitter:
                        float sand=Mathf.Repeat(e.Age*(e.Variant==1?10:14)+i*.25f,1);float side=(i%2==0?-1:1);
                        offset=-e.Actor.transform.forward*(.15f+sand*1.25f)+e.Actor.transform.right*side*(.2f+sand*.35f)+Vector3.up*(.08f+Mathf.Sin(sand*Mathf.PI)*.48f);
                        size=.18f+(1-sand)*.35f;roll=side*(sand*140);break;
                }
                var piece=e.Pieces[i];piece.position=e.Root.transform.position+offset*e.Scale;piece.rotation=rotation*Quaternion.Euler(0,0,roll);piece.localScale=Vector3.one*size;
                // Cutout ink thins by shrinking away; no per-frame material instances or strings.
            }
        }
        public void TickEffects(float dt)
        {
            if(!_camera)_camera=Camera.main;
            for(int i=0;i<_effects.Count;i++)
            {
                var e=_effects[i];if(!e.Active)continue;e.Age+=dt;
                if(e.WorldAnchored){if(!e.WorldParent||!e.WorldParent.gameObject.activeInHierarchy)Release(e);continue;}
                bool loopEnded=e.Loop&&e.Actor&&(e.Slot==EComedyVfxSlot.CatBuryLitter?!(e.Actor.Cat&&e.Actor.Cat.IsBurying):!e.Actor.HasStatus(EAnimalStatus.Sleep)&&!e.Actor.IsRestingAtChair);
                if(!e.Actor||!e.Root||!e.Actor.IsAlive||(!e.Loop&&e.Age>=e.Duration)||loopEnded)
                {Release(e);continue;}
                Render(e);
            }
            foreach(var mound in _mounds)
            {
                if(mound==null||mound.Remaining<=0)continue;mound.Remaining=Mathf.Max(0,mound.Remaining-dt);
                if(mound.Remaining<=0){mound.Root.SetActive(false);continue;}
                if(_camera){var toward=Vector3.ProjectOnPlane(_camera.transform.position-mound.Root.transform.position,Vector3.up);if(toward.sqrMagnitude>.001f)mound.Root.transform.rotation=Quaternion.LookRotation(-toward)*Quaternion.Euler(12,0,0);}
                mound.Root.transform.localScale=Vector3.one*Mathf.Clamp01(mound.Remaining/.25f);
            }
        }
        public void ShowMound(Vector3 point,float duration)
        {
            Mound chosen=null;foreach(var mound in _mounds)if(mound.Remaining>0&&(mound.Root.transform.position-point).sqrMagnitude<.25f){chosen=mound;break;}
            chosen??=_mounds[_nextMound++%_mounds.Length];chosen.Remaining=Mathf.Max(.1f,duration);point.y=.025f;chosen.Root.transform.position=point;chosen.Root.transform.localScale=Vector3.one;chosen.Root.SetActive(true);chosen.Paper.SetAppearance(_catalog.CatLitterMoundTexture,Color.white,0,Color.white);chosen.Paper.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;MoundCount++;LastMoundPoint=point;
        }
        private void StopBury(AnimalEntity actor)
        {
            foreach(var effect in _effects)if(effect.Active&&effect.Actor==actor&&effect.Slot==EComedyVfxSlot.CatBuryLitter)Release(effect);
            actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>()?.StopComedyPose(EComedyVfxSlot.CatBuryLitter);
        }
        private void LateUpdate()=>TickEffects(ComedyLabController.VisualDeltaTime);
        public GameObject RentWorldPrefab(GameObject prefab,Transform parent)
        {
            WarmPrefab(prefab);foreach(var e in _effects)if(!e.Active&&e.Root&&e.PrefabKey==prefab)
            {e.Active=true;e.WorldAnchored=true;e.WorldParent=parent;e.Root.transform.SetParent(parent,false);e.Root.SetActive(true);if(e.Particles!=null)foreach(var p in e.Particles)if(p)p.Play(true);return e.Root;}return null;
        }
        public void ReturnWorldPrefab(GameObject root){foreach(var e in _effects)if(e.Root==root){Release(e);return;}}
        private static void Release(Effect e){e.Active=false;if(e.Visual)e.Visual.StopComedyPose(e.Slot);if(e.Root){e.Root.SetActive(false);if(e.WorldAnchored&&Instance)e.Root.transform.SetParent(Instance.transform,false);}e.WorldAnchored=false;e.WorldParent=null;if(e.Particles!=null)foreach(var p in e.Particles)if(p)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);e.Actor=null;e.Visual=null;}
        public void Clear(){for(int i=0;i<_effects.Count;i++)Release(_effects[i]);foreach(var m in _mounds)if(m!=null){m.Remaining=0;m.Root.SetActive(false);}if(ArenaWorld.Instance)foreach(var actor in ArenaWorld.Instance.Animals){if(!actor||!actor.VisualRig||!actor.VisualRig.VisualRoot)continue;var visual=actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>(true);if(visual&&visual.LayeredRig&&visual.LayeredRig.SleepBubble)visual.LayeredRig.SleepBubble.ClearPreview();}}
        private void OnReset(WorldPresentationResetEvent e)=>Clear();
        private void OnStatus(AnimalStatusEvent e){if(e.Status==EAnimalStatus.Sleep)Play(ArenaWorldApi.GetActor(e.EntityId),EComedyVfxSlot.SleepBubble,-1,1,true);}
        private void OnMorph(FoodMorphEvent e){/* Body deformation stays in PaperBillboardVisual; no duplicate burst. */}
        private void OnHit(HitFeedbackEvent e){if(e.Kind==EHitFeedbackKind.Weapon&&e.HasImpact)Play(ArenaWorldApi.GetActor(e.TargetId),EComedyVfxSlot.FlattenSlam);}
        private void OnBounce(WallBouncePresentationEvent e)=>Play(ArenaWorldApi.GetActor(e.EntityId),EComedyVfxSlot.WallBounceSpark,-1,Mathf.Min(1.8f,1+(e.Count-1)*.22f));
        private void OnCard(CardTriggeredEvent e){if(e.CardId==3009&&!e.TextOnly)Play(ArenaWorldApi.GetActor(e.EntityId),EComedyVfxSlot.IronStomachGlow);}
        private void OnAbility(AnimalAbilityCue e)
        {
            var actor=ArenaWorldApi.GetActor(e.EntityId);if(!actor)return;
            if(e.Kind==1&&!actor.HasStatus(EAnimalStatus.Sleep))Play(actor,EComedyVfxSlot.SmellGoodHeal);
            else if(e.Kind==3)Play(actor,EComedyVfxSlot.StinkStun);
            else if(e.Kind==2)Play(actor,EComedyVfxSlot.CatHissSpike);
            else if(e.Kind==6)Play(actor,EComedyVfxSlot.SleepBubble,-1,1,true);
            else if(e.Kind==10)Play(actor,EComedyVfxSlot.BurpWave);
            else if(e.Kind==16)Play(actor,EComedyVfxSlot.CatBuryLitter,-1,1,true);
            else if(e.Kind==17)StopBury(actor);
            else if(e.Kind==18){StopBury(actor);ShowMound(e.Position,e.Duration);}
            else if(e.Kind==27)Play(actor,EComedyVfxSlot.DurianPullPop);
        }
        private void OnDisable()
        {
            var b=EventBus.Instance;b.Unsubscribe<AnimalAbilityCue>(OnAbility);b.Unsubscribe<AnimalStatusEvent>(OnStatus);b.Unsubscribe<CardTriggeredEvent>(OnCard);
            b.Unsubscribe<HitFeedbackEvent>(OnHit);b.Unsubscribe<FoodMorphEvent>(OnMorph);b.Unsubscribe<WallBouncePresentationEvent>(OnBounce);b.Unsubscribe<WorldPresentationResetEvent>(OnReset);Clear();
            if(Instance==this)Instance=null;
        }
    }
}
