using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    public sealed class ItemBattleBatch2Visual:MonoBehaviour
    {
        private const int SmokePuffCount=18;
        private const int SnowLumpCount=6;
        private const int SnowShardCount=12;
        private Transform _root,_ball,_pool,_carRoot,_carWheel,_carSpark;private PaperStandeeRenderer _paper;
        private readonly Transform[] _puffs=new Transform[8];private readonly Renderer[] _puffRenderers=new Renderer[8];
        private readonly Transform[] _csgoPuffs=new Transform[SmokePuffCount];private readonly Renderer[] _csgoRenderers=new Renderer[SmokePuffCount];
        private readonly Transform[] _snowLumps=new Transform[SnowLumpCount];
        private readonly Transform[] _snowShards=new Transform[SnowShardCount];private readonly Renderer[] _snowShardRenderers=new Renderer[SnowShardCount];
        private readonly LineRenderer[] _lines=new LineRenderer[9];private Camera _camera;private PaperItemVisualCatalog _catalog;
        private MaterialPropertyBlock _block,_netBlock;private int _itemId;private static int _references;
        private static Material _fade,_flat,_csgoSmokeMat,_snowMat,_iceShardMat;
        private static Material _carRedMat,_carGoldMat,_carRubberMat,_carDarkMat,_carLightMat,_carChromeMat;
        private static Texture2D _snowTex;
        private static readonly int ColorId=Shader.PropertyToID("_Color");
        private static readonly int ShadowColorId=Shader.PropertyToID("_ShadowColor");
        private static readonly int SeedId=Shader.PropertyToID("_Seed");
        private static readonly int SoftnessId=Shader.PropertyToID("_Softness");
        private static readonly Vector3[] LumpDirs=
        {
            new Vector3(1,0,0),new Vector3(-1,0,0),new Vector3(0,1,0),new Vector3(0,-1,0),new Vector3(0,0,1),new Vector3(0,0,-1)
        };
        public void Initialize(PaperItemVisualCatalog catalog)
        {
            _references++;_block=new MaterialPropertyBlock();_netBlock=new MaterialPropertyBlock();_catalog=catalog;_camera=Camera.main;
            if(!_snowTex)_snowTex=Resources.Load<Texture2D>("VFX/VFX_SnowballSurface");
            if(!_fade){_fade=new Material(Shader.Find("Standard")){name="ItemBattleBatch2_SharedFade",renderQueue=3000};_fade.SetFloat("_Mode",2);_fade.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);_fade.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);_fade.SetInt("_ZWrite",0);_fade.SetFloat("_Glossiness",0);_fade.EnableKeyword("_ALPHABLEND_ON");}
            if(!_flat){_flat=new Material(Shader.Find("Standard")){name="ItemBattleBatch2_SharedFlat"};_flat.SetFloat("_Glossiness",0);}
            if(!_snowMat)
            {
                _snowMat=new Material(Shader.Find("Standard")){name="ItemBattleBatch2_DotaSnowball",color=Color.white};
                _snowMat.SetFloat("_Glossiness",0.32f);_snowMat.SetFloat("_Metallic",0f);
                if(_snowTex){_snowMat.mainTexture=_snowTex;_snowMat.mainTextureScale=new Vector2(2f,1.5f);}
            }
            if(!_iceShardMat)
            {
                _iceShardMat=new Material(Shader.Find("Standard")){name="ItemBattleBatch2_IceShard",color=new Color(0.76f,0.93f,1f,1f)};
                _iceShardMat.SetFloat("_Glossiness",0.7f);
            }
            if(!_csgoSmokeMat)
            {
                var sh=Shader.Find("ArenaAnimals/CsgoVolumetricSmoke");
                if(sh)_csgoSmokeMat=new Material(sh){name="ItemBattleBatch2_SharedCsgoSmoke"};
            }
            if(!_carRedMat){_carRedMat=new Material(Shader.Find("Standard")){name="BumperCar_Red",color=new Color(0.86f,0.19f,0.16f,1f)};_carRedMat.SetFloat("_Glossiness",0.48f);}
            if(!_carGoldMat){_carGoldMat=new Material(Shader.Find("Standard")){name="BumperCar_Gold",color=new Color(0.98f,0.78f,0.22f,1f)};_carGoldMat.SetFloat("_Glossiness",0.58f);_carGoldMat.SetFloat("_Metallic",0.22f);}
            if(!_carRubberMat){_carRubberMat=new Material(Shader.Find("Standard")){name="BumperCar_Rubber",color=new Color(0.15f,0.16f,0.19f,1f)};_carRubberMat.SetFloat("_Glossiness",0.15f);}
            if(!_carDarkMat){_carDarkMat=new Material(Shader.Find("Standard")){name="BumperCar_Interior",color=new Color(0.11f,0.09f,0.10f,1f)};_carDarkMat.SetFloat("_Glossiness",0.05f);}
            if(!_carLightMat){_carLightMat=new Material(Shader.Find("Standard")){name="BumperCar_Headlight",color=new Color(1f,0.96f,0.72f,1f)};_carLightMat.EnableKeyword("_EMISSION");_carLightMat.SetColor("_EmissionColor",new Color(1f,0.88f,0.45f)*1.1f);}
            if(!_carChromeMat){_carChromeMat=new Material(Shader.Find("Standard")){name="BumperCar_Chrome",color=new Color(0.76f,0.79f,0.84f,1f)};_carChromeMat.SetFloat("_Glossiness",0.72f);_carChromeMat.SetFloat("_Metallic",0.45f);}
            var root=new GameObject("Batch2_ReusedVisual");root.transform.SetParent(transform,false);_root=root.transform;
            for(int i=0;i<8;i++){_puffs[i]=ArenaVisuals.Primitive("CartoonCloudOrSnowflake",PrimitiveType.Sphere,_root,Vector3.zero,Vector3.one,Color.white).transform;_puffRenderers[i]=_puffs[i].GetComponent<Renderer>();_puffRenderers[i].sharedMaterial=_fade;_puffRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
            var smokeMat=_csgoSmokeMat?_csgoSmokeMat:_fade;
            for(int i=0;i<SmokePuffCount;i++)
            {
                _csgoPuffs[i]=ArenaVisuals.Primitive("CsgoVolumetricSmokePuff_"+i,PrimitiveType.Sphere,_root,Vector3.zero,Vector3.one,Color.white).transform;
                _csgoRenderers[i]=_csgoPuffs[i].GetComponent<Renderer>();
                _csgoRenderers[i].sharedMaterial=smokeMat;
                _csgoRenderers[i].shadowCastingMode=ShadowCastingMode.Off;
                _csgoRenderers[i].receiveShadows=false;
                _csgoPuffs[i].gameObject.SetActive(false);
            }
            for(int i=0;i<_lines.Length;i++){_lines[i]=ArenaVisuals.Line("NetWaterSnowContour",_root,Color.black,.055f);_lines[i].positionCount=33;}
            _pool=ArenaVisuals.Primitive("BrightBlueWaterPool",PrimitiveType.Cylinder,_root,Vector3.zero,Vector3.one,Color.white).transform;_pool.GetComponent<Renderer>().sharedMaterial=_fade;

            // ===== Dota 2 海民雪球：高对比旋涡雪纹球体 + 6 块随球翻滚的立体凹凸雪块/冰晶 =====
            _ball=ArenaVisuals.Primitive("GiantSnowballOrCarShell",PrimitiveType.Sphere,_root,Vector3.zero,Vector3.one,Color.white).transform;
            _ball.GetComponent<Renderer>().sharedMaterial=_snowMat;
            for(int i=0;i<SnowLumpCount;i++)
            {
                var lump=ArenaVisuals.Primitive("SnowLump_"+i,i%2==0?PrimitiveType.Cube:PrimitiveType.Sphere,_ball,LumpDirs[i]*.42f,i%2==0?new Vector3(.26f,.26f,.26f):new Vector3(.34f,.28f,.34f),Color.white).transform;
                lump.localRotation=Quaternion.Euler(i*37f,i*53f,i*29f);
                lump.GetComponent<Renderer>().sharedMaterial=i%2==0?_iceShardMat:_snowMat;
                _snowLumps[i]=lump;
            }
            // 雪球撞墙裂开时的 12 块飞溅大雪块/冰渣
            for(int i=0;i<SnowShardCount;i++)
            {
                var shard=ArenaVisuals.Primitive("SnowCrackShard_"+i,i%3==0?PrimitiveType.Cube:PrimitiveType.Sphere,_root,Vector3.zero,Vector3.one*.25f,Color.white).transform;
                _snowShardRenderers[i]=shard.GetComponent<Renderer>();
                _snowShardRenderers[i].sharedMaterial=i%3==0?_iceShardMat:_snowMat;
                shard.gameObject.SetActive(false);
                _snowShards[i]=shard;
            }

            var sheet=new GameObject("Batch2_RegisteredPaperIcon");sheet.transform.SetParent(_root,false);sheet.SetActive(false);_paper=sheet.AddComponent<PaperStandeeRenderer>();if(catalog){_paper.PaperMaterial=catalog.PaperMaterial;_paper.QuadMesh=catalog.QuadMesh;}_paper.Width=1.45f;_paper.Height=1.05f;_paper.EnsureGeometry();sheet.SetActive(true);
            BuildBumperCar3D();
            foreach(var node in GetComponentsInChildren<Transform>(true))ArenaSceneLayers.StampInteractable(node.gameObject);_root.gameObject.SetActive(false);
        }
        private Transform CarPart(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 scale,Material mat,Vector3 euler=default)
        {
            var go=ArenaVisuals.Primitive(name,type,parent,pos,scale,Color.white);
            go.transform.localRotation=Quaternion.Euler(euler);
            var r=go.GetComponent<Renderer>();if(r){r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
            return go.transform;
        }
        private void BuildBumperCar3D()
        {
            var car=new GameObject("BumperCar3D_Cockpit");car.transform.SetParent(_root,false);_carRoot=car.transform;
            // 1. 贴地黑色厚橡胶防撞圈（12 段紧密首尾相连的椭圆形缓冲轮胎圈，y=0.04~0.28m 彻底封死车底不露脚！）
            const int segs=12;
            for(int i=0;i<segs;i++)
            {
                float a=i*(Mathf.PI*2f/segs);
                float nextA=(i+1)*(Mathf.PI*2f/segs);
                Vector3 p0=new Vector3(Mathf.Sin(a)*0.72f,0.16f,Mathf.Cos(a)*0.88f);
                Vector3 p1=new Vector3(Mathf.Sin(nextA)*0.72f,0.16f,Mathf.Cos(nextA)*0.88f);
                Vector3 mid=(p0+p1)*0.5f;
                Vector3 dir=p1-p0;
                float len=dir.magnitude;
                var seg=CarPart("RubberBumper_"+i,PrimitiveType.Capsule,_carRoot,mid,new Vector3(0.25f,len*0.58f,0.25f),_carRubberMat);
                seg.localRotation=Quaternion.LookRotation(dir)*Quaternion.Euler(90f,0f,0f);
            }
            // 2. 车底暗色凹陷驾驶舱地板（角色双脚稳稳藏在舱内）
            CarPart("CockpitFloor",PrimitiveType.Cylinder,_carRoot,new Vector3(0f,0.09f,0f),new Vector3(1.18f,0.06f,1.42f),_carDarkMat);
            // 3. 中空敞篷红金车身：前机盖 + 左右车门 + 后靠背（中空留出完整驾驶舱让角色站在车里面！）
            CarPart("FrontHood",PrimitiveType.Cube,_carRoot,new Vector3(0f,0.36f,0.62f),new Vector3(1.06f,0.36f,0.44f),_carRedMat);
            CarPart("FrontHoodRound",PrimitiveType.Cylinder,_carRoot,new Vector3(0f,0.36f,0.72f),new Vector3(1.02f,0.18f,0.38f),_carRedMat);
            CarPart("FrontGoldStripe",PrimitiveType.Cube,_carRoot,new Vector3(0f,0.545f,0.64f),new Vector3(0.22f,0.03f,0.44f),_carGoldMat);
            CarPart("FrontGrille",PrimitiveType.Cube,_carRoot,new Vector3(0f,0.34f,0.88f),new Vector3(0.46f,0.14f,0.08f),_carChromeMat);
            // 双圆萌系车大灯（标明车头朝向与正面防撞护盾）
            CarPart("Headlight_L",PrimitiveType.Sphere,_carRoot,new Vector3(-0.34f,0.42f,0.83f),new Vector3(0.20f,0.20f,0.14f),_carLightMat);
            CarPart("Headlight_R",PrimitiveType.Sphere,_carRoot,new Vector3(0.34f,0.42f,0.83f),new Vector3(0.20f,0.20f,0.14f),_carLightMat);
            // 左右敞篷车门 + 金色包边扶手（挡住下半身，完全露出角色上半身和完整大头）
            CarPart("SideWall_L",PrimitiveType.Cube,_carRoot,new Vector3(-0.56f,0.37f,-0.02f),new Vector3(0.16f,0.38f,1.22f),_carRedMat);
            CarPart("SideWall_R",PrimitiveType.Cube,_carRoot,new Vector3(0.56f,0.37f,-0.02f),new Vector3(0.16f,0.38f,1.22f),_carRedMat);
            CarPart("SideTrim_L",PrimitiveType.Cube,_carRoot,new Vector3(-0.56f,0.57f,-0.02f),new Vector3(0.18f,0.05f,1.24f),_carGoldMat);
            CarPart("SideTrim_R",PrimitiveType.Cube,_carRoot,new Vector3(0.56f,0.57f,-0.02f),new Vector3(0.18f,0.05f,1.24f),_carGoldMat);
            // 后部高靠背座椅 + 红色尾灯（稳稳衬在角色背后！）
            CarPart("RearBack",PrimitiveType.Cube,_carRoot,new Vector3(0f,0.44f,-0.64f),new Vector3(1.12f,0.52f,0.28f),_carRedMat);
            CarPart("RearSeatCushion",PrimitiveType.Cube,_carRoot,new Vector3(0f,0.69f,-0.58f),new Vector3(0.96f,0.14f,0.18f),_carGoldMat);
            CarPart("RearTail_L",PrimitiveType.Sphere,_carRoot,new Vector3(-0.38f,0.42f,-0.79f),new Vector3(0.14f,0.14f,0.10f),_carLightMat);
            CarPart("RearTail_R",PrimitiveType.Sphere,_carRoot,new Vector3(0.38f,0.42f,-0.79f),new Vector3(0.14f,0.14f,0.10f),_carLightMat);
            // 驾驶舱前方向盘 + 转向柱
            CarPart("SteerColumn",PrimitiveType.Cylinder,_carRoot,new Vector3(0f,0.54f,0.43f),new Vector3(0.06f,0.14f,0.06f),_carChromeMat,new Vector3(-34f,0f,0f));
            var wheelRoot=new GameObject("SteeringWheelRoot").transform;wheelRoot.SetParent(_carRoot,false);
            wheelRoot.localPosition=new Vector3(0f,0.65f,0.34f);wheelRoot.localRotation=Quaternion.Euler(-34f,0f,0f);_carWheel=wheelRoot;
            CarPart("WheelHub",PrimitiveType.Cylinder,wheelRoot,Vector3.zero,new Vector3(0.12f,0.03f,0.12f),_carGoldMat);
            for(int i=0;i<8;i++)
            {
                float a=i*(Mathf.PI*2f/8f);
                CarPart("WheelRim_"+i,PrimitiveType.Cube,wheelRoot,new Vector3(Mathf.Sin(a)*0.17f,0f,Mathf.Cos(a)*0.17f),new Vector3(0.15f,0.04f,0.05f),_carRubberMat,new Vector3(0f,a*Mathf.Rad2Deg,0f));
            }
            // 经典游乐场碰碰车后导电天线杆 + 顶部金色发光火花球
            CarPart("PowerPole",PrimitiveType.Cylinder,_carRoot,new Vector3(0.24f,1.05f,-0.76f),new Vector3(0.045f,0.62f,0.045f),_carChromeMat,new Vector3(-8f,0f,-6f));
            _carSpark=CarPart("PowerPoleSpark",PrimitiveType.Sphere,_carRoot,new Vector3(0.31f,1.66f,-0.84f),new Vector3(0.16f,0.16f,0.16f),_carLightMat);
            _carRoot.gameObject.SetActive(false);
        }
        internal void TickPresentation(ActivePropSnapshot s)
        {
            bool visible=s.Kind>=10&&s.Kind<20;if(_root.gameObject.activeSelf!=visible)_root.gameObject.SetActive(visible);if(!visible)return;
            if(!_camera)_camera=Camera.main;var t=ItemBattleTuning.Current;float now=Time.unscaledTime;
            bool smoke=s.Kind==10,water=s.Kind==15||s.Kind==19,snow=s.Kind==16,snowCrack=s.Kind==17,carBurst=s.Kind==18,net=s.Kind==12,car=s.Kind==13;
            bool icon=s.Kind==11||net;_paper.gameObject.SetActive(icon);_pool.gameObject.SetActive(water);_ball.gameObject.SetActive(snow);
            if(_carRoot)
            {
                _carRoot.gameObject.SetActive(car);
                if(car)
                {
                    float engineBounce=Mathf.Sin(now*28f)*0.018f;
                    _carRoot.position=new Vector3(s.Position.x,Mathf.Max(0f,s.Position.y-0.36f)+engineBounce,s.Position.z);
                    _carRoot.rotation=s.Rotation*Quaternion.Euler(Mathf.Sin(now*22f)*1.4f,0f,Mathf.Cos(now*16f)*1.8f);
                    if(_carWheel)_carWheel.localRotation=Quaternion.Euler(-34f,Mathf.Sin(now*10f)*18f,0f);
                    if(_carSpark){float pulse=0.14f+Mathf.Abs(Mathf.Sin(now*24f))*0.06f;_carSpark.localScale=new Vector3(pulse,pulse,pulse);}
                }
            }
            if(icon){if(_itemId!=s.ItemId){_itemId=s.ItemId;_paper.Texture=_catalog?_catalog.Find(s.ItemId)?.Texture:null;}_paper.Renderer.sharedMaterial=net?_fade:_catalog.PaperMaterial;_paper.Renderer.shadowCastingMode=net?ShadowCastingMode.Off:ShadowCastingMode.On;
                if(net){_netBlock.SetTexture(Shader.PropertyToID("_MainTex"),_paper.Texture);_netBlock.SetColor(ColorId,new Color(1,1,1,.58f));_paper.Renderer.SetPropertyBlock(_netBlock);}else _paper.SetAppearance(_paper.Texture,Color.white,0,Color.white);
                _paper.transform.position=s.Position+(net&&_camera?Vector3.ProjectOnPlane(-_camera.transform.forward,Vector3.up)*.9f:Vector3.zero);if(_camera)_paper.transform.rotation=_camera.transform.rotation;_paper.transform.localScale=Vector3.one*(net?t.NetRadius*.95f:1);}
            float radius=snow?Mathf.Lerp(t.SnowMinRadius,t.SnowMaxRadius,Mathf.Clamp01(s.Age/t.SnowDuration)):net?t.NetRadius:water?t.WaterRadius:1;
            if(snow)
            {
                _ball.position=s.Position;
                _ball.rotation=s.Rotation;
                _ball.localScale=Vector3.one*(radius*2f);
            }
            if(water){_pool.position=s.Position;_pool.localScale=new Vector3(radius*2,.008f,radius*2);_block.SetColor(ColorId,s.Kind==19?new Color(.18f,.86f,1,.78f):new Color(.07f,.47f,1,.57f));_pool.GetComponent<Renderer>().SetPropertyBlock(_block);}

            // ===== 紧密融合成【一整团厚重巨大的 CS:GO 浓烟穹顶】（绝不分散成几团云！） =====
            float bloom=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(s.Age/.42f));
            float fadeOut=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(s.Remaining/.85f));
            float dissipateLift=(1f-fadeOut)*2.0f;
            Vector3 smokeCenter=new Vector3(s.Position.x,0f,s.Position.z);
            for(int i=0;i<SmokePuffCount;i++)
            {
                _csgoPuffs[i].gameObject.SetActive(smoke);
                if(!smoke)continue;
                // 3 层紧紧咬合重叠：中心巨芯(0..3) + 紧密内环(4..10) + 贴地厚云裙(11..17)，整体是一整团 9~10m 宽厚重 CS:GO 烟球！
                float offsetR=i<4?0.65f:(i<11?2.05f:3.15f);
                int ringCount=i<4?4:(i<11?7:7);
                int ringIdx=i<4?i:(i<11?i-4:i-11);
                float baseAngle=(ringIdx*Mathf.PI*2f/ringCount)+(i<4?0.2f:i<11?0.7f:1.3f)+s.RuntimeId*.7f;
                float swirl=baseAngle+now*(i<4?0.16f:-0.10f);
                float dist=offsetR*bloom;
                float yBase=(i<4?2.5f:(i<11?1.85f:1.15f))+(i%3)*.32f;
                float bob=Mathf.Sin(now*1.3f+i*1.2f)*.16f;
                _csgoPuffs[i].position=smokeCenter+new Vector3(Mathf.Sin(swirl)*dist,yBase+bob+dissipateLift,Mathf.Cos(swirl)*dist);
                float puffW=(i<4?6.4f:(i<11?5.1f:4.2f))*Mathf.Lerp(0.25f,1f,bloom);
                float puffH=(i<4?5.0f:(i<11?4.0f:3.1f))*Mathf.Lerp(0.30f,1f,bloom);
                _csgoPuffs[i].localScale=new Vector3(puffW,puffH,puffW*(0.94f+(i%3)*.04f));
                _csgoPuffs[i].rotation=Quaternion.Euler(0f,(swirl*Mathf.Rad2Deg)+now*12f*(i%2==0?1f:-1f),0f);
                float tint=0.84f+(i%3)*0.03f;
                float coreAlpha=(i<11?0.98f:0.93f)*fadeOut;
                _block.SetColor(ColorId,new Color(tint,tint+0.01f,tint+0.025f,coreAlpha));
                _block.SetColor(ShadowColorId,new Color(0.36f,0.40f,0.46f,1f));
                _block.SetFloat(SeedId,i*3.71f+s.RuntimeId*1.3f);
                _block.SetFloat(SoftnessId,i<4?1.05f:1.35f);
                _csgoRenderers[i].SetPropertyBlock(_block);
            }

            // ===== 雪球滚动时的后方飞雪拖尾 + 翻车碎片 =====
            for(int i=0;i<8;i++)
            {
                bool showPuff=carBurst||(snow&&i<5);
                _puffs[i].gameObject.SetActive(showPuff);if(!showPuff)continue;
                if(snow)
                {
                    // 滚动雪球身后扬起的冰雾飞雪尾迹
                    float phase=Mathf.Repeat(now*2.6f+i*.21f,1f);
                    var side=Vector3.Cross(Vector3.up,s.Direction.sqrMagnitude>.01f?s.Direction:Vector3.forward);
                    float spread=(i-2f)*radius*.32f;
                    _puffs[i].position=s.Position-s.Direction*(radius*.85f+phase*2.1f)+side*spread+Vector3.up*(.18f+phase*.95f-radius*.65f);
                    float sz=Mathf.Lerp(radius*.36f,.08f,phase);
                    _puffs[i].localScale=new Vector3(sz,sz*.85f,sz);
                    _block.SetColor(ColorId,new Color(0.92f,0.98f,1f,(1f-phase)*.72f));
                }
                else
                {
                    float angle=i*Mathf.PI*.25f+now*.15f;
                    float distance=s.Age*5;
                    _puffs[i].position=s.Position+new Vector3(Mathf.Sin(angle)*distance,Mathf.Sin(s.Age*3+i)*distance*.4f,Mathf.Cos(angle)*distance);
                    _puffs[i].localScale=new Vector3(.26f,.16f,.24f)*Mathf.Clamp01(s.Remaining*3);
                    _block.SetColor(ColorId,new Color(.35f,.35f,.38f,.85f));
                }
                _puffRenderers[i].SetPropertyBlock(_block);
            }

            // ===== 雪球撞墙/到期【轰然裂开】12 块大雪块与冰渣抛射 =====
            for(int i=0;i<SnowShardCount;i++)
            {
                _snowShards[i].gameObject.SetActive(snowCrack);
                if(!snowCrack)continue;
                float a=i*(Mathf.PI*2f/SnowShardCount)+(s.RuntimeId*.4f);
                float speed=4.2f+(i%3)*1.9f;
                float lift=3.8f+(i%4)*1.1f;
                float tAge=s.Age;
                float y=Mathf.Max(.14f,.55f+lift*tAge-4.9f*tAge*tAge);
                _snowShards[i].position=s.Position+new Vector3(Mathf.Sin(a)*speed*tAge,y,Mathf.Cos(a)*speed*tAge);
                _snowShards[i].rotation=Quaternion.Euler(tAge*360f+i*40f,tAge*280f+i*55f,tAge*220f);
                float sc=Mathf.Clamp01(s.Remaining/.35f)*(i%3==0?.46f:.36f);
                _snowShards[i].localScale=new Vector3(sc,sc*(i%2==0?.72f:1.15f),sc);
            }

            for(int i=0;i<_lines.Length;i++)
            {
                var line=_lines[i];line.enabled=net||water&&i<2||snowCrack&&i<2||s.Kind==14&&i<4||s.Kind==19&&i<5;if(!line.enabled)continue;
                var tint=net?new Color(.08f,.12f,.15f,.72f):snowCrack?(i==0?new Color(.75f,.95f,1f,Mathf.Clamp01(s.Remaining*2.2f)):new Color(1f,1f,1f,Mathf.Clamp01(s.Remaining*2f))):s.Kind==19?(i%2==0?Color.yellow:Color.cyan):new Color(.12f,.72f,1,.8f);line.startColor=line.endColor=tint;
                for(int j=0;j<33;j++)
                {
                    float f=j/32f;Vector3 p;
                    if(net){float lane=(i-4)*radius*.21f;float extent=Mathf.Sqrt(Mathf.Max(0,radius*radius-lane*lane));float across=Mathf.Lerp(-extent,extent,f);p=s.Position+(i%2==0?new Vector3(lane,.28f+Mathf.Sin(f*Mathf.PI)*.8f,across):new Vector3(across,.28f+Mathf.Sin(f*Mathf.PI)*.8f,lane));}
                    else if(s.Kind==14){var side=Vector3.Cross(Vector3.up,s.Direction);float width=(i-1.5f)*.11f*f;p=s.Position+s.Direction*(f*t.WaterRange)+side*width+Vector3.up*(.05f+Mathf.Sin(f*25-now*42)*.06f);}
                    else if(snowCrack){float angle=f*Mathf.PI*2;float r=Mathf.Lerp(0.6f,t.SnowBlastRadius*(i==0?1.05f:.72f),Mathf.Clamp01(s.Age/.32f));p=s.Position+new Vector3(Mathf.Sin(angle)*r,.08f+i*.25f,Mathf.Cos(angle)*r);}
                    else{float angle=f*Mathf.PI*2;p=s.Position+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius+Vector3.up*(water?.025f:0);if(s.Kind==19)p+=Vector3.up*(Mathf.Sin(f*49+now*50)*.1f);}
                    line.SetPosition(j,p);
                }
            }
        }
        private void OnDestroy(){if(--_references==0){if(_fade)Destroy(_fade);if(_flat)Destroy(_flat);if(_csgoSmokeMat)Destroy(_csgoSmokeMat);if(_snowMat)Destroy(_snowMat);if(_iceShardMat)Destroy(_iceShardMat);if(_carRedMat)Destroy(_carRedMat);if(_carGoldMat)Destroy(_carGoldMat);if(_carRubberMat)Destroy(_carRubberMat);if(_carDarkMat)Destroy(_carDarkMat);if(_carLightMat)Destroy(_carLightMat);if(_carChromeMat)Destroy(_carChromeMat);_fade=_flat=_csgoSmokeMat=_snowMat=_iceShardMat=_carRedMat=_carGoldMat=_carRubberMat=_carDarkMat=_carLightMat=_carChromeMat=null;}}
    }
}
