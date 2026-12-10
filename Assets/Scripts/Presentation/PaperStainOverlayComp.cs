using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    /// <summary>One immutable shared stencil material. Owner-alpha gating prevents cross-animal stencil borrowing.</summary>
    [DefaultExecutionOrder(130)]public sealed class PaperStainOverlayComp:MonoBehaviour
    {
        private AnimalEntity _owner;private PaperBillboardVisual _paper;private Transform _root;
        // Indices 0..15: red-cross/paint, 16..27: cat scratches (bits 4..6), 28..35: panda bear paw prints (bits 8..9).
        private readonly PaperStandeeRenderer[] _layers=new PaperStandeeRenderer[36];
        private static Texture2D _scratchTexture,_pandaPawTexture;
        private const int SupportedStainMask=127|256|512;
        private readonly PaperStandeeRenderer[] _targets=new PaperStandeeRenderer[3];
        private StudyDeskPresentationResources _resources;
        public int StainMask{get;private set;}
        public float EraseRemaining{get;private set;}
        public float EraseAmount=>Mathf.Clamp01(EraseRemaining/.18f);
        public int ColourCount=>((StainMask&2)!=0?1:0)+((StainMask&4)!=0?1:0)+((StainMask&8)!=0?1:0);
        public Material StainMaterial=>_resources?_resources.StainStencilMaterial:null;
        public PaperStandeeRenderer StainLayer(int index)=>index>=0&&index<_layers.Length?_layers[index]:null;
        public void Initialize(AnimalEntity owner)=>_owner=owner;
        public void ConfigurePreview(PaperBillboardVisual paper){_paper=paper;EnsureLayers();}
        public void ApplySnapshot(int mask,float erase){StainMask=mask&SupportedStainMask;EraseRemaining=Mathf.Max(0,erase);}
        internal void AddCatScratch()
        {
            if(!_owner||!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            int site=(StainMask&16)==0?0:(StainMask&32)==0?1:(StainMask&64)==0?2:-1;if(site<0)return;
            AddMark(33+site);AnimalEffects.Cue(_owner,133+site,null,0);
        }
        internal void AddPandaPawPrint()
        {
            if(!_owner||!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            int site=(StainMask&256)==0?0:(StainMask&512)==0?1:-1;if(site<0)return;
            AddMark(36+site);AnimalEffects.Cue(_owner,136+site,null,0);
        }
        public void AddMark(int kind)
        {
            if(kind==32){StainMask=0;EraseRemaining=3;return;}
            int before=ColourCount;StainMask|=kind switch{28=>1,29=>2,30=>4,31=>8,33=>16,34=>32,35=>64,36=>256,37=>512,_=>0};
            if(ColourCount>=3&&before<3&&_owner&&ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=_owner.EntityId,Kind=EComedyMetric.PaintPalette,Value=3});
        }
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue cue){if(_owner&&cue.EntityId==_owner.EntityId&&cue.Kind>=128&&cue.Kind<=137){AddMark(cue.Kind-100);if(cue.Kind==132&&cue.Duration>0)EraseRemaining=cue.Duration;}}
        private void EnsureLayers()
        {
            if(!_paper||!_paper.FlipRoot||_root)return;_resources=StudyDeskPresentationResources.Current;if(!_resources||!_resources.StainStencilMaterial)return;
            _root=new GameObject("PersistentStainLayers").transform;_root.SetParent(_paper.FlipRoot,false);
            EnsureScratchTexture();EnsurePandaPawTexture();
            for(int i=0;i<_layers.Length;i++){var node=new GameObject("Stain_"+i);node.transform.SetParent(_root,false);var layer=node.AddComponent<PaperStandeeRenderer>();layer.PaperMaterial=_resources.StainStencilMaterial;layer.QuadMesh=_paper.QuadMesh;layer.EnsureGeometry();layer.Renderer.shadowCastingMode=ShadowCastingMode.Off;layer.Renderer.receiveShadows=false;if(i>=16)layer.Renderer.sortingOrder=i>=28?2:1;node.SetActive(false);_layers[i]=layer;}
        }
        private static Color Ink(int i)=>i switch{0=>new Color(1,.05f,.08f,1),1=>new Color(.05f,.9f,1,.78f),2=>new Color(1,.06f,.67f,.78f),_=>new Color(1,.9f,.03f,.78f)};
        private static void EnsureScratchTexture()
        {
            if(_scratchTexture)return;
            const int size=256;var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float v=y/(float)(size-1),u=x/(float)(size-1);if(v<.12f||v>.88f)continue;
                float t=(v-.12f)/.76f,tip=Mathf.Sin(t*Mathf.PI),width=.025f*tip+.004f;
                for(int claw=0;claw<3;claw++)
                {
                    float centre=.20f+claw*.245f+.10f*t+.045f*Mathf.Sin(t*Mathf.PI);float d=Mathf.Abs(u-centre);
                    if(d>width+.013f*tip)continue;
                    pixels[y*size+x]=d>width?new Color32(18,10,14,255):u<centre?new Color32(255,28,36,255):new Color32(174,8,24,255);break;
                }
            }
            _scratchTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="ThreeInkOutlinedRedCatClaws",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            _scratchTexture.SetPixels32(pixels);_scratchTexture.Apply(false,true);
        }
        private static float EllipseSdf(float u,float v,float cx,float cy,float rx,float ry,float deg)
        {
            float rad=deg*Mathf.Deg2Rad,ca=Mathf.Cos(rad),sa=Mathf.Sin(rad),dx=u-cx,dy=v-cy;
            float lx=(dx*ca+dy*sa)/rx,ly=(-dx*sa+dy*ca)/ry;
            return Mathf.Sqrt(lx*lx+ly*ly)-1f;
        }
        private static void EnsurePandaPawTexture()
        {
            if(_pandaPawTexture)return;
            const int size=256;var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            {
                float v=y/(float)(size-1);
                for(int x=0;x<size;x++)
                {
                    float u=x/(float)(size-1);
                    float pMain=Mathf.Min(
                        Mathf.Min(EllipseSdf(u,v,.50f,.34f,.27f,.17f,0f),EllipseSdf(u,v,.36f,.37f,.17f,.15f,14f)),
                        Mathf.Min(EllipseSdf(u,v,.64f,.37f,.17f,.15f,-14f),EllipseSdf(u,v,.50f,.26f,.18f,.12f,0f)));
                    float pToe=Mathf.Min(
                        Mathf.Min(EllipseSdf(u,v,.21f,.62f,.088f,.115f,22f),EllipseSdf(u,v,.39f,.74f,.092f,.122f,8f)),
                        Mathf.Min(EllipseSdf(u,v,.61f,.74f,.092f,.122f,-8f),EllipseSdf(u,v,.79f,.62f,.088f,.115f,-22f)));
                    float pClaw=Mathf.Min(
                        Mathf.Min(EllipseSdf(u,v,.16f,.76f,.032f,.055f,28f),EllipseSdf(u,v,.37f,.89f,.032f,.058f,10f)),
                        Mathf.Min(EllipseSdf(u,v,.63f,.89f,.032f,.058f,-10f),EllipseSdf(u,v,.84f,.76f,.032f,.055f,-28f)));
                    float d=Mathf.Min(pMain,pToe);
                    if(d<=.14f)
                        pixels[y*size+x]=d>0f?new Color32(24,12,16,255):(v>.36f&&d<-.22f)?new Color32(245,58,66,245):new Color32(208,24,38,245);
                    else if(pClaw<=.22f)
                        pixels[y*size+x]=pClaw>0f?new Color32(26,14,18,255):new Color32(72,22,28,255);
                }
            }
            _pandaPawTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="InkOutlinedPandaBearPawPrint",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            _pandaPawTexture.SetPixels32(pixels);_pandaPawTexture.Apply(false,true);
        }
        private static Vector4 PandaPawParams(int site,bool wholeBody)
        {
            float angle=(site==1?16f:-16f)*Mathf.Deg2Rad,scale=wholeBody?3.1f:2.25f;
            var centre=new Vector2(site==0?.30f:.70f,wholeBody?.78f:.36f)-Vector2.one*.5f;
            float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
            return new Vector4(angle,scale,-(cos*centre.x-sin*centre.y)*scale,-(sin*centre.x+cos*centre.y)*scale);
        }
        private static Vector4 ScratchParams(int site,bool wholeBody)
        {
            float angle=(site==1?12f:-14f)*Mathf.Deg2Rad,scale=wholeBody?3.5f:2.6f;
            var centre=new Vector2(site==0?.28f:site==1?.72f:.5f,site==2?.45f:wholeBody?.78f:.38f)-Vector2.one*.5f;
            float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
            return new Vector4(angle,scale,-(cos*centre.x-sin*centre.y)*scale,-(sin*centre.x+cos*centre.y)*scale);
        }
        private static void Pose(PaperStandeeRenderer layer,PaperStandeeRenderer target)
        {
            if(layer.transform.parent!=target.transform){layer.transform.SetParent(target.transform,false);layer.transform.localRotation=Quaternion.identity;layer.transform.localScale=Vector3.one;}
            if(layer.QuadMesh!=target.QuadMesh||layer.Width!=target.Width||layer.Height!=target.Height){layer.QuadMesh=target.QuadMesh;layer.Width=target.Width;layer.Height=target.Height;layer.EnsureGeometry();layer.Renderer.shadowCastingMode=ShadowCastingMode.Off;layer.Renderer.receiveShadows=false;}
            // Coplanar owner geometry keeps the exact projected silhouette at every view angle.
            // Shader depth bias avoids z-fighting; its face gate draws just one of the two cached sides.
            layer.transform.localPosition=Vector3.zero;
        }
        public void TickPresentation(float dt)
        {
            EraseRemaining=Mathf.Max(0,EraseRemaining-dt);
            if(!_paper&&_owner&&_owner.VisualRig)_paper=_owner.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
            if(!_paper)return;EnsureLayers();if(!_root)return;
            var rig=_paper.LayeredRig;bool rest=_paper.IsCatRestBallVisible,layered=rig&&rig.IsActive&&!rest;var face=_paper.FaceLayer;_targets[0]=rest?_paper.CatRestVisual.Standee:layered?rig.PartRenderer(0):_paper.Standee;_targets[1]=rest?null:layered?rig.PartRenderer(1):face&&face.gameObject.activeInHierarchy?face.Front:null;_targets[2]=!rest&&!layered&&face&&face.gameObject.activeInHierarchy?face.Back:null;
            for(int i=0;i<16;i++)
            {
                int group=i/8,index=i%4;var target=_targets[group==0?0:!layered&&i>=12?2:1];var layer=_layers[i];bool active=(StainMask&(1<<index))!=0&&target&&target.Renderer&&target.Renderer.enabled;
                if(layer.gameObject.activeSelf!=active)layer.gameObject.SetActive(active);if(!active)continue;
                Pose(layer,target);
                layer.SetAppearance(index==0?_resources.RedCross:_resources.PaintSplash,Ink(index),_paper.CurrentFlash,_paper.HitFlashColor);
                // Rotate ink UVs, not the owner mesh. The sampling coordinates of the silhouette remain exact.
                layer.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,new Vector4((index==0?-12:index*41)*Mathf.Deg2Rad,.85f,0,group==0&&layered?-.08f:0),!layered&&group==1?0:i%8<4?-1:1);
            }
            for(int i=16;i<28;i++)
            {
                int site=(i-16)/4,side=(i-16)%4;PaperStandeeRenderer target;
                if(side<2)target=site==2&&layered?_targets[1]:_targets[0];
                else target=!layered&&!rest&&site<2?_targets[side==2?1:2]:null;
                var layer=_layers[i];bool active=(StainMask&(16<<site))!=0&&target&&target.Renderer&&target.Renderer.enabled;
                if(layer.gameObject.activeSelf!=active)layer.gameObject.SetActive(active);if(!active)continue;
                Pose(layer,target);layer.SetAppearance(_scratchTexture,Color.white,_paper.CurrentFlash,_paper.HitFlashColor);
                layer.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,ScratchParams(site,!layered&&side<2),side>=2?0:side==0?-1:1);
            }
            for(int i=28;i<_layers.Length;i++)
            {
                int site=(i-28)/4,side=(i-28)%4;PaperStandeeRenderer target;
                if(side<2)target=_targets[0];
                else target=!layered&&!rest?_targets[side==2?1:2]:null;
                var layer=_layers[i];bool active=(StainMask&(256<<site))!=0&&target&&target.Renderer&&target.Renderer.enabled;
                if(layer.gameObject.activeSelf!=active)layer.gameObject.SetActive(active);if(!active)continue;
                Pose(layer,target);layer.SetAppearance(_pandaPawTexture,Color.white,_paper.CurrentFlash,_paper.HitFlashColor);
                layer.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,PandaPawParams(site,!layered&&side<2),side>=2?0:side==0?-1:1);
            }
            _paper.Standee.SetErasure(EraseAmount);
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        public static void CreateFrozen(Transform parent,int mask,Material material,Mesh mesh,float width,float height)
        {
            var resources=StudyDeskPresentationResources.Current;if(!resources||!resources.StainStencilMaterial)return;
            var head=parent.Find("Head/PreservedArt");var belly=parent.Find("Belly/PreservedArt");
            if(head&&belly){var headRenderer=head.GetComponent<PaperStandeeRenderer>();var bellyRenderer=belly.GetComponent<PaperStandeeRenderer>();CreateOn(headRenderer,mask,resources,true,0);CreateOn(bellyRenderer,mask,resources,true,1);for(int site=0;site<3;site++)CreateScratchOn(site<2?headRenderer:bellyRenderer,mask,site,resources,false);for(int site=0;site<2;site++)CreatePandaPawOn(headRenderer,mask,site,resources,false);}
            else{var target=parent.GetComponent<PaperStandeeRenderer>();if(target&&target.Renderer.enabled){CreateOn(target,mask,resources,false,0);for(int site=0;site<3;site++)CreateScratchOn(target,mask,site,resources,true);for(int site=0;site<2;site++)CreatePandaPawOn(target,mask,site,resources,true);var face=parent.GetComponentInChildren<PaperFaceLayer>();if(face){CreateOn(face.Front,mask,resources,false,1,true);CreateOn(face.Back,mask,resources,false,2,true);for(int site=0;site<2;site++){CreateScratchOn(face.Front,mask,site,resources,false,true);CreateScratchOn(face.Back,mask,site,resources,false,true);CreatePandaPawOn(face.Front,mask,site,resources,false,true);CreatePandaPawOn(face.Back,mask,site,resources,false,true);}}}}
        }
        private static void CreatePandaPawOn(PaperStandeeRenderer target,int mask,int site,StudyDeskPresentationResources resources,bool wholeBody,bool face=false)
        {
            if(!target||(mask&(256<<site))==0)return;EnsurePandaPawTexture();
            for(int side=0;side<(face?1:2);side++)
            {
                var p=new GameObject("PreservedPandaPaw_"+site+"_"+side).AddComponent<PaperStandeeRenderer>();p.PaperMaterial=resources.StainStencilMaterial;Pose(p,target);
                p.Renderer.sortingOrder=2;p.SetAppearance(_pandaPawTexture,Color.white,0,Color.white);p.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,PandaPawParams(site,wholeBody),face?0:side==0?-1:1);
            }
        }
        private static void CreateOn(PaperStandeeRenderer target,int mask,StudyDeskPresentationResources resources,bool layered,int group,bool face=false)
        {
            if(!target)return;
            for(int i=0;i<(face?4:8);i++){int index=i%4;if((mask&(1<<index))==0)continue;var p=new GameObject("PreservedStain_"+(face?4+group*4+i:group*8+i)).AddComponent<PaperStandeeRenderer>();p.PaperMaterial=resources.StainStencilMaterial;Pose(p,target);p.SetAppearance(index==0?resources.RedCross:resources.PaintSplash,Ink(index),0,Color.white);p.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,new Vector4((index==0?-12:index*41)*Mathf.Deg2Rad,.85f,0,group==0&&layered?-.08f:0),face?0:i<4?-1:1);}
        }
        private static void CreateScratchOn(PaperStandeeRenderer target,int mask,int site,StudyDeskPresentationResources resources,bool wholeBody,bool face=false)
        {
            if(!target||(mask&(16<<site))==0)return;EnsureScratchTexture();
            for(int side=0;side<(face?1:2);side++)
            {
                var p=new GameObject("PreservedCatScratch_"+site+"_"+side).AddComponent<PaperStandeeRenderer>();p.PaperMaterial=resources.StainStencilMaterial;Pose(p,target);
                p.Renderer.sortingOrder=1;p.SetAppearance(_scratchTexture,Color.white,0,Color.white);p.SetStainSilhouette(target.CurrentTexture,target.AlphaCutoff,ScratchParams(site,wholeBody),face?0:side==0?-1:1);
            }
        }
    }
}

