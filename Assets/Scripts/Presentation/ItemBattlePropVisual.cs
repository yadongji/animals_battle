using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
using ArenaAnimals.Network;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    // All geometry/material references and text variants are warmed by the round pool.
    public sealed class ItemBattlePropVisual:MonoBehaviour
    {
        private PaperStandeeRenderer _paper;private LineRenderer _line,_zeusGlow;private readonly LineRenderer[] _zeusBranches=new LineRenderer[2];private TextMesh _counter;
        private readonly Transform[] _bits=new Transform[8];private PaperItemVisualCatalog _catalog;private Camera _camera;private int _digit=-1;
        private Transform _poolFill,_poolOutline,_boomQuad;
        private Transform _tntWarning;private Renderer _tntWarningRenderer;private MaterialPropertyBlock _warningBlock;
        private static Material _warningMaterial;private static Mesh _warningDisk;
        internal bool LandingWarningVisible=>_tntWarning&&_tntWarning.gameObject.activeSelf;
        internal Vector3 LandingWarningPosition=>_tntWarning?_tntWarning.position:Vector3.zero;
        private Renderer _liquidRenderer,_boomRenderer;private MaterialPropertyBlock _liquidBlock,_boomBlock;
        private readonly Renderer[] _bitRenderers=new Renderer[8];private readonly Material[] _sparkMaterials=new Material[8];
        private static Material _liquidMaterial,_puddleDecalMaterial,_boomMaterial;private static Texture2D _puddleTex,_boomTex;private static int _liquidReferences;
        private static readonly int ColorId=Shader.PropertyToID("_Color");
        private static readonly int MainTexId=Shader.PropertyToID("_MainTex");
        private static readonly string[] Digits={"","1","2","3","4"};
        public void Initialize(PaperItemVisualCatalog catalog)
        {
            _catalog=catalog;_camera=Camera.main;
            _warningBlock=new MaterialPropertyBlock();
            _liquidReferences++;_liquidBlock=new MaterialPropertyBlock();_boomBlock=new MaterialPropertyBlock();
            if(!_puddleTex)_puddleTex=Resources.Load<Texture2D>("VFX/GluePuddle_ClearSplash");
            if(!_boomTex)_boomTex=Resources.Load<Texture2D>("VFX/VFX_ComicBoom");
            if(!_liquidMaterial)
            {
                _liquidMaterial=new Material(Shader.Find("Standard")){name="Shared_ClearLiquidGlue",renderQueue=3000};
                _liquidMaterial.SetOverrideTag("RenderType","Transparent");_liquidMaterial.SetFloat("_Mode",2);
                _liquidMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);_liquidMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                _liquidMaterial.SetInt("_ZWrite",0);_liquidMaterial.SetFloat("_Glossiness",.92f);_liquidMaterial.SetFloat("_Metallic",0);
                _liquidMaterial.EnableKeyword("_ALPHABLEND_ON");
            }
            if(!_puddleDecalMaterial)
            {
                _puddleDecalMaterial=new Material(Shader.Find("Standard")){name="Shared_IrregularGlueDecal",renderQueue=3000};
                _puddleDecalMaterial.SetOverrideTag("RenderType","Transparent");_puddleDecalMaterial.SetFloat("_Mode",2);
                _puddleDecalMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);_puddleDecalMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                _puddleDecalMaterial.SetInt("_ZWrite",0);_puddleDecalMaterial.SetFloat("_Glossiness",.94f);_puddleDecalMaterial.SetFloat("_Metallic",0);
                _puddleDecalMaterial.EnableKeyword("_ALPHABLEND_ON");
                if(_puddleTex)_puddleDecalMaterial.SetTexture(MainTexId,_puddleTex);
            }
            if(!_boomMaterial)
            {
                var sh=Shader.Find("Sprites/Default");if(!sh)sh=Shader.Find("Unlit/Transparent");
                _boomMaterial=new Material(sh){name="Shared_ComicBoomVfx",renderQueue=3120};
                if(_boomTex)_boomMaterial.SetTexture(MainTexId,_boomTex);
            }
            var sheet=new GameObject("PaperProp");sheet.transform.SetParent(transform,false);sheet.SetActive(false);_paper=sheet.AddComponent<PaperStandeeRenderer>();
            if(catalog){_paper.PaperMaterial=catalog.PaperMaterial;_paper.QuadMesh=catalog.QuadMesh;}_paper.Width=_paper.Height=1;_paper.EnsureGeometry();sheet.SetActive(true);
            _line=ArenaVisuals.Line("PropContour",transform,Color.yellow,.10f);_line.positionCount=33;
            _zeusGlow=ArenaVisuals.Line("ZeusLightningGlow",transform,new Color(.24f,.86f,1f,.72f),.42f);_zeusGlow.positionCount=17;_zeusGlow.enabled=false;
            for(int b=0;b<2;b++){_zeusBranches[b]=ArenaVisuals.Line("ZeusLightningBranch_"+b,transform,new Color(.65f,.95f,1f,.92f),.11f);_zeusBranches[b].positionCount=7;_zeusBranches[b].enabled=false;}
            var text=new GameObject("Fuse_3_2_1");text.transform.SetParent(transform,false);_counter=text.AddComponent<TextMesh>();_counter.font=ArenaAnimals.UI.ArenaHudView.SharedFont;_counter.GetComponent<Renderer>().sharedMaterial=_counter.font.material;
            _counter.characterSize=.24f;_counter.fontSize=64;_counter.anchor=TextAnchor.MiddleCenter;_counter.color=new Color(1,.1f,.12f);_counter.text="";
            for(int i=0;i<_bits.Length;i++){_bits[i]=ArenaVisuals.Primitive("PooledSpark_"+i,PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*.1f,ArenaVisualsColor(i)).transform;_bitRenderers[i]=_bits[i].GetComponent<Renderer>();_sparkMaterials[i]=_bitRenderers[i].sharedMaterial;}
            // 不规则透明水状胶水地面贴图 Quad（保留兼容名 TransparentLiquidGluePuddle + Standard Fade 光泽材质）
            var decalGo=GameObject.CreatePrimitive(PrimitiveType.Quad);decalGo.name="TransparentLiquidGluePuddle";decalGo.transform.SetParent(transform,false);
            decalGo.transform.localPosition=Vector3.up*.028f;decalGo.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            var decalCol=decalGo.GetComponent<Collider>();if(decalCol){decalCol.enabled=false;if(Application.isPlaying)Destroy(decalCol);else DestroyImmediate(decalCol);}
            _poolFill=decalGo.transform;
            _liquidRenderer=decalGo.GetComponent<Renderer>();
            _liquidRenderer.sharedMaterial=_puddleTex?_puddleDecalMaterial:_liquidMaterial;
            _liquidRenderer.shadowCastingMode=ShadowCastingMode.Off;_liquidRenderer.receiveShadows=false;
            _poolOutline=new GameObject("GlueDecalAnchor").transform;_poolOutline.SetParent(transform,false);

            // 漫画 BOOM! 爆炸星芒立牌特效（预热复用，0 GC）
            var boomGo=GameObject.CreatePrimitive(PrimitiveType.Quad);boomGo.name="ComicBoomBurstVfx";boomGo.transform.SetParent(transform,false);
            var boomCol=boomGo.GetComponent<Collider>();if(boomCol){boomCol.enabled=false;if(Application.isPlaying)Destroy(boomCol);else DestroyImmediate(boomCol);}
            _boomQuad=boomGo.transform;_boomRenderer=boomGo.GetComponent<Renderer>();
            _boomRenderer.sharedMaterial=_boomMaterial;_boomRenderer.shadowCastingMode=ShadowCastingMode.Off;_boomRenderer.receiveShadows=false;
            _boomQuad.gameObject.SetActive(false);

            if(!_warningMaterial){_warningMaterial=new Material(Shader.Find("Sprites/Default")){name="Shared_TntLandingWarning_AlphaBlend",renderQueue=2998};_warningDisk=EdgeBushVisual.Disk();}
            var warning=new GameObject("TntLandingWarning");warning.transform.SetParent(transform,false);warning.AddComponent<MeshFilter>().sharedMesh=_warningDisk;_tntWarningRenderer=warning.AddComponent<MeshRenderer>();_tntWarningRenderer.sharedMaterial=_warningMaterial;_tntWarningRenderer.shadowCastingMode=ShadowCastingMode.Off;_tntWarningRenderer.receiveShadows=false;_tntWarning=warning.transform;warning.SetActive(false);

            foreach(var t in GetComponentsInChildren<Transform>(true))ArenaSceneLayers.StampInteractable(t.gameObject);
        }
        private static Color ArenaVisualsColor(int i)=>(i%4) switch{0=>new Color(1,.2f,.3f),1=>new Color(1,.8f,.16f),2=>new Color(.2f,1,.9f),_=>new Color(.7f,.35f,1)};
        public void Configure(ActivePropSnapshot s)
        {
            _digit=-1;var entry=_catalog?_catalog.Find(s.ItemId):null;
            _paper.Texture=entry?.Texture;_paper.SetAppearance(_paper.Texture,Color.white,0,Color.white);TickPresentation(s);
        }
        public void TickPresentation(ActivePropSnapshot s)
        {
            _tntWarning.gameObject.SetActive(s.Kind==4);
            if(s.Kind>=10){_paper.gameObject.SetActive(false);_line.enabled=false;if(_zeusGlow)_zeusGlow.enabled=false;for(int b=0;b<2;b++)if(_zeusBranches[b])_zeusBranches[b].enabled=false;_counter.gameObject.SetActive(false);_poolFill.gameObject.SetActive(false);_poolOutline.gameObject.SetActive(false);if(_boomQuad)_boomQuad.gameObject.SetActive(false);for(int i=0;i<_bits.Length;i++)_bits[i].gameObject.SetActive(false);return;}
            if(!_camera)_camera=Camera.main;
            float now=Time.unscaledTime;var t=ItemBattleTuning.Current;
            if(s.Kind==4)
            {
                float progress=s.Age/Mathf.Max(.01f,s.Age+s.Remaining);float pulse=.5f+.5f*Mathf.Sin(now*(12+progress*20));
                _tntWarning.position=new Vector3(s.Direction.x,.035f,s.Direction.z);_tntWarning.rotation=Quaternion.identity;_tntWarning.localScale=Vector3.one*t.TntRadius;
                _warningBlock.SetColor(ColorId,new Color(1,.13f,.025f,.18f+.16f*pulse));_tntWarningRenderer.SetPropertyBlock(_warningBlock);
            }
            bool zeus=s.Kind==6;
            bool sheet=s.Kind==3||s.Kind==4||s.Kind==5||s.Kind==9||zeus;_paper.gameObject.SetActive(sheet);
            _poolFill.gameObject.SetActive(s.Kind==1);_poolOutline.gameObject.SetActive(s.Kind==1);
            if(s.Kind==1)
            {
                float pop=Mathf.SmoothStep(0.35f,1.0f,Mathf.Clamp01(s.Age/.16f));
                float fade=Mathf.Clamp01(s.Remaining/.35f);
                float span=t.GlueRadius*2.32f*pop;
                float yaw=(s.RuntimeId*137.5f)%360f;
                _poolFill.localPosition=Vector3.up*.028f;
                _poolFill.localRotation=Quaternion.Euler(90f,yaw,0f);
                _poolFill.localScale=new Vector3(span,span,1f);
                float alpha=_puddleTex?Mathf.Clamp01(0.48f*fade):t.GlueLiquidAlpha*fade;
                _liquidBlock.SetColor(ColorId,new Color(0.95f,0.99f,1f,alpha));
                _liquidRenderer.SetPropertyBlock(_liquidBlock);
            }
            // ===== 漫画 BOOM! 爆炸特效（TNT 大爆炸瞬发弹出 + 弹性过冲 + 漫画抖动 + 淡出） =====
            bool boom=s.Kind==8&&_boomTex;
            if(_boomQuad)
            {
                _boomQuad.gameObject.SetActive(boom);
                if(boom)
                {
                    float popT=Mathf.Clamp01(s.Age/.14f);
                    // 弹性过冲：0 -> 1.18 -> 1.0
                    float overshoot=popT<1f?Mathf.Sin(popT*Mathf.PI*.72f)*1.22f:Mathf.Lerp(1.12f,1.0f,Mathf.Clamp01((s.Age-.14f)/.18f));
                    float fade=Mathf.Clamp01(s.Remaining/.28f);
                    float rise=Mathf.Clamp01(s.Age/.95f)*1.1f;
                    float scale=4.8f*Mathf.Max(.2f,overshoot)*Mathf.Lerp(1.12f,1f,fade);
                    _boomQuad.position=s.Position+Vector3.up*(1.55f+rise);
                    if(_camera)_boomQuad.rotation=_camera.transform.rotation*Quaternion.Euler(0f,0f,Mathf.Sin(now*42f)*7.5f*fade);
                    _boomQuad.localScale=new Vector3(scale,scale,1f);
                    _boomBlock.SetColor(ColorId,new Color(1f,1f,1f,fade));
                    _boomRenderer.SetPropertyBlock(_boomBlock);
                }
            }
            if(sheet)
            {
                if(zeus)
                {
                    // 角色开火瞬间在手前举出电击枪并伴随高压电后坐力高频震动
                    var beamDir=Vector3.ProjectOnPlane(s.Direction-s.Position,Vector3.up);
                    if(beamDir.sqrMagnitude<.001f)beamDir=Vector3.forward;
                    beamDir.Normalize();
                    var camRight=_camera?_camera.transform.right:Vector3.right;
                    float recoil=Mathf.Sin(now*72f)*.055f;
                    _paper.transform.position=s.Position-beamDir*(.18f+recoil)+Vector3.up*.04f;
                    if(_camera)_paper.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(_paper.transform.position-_camera.transform.position,Vector3.up))*Quaternion.Euler(0f,0f,Mathf.Sin(now*64f)*9f);
                    float flip=Vector3.Dot(beamDir,camRight)<0f?-1f:1f;
                    _paper.Renderer.transform.localScale=new Vector3(.78f*flip,.78f,1f);
                    _paper.SetAppearance(_paper.Texture,Color.Lerp(Color.white,new Color(.65f,.95f,1f),Mathf.Abs(Mathf.Sin(now*45f))),0,Color.white);
                }
                else
                {
                    _paper.transform.localPosition=Vector3.up*(s.Kind==5?.03f:.1f);
                    if(_camera)_paper.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position-_camera.transform.position,Vector3.up));
                    _paper.Renderer.transform.localScale=Vector3.one*(s.Kind==5?.8f:.7f);
                    if(s.Kind==9)_paper.Renderer.transform.localScale=new Vector3(.8f,.8f*Mathf.Lerp(1,.15f,Mathf.Clamp01(s.Age/.15f)),1);
                    _paper.SetAppearance(_paper.Texture,s.Kind==4?Color.Lerp(Color.white,Color.red,Mathf.Abs(Mathf.Sin(now*(10+12/(s.Remaining+.3f))))):Color.white,0,Color.white);
                }
            }
            bool fuse=false;_counter.gameObject.SetActive(fuse);
            if(fuse)
            {
                int digit=Mathf.Clamp(Mathf.CeilToInt(s.Remaining),1,3);if(digit!=_digit){_digit=digit;_counter.text=Digits[digit];ItemBattleAudio.Instance?.Play(6,transform.position);}
                _counter.transform.position=transform.position+Vector3.up*1.2f;if(_camera)_counter.transform.rotation=_camera.transform.rotation;
            }
            float radius=s.Kind==1?t.GlueRadius:s.Kind==5?t.TrapRadius:s.Kind==8?t.TntRadius:1;
            _line.enabled=s.Kind!=1&&s.Kind!=3;
            if(_zeusGlow)_zeusGlow.enabled=zeus;
            for(int b=0;b<2;b++)if(_zeusBranches[b])_zeusBranches[b].enabled=zeus;
            if(_line.enabled)
            {
                if(zeus)
                {
                    // ===== Dota 2 宙斯式高能分叉闪电：刺眼纯白内核 + 粗电光蓝辉光 + 2 道狂暴锯齿分叉支流 =====
                    float zFade=Mathf.Clamp01(s.Remaining/.14f);
                    int tickSeed=Mathf.FloorToInt(now*26f)+s.RuntimeId*17;
                    Vector3 startPt=s.Position,endPt=s.Direction;
                    Vector3 fwd=(endPt-startPt);
                    float len=Mathf.Max(.2f,fwd.magnitude);
                    Vector3 side=Vector3.Cross(Vector3.up,fwd/len);
                    if(side.sqrMagnitude<.001f)side=Vector3.right;
                    side.Normalize();
                    _line.positionCount=17;
                    _line.startWidth=.20f*zFade;_line.endWidth=.14f*zFade;
                    _line.startColor=new Color(1f,1f,1f,zFade);_line.endColor=new Color(.82f,.97f,1f,zFade);
                    _zeusGlow.startWidth=.48f*zFade;_zeusGlow.endWidth=.34f*zFade;
                    _zeusGlow.startColor=new Color(.18f,.80f,1f,.72f*zFade);_zeusGlow.endColor=new Color(.35f,.92f,1f,.58f*zFade);
                    Vector3 branchOrigin0=startPt,branchOrigin1=startPt;
                    for(int j=0;j<17;j++)
                    {
                        float f=j/16f;
                        float env=Mathf.Sin(f*Mathf.PI);
                        float h1=Mathf.Sin((j*19.37f+tickSeed*11.71f))*1.0f;
                        float h2=Mathf.Cos((j*27.13f-tickSeed*7.93f))*1.0f;
                        float jagAmp=Mathf.Clamp(len*.09f,.18f,.52f)*env;
                        Vector3 pt=Vector3.Lerp(startPt,endPt,f)+side*(h1*jagAmp)+Vector3.up*(h2*jagAmp*.75f+env*.18f);
                        _line.SetPosition(j,pt);
                        _zeusGlow.SetPosition(j,pt);
                        if(j==5)branchOrigin0=pt;
                        if(j==11)branchOrigin1=pt;
                    }
                    // 2 条宙斯式分叉电弧支流
                    for(int b=0;b<2;b++)
                    {
                        var br=_zeusBranches[b];
                        Vector3 orig=b==0?branchOrigin0:branchOrigin1;
                        float sign=b==0?1f:-1f;
                        Vector3 tip=orig+(fwd/len)*(len*.28f)+side*(sign*(.85f+.35f*Mathf.Sin(tickSeed*3.1f+b)))+Vector3.up*(b==0?.65f:-.32f);
                        br.startWidth=.13f*zFade;br.endWidth=.02f;
                        br.startColor=new Color(.85f,.98f,1f,.95f*zFade);br.endColor=new Color(.15f,.75f,1f,0f);
                        for(int j=0;j<7;j++)
                        {
                            float u=j/6f;
                            float jg=Mathf.Sin(j*23.1f+tickSeed*9.4f+b*5f)*.22f*Mathf.Sin(u*Mathf.PI);
                            br.SetPosition(j,Vector3.Lerp(orig,tip,u)+side*jg+Vector3.up*(jg*.6f));
                        }
                    }
                }
                else
                {
                    if(_line.positionCount!=33)_line.positionCount=33;
                    var colour=s.Kind==4?new Color(1,.12f,.02f,.7f+.3f*Mathf.Abs(Mathf.Sin(now*17))):s.Kind==5?(s.Age>=t.TrapArmDelay?Color.red:Color.gray):s.Kind==8?new Color(1,.42f,.06f,Mathf.Clamp01(s.Remaining*2f)):new Color(.4f,.9f,1);
                    _line.startWidth=_line.endWidth=s.Kind==8?.22f:.1f;
                    _line.startColor=_line.endColor=colour;
                    for(int j=0;j<33;j++)
                    {
                        float f=j/32f;float a=f*Mathf.PI*2;float r=(s.Kind==4?t.TntRadius:radius)*(s.Kind>=7?Mathf.Clamp01(s.Age/.32f):1);
                        _line.SetPosition(j,(s.Kind==4?new Vector3(s.Direction.x,0,s.Direction.z):s.Position)+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*r+Vector3.up*.04f);
                    }
                }
            }
            bool particles=s.Kind==1||s.Kind==3||s.Kind==6||s.Kind==7||s.Kind==8;
            for(int i=0;i<_bits.Length;i++)
            {
                var bit=_bits[i];bit.gameObject.SetActive(particles);if(!particles)continue;
                _bitRenderers[i].sharedMaterial=s.Kind==1?_liquidMaterial:_sparkMaterials[i];
                if(s.Kind==1){_liquidBlock.SetColor(ColorId,new Color(.96f,.99f,1,t.GlueBubbleAlpha*1.25f*Mathf.Clamp01(s.Remaining/.35f)));_bitRenderers[i].SetPropertyBlock(_liquidBlock);_bitRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
                else if(zeus){_liquidBlock.SetColor(ColorId,i%2==0?Color.white:new Color(.25f,.90f,1f,1f));_bitRenderers[i].SetPropertyBlock(_liquidBlock);_bitRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
                else _bitRenderers[i].SetPropertyBlock(null);
                float a=i*Mathf.PI*.25f+(s.RuntimeId*.7f)+now*.35f;
                if(zeus)
                {
                    // 枪口(0..2) + 命中点(3..7) 炸裂电火花
                    Vector3 anchor=i<3?s.Position:s.Direction;
                    float spR=(i<3?.32f:.75f)*Mathf.Repeat(now*5.5f+i*.23f,1f);
                    bit.position=anchor+new Vector3(Mathf.Sin(a*3f+now*25f)*spR,Mathf.Cos(a*2f+now*19f)*spR*.7f,Mathf.Cos(a*3f+now*25f)*spR);
                    bit.localScale=Vector3.one*(i%2==0?.18f:.12f)*Mathf.Clamp01(s.Remaining/.12f);
                }
                else if(s.Kind==8){float r=Mathf.Min(s.Age*8.5f,4.2f);bit.position=s.Position+new Vector3(Mathf.Sin(a)*r,Mathf.Max(.15f,Mathf.Sin(s.Age*4.2f+i)*r*.55f+.6f),Mathf.Cos(a)*r);bit.localScale=Vector3.one*(.42f*Mathf.Clamp01(s.Remaining*2.2f));}
                else if(s.Kind==7){float r=Mathf.Min(s.Age*7,3.4f);bit.position=s.Position+new Vector3(Mathf.Sin(a)*r,Mathf.Sin(s.Age*5+i)*r*.5f,Mathf.Cos(a)*r);bit.localScale=Vector3.one*(.18f*Mathf.Clamp01(s.Remaining*3));}
                else if(s.Kind==3){bit.position=s.Position-s.Direction*(i*.13f)+Vector3.up*Mathf.Sin(now*25+i)*.06f;bit.localScale=Vector3.one*.08f;}
                else{float rad=radius*(.32f+(i%3)*.22f);float bubble=.055f+.022f*Mathf.Sin(now*2.1f+i*1.7f);bit.position=s.Position+new Vector3(Mathf.Sin(a)*rad,.032f,Mathf.Cos(a)*rad);bit.localScale=new Vector3(bubble,.025f+bubble*.22f,bubble);}
            }
        }
        private void OnDestroy(){if(--_liquidReferences<=0){_liquidReferences=0;if(_liquidMaterial)Destroy(_liquidMaterial);if(_puddleDecalMaterial)Destroy(_puddleDecalMaterial);if(_boomMaterial)Destroy(_boomMaterial);if(_warningMaterial)Destroy(_warningMaterial);if(_warningDisk)Destroy(_warningDisk);_liquidMaterial=_puddleDecalMaterial=_boomMaterial=_warningMaterial=null;}}
    }
}
