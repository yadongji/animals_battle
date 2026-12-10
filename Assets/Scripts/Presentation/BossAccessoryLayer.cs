using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    /// <summary>Cosmetic only; the host snapshots the irreversible per-round break state.</summary>
    [DefaultExecutionOrder(126)]public sealed class BossAccessoryLayer:MonoBehaviour
    {
        private AnimalEntity _owner;private LayeredPaperPartSet _set;private Vector2 _headSize;private PaperBillboardVisual _paper;
        private PaperStandeeRenderer _glasses,_cigar,_briefcase;private readonly PaperStandeeRenderer[] _shards=new PaperStandeeRenderer[6];
        private readonly Vector3[] _shardVelocity=new Vector3[6];private readonly LineRenderer[] _smoke=new LineRenderer[2];private readonly Vector3[][] _points={new Vector3[12],new Vector3[12]};
        private Quaternion _caseArmArtRotation=Quaternion.identity;private Transform _rigRoot,_fxRoot,_caseArm;private readonly PaperStandeeRenderer[] _notes=new PaperStandeeRenderer[8];private readonly Vector3[] _noteVelocity=new Vector3[8];private float _noteAge=1,_caseAngle,_caseVelocity;private bool _frozen,_frozenHideCase;public bool BriefcaseVisible=>_briefcase&&_briefcase.gameObject.activeSelf;public PaperStandeeRenderer Briefcase=>_briefcase;public int ActiveNoteCount=>_noteAge<.9f?8:0;
        private float _burst;private EFaceExpression _expression;private int _roundId=-1;private bool _breakFeedbackPlayed,_subscribed;
        [Min(.1f)]public float GlintInterval=4.5f,GlintDuration=.28f;
        private PaperStandeeRenderer _glint;private MaterialPropertyBlock _glintBlock;private float _glintTimer,_glintAge=10;
        private static readonly int SweepId=Shader.PropertyToID("_Sweep");
        public bool IsGlinting=>_glint&&_glint.Renderer.enabled;
        public byte State{get;private set;}=1;public bool ShowAccessories=true;public int BreakCount{get;private set;}
        public bool IsBroken=>State==2;
        private static PaperStandeeRenderer Quad(Transform parent,string name,Material material,Mesh mesh)
        {
            var node=parent.Find(name);if(!node){node=new GameObject(name).transform;node.SetParent(parent,false);}var paper=node.GetComponent<PaperStandeeRenderer>();if(!paper)paper=node.gameObject.AddComponent<PaperStandeeRenderer>();paper.PaperMaterial=material;paper.QuadMesh=mesh;return paper;
        }
        public void Configure(AnimalEntity owner,PaperBillboardVisual paper,LayeredPaperPartSet set,Vector2 headSize)
        {
            ConfigureInternal(owner,paper,set,headSize,null);
        }
        private void ConfigureInternal(AnimalEntity owner,PaperBillboardVisual paper,LayeredPaperPartSet set,Vector2 headSize,Transform frozenRig)
        {
            _owner=owner;_paper=paper;_set=set;_headSize=headSize;_frozen=frozenRig;_rigRoot=frozenRig?frozenRig:paper.LayeredRig.Root;
            var arm=_rigRoot.Find("ArmR");_caseArm=arm;var armArt=arm?arm.Find("Art"):null;_caseArmArtRotation=armArt?armArt.localRotation:Quaternion.identity;_briefcase=Quad(_rigRoot,"BossBriefcase",paper.PaperMaterial,paper.QuadMesh);_briefcase.Width=set.BriefcaseSize.x;_briefcase.Height=set.BriefcaseSize.y;_briefcase.EnsureGeometry();_briefcase.SetLightingCeiling(set.LightingCeiling);
            var fxParent=frozenRig?frozenRig:paper.transform;var fx=fxParent.Find("BossBreakComicPool");if(!fx){fx=new GameObject("BossBreakComicPool").transform;fx.SetParent(fxParent,false);}_fxRoot=fx;
            for(int i=0;i<8;i++){_notes[i]=Quad(_fxRoot,"BossFlyingPaper_"+i,PandaComicTextures.NotesMaterial,paper.QuadMesh);_notes[i].Width=.19f;_notes[i].Height=.13f;_notes[i].Texture=i%2==0?PandaComicTextures.Cash:PandaComicTextures.Paper;_notes[i].EnsureGeometry();_notes[i].Renderer.shadowCastingMode=ShadowCastingMode.Off;_notes[i].gameObject.SetActive(false);}
            _glasses=Quad(transform,"BossSunglasses",paper.PaperMaterial,paper.QuadMesh);_cigar=Quad(transform,"BossCigar",paper.PaperMaterial,paper.QuadMesh);
            _glasses.Width=set.SunglassesSize.x;_glasses.Height=set.SunglassesSize.y;_cigar.Width=set.CigarSize.x;_cigar.Height=set.CigarSize.y;_glasses.EnsureGeometry();_cigar.EnsureGeometry();_glasses.SetLightingCeiling(set.LightingCeiling);_cigar.SetLightingCeiling(set.LightingCeiling);_glasses.Renderer.shadowCastingMode=_cigar.Renderer.shadowCastingMode=ShadowCastingMode.Off;
            _glint=Quad(_glasses.transform,"IntactGlassesGlint",PandaComicTextures.GlintMaterial,paper.QuadMesh);_glint.Texture=set.BossSunglassesIntact;_glint.Width=_glasses.Width;_glint.Height=_glasses.Height;_glint.EnsureGeometry();_glint.Renderer.shadowCastingMode=ShadowCastingMode.Off;_glint.Renderer.receiveShadows=false;_glint.transform.localPosition=new Vector3(0,0,-.001f);_glintBlock??=new MaterialPropertyBlock();_glint.Renderer.enabled=false;
            var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");for(int i=0;i<6;i++){if(!_shards[i])_shards[i]=Quad(_fxRoot,"BossGlassShard_"+i,paper.PaperMaterial,paper.QuadMesh);var s=_shards[i];s.Width=.035f;s.Height=.05f;s.Texture=resources?resources.StarTexture:null;s.EnsureGeometry();s.Renderer.shadowCastingMode=ShadowCastingMode.Off;s.gameObject.SetActive(false);}
            for(int i=0;i<2;i++)if(!_smoke[i]){_smoke[i]=ArenaVisuals.Line("BossCigarSmoke",transform,new Color(.8f,.83f,.85f,.65f),.023f);_smoke[i].useWorldSpace=false;_smoke[i].positionCount=12;}
            BindOwner();TickPresentation(0,0);
        }
        private void BindOwner(){if(_owner&&_owner.EntityId>0&&_owner.BossAccessories!=this)_owner.BindBossAccessories(this);}
        private void OnEnable(){if(_subscribed)return;_subscribed=true;EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRound);}
        // Summary presentation can hide the source actor before the lethal hit feedback is published.
        // Retain discrete listeners until destruction so the final cosmetic transition is not lost.
        private void OnDestroy(){if(!_subscribed)return;_subscribed=false;EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRound);}
        private bool IsCurrentOwner()
        {
            if(!_owner)return false;if(!ArenaWorld.IsAuthoritative)return GameEntry.Instance&&GameEntry.Instance.Replicator&&GameEntry.Instance.Replicator.GetProxy(_owner.EntityId)==_owner;
            var world=ArenaWorld.Instance;if(!world)return false;foreach(var actor in world.Animals)if(actor.EntityId==_owner.EntityId)return actor==_owner;return false;
        }
        private void OnRound(WorldPresentationResetEvent e){if(!IsCurrentOwner()||e.RoundId==_roundId)return;_roundId=e.RoundId;ResetIntact();}
        private void OnCue(AnimalAbilityCue cue){if(!_owner||cue.EntityId!=_owner.EntityId||!IsCurrentOwner())return;if(cue.Kind==35)ResetIntact();else if(cue.Kind==36)Break(true);}
        private void OnHit(HitFeedbackEvent hit)
        {
            if(!_owner||hit.TargetId!=_owner.EntityId||!hit.HasImpact||!IsCurrentOwner())return;
            if(hit.Kind==EHitFeedbackKind.HeavyMelee||hit.Kind==EHitFeedbackKind.Weapon||hit.Kind==EHitFeedbackKind.WallSlam)Break(true);
        }
        public void ResetIntact(){State=1;_burst=0;_noteAge=1;_caseAngle=_caseVelocity=0;_breakFeedbackPlayed=false;_glintTimer=0;_glintAge=10;if(_glint)_glint.Renderer.enabled=false;Publish(false);}
        public void ApplyRemote(byte state){if(state==2&&State!=2)Break(false);else if(state==0)State=0;else if(State==0&&state==1)State=1;}
        private void Publish(bool feedback){if(_owner&&_owner.EntityId>0)EventBus.Instance.Publish(new BossAccessoryChangedEvent{EntityId=_owner.EntityId,State=State,PlayBreakFeedback=feedback,Position=transform.position});}
        private void Break(bool feedback)
        {
            // An unreliable snapshot may establish the broken pose before the reliable hit arrives.
            // Keep the once-per-round sound/shard feedback independent of that replicated pose.
            bool first=State!=2;if(!first&&(!feedback||_breakFeedbackPlayed))return;
            State=2;if(first)BreakCount++;if(feedback)_breakFeedbackPlayed=true;_burst=feedback?.35f:0;
            _fxRoot.position=_paper?_paper.transform.position:transform.position;_fxRoot.rotation=_paper?_paper.FacingRoot.rotation:Quaternion.identity;_noteAge=feedback?0:1;var noteOrigin=_fxRoot.InverseTransformPoint(_briefcase.transform.position+Vector3.up*.22f);
            for(int i=0;i<8;i++){_notes[i].transform.localPosition=noteOrigin;_notes[i].transform.localRotation=Quaternion.Euler(0,0,i*43);_noteVelocity[i]=new Vector3((i-3.5f)*.42f,1.6f+(i%3)*.3f,(i%2==0?-1:1)*.25f);}
            for(int i=0;i<6;i++){_shardVelocity[i]=new Vector3((i-2.5f)*.5f,.6f+(i%3)*.3f,0);if(_shards[i])_shards[i].transform.localPosition=_fxRoot.InverseTransformPoint(_glasses.transform.position);}
            Publish(feedback);
        }
        public void SetExpression(EFaceExpression expression)=>_expression=expression;
        public void SetFrozenHandsFree(){if(_frozen)_frozenHideCase=false;}
        public void TickPresentation(float dt,float clock)
        {
            if(!_set||!_glasses)return;BindOwner();bool visible=ShowAccessories&&_set.EnableBossAccessories&&State!=0;
            if(_glasses.gameObject.activeSelf!=visible)_glasses.gameObject.SetActive(visible);if(_cigar.gameObject.activeSelf!=visible)_cigar.gameObject.SetActive(visible);
            TickGlint(dt,visible);
            float flash=_paper?_paper.CurrentFlash:0;var tint=_paper?_paper.CurrentBodyTint:Color.white;var flashColour=_paper?_paper.HitFlashColor:Color.white;
            bool busy=!_frozen&&((_owner&&(_owner.HeldItem!=null||_owner.CarriedOpponent||_owner.IsCarried||(_owner.Panda&&_owner.Panda.IsRolling)))||(_owner&&_owner.ComedyProps&&_owner.ComedyProps.PawPose!=EPawPose.Idle)||(_paper&&_paper.SpaceVisualKind==23));
            bool showCase=visible&&!busy&&!_frozenHideCase;if(_briefcase.gameObject.activeSelf!=showCase)_briefcase.gameObject.SetActive(showCase);float target=_owner?Mathf.Sin(_paper?_paper.WalkPhase:clock)*Mathf.Clamp01(_owner.PresentationVelocity.magnitude/3)*9:Mathf.Sin(clock*2)*2;float step=Mathf.Min(.04f,dt);_caseVelocity+=(target-_caseAngle)*160*step-_caseVelocity*17*step;_caseAngle=Mathf.Clamp(_caseAngle+_caseVelocity*step,-20,20);var caseRotation=Quaternion.Euler(0,0,_caseAngle+(IsBroken?-11:0));var handle=new Vector3(0,_briefcase.Height*.90f,0);caseRotation=(_caseArm?_caseArm.localRotation*_caseArmArtRotation:Quaternion.identity)*caseRotation;_briefcase.transform.localScale=Vector3.one;_briefcase.transform.localPosition=(_caseArm?_rigRoot.InverseTransformPoint(_caseArm.position):Vector3.zero)+_set.BriefcaseOffset+handle-caseRotation*handle;_briefcase.transform.localRotation=caseRotation;_briefcase.SetAppearance(IsBroken?_set.BossBriefcaseBroken:_set.BossBriefcaseIntact,tint,flash,flashColour);
            if(visible){
                var uv=_set.SunglassesUV;float y=uv.y*_headSize.y-_glasses.Height*.5f-(IsBroken?.09f:0);
                // Head is at rig Z=-0.014; these are child-local depths (effective -0.022 / -0.023).
                _glasses.transform.localPosition=new Vector3((uv.x-.5f)*_headSize.x+(IsBroken?.035f:0),y,-.008f);_glasses.transform.localRotation=Quaternion.Euler(0,0,IsBroken?-18:0);
                _glasses.SetAppearance(IsBroken?_set.BossSunglassesBroken:_set.BossSunglassesIntact,tint,flash,flashColour);
                var cigarArt=IsBroken?_set.BossCigarBroken:_set.BossCigarIntact;
                // The intact PNG includes a tall hand-drawn smoke curl, and the broken PNG bends downward.
                // Preserve their aspect instead of squeezing all that artwork into a toothpick-height quad.
                float artHeight=cigarArt?Mathf.Max(_set.CigarSize.y,_set.CigarSize.x*cigarArt.height/cigarArt.width):_set.CigarSize.y;
                if(Mathf.Abs(_cigar.Height-artHeight)>.0001f){_cigar.Height=artHeight;_cigar.EnsureGeometry();_cigar.Renderer.shadowCastingMode=ShadowCastingMode.Off;}
                var cigarRotation=Quaternion.Euler(0,0,IsBroken?-28:10);var bite=new Vector3((.08f-.5f)*_cigar.Width,(IsBroken?.78f:.34f)*_cigar.Height,0);
                _cigar.transform.localPosition=new Vector3((_set.CigarUV.x-.5f)*_headSize.x,_set.CigarUV.y*_headSize.y,-.009f)-cigarRotation*bite;_cigar.transform.localRotation=cigarRotation;
                _cigar.SetAppearance(cigarArt,tint,flash,flashColour);}
            _burst=Mathf.Max(0,_burst-dt);for(int i=0;i<6;i++){var s=_shards[i];if(!s)continue;bool active=_burst>0&&visible;if(s.gameObject.activeSelf!=active)s.gameObject.SetActive(active);if(!active)continue;_shardVelocity[i]+=Vector3.down*2*dt;s.transform.localPosition+=_shardVelocity[i]*dt;s.transform.localRotation=Quaternion.Euler(0,0,clock*550+i*47);s.SetAppearance(s.Texture,new Color(.6f,.9f,1,_burst/.35f),0,Color.white);}
            _noteAge+=dt;for(int i=0;i<8;i++){var note=_notes[i];bool show=_noteAge<.9f&&visible;if(note.gameObject.activeSelf!=show)note.gameObject.SetActive(show);if(!show)continue;_noteVelocity[i]+=Vector3.down*(2.3f*dt);note.transform.localPosition+=_noteVelocity[i]*dt;note.transform.localRotation=Quaternion.Euler(Mathf.Sin((_noteAge+i)*8)*55,_noteAge*320+i*41,_noteAge*210+i*43);note.SetAppearance(note.Texture,new Color(1,1,1,Mathf.Clamp01((.9f-_noteAge)/.32f)),0,Color.white);}
            for(int i=0;i<2;i++){var line=_smoke[i];if(!line)continue;line.enabled=visible&&!IsBroken;if(!line.enabled)continue;var origin=transform.InverseTransformPoint(_cigar.transform.TransformPoint(new Vector3(_cigar.Width*.43f,_cigar.Height*.20f,-.002f)));for(int p=0;p<12;p++){float h=p/11f;_points[i][p]=origin+new Vector3(Mathf.Sin(h*7-clock*3+i)*.027f+.025f*i,h*.36f,-.01f);}_smoke[i].SetPositions(_points[i]);}
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime,ComedyLabController.PreviewTime);
        private void TickGlint(float dt,bool visible)
        {
            if(!_glint)return;
            if(!visible||IsBroken){_glint.Renderer.enabled=false;_glintTimer=0;_glintAge=10;return;}
            _glintTimer+=Mathf.Max(0,dt);_glintAge+=Mathf.Max(0,dt);
            if(_glintTimer>=Mathf.Max(.1f,GlintInterval))
            {
                _glintTimer=Mathf.Repeat(_glintTimer,Mathf.Max(.1f,GlintInterval));_glintAge=0;
                var audio=GameEntry.Instance?GameEntry.Instance.GetComponent<ArenaCombatAudio>():null;audio?.PlayPandaDetail(transform.position,false);
            }
            bool active=_glintAge<GlintDuration;_glint.Renderer.enabled=active;if(!active)return;
            float t=_glintAge/Mathf.Max(.01f,GlintDuration);_glint.SetAppearance(_glint.Texture,new Color(1,1,1,Mathf.Sin(t*Mathf.PI)*.85f),0,Color.white);
            _glint.Renderer.GetPropertyBlock(_glintBlock);_glintBlock.SetFloat(SweepId,Mathf.Lerp(-.18f,1.52f,t));_glint.Renderer.SetPropertyBlock(_glintBlock);
        }
        public void CreateFrozen(Transform parent)=>CreateFrozen(parent,State);
        public void CreateFrozen(Transform parent,byte state)
        {
            if(!_set||!_set.EnableBossAccessories||State==0)return;
            var layer=parent.gameObject.AddComponent<BossAccessoryLayer>();layer.State=state;layer.ShowAccessories=ShowAccessories;layer.ConfigureInternal(null,_paper,_set,_headSize,parent.parent);layer._frozenHideCase=!BriefcaseVisible;layer._expression=_expression;layer._paper=null;layer.TickPresentation(0,0);
        }
    }
}
