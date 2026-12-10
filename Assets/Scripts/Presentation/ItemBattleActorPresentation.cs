using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(140)]public sealed class ItemBattleActorPresentation:MonoBehaviour
    {
        private AnimalEntity _owner;
        private readonly LineRenderer[] _smoke=new LineRenderer[3];
        private readonly LineRenderer[] _glueStrands=new LineRenderer[4];
        private readonly Vector3[] _glueAnchors=new Vector3[4];
        private readonly bool[] _glueAnchorInit=new bool[4];
        private readonly LineRenderer[] _wetDrops=new LineRenderer[4];
        private LineRenderer _electric,_electric2,_fur,_launchFlame;
        private Camera _camera;private PaperStandeeRenderer _rocketHarness;
        private Transform _xrayQuad;private Renderer _xrayRenderer;private MaterialPropertyBlock _xrayBlock;
        private static Material _xrayMaterial;private static Texture2D _xrayTex;private static int _xrayRefs;
        private static readonly int XrayColorId=Shader.PropertyToID("_Color");
        private float _wetCueUntil;
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;_camera=Camera.main;_xrayRefs++;_xrayBlock=new MaterialPropertyBlock();
            if(!_xrayTex)_xrayTex=Resources.Load<Texture2D>("VFX/VFX_CartoonSkeletonXRay");
            if(!_xrayMaterial)
            {
                var sh=Shader.Find("Sprites/Default");if(!sh)sh=Shader.Find("Unlit/Transparent");
                _xrayMaterial=new Material(sh){name="Shared_CartoonSkeletonXRay",renderQueue=3140};
                if(_xrayTex)_xrayMaterial.mainTexture=_xrayTex;
            }
            for(int i=0;i<3;i++){_smoke[i]=ArenaVisuals.Line("CharredSmoke_"+i,transform,new Color(.12f,.11f,.10f,.82f),.075f);_smoke[i].loop=true;}
            _electric=ArenaVisuals.Line("TaserBlueYellowArc",transform,new Color(.35f,.90f,1f),.12f);_electric.positionCount=17;
            _electric2=ArenaVisuals.Line("TaserZeusCageArc",transform,Color.white,.085f);_electric2.positionCount=13;_electric2.enabled=false;
            // 《猫和老鼠》式触电 X 光白骨架高频闪现立牌（预热复用，0 GC）
            var xrayGo=GameObject.CreatePrimitive(PrimitiveType.Quad);xrayGo.name="XRaySkeletonFlashVfx";xrayGo.transform.SetParent(transform,false);
            var xCol=xrayGo.GetComponent<Collider>();if(xCol){xCol.enabled=false;if(Application.isPlaying)Destroy(xCol);else DestroyImmediate(xCol);}
            _xrayQuad=xrayGo.transform;_xrayRenderer=xrayGo.GetComponent<Renderer>();
            _xrayRenderer.sharedMaterial=_xrayMaterial;_xrayRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;_xrayRenderer.receiveShadows=false;
            _xrayQuad.gameObject.SetActive(false);
            // 4 根真实弹性胶水拉丝（从双脚粘连到地面足印，走动时拉长下垂、拉断再重粘！）
            for(int i=0;i<4;i++)
            {
                _glueStrands[i]=ArenaVisuals.Line("ClearGlueFootStrand_"+i,transform,new Color(.88f,.97f,1f,.82f),.038f);
                _glueStrands[i].positionCount=9;_glueStrands[i].startWidth=.048f;_glueStrands[i].endWidth=.024f;_glueStrands[i].enabled=false;
            }
            // 4 颗湿润水滴下坠表现（水枪/水渍挂湿润 Debuff 时全身滴水！）
            for(int i=0;i<4;i++)
            {
                _wetDrops[i]=ArenaVisuals.Line("WetWaterDroplet_"+i,transform,new Color(.24f,.78f,1f,.88f),.042f);
                _wetDrops[i].positionCount=4;_wetDrops[i].startWidth=.018f;_wetDrops[i].endWidth=.048f;_wetDrops[i].enabled=false;
            }
            _fur=ArenaVisuals.Line("FrizzedBlackZigzag",transform,Color.black,.045f);_fur.positionCount=33;
            var rocket=new GameObject("BoundRocketPaper");rocket.transform.SetParent(transform,false);rocket.SetActive(false);_rocketHarness=rocket.AddComponent<PaperStandeeRenderer>();var catalog=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");if(catalog){_rocketHarness.PaperMaterial=catalog.PaperMaterial;_rocketHarness.QuadMesh=catalog.QuadMesh;_rocketHarness.Texture=catalog.Find(2503)?.Texture;}_rocketHarness.Width=.65f;_rocketHarness.Height=1.4f;_rocketHarness.EnsureGeometry();_rocketHarness.SetAppearance(_rocketHarness.Texture,Color.white,0,Color.white);
            _launchFlame=ArenaVisuals.Line("RocketLiftFlame",transform,new Color(1,.52f,.08f),.16f);_launchFlame.positionCount=9;
            foreach(var t in GetComponentsInChildren<Transform>(true))if(t!=transform)ArenaSceneLayers.StampInteractable(t.gameObject);
            EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbilityCue);
        }
        private void OnAbilityCue(AnimalAbilityCue cue)
        {
            if(_owner&&cue.EntityId==_owner.EntityId&&cue.Kind==116)
                _wetCueUntil=Mathf.Max(_wetCueUntil,Time.unscaledTime+Mathf.Max(.5f,cue.Duration));
        }
        public void TickPresentation(float now)
        {
            if(!_owner||!_owner.ActiveProp)return;
            if(!_owner.isActiveAndEnabled)
            {
                for(int i=0;i<3;i++)_smoke[i].enabled=false;
                for(int i=0;i<4;i++){_glueStrands[i].enabled=false;_wetDrops[i].enabled=false;_glueAnchorInit[i]=false;}
                _electric.enabled=_fur.enabled=_launchFlame.enabled=false;if(_electric2)_electric2.enabled=false;if(_xrayQuad)_xrayQuad.gameObject.SetActive(false);_rocketHarness.gameObject.SetActive(false);return;
            }
            var state=_owner.ActiveProp;var paper=_owner.VisualRig.PaperVisual;
            var head=paper?paper.ComedyHeadPosition:_owner.VisualRig.HeadAnchor.position;var right=_camera?_camera.transform.right:Vector3.right;
            _rocketHarness.gameObject.SetActive(state.IsRocketRiding);_launchFlame.enabled=state.IsRocketRiding;
            if(state.IsRocketRiding){_rocketHarness.transform.position=_owner.transform.position-right*.22f-Vector3.up*.5f;if(_camera)_rocketHarness.transform.rotation=_camera.transform.rotation*Quaternion.Euler(0,0,Mathf.Sin(now*18)*12);for(int j=0;j<9;j++)_launchFlame.SetPosition(j,_owner.transform.position-Vector3.up*(.5f+j*.08f)+right*Mathf.Sin(now*80+j)*.07f);}
            _fur.enabled=state.FrizzedRemaining>0;if(_fur.enabled)for(int j=0;j<33;j++){float a=j*Mathf.PI/16,r=j%2==0?.34f:.44f;_fur.SetPosition(j,head-Vector3.up*.32f+right*(Mathf.Sin(a)*r)+Vector3.up*(Mathf.Cos(a)*r));}
            // ===== 电完后经典喜剧「口吐黑烟圈」：从嘴巴一圈一圈飘出扩大淡出的卡通 O 形黑烟圈！ =====
            bool puffSmoke=state.CharredRemaining>0&&state.TaserRemaining<=0;
            Vector3 mouth=paper?paper.ComedyMouthPosition:(head-Vector3.up*.35f);
            Vector3 fwd=_owner.transform.forward;
            Vector3 camUp=_camera?_camera.transform.up:Vector3.up;
            for(int i=0;i<3;i++)
            {
                var line=_smoke[i];line.enabled=puffSmoke;if(!puffSmoke)continue;
                line.positionCount=17;
                float cycle=Mathf.Repeat(now*.72f+i*.333f,1f);
                float fade=Mathf.Clamp01(1f-cycle)*Mathf.Clamp01(cycle*6f);
                float ringR=Mathf.Lerp(.055f,.24f,cycle);
                line.startWidth=line.endWidth=Mathf.Lerp(.078f,.028f,cycle);
                var ringCol=new Color(.10f,.09f,.09f,.86f*fade);
                line.startColor=line.endColor=ringCol;
                Vector3 ringCenter=mouth+fwd*(.16f+cycle*.58f)+Vector3.up*(.04f+cycle*1.12f)+right*(Mathf.Sin(now*4.2f+i*2.1f+cycle*4f)*.12f);
                for(int j=0;j<17;j++)
                {
                    float a=j*Mathf.PI/8f;
                    line.SetPosition(j,ringCenter+right*(Mathf.Cos(a)*ringR)+camUp*(Mathf.Sin(a)*ringR*.72f));
                }
            }
            // ===== 《猫和老鼠》黑白剪影 + 卡通 X 光白骨架 22Hz 高频闪烁 + 宙斯级狂暴雷电环身！ =====
            bool shocked=state.TaserRemaining>0;
            _electric.enabled=shocked;
            if(_electric2)_electric2.enabled=shocked;
            if(_xrayQuad)
            {
                bool bonePhase=shocked&&_xrayTex&&(((int)(now*22f)&1)==0);
                _xrayQuad.gameObject.SetActive(bonePhase);
                if(bonePhase)
                {
                    Vector3 camBack=_camera?-_camera.transform.forward:Vector3.back;
                    float bodyH=(paper?paper.Height:1.45f)*_owner.VisualRig.TotalVisualScale;
                    Vector3 center=new Vector3(_owner.transform.position.x,Mathf.Max(.15f,_owner.transform.position.y-_owner.StandingHeight+bodyH*.52f),_owner.transform.position.z);
                    float jitX=Mathf.Sin(now*115f)*.05f,jitY=Mathf.Cos(now*97f)*.04f;
                    _xrayQuad.position=center+camBack*.24f+right*jitX+Vector3.up*jitY;
                    if(_camera)_xrayQuad.rotation=_camera.transform.rotation*Quaternion.Euler(0f,0f,Mathf.Sin(now*68f)*7f);
                    float sz=bodyH*.96f;
                    _xrayQuad.localScale=new Vector3(sz,sz,1f);
                    _xrayBlock.SetColor(XrayColorId,new Color(1f,1f,1f,1f));
                    _xrayRenderer.SetPropertyBlock(_xrayBlock);
                }
            }
            if(shocked)
            {
                int seed=Mathf.FloorToInt(now*28f)+_owner.EntityId*13;
                for(int j=0;j<17;j++)
                {
                    float a=j*Mathf.PI/8f;
                    float jag=Mathf.Sin(j*17.3f+seed*9.1f)*.16f;
                    _electric.SetPosition(j,_owner.transform.position+right*(Mathf.Sin(a)*(.74f+jag))+Vector3.up*(.18f+Mathf.Cos(a)*(.66f+jag)));
                }
                _electric.startColor=_electric.endColor=((seed&1)==0)?new Color(.30f,.90f,1f,1f):Color.white;
                if(_electric2)
                {
                    for(int j=0;j<13;j++)
                    {
                        float f=j/12f;
                        float jag=Mathf.Sin(j*21.7f-seed*11.3f)*.26f;
                        _electric2.SetPosition(j,_owner.transform.position+Vector3.up*(-.55f+f*1.55f)+right*jag+fwd*(Mathf.Cos(j*13f+seed)*.22f));
                    }
                    _electric2.startColor=_electric2.endColor=((seed&1)==0)?Color.white:new Color(1f,.94f,.35f,1f);
                }
            }

            // ===== 脚下真实透明胶水拉丝（踩胶或涂胶时，双脚与地面之间拉出弹性粘液丝，迈步拉长拉断再粘！） =====
            bool glued=state.GlueRemaining>0||state.GlueSlowRemaining>0;
            float footY=Mathf.Max(0.03f,_owner.transform.position.y-_owner.StandingHeight+0.06f);
            for(int i=0;i<4;i++)
            {
                var strand=_glueStrands[i];
                strand.enabled=glued;
                if(!glued){_glueAnchorInit[i]=false;continue;}
                float sideSign=(i%2==0?-1f:1f);
                float liftWave=Mathf.Max(0f,Mathf.Sin(now*11f+i*1.8f))*.18f;
                Vector3 footPos=new Vector3(_owner.transform.position.x,footY+0.12f+liftWave,_owner.transform.position.z)+right*(sideSign*(0.16f+(i/2)*0.11f));
                if(!_glueAnchorInit[i]||(Vector3.ProjectOnPlane(footPos-_glueAnchors[i],Vector3.up).sqrMagnitude>1.1f))
                {
                    float ang=i*1.57f+now*.7f;
                    _glueAnchors[i]=new Vector3(footPos.x+Mathf.Sin(ang)*.22f,0.03f,footPos.z+Mathf.Cos(ang)*.22f);
                    _glueAnchorInit[i]=true;
                }
                Vector3 anchor=_glueAnchors[i];
                float dist=Vector3.Distance(footPos,anchor);
                float thin=Mathf.Lerp(1f,0.38f,Mathf.Clamp01(dist/1.05f));
                strand.startWidth=0.052f*thin;strand.endWidth=0.024f*thin;
                var strandColor=new Color(0.90f,0.98f,1f,Mathf.Lerp(0.88f,0.42f,Mathf.Clamp01(dist/1.05f)));
                strand.startColor=strand.endColor=strandColor;
                for(int j=0;j<9;j++)
                {
                    float u=j/8f;
                    Vector3 p=Vector3.Lerp(footPos,anchor,u);
                    // 弹性下垂悬链弧 + 微抖动
                    float sag=Mathf.Sin(u*Mathf.PI)*(0.06f+dist*0.09f);
                    p.y=Mathf.Max(0.025f,p.y-sag);
                    p+=right*(Mathf.Sin(now*18f+i*2.1f+u*4f)*0.015f*Mathf.Sin(u*Mathf.PI));
                    strand.SetPosition(j,p);
                }
            }

            // ===== 湿润 Debuff 滴水表现（水枪/水渍命中后持续滴蓝水珠） =====
            bool wet=state.WetRemaining>0f||now<_wetCueUntil;
            for(int i=0;i<4;i++)
            {
                var drop=_wetDrops[i];
                drop.enabled=wet;
                if(!wet)continue;
                float fall=Mathf.Repeat(now*1.65f+i*0.27f,1f);
                float side=(i-1.5f)*0.24f;
                Vector3 top=head-Vector3.up*(0.15f+fall*0.95f)+right*side;
                for(int j=0;j<4;j++)
                {
                    drop.SetPosition(j,top-Vector3.up*(j*0.045f));
                }
            }
        }
        private void LateUpdate()=>TickPresentation(Time.unscaledTime);
        private void OnDestroy(){EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbilityCue);if(--_xrayRefs<=0){_xrayRefs=0;if(_xrayMaterial){Destroy(_xrayMaterial);_xrayMaterial=null;}}}
    }
}
