using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    [ExecuteAlways,DisallowMultipleComponent,DefaultExecutionOrder(125)]
    public sealed class LayeredPaperRig:MonoBehaviour
    {
        private PaperBillboardVisual _source;private AnimalEntity _owner;private Transform _root;
        private readonly Transform[] _bones=new Transform[8];private readonly PaperStandeeRenderer[] _parts=new PaperStandeeRenderer[8];
        private readonly Mesh[] _spriteMeshes=new Mesh[8];private readonly Vector3[] _rest=new Vector3[8];private readonly Vector2[] _sizes=new Vector2[8];
        private readonly Vector3[] _shoulders=new Vector3[8];private readonly Quaternion[] _restRotations=new Quaternion[8];
        private readonly Vector3[] _posedShoulders=new Vector3[8];private float _catUpright,_catGaitPhase;
        private Vector3 _chairRootOffset,_biteRootOffset;
        private Transform _biteFangs;
        private static Material _biteFangsMat;private static Texture2D _biteFangsTex;private static int _biteFangsRefs;
        private ArticulatedCatRig _articulated;
        private ArtistPaperAnimatorBridge _animBridge;
        public ArticulatedCatRig Articulated=>_articulated&&_set&&_set.UseArticulatedCat?_articulated:null;
        public int RenderPartCount=>_set&&_set.UseArticulatedCat?12:8;
        private bool IsStandingCat=>_set&&!_set.Quadruped&&!_set.UseArticulatedCat&&_owner&&_owner.AnimalConfigId==1004;
        public float QuadrupedUprightBlend=>IsStandingCat?1:Articulated?Articulated.UprightBlend:_catUpright;
        private Vector2 _belly,_velocity;private Vector3 _lastVelocity;private LayeredPaperPartSet _set;private float _hair,_hairVelocity,_clock;
        private CatTailWaveMesh _tailWave;private FullHeadPeekingPupils _peeking;private BossAccessoryLayer _boss;
        private PandaBellyArcLayer _bellyArcs;private PandaNoseBubbleVisual _sleepBubble;private CartoonPopEyeballsVisual _popEyeballs;
        public PandaBellyArcLayer BellyArcs=>_bellyArcs;public PandaNoseBubbleVisual SleepBubble=>_sleepBubble;public CartoonPopEyeballsVisual PopEyeballs=>_popEyeballs;
        public LayeredPaperPartSet Parts=>_set;public Transform Root=>_root;public bool IsActive=>_root&&_root.gameObject.activeSelf;
        public bool WheelLegsVisible=>false;
        public bool SprintLegsVisible=>_set&&(_set.Quadruped||IsStandingCat)&&_owner&&_owner.Cat&&_owner.Cat.IsWheelRunning&&_owner.IsAlive&&!_owner.IsCarried&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator&&!_owner.Cat.IsOverloaded&&!_owner.Cat.IsKicking&&!_owner.Cat.IsBurying&&!_owner.HasStatus(EAnimalStatus.Crushed)&&!_owner.HasStatus(EAnimalStatus.Stun)&&!_owner.HasStatus(EAnimalStatus.Sleep)&&!_owner.HasStatus(EAnimalStatus.Thrown);
        public Vector3 PawGroundPosition(int paw){if(Articulated)return Articulated.FootWorld(paw);var p=_bones[Mathf.Clamp(paw+2,2,5)].position;p.y=_owner.VisualRig.VisualRoot.position.y+.13f*_owner.VisualRig.TotalVisualScale;return p;}
        public Transform Head=>_bones[0];public Transform Belly=>_bones[1];public Transform ArmL=>_bones[2];public Transform ArmR=>_bones[3];public Transform HairTuft=>_bones[7];public Transform Tail=>_bones[6];
        public Transform LegL=>_bones[4];public Transform LegR=>_bones[5];
        public Vector2 BellyDisplacement=>_belly;public Vector2 BellyVelocity=>_velocity;public float HairAngle=>_hair;public float HairVelocity=>_hairVelocity;
        public BossAccessoryLayer BossAccessories=>_boss;public FullHeadPeekingPupils PeekingPupils=>_peeking;
        public bool FullHeadActive=>IsActive&&_set&&_set.UseFullHeadExpressions&&(!_source.FaceLayer||!_source.FaceLayer.CustomTexture)&&(!_source.SkinProfile||!_source.SkinProfile.OverrideFaces);
        public Texture2D CurrentHeadTexture=>_parts[0]?_parts[0].CurrentTexture:null;
        private EFaceExpression BossExpression(EFaceExpression expression,byte state)=>_set&&_set.EnableBossAccessories&&state!=0&&expression==EFaceExpression.Normal?EFaceExpression.AttackOrSmug:expression;
        public EFaceExpression CurrentHeadExpression=>BossExpression(_source?_source.CurrentFaceExpression:EFaceExpression.Normal,_boss?_boss.State:(byte)0);
        public Vector3 HeadTopPosition
        {
            get
            {
                if(!_bones[0])return transform.position;var center=_bones[0].TransformPoint(Vector3.up*_sizes[0].y*.46f);float top=float.NegativeInfinity;
                for(int i=0;i<4;i++){var p=new Vector3(((i&1)==0?-1:1)*_sizes[0].x*.44f,_sizes[0].y*((i&2)==0?.10f:(_set?_set.HeadCrownY:1)),0);top=Mathf.Max(top,_bones[0].TransformPoint(p).y);}
                return new Vector3(center.x,top,center.z);
            }
        }
        public PaperStandeeRenderer PartRenderer(int index)=>index>=8&&index<12&&Articulated?Articulated.LowerRenderer(index-8):index>=0&&index<_parts.Length?_parts[index]:null;
        private LayeredPaperPart Part(int index)=>index switch{0=>_set.Head,1=>_set.Belly,2=>_set.ArmL,3=>_set.ArmR,4=>_set.LegL,5=>_set.LegR,6=>_set.Tail,_=>_set.HairTuft};
        private static string BoneName(int i)=>i switch{0=>"Head",1=>"Belly",2=>"ArmL",3=>"ArmR",4=>"LegL",5=>"LegR",6=>"Tail",_=>"HairTuft"};
        private bool IsEditAuthoringMode()
        {
            if(Application.isPlaying)return false;
            if(transform.root&&transform.root.name=="FiveAnimal_EditPreview_VisualOnly")return true;
#if UNITY_EDITOR
            if(UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject)!=null)return true;
            if(UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject))return true;
#endif
            return false;
        }
        private bool AllBonesValid()
        {
            for(int i=0;i<8;i++)if(!_bones[i]||!_parts[i])return false;
            return true;
        }
        public void Configure(PaperBillboardVisual source,LayeredPaperPartSet set)
        {
            _source=source;_owner=source.GetComponentInParent<AnimalEntity>();if(_set==set&&_root&&AllBonesValid())return;_set=set;if(!set){SetActive(false);return;}
            if(!_root){_root=source.FlipRoot.Find("LayeredPaperRig");if(!_root){_root=new GameObject("LayeredPaperRig").transform;_root.SetParent(source.FlipRoot,false);}}
            var factor=new Vector2(source.Width/Mathf.Max(.1f,set.ReferenceSize.x),source.Height/Mathf.Max(.1f,set.ReferenceSize.y));
            bool preserveEditPreview=IsEditAuthoringMode();
            for(int i=0;i<8;i++)
            {
                var parent=i==7?_bones[0]:_root;bool existed=_bones[i]||parent.Find(BoneName(i));
                if(!_bones[i]){_bones[i]=parent.Find(BoneName(i));if(!_bones[i]){_bones[i]=new GameObject(BoneName(i)).transform;_bones[i].SetParent(parent,false);}}
                if(!_parts[i]){var art=_bones[i].Find("Art");if(!art){art=new GameObject("Art").transform;art.SetParent(_bones[i],false);}_parts[i]=art.GetComponent<PaperStandeeRenderer>();if(!_parts[i])_parts[i]=art.gameObject.AddComponent<PaperStandeeRenderer>();}
                var entry=Part(i);_rest[i]=new Vector3(entry.Position.x*factor.x,entry.Position.y*factor.y,entry.Position.z);_sizes[i]=Vector2.Scale(entry.Size,factor);
                _parts[i].PaperMaterial=source.PaperMaterial;_parts[i].QuadMesh=source.QuadMesh;_parts[i].Texture=entry.ResolvedTexture;
                if(!preserveEditPreview||!existed){_parts[i].Width=_sizes[i].x;_parts[i].Height=_sizes[i].y;}
                if(_spriteMeshes[i]){ReleaseMesh(_spriteMeshes[i]);_spriteMeshes[i]=null;}
                if(entry.Sprite)
                {
                    var sprite=entry.Sprite;var points=sprite.vertices;var vertices=new Vector3[points.Length];var normals=new Vector3[points.Length];var bounds=sprite.bounds;var raw=sprite.triangles;var triangles=new int[raw.Length];
                    for(int j=0;j<points.Length;j++){vertices[j]=new Vector3((points[j].x-bounds.center.x)/Mathf.Max(.001f,bounds.size.x),(points[j].y-bounds.min.y)/Mathf.Max(.001f,bounds.size.y),0);normals[j]=Vector3.back;}
                    for(int j=0;j<raw.Length;j++)triangles[j]=raw[j];var mesh=new Mesh{name="CachedSpritePartMesh"};mesh.vertices=vertices;mesh.uv=sprite.uv;mesh.normals=normals;mesh.triangles=triangles;mesh.RecalculateBounds();_spriteMeshes[i]=mesh;_parts[i].QuadMesh=mesh;
                }
                var userRot=Mathf.Abs(entry.RotationZ)>.01f?Quaternion.Euler(0,0,entry.RotationZ):Quaternion.identity;
                _restRotations[i]=userRot;
                Quaternion armBasis=Quaternion.identity;
                if(i==2||i==3)
                {
                    var grip=set.UseAuthoredLimbAnchors?entry.GripUV:new Vector2(.5f,0);var delta=Vector2.Scale(entry.ShoulderUV-grip,_sizes[i]);var shoulderOffset=new Vector3(delta.x,delta.y,0);
                    _shoulders[i]=_rest[i]+userRot*shoulderOffset;_posedShoulders[i]=_shoulders[i];armBasis=Quaternion.FromToRotation(shoulderOffset,Vector3.up);
                    _restRotations[i]=userRot*Quaternion.Inverse(armBasis);
                }
                if(preserveEditPreview&&existed)
                {
                    _parts[i].EnsureGeometry();
                    _parts[i].SetAppearance(entry.ResolvedTexture,Color.white,0,Color.white);
                    if(_parts[i].Renderer)_parts[i].Renderer.enabled=entry.ResolvedTexture;
                    continue;
                }
                // Hair must rotate around its opaque ink root, not the transparent bottom of its PNG.
                bool anchored=i==7||(set.UseAuthoredLimbAnchors&&(i==2||i==3));
                _parts[i].EnsureGeometry();_parts[i].transform.localPosition=anchored?new Vector3((.5f-entry.GripUV.x)*_sizes[i].x,-entry.GripUV.y*_sizes[i].y,0):Vector3.zero;
                _parts[i].transform.localRotation=Quaternion.identity;
                if(i==2||i==3)
                {
                    _parts[i].transform.localPosition=armBasis*_parts[i].transform.localPosition;_parts[i].transform.localRotation=armBasis;
                }
                _parts[i].SetAppearance(entry.ResolvedTexture,Color.white,0,Color.white);if(_parts[i].Renderer)_parts[i].Renderer.enabled=entry.ResolvedTexture;_bones[i].localPosition=_rest[i];_bones[i].localRotation=_restRotations[i];
            }
            // BuildPipeline may clone and dispose ExecuteAlways previews. Mutable tail meshes belong only to runtime actors.
            if((set.Quadruped||IsStandingCat)&&Application.isPlaying){_tailWave??=new CatTailWaveMesh();_parts[6].QuadMesh=_tailWave.Mesh;_parts[6].EnsureGeometry();}
            _articulated=GetComponent<ArticulatedCatRig>();if(set.UseArticulatedCat&&!_articulated)_articulated=gameObject.AddComponent<ArticulatedCatRig>();if(_articulated)_articulated.Configure(this,source,set);
            if(source.FaceLayer)source.FaceLayer.gameObject.name="Face";
            _bellyArcs=_bones[1].GetComponent<PandaBellyArcLayer>();
            if((set.BellyArcUpper&&set.BellyArcLower)||_bellyArcs){if(!_bellyArcs)_bellyArcs=_bones[1].gameObject.AddComponent<PandaBellyArcLayer>();_bellyArcs.Configure(set,_sizes[1],source.QuadMesh);}
            _sleepBubble=_bones[0].GetComponent<PandaNoseBubbleVisual>();
            if(_owner&&_owner.Cat){var fx=GetComponent<CatCombatPresentation>();if(!fx)fx=gameObject.AddComponent<CatCombatPresentation>();fx.Initialize(_owner);}
            if((_owner&&_owner.AnimalConfigId==1001)||_sleepBubble){if(!_sleepBubble)_sleepBubble=_bones[0].gameObject.AddComponent<PandaNoseBubbleVisual>();_sleepBubble.Configure(_owner,_sizes[0],source.QuadMesh);}
            if(_owner&&_owner.AnimalConfigId==1002&&!_biteFangs&&Application.isPlaying)
            {
                _biteFangsRefs++;
                if(!_biteFangsTex)_biteFangsTex=Resources.Load<Texture2D>("VFX/VFX_ShibaBiteFangs");
                if(!_biteFangsMat){var sh=Shader.Find("Sprites/Default");if(!sh)sh=Shader.Find("Unlit/Transparent");_biteFangsMat=new Material(sh){name="Shared_ShibaBiteFangs",renderQueue=3130};if(_biteFangsTex)_biteFangsMat.mainTexture=_biteFangsTex;}
                var fg=GameObject.CreatePrimitive(PrimitiveType.Quad);fg.name="ShibaExposedBiteFangs";fg.transform.SetParent(_bones[0],false);
                var fc=fg.GetComponent<Collider>();if(fc){fc.enabled=false;Destroy(fc);}
                var fr=fg.GetComponent<Renderer>();if(fr){fr.sharedMaterial=_biteFangsMat;fr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fr.receiveShadows=false;}
                fg.SetActive(false);_biteFangs=fg.transform;
            }
            _peeking=_bones[0].GetComponent<FullHeadPeekingPupils>();if(!_peeking)_peeking=_bones[0].gameObject.AddComponent<FullHeadPeekingPupils>();_peeking.Configure(set,_sizes[0],source.PaperMaterial,source.QuadMesh);
            _popEyeballs=_bones[0].GetComponent<CartoonPopEyeballsVisual>();if(!_popEyeballs)_popEyeballs=_bones[0].gameObject.AddComponent<CartoonPopEyeballsVisual>();_popEyeballs.Configure(_owner,set,_sizes[0],source.PaperMaterial,source.QuadMesh);
            _boss=_bones[0].GetComponent<BossAccessoryLayer>();if(set.EnableBossAccessories&&!_boss)_boss=_bones[0].gameObject.AddComponent<BossAccessoryLayer>();if(_boss)_boss.Configure(_owner,source,set,_sizes[0]);
            if(set.CustomAnimatorController){_animBridge??=new ArtistPaperAnimatorBridge();_animBridge.Configure(_root,set.CustomAnimatorController);}
            else if(_animBridge!=null)_animBridge.Configure(_root,null);
            ResetSpring();
        }
        public void SetActive(bool active)
        {
            if(!_root)return;if(_source&&_source.FaceLayer){var parent=active?_root:_source.FlipRoot;if(_source.FaceLayer.transform.parent!=parent){_source.FaceLayer.transform.SetParent(parent,false);_source.FaceLayer.transform.localPosition=Vector3.zero;_source.FaceLayer.transform.localScale=Vector3.one;}}
            if(_root.gameObject.activeSelf!=active)_root.gameObject.SetActive(active);if(_source&&_source.FaceLayer)_source.FaceLayer.SetFullHeadPresentation(FullHeadActive);
        }
        public void ResetSpring(){_belly=_velocity=Vector2.zero;_lastVelocity=Vector3.zero;_hair=_hairVelocity=0;}
        [ContextMenu("Apply Layered Part Set Preview")]
        public void ApplyPartSetPreview(){var set=_set;_set=null;if(_source)Configure(_source,set);}
        public void CreateFrozenCopy(Transform parent,Color tint,float erasure=0)=>CreateFrozenCopy(parent,tint,erasure,CurrentHeadExpression,_boss?_boss.State:(byte)0);
        public void CreateFrozenCopy(Transform parent,Color tint,float erasure,EFaceExpression expression,byte bossState)
        {
            if(!AllBonesValid()&&_source&&_set){var s=_set;_set=null;Configure(_source,s);}
            if(!AllBonesValid())return;
            expression=BossExpression(expression,bossState);
            parent.localRotation=Quaternion.identity;
            Transform headCopy=null;
            for(int i=0;i<8;i++){if(!Part(i).ResolvedTexture)continue;var bone=new GameObject(_bones[i].name).transform;bone.SetParent(i==7&&headCopy?headCopy:parent,false);bone.localPosition=_rest[i];bone.localRotation=_restRotations[i];bone.localScale=Vector3.one;if(i==0)headCopy=bone;
                var art=new GameObject("PreservedArt").AddComponent<PaperStandeeRenderer>();art.transform.SetParent(bone,false);art.transform.localPosition=_parts[i].transform.localPosition;art.transform.localRotation=_parts[i].transform.localRotation;art.PaperMaterial=_parts[i].PaperMaterial;art.QuadMesh=_parts[i].QuadMesh;art.Texture=i==0&&FullHeadActive?_set.FullHeads.Resolve(expression):Part(i).ResolvedTexture;art.Width=_sizes[i].x;art.Height=_sizes[i].y;art.EnsureGeometry();art.SetLightingCeiling(_set.LightingCeiling);var preservedTint=tint;if(_set.UseArticulatedCat&&(i==3||i==5)){preservedTint.r*=_set.FarLegTint;preservedTint.g*=_set.FarLegTint;preservedTint.b*=_set.FarLegTint;}art.SetAppearance(art.Texture,preservedTint,0,Color.white);
                if((i==4||i==5)&&Part(i).ContactHull!=null&&Part(i).ContactHull.Length>0){var hull=Part(i).ContactHull;float min=float.PositiveInfinity;for(int p=0;p<hull.Length;p++)min=Mathf.Min(min,bone.localPosition.y+art.transform.localPosition.y+hull[p].y*_sizes[i].y);if(min<0.008f)bone.localPosition+=Vector3.up*(0.008f-min);}
                if(i==1){art.SetErasure(erasure);PandaBellyArcLayer.CreateFrozen(bone,_set,_sizes[i],_source.QuadMesh,tint,erasure);}}
            if(headCopy&&FullHeadActive&&expression==EFaceExpression.CrushedPeek){var eyes=headCopy.gameObject.AddComponent<FullHeadPeekingPupils>();eyes.Configure(_set,_sizes[0],_source.PaperMaterial,_source.QuadMesh);eyes.Tick(true,0,tint,0,Color.white);eyes.AutoAnimate=true;}
            if(headCopy&&_boss)_boss.CreateFrozen(headCopy,bossState);
            if(Articulated)Articulated.CreateFrozen(parent,tint,erasure);
        }
        public void TickRig(float dt)
        {
            if(!IsActive||!_source||!_set)return;
            if(!AllBonesValid()){var s=_set;_set=null;Configure(_source,s);if(!AllBonesValid())return;}
            if(_source.IsVisualHitStopped)dt=0;_clock+=dt;
            _root.localPosition-=_chairRootOffset;_chairRootOffset=Vector3.zero;
            _root.localPosition-=_biteRootOffset;_biteRootOffset=Vector3.zero;
            _root.localScale=new Vector3(1,1,Mathf.Abs(_source.FlipAngle)>90?-1:1);_root.localRotation=Quaternion.identity;
            float phase=_source.WalkPhase*(_owner&&_owner.AnimalConfigId==1003?.42f:1);var velocity=_owner?_owner.PresentationVelocity:Vector3.zero;float speed=new Vector2(velocity.x,velocity.z).magnitude;
            float movement=Mathf.Clamp01(speed/Mathf.Max(.1f,_owner?_owner.MoveSpeed:5));bool weak=_owner&&_owner.StudyStatus&&_owner.StudyStatus.IsWeak;
            var acceleration=dt>.0001f?(velocity-_lastVelocity)/Mathf.Max(.005f,dt):Vector3.zero;_lastVelocity=velocity;
            var target=new Vector2(Mathf.Sin(phase)*_set.BellyWalkLag*movement-Mathf.Clamp(acceleration.x,-20,20)*.0015f,Mathf.Sin(phase*2)*_set.BellyVerticalLag*movement);
            float remaining=Mathf.Min(.06f,Mathf.Max(0,dt)),omega=2*Mathf.PI*_set.BellySpringFrequency;
            float hairTarget=Mathf.Sin(phase)*_set.HairWalkAngle*movement-Mathf.Clamp(acceleration.x,-20,20)*_set.HairAccelerationGain;
            if(_source.IsHurtFaceActive||_source.IsHissPerforming||CurrentHeadExpression==EFaceExpression.ScaredOrLifted)hairTarget+=16+Mathf.Sin(_clock*60)*12;
            var chair=_source.ChairOrbit;if(chair&&chair.IsVerticalChairSwing)hairTarget+=chair.SwingAge<chair.WindupDuration?-30*Mathf.Clamp01(chair.SwingAge/chair.WindupDuration):45*Mathf.Sin(Mathf.Clamp01((chair.SwingAge-chair.WindupDuration)/Mathf.Max(.01f,chair.SweepDuration))*Mathf.PI);
            float hairOmega=2*Mathf.PI*_set.HairSpringFrequency;
            for(int i=0;i<12&&remaining>0;i++){float step=Mathf.Min(1f/180,remaining);_velocity+=(omega*omega*(target-_belly)-2*_set.BellyDamping*omega*_velocity)*step;_belly+=_velocity*step;_hairVelocity+=(hairOmega*hairOmega*(hairTarget-_hair)-2*_set.HairDamping*hairOmega*_hairVelocity)*step;_hair+=_hairVelocity*step;remaining-=step;}
            _belly.x=Mathf.Clamp(_belly.x,-.16f,.16f);_belly.y=Mathf.Clamp(_belly.y,-.12f,.12f);_hair=Mathf.Clamp(_hair,-70,70);
            for(int i=0;i<8;i++){_bones[i].localPosition=_rest[i];_bones[i].localRotation=_restRotations[i];_bones[i].localScale=Vector3.one;_posedShoulders[i]=_shoulders[i];}
            float inflate=_source.IsDigestingVisual?(1+Mathf.Sin(_source.AttackPresentationTime*16)*.25f)*_set.DigestionInflation:0;float flesh=Mathf.Sin(phase*2)*_set.BellyWalkSquash*movement;
            bool sleeping=_owner&&_owner.HasStatus(EAnimalStatus.Sleep);bool crushed=_source.IsPancakePresentation;
            float idleWeight=(1-movement)*(sleeping||crushed||weak?0:1);
            float breathFreq=IsStandingCat?3.6f:2.1f;float breath=Mathf.Sin(_clock*breathFreq)*idleWeight;
            float breathSquash=breath*(IsStandingCat?.028f:.024f);
            _bones[1].localPosition+=new Vector3(_belly.x,_belly.y+breath*(IsStandingCat?.007f:.010f),0);
            _bones[1].localScale=new Vector3((1+inflate+Mathf.Abs(_belly.x)*.5f+breathSquash*.6f)/Mathf.Sqrt(1+flesh),1+inflate*.75f-Mathf.Abs(_belly.x)*.3f+flesh+breathSquash,1);
            bool swagger=_set.EnableBossAccessories&&_boss&&_boss.State==1&&!weak&&CurrentHeadExpression==EFaceExpression.AttackOrSmug&&!crushed;
            float bossWalkRock=swagger?Mathf.Sin(phase)*4.2f*movement:0;
            if(swagger){_bones[1].localPosition+=new Vector3(0,.005f,0);_root.localRotation=Quaternion.Euler(0,0,bossWalkRock);_bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1.022f,.99f,1));}
            if(!_set.Quadruped)SyncAttachmentsToBelly(false);
            float headBreathY=Mathf.Sin(_clock*breathFreq-.55f)*idleWeight*(IsStandingCat?.008f:.010f);
            float headBreathRot=Mathf.Sin(_clock*breathFreq-.75f)*idleWeight*(IsStandingCat?2.2f:1.8f);
            var headOffset=weak?new Vector3(.025f,-.045f,-.001f):new Vector3(0,(swagger?.008f:0)+headBreathY,0);_bones[0].localPosition+=headOffset;_bones[0].localRotation=_restRotations[0]*Quaternion.Euler(0,0,weak?-9:(Mathf.Sin(phase*.5f)*(swagger?4.8f:2.2f)*movement-bossWalkRock*.45f+headBreathRot));
            if(FullHeadActive&&(CurrentHeadExpression==EFaceExpression.CrushedPeek||(CurrentHeadExpression==EFaceExpression.HeadacheSquint&&crushed)))_bones[0].localScale=new Vector3(1,.68f/Mathf.Max(.2f,_source.PoseRoot.localScale.y),1);
            if(_source.FaceLayer){_source.FaceLayer.transform.localPosition=headOffset;_source.FaceLayer.transform.localScale=weak?new Vector3(.86f,.95f,1):Vector3.one;_source.FaceLayer.SetFullHeadPresentation(FullHeadActive);}
            for(int i=4;i<=5;i++){float side=i==4?1:-1;_bones[i].localRotation=_restRotations[i]*Quaternion.Euler(0,0,Mathf.Sin(phase*side)*(weak?5:swagger?22:18)*movement);_bones[i].localPosition+=Vector3.up*Mathf.Max(0,Mathf.Sin(phase*side))*(weak?.015f:swagger?.055f:.045f)*movement;}
            _bones[6].localRotation=_restRotations[6]*Quaternion.Euler(0,0,sleeping?Mathf.Sin(_clock*1.5f)*4:Mathf.Sin(phase*.75f)*16*movement+Mathf.Sin(_clock*2.2f)*4*idleWeight);_bones[7].localRotation=_restRotations[7]*Quaternion.Euler(0,0,_hair+breath*3.5f);
            if(_set.Quadruped&&!_set.UseArticulatedCat)TickQuadruped(dt,phase,movement);
            var props=_owner?_owner.ComedyProps:_source.GetComponent<AnimalComedyPropAttachComp>();if(props){props.SetLayeredPaws(true);if(props.PawPose==EPawPose.Idle&&_set.UseAuthoredLimbAnchors){if(!_set.Quadruped){float armSwing=Mathf.Sin(phase)*(swagger?13:8)*movement+Mathf.Sin(_clock*breathFreq-.4f)*2.4f*idleWeight;SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,armSwing),Vector3.one);SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,-armSwing),Vector3.one);}}else if(props.PawPose!=EPawPose.Hidden){bool reversed=Mathf.Abs(_source.FlipAngle)>90;AimArm(2,reversed?props.RightPawWorldPosition:props.LeftPawWorldPosition);AimArm(3,reversed?props.LeftPawWorldPosition:props.RightPawWorldPosition);}}
            if(_boss&&_boss.BriefcaseVisible&&props&&props.PawPose==EPawPose.Idle)AimArm(3,_root.TransformPoint(AttachToBelly(_rest[3])+Vector3.right*.12f+Vector3.up*(Mathf.Sin(phase*2)*.020f*movement+breath*.008f)));
            if(_owner&&_owner.Panda&&_source.IsPandaSpinVisual)
            {
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1.08f,.95f,1));
                _root.localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*38f)*2.5f);SyncAttachmentsToBelly(false);
                float flare=(_owner.Panda.SpinCombo==3?82f:74f)+Mathf.Sin(_clock*48f)*3f;
                SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-flare),Vector3.one);SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,flare),Vector3.one);
            }
            else if(IsStandingCat)TickStandingCat(dt,phase,movement,props);
            else if(_owner&&_owner.AnimalConfigId==1005)
            {
                bool handsFree=!props||props.PawPose==EPawPose.Idle||props.PawPose==EPawPose.Hidden;
                var rooster=_owner.Seagull;
                bool kicking=rooster&&rooster.IsRoosterKicking;
                bool dashing=rooster&&rooster.IsIronShoulderDashing;
                bool slamming=rooster&&rooster.IsBasketballSlamming;
                bool holdingBall=props&&props.HeldBasketball;
                bool angry=kicking||dashing||CurrentHeadExpression==EFaceExpression.Hiss||CurrentHeadExpression==EFaceExpression.ScaredOrLifted||_source.IsHurtFaceActive;
                float strut=Mathf.Sin(phase)*4.5f*movement;
                float rootLean=dashing?-34f+Mathf.Sin(_clock*61f)*4f:kicking?-24f+Mathf.Sin(_clock*55f)*3f:slamming?-16f:angry?Mathf.Sin(_clock*46f)*4.5f:strut;
                if(kicking||dashing){_bones[1].localPosition+=new Vector3(dashing?.10f:.06f,dashing?-.035f:-.02f,0);_bones[1].localScale=Vector3.Scale(_bones[1].localScale,dashing?new Vector3(1.23f,.84f,1):new Vector3(1.14f,.90f,1));}
                _root.localRotation=Quaternion.Euler(0,0,rootLean);
                SyncAttachmentsToBelly(false);
                _bones[0].localRotation*=Quaternion.Euler(0,0,dashing?23f:kicking?16f+Mathf.Sin(_clock*31f)*2f:angry?Mathf.Sin(_clock*58f)*6f:-strut*.45f+Mathf.Sin(_clock*2.6f)*3f*idleWeight);
                if(kicking||dashing)
                {
                    // Tucked shoulders and planted, staggered legs. All torso lean is on _root.
                    if(handsFree){SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,dashing?-37f:-27f),new Vector3(1,.96f,1));SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,dashing?17f:11f),Vector3.one);}
                    _bones[4].localPosition=AttachToBelly(_rest[4])+Vector3.left*(dashing?.10f:.06f);
                    _bones[5].localPosition=AttachToBelly(_rest[5])+Vector3.right*(dashing?.10f:.06f);
                    _bones[4].localRotation=_restRotations[4]*Quaternion.Euler(0,0,dashing?18f:12f);_bones[4].localScale=Vector3.one;
                    _bones[5].localRotation=_restRotations[5]*Quaternion.Euler(0,0,dashing?-13f:-8f);_bones[5].localScale=Vector3.one;
                    _bones[6].localRotation=Quaternion.Euler(0,0,16f+Mathf.Sin(_clock*30f)*5f);
                }
                else if(handsFree)
                {
                    float flap=dashing?36f:angry?28f+Mathf.Sin(_clock*52f)*24f:holdingBall?12f+Mathf.Sin(_clock*10f)*14f:Mathf.Sin(phase*2f)*18f*movement+Mathf.Sin(_clock*2.6f)*4f*idleWeight;
                    SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-flap),Vector3.one);SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,flap),Vector3.one);
                }
            }
            else if(_owner&&_owner.AnimalConfigId==1003)
            {
                // Ice-Age Scrat Squirrel: synchronized bouncy hop gait + energetic wagging big tail + acorn cheek puff!
                bool handsFree=!props||props.PawPose==EPawPose.Idle||props.PawPose==EPawPose.Hidden;
                float hopArc=Mathf.Abs(Mathf.Sin(phase));
                float tailWag=Mathf.Sin(_clock*(movement>.1f?10f:4.8f))*(movement>.1f?28f:14f)+hopArc*24f*movement;
                _root.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-6f,4f,hopArc)*movement);
                SyncAttachmentsToBelly(false);
                if(_owner.Squirrel&&_owner.Squirrel.StoredNuts>0){float puff=1f+_owner.Squirrel.StoredNuts*.055f;_bones[0].localScale=Vector3.Scale(_bones[0].localScale,new Vector3(puff,1f+_owner.Squirrel.StoredNuts*.02f,1));}
                _bones[6].localRotation=Quaternion.Euler(0,0,tailWag);
                if(movement>.08f)
                {
                    float kick=Mathf.Lerp(18f,-32f,hopArc)*movement;
                    _bones[4].localRotation=Quaternion.Euler(0,0,kick);
                    _bones[5].localRotation=Quaternion.Euler(0,0,kick*.9f);
                }
                if(handsFree)
                {
                    float clutch=16f+Mathf.Sin(_clock*14f)*6f*(movement+.35f);
                    SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,clutch),Vector3.one);
                    SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,-clutch),Vector3.one);
                }
            }
            else if(_owner&&_owner.AnimalConfigId==1002)
            {
                // Stubborn Tough-Guy Shiba: cocky chest-out swagger, tilted bruised smirk & fast spinning tail!
                var shiba=_owner.Beetle;
                bool macho=shiba&&shiba.IsInflated;
                bool smirking=shiba&&shiba.SmirkRemaining>0;
                float strut=Mathf.Sin(phase)*(macho?7f:4.5f)*movement;
                _root.localRotation=Quaternion.Euler(0,0,strut);
                SyncAttachmentsToBelly(false);
                if(smirking)_bones[0].localRotation*=Quaternion.Euler(0,0,8f+Mathf.Sin(_clock*5f)*3f);
                if(shiba&&shiba.IsBiting)
                {
                    // 头死死咬在目标身上，身体在后面水平悬空像小旗子一样疯狂飘甩 + 双脚蹬空气 + 露出大白尖牙！
                    float sideSign=1f;
                    float victimSpeed=0f;
                    if(shiba.BiteTarget)
                    {
                        var toVictim=_root.parent.InverseTransformPoint(shiba.BiteTarget.transform.position);
                        if(Mathf.Abs(toVictim.x)>.005f)sideSign=toVictim.x>=0f?1f:-1f;
                        var vv=shiba.BiteTarget.PresentationVelocity;
                        victimSpeed=new Vector2(vv.x,vv.z).magnitude;
                    }
                    float flutterAmp=8f+Mathf.Clamp(victimSpeed*1.9f,0f,14f)+shiba.BiteShake*42f;
                    float flutter=Mathf.Sin(_clock*22f)*flutterAmp+Mathf.Sin(_clock*54f)*(3f+shiba.BiteShake*18f);
                    float tiltDeg=-sideSign*(66f+Mathf.Clamp(victimSpeed*1.6f,0f,12f))+flutter;
                    var rot=Quaternion.Euler(0,0,tiltDeg);
                    // 身体微微被拉长，双腿在空中高频扑腾，尾巴疯狂甩动
                    _bones[1].localScale=new Vector3(.92f,1.12f+Mathf.Sin(_clock*28f)*.05f,1f);
                    SyncAttachmentsToBelly(false);
                    // 头部略微反向回正并高频啃咬
                    _bones[0].localRotation=_restRotations[0]*Quaternion.Euler(0,0,sideSign*28f+Mathf.Sin(_clock*34f)*9f);
                    _bones[0].localScale=new Vector3(1.06f,.96f+Mathf.Abs(Mathf.Sin(_clock*26f))*.08f,1f);
                    // 双手抱/挠向目标方向，双脚悬空疯狂踢蹬
                    SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-42f+Mathf.Sin(_clock*30f)*16f),Vector3.one);
                    SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,42f-Mathf.Sin(_clock*30f)*16f),Vector3.one);
                    _bones[4].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*34f)*36f);
                    _bones[5].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*34f+Mathf.PI)*36f);
                    _bones[6].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*42f)*42f);
                    // 以头部/嘴部为圆心锚定到目标身上，让整条狗身子往外水平飘在半空！
                    var headAnchor=_rest[0]+Vector3.up*(_sizes[0].y*.42f);
                    var clampSpot=new Vector3(sideSign*.44f,.78f,-.04f);
                    _biteRootOffset=clampSpot-rot*headAnchor;
                    _root.localPosition+=_biteRootOffset;
                    _root.localRotation=rot;
                    if(_biteFangs&&_biteFangsTex)
                    {
                        if(!_biteFangs.gameObject.activeSelf)_biteFangs.gameObject.SetActive(true);
                        float chomp=Mathf.Abs(Mathf.Sin(_clock*26f));
                        _biteFangs.localPosition=new Vector3(sideSign*.04f,_sizes[0].y*.24f,-.055f);
                        _biteFangs.localRotation=Quaternion.Euler(0,0,-sideSign*10f+Mathf.Sin(_clock*34f)*5f);
                        _biteFangs.localScale=new Vector3(_sizes[0].x*.58f,_sizes[0].y*(.28f+chomp*.14f),1f);
                    }
                }
                else
                {
                    if(_biteFangs&&_biteFangs.gameObject.activeSelf)_biteFangs.gameObject.SetActive(false);
                    if(shiba&&shiba.IsPouncing)
                    {
                        bool launch=shiba.IsPounceDashing;
                        _root.localRotation=Quaternion.Euler(0,0,launch?-26:shiba.PouncePhase==1?12:-12);
                        _bones[1].localScale=Vector3.Scale(_bones[1].localScale,launch?new Vector3(1.20f,.82f,1):new Vector3(1.12f,.72f,1));
                        SyncAttachmentsToBelly(false);
                        _bones[0].localRotation*=Quaternion.Euler(0,0,launch?10:-5);
                        SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,launch?-48:-18),Vector3.one);
                        SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,launch?48:18),Vector3.one);
                    }
                }
                if(!(shiba&&shiba.IsBiting))_bones[6].localRotation=Quaternion.Euler(0,0,macho?_clock*540f:Mathf.Sin(_clock*(movement>.1f?16f:5.5f))*(movement>.1f?26f:11f));
            }
            if(_owner&&_owner.Beetle&&!_owner.Beetle.IsBiting&&!_owner.Beetle.IsPouncing){SyncAttachmentsToBelly(false);_root.localRotation=Quaternion.Euler(0,0,_owner.Beetle.IsInflated?Mathf.Sin(phase)*4*movement:0);}
            if(_owner&&_owner.Squirrel){float full=_owner.Squirrel.StoredNuts;_bones[0].localScale=Vector3.Scale(_bones[0].localScale,new Vector3(1+full*ArenaAnimals.Config.AllStarCombatTuning.Current.HeadGrowthPerNut,1+full*.018f,1));}
            if(!_set.Quadruped&&!_set.UseArticulatedCat)
            {
                if(props&&props.PawPose!=EPawPose.Idle&&props.PawPose!=EPawPose.Hidden){bool reversed=Mathf.Abs(_source.FlipAngle)>90;AimArm(2,reversed?props.RightPawWorldPosition:props.LeftPawWorldPosition);AimArm(3,reversed?props.LeftPawWorldPosition:props.RightPawWorldPosition);}
                else for(int i=2;i<=3;i++)SetArmPose(i,_bones[i].localRotation,_bones[i].localScale);
            }
            if(_owner&&_owner.AnimalConfigId==1005&&props&&props.PawPose==EPawPose.Idle&&props.HeldBasketball is BasketballWeapon heldBall&&!_source.IsChairLaydown)
            {
                // Keep the right shoulder welded, aim only the right paw at the ball.
                // The left wing guards the chest instead of reaching over the crown.
                AimArm(3,heldBall.PalmPosition);
                SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-17f+Mathf.Sin(phase)*5f*movement),Vector3.one);
            }
            if(Articulated)Articulated.TickRig(dt,phase,movement);
            if(Articulated&&_tailWave!=null){float tailFrequency=_owner&&_owner.Cat&&_owner.Cat.IsTrickSmug?17:SprintLegsVisible?10:2.3f;_tailWave.Tick(_clock,tailFrequency,CatCombatTuning.Current.TailWaveAmplitude);}
            if(_source.IsChairLaydown)ApplyChairLaydown();
            else
            {
                float rebound=_source.ChairRecoverPulse;
                if(Mathf.Abs(rebound)>.001f){_bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1-rebound*.05f,1+rebound*.08f,1));SyncAttachmentsToBelly(false);for(int i=2;i<=3;i++)SetArmPose(i,_bones[i].localRotation,_bones[i].localScale);}
                if(_owner&&_owner.Squirrel&&_source.StuffMouthProgress>=0)ApplyStuffMouth(_source.StuffMouthProgress);
            }
            if(_animBridge!=null&&_animBridge.HasController)
            {
                if(_animBridge.TryEvaluate(dt,speed,_source,_owner))
                {
                    _root.localRotation=Quaternion.identity;
                }
            }
            var tint=_source.CurrentBodyTint;float flash=_source.CurrentFlash,erase=_owner&&_owner.Stains?_owner.Stains.EraseAmount:0;
            bool eyesPopping=_popEyeballs&&_popEyeballs.IsActive&&FullHeadActive&&!_source.IsCatRestBallVisible;
            if(eyesPopping){_bones[0].localRotation*=Quaternion.Euler(0,0,Mathf.Sin(_clock*68)*6f);_bones[0].localScale=Vector3.Scale(_bones[0].localScale,new Vector3(1.06f,.95f,1));}
            var headExpr=eyesPopping?EFaceExpression.CrushedPeek:CurrentHeadExpression;
            bool inCar=_owner&&_owner.ActiveProp&&_owner.ActiveProp.Batch2&&_owner.ActiveProp.Batch2.CarRemaining>0;
            if(inCar)
            {
                float carBounce=Mathf.Sin(_clock*28f)*.018f;
                _root.localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*16f)*2.4f);
                _bones[1].localPosition=_rest[1]+Vector3.up*(.14f+carBounce);
                _bones[1].localRotation=Quaternion.identity;
                _bones[1].localScale=Vector3.one;
                SyncAttachmentsToBelly(false);
                _bones[0].localRotation=_restRotations[0]*Quaternion.Euler(0,0,Mathf.Sin(_clock*10f)*4f);
                SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-22f+Mathf.Sin(_clock*12f)*8f),Vector3.one);
                SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,22f+Mathf.Sin(_clock*12f)*8f),Vector3.one);
            }
            for(int i=0;i<8;i++){var texture=i==0&&FullHeadActive?_set.FullHeads.Resolve(headExpr):Part(i).ResolvedTexture;bool hideInCar=inCar&&i>=4&&i<=6;_parts[i].Renderer.enabled=texture&&!_source.IsCatRestBallVisible&&!hideInCar;_parts[i].SetLightingCeiling(_set.LightingCeiling);_parts[i].SetErasure(i==1?erase:0);_parts[i].SetAppearance(texture,tint,flash,_source.HitFlashColor);}
            if(Articulated)Articulated.ApplyAppearance(tint,flash,_source.HitFlashColor,erase);
            if(_bellyArcs)_bellyArcs.TickPresentation(_belly.y,_velocity.y,velocity.y,_source.IsDigestingVisual,erase,tint,flash,_source.HitFlashColor);
            if(_sleepBubble)_sleepBubble.TickPresentation(dt,_clock,tint,flash,_source.HitFlashColor);
            if(_popEyeballs)_popEyeballs.Tick(_source.IsCatRestBallVisible?0:dt,_clock,tint,flash,_source.HitFlashColor);
            if(_peeking)_peeking.Tick(FullHeadActive&&CurrentHeadExpression==EFaceExpression.CrushedPeek&&!eyesPopping,_clock,tint,flash,_source.HitFlashColor);if(_boss)_boss.SetExpression(CurrentHeadExpression);
            if(_boss&&_source.IsPandaSpinVisual)_boss.TickPresentation(0,_clock);
            // Props prepare grip state at order 120; the rig solves bones at 125.
            // Rebind world-space collars/bump/paws after the solve, without advancing timers twice.
            if(_owner&&_owner.ComedyProps)_owner.ComedyProps.TickPresentation(0);
        }
        private void ApplyChairLaydown()
        {
            float blend=_source.ChairLayBlend;_bones[1].localScale=Vector3.one;
            // Fold the paper plane onto the ground, not just sideways within the
            // billboard plane. Account for camera tilt and either facing flip.
            float parentPitch=Mathf.Atan2(_root.parent.forward.y,_root.parent.up.y)*Mathf.Rad2Deg;
            _root.localRotation=Quaternion.Euler((AllStarCombatTuning.Current.ChairLayAngle+parentPitch)*blend,0,0);
            SyncAttachmentsToBelly(false);
            for(int i=2;i<=3;i++)SetArmPose(i,_restRotations[i]*Quaternion.Euler(0,0,(i==2?-1:1)*9f*blend),Vector3.one);
            for(int i=4;i<=5;i++){_bones[i].localPosition=AttachToBelly(_rest[i]);_bones[i].localRotation=_restRotations[i];}
            // Rotate about the authored neck/root point: the head stays outside the
            // horizontal body but its chin never detaches from the torso endpoint.
            _bones[0].localRotation=Quaternion.Inverse(_root.localRotation)*_restRotations[0]*Quaternion.Euler(0,0,Mathf.Sin(_clock*78f)*3.5f*blend);
            var neck=AttachToBelly(_rest[0]);var exposedNeck=new Vector3(neck.x,_bones[1].localPosition.y+_sizes[1].y*.9f,neck.z);
            _bones[0].localPosition=Vector3.Lerp(neck,exposedNeck,blend);
            _bones[0].localPosition+=new Vector3(Mathf.Sin(_clock*78)*.007f,Mathf.Cos(_clock*91)*.005f,0)*blend;
            _bones[0].localScale=Vector3.one;
            float minimum=float.PositiveInfinity;
            for(int i=0;i<8;i++)if(_parts[i]&&_parts[i].Renderer&&_parts[i].CurrentTexture)minimum=Mathf.Min(minimum,_parts[i].Renderer.bounds.min.y);
            if(!float.IsInfinity(minimum)&&_owner)
            {
                var before=_root.localPosition;_root.position+=Vector3.up*(_owner.transform.position.y-_owner.StandingHeight-minimum);
                _chairRootOffset=_root.localPosition-before;
            }
        }
        private void ApplyStuffMouth(float progress)
        {
            float pulse=Mathf.Sin(progress*Mathf.PI);_bones[0].localScale=Vector3.Scale(_bones[0].localScale,new Vector3(1+pulse*.14f,1+pulse*.045f,1));
            float nibble=Mathf.Sin(progress*Mathf.PI*8)*.025f;
            var left=_bones[0].TransformPoint(new Vector3(-_sizes[0].x*.18f,_sizes[0].y*.25f+nibble,-.04f));
            var right=_bones[0].TransformPoint(new Vector3(_sizes[0].x*.18f,_sizes[0].y*.25f-nibble,-.04f));
            AimArm(2,left);AimArm(3,right);
        }
        private Vector3 AttachToBelly(Vector3 restPos)
        {
            var rel=restPos-_rest[1];
            return _bones[1].localPosition+_bones[1].localRotation*Vector3.Scale(rel,_bones[1].localScale);
        }
        private void SyncAttachmentsToBelly(bool tuckShoulders=false)
        {
            _bones[0].localPosition=AttachToBelly(_rest[0])+(tuckShoulders?Vector3.down*.045f:Vector3.zero);
            var shL=_shoulders[2];var shR=_shoulders[3];
            if(tuckShoulders){shL.x+=.09f;shR.x-=.09f;shL.y-=.11f;shR.y-=.11f;}
            _posedShoulders[2]=AttachToBelly(shL);
            _posedShoulders[3]=AttachToBelly(shR);
            _bones[6].localPosition=AttachToBelly(_rest[6]);
        }
        private void TickStandingCat(float dt,float phase,float movement,AnimalComedyPropAttachComp props)
        {
            var cat=_owner.Cat;bool fast=SprintLegsVisible,weak=_owner.StudyStatus&&_owner.StudyStatus.IsWeak;var tune=CatCombatTuning.Current;
            bool skidding=cat.IsRunSkidding||cat.IsLaserSkidding;
            if(fast){movement=Mathf.Max(movement,.9f);_catGaitPhase+=dt*8.6f*tune.SprintLegFrequency;}else _catGaitPhase=phase*.72f;
            float gait=_catGaitPhase;if(weak)movement*=.45f;
            bool handsFree=!props||props.PawPose==EPawPose.Idle||props.PawPose==EPawPose.Hidden;

            // 1. Unified whole-body lean via _root (never shears Belly away from Head / Red Collar / Shoulders!)
            float rootLean=0f,headTiltExtra=0f,bellyLift=0f;
            if(fast&&!skidding)
            {
                bellyLift=Mathf.Abs(Mathf.Sin(gait))*.042f;
                rootLean=-10.5f+Mathf.Sin(gait*2f)*2.8f;
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1.045f,.96f,1));
                headTiltExtra=5f;
            }
            else if(skidding)
            {
                rootLean=16.5f+Mathf.Sin(_clock*42f)*2.5f;
                bellyLift=-.02f;
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1.07f,.93f,1));
                headTiltExtra=-6f;
            }
            else if(movement>.08f)
            {
                bellyLift=Mathf.Abs(Mathf.Sin(gait))*.030f*movement;
                rootLean=Mathf.Sin(gait)*4.5f*movement;
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1f-bellyLift*.4f,1f+bellyLift*.8f,1));
                headTiltExtra=-rootLean*.4f;
            }
            else if(!cat.IsOverloaded&&!cat.IsKicking&&!weak)
            {
                float twitchCycle=Mathf.Repeat(_clock,3.6f);
                if(twitchCycle<.32f)
                {
                    float u=twitchCycle/.32f;
                    headTiltExtra=Mathf.Sin(u*Mathf.PI)*Mathf.Sin(u*Mathf.PI*2f)*6.5f;
                    _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1f+Mathf.Sin(u*Mathf.PI)*.025f,1f-Mathf.Sin(u*Mathf.PI)*.02f,1));
                }
            }

            // 2. Mischievous smug victory shimmy after landing a face-kick or cheeky slap
            if(cat.IsTrickSmug&&!cat.IsOverloaded&&!cat.IsKicking)
            {
                float shimmy=Mathf.Sin(_clock*11.5f);
                rootLean+=shimmy*5.5f;
                headTiltExtra+=shimmy*9.5f;
                bellyLift+=Mathf.Abs(shimmy)*.018f;
            }

            // Weld Head, Shoulders, and Tail mathematically to Belly's exact transformed anchor points!
            _bones[1].localPosition+=Vector3.up*bellyLift;
            _bones[1].localRotation=Quaternion.identity;
            SyncAttachmentsToBelly(false);
            _bones[0].localRotation*=Quaternion.Euler(0,0,headTiltExtra);

            // 3. Snappy alternating short-leg locomotion with ground hull contact
            for(int i=4;i<=5;i++)
            {
                float step=Mathf.Sin(gait+(i==4?0:Mathf.PI));
                float lift=Mathf.Max(0,step)*(fast?.078f:.034f)*movement;
                _bones[i].localRotation=Quaternion.Euler(0,0,step*(fast?34:15)*movement);
                _bones[i].localPosition=_rest[i]+Vector3.up*lift;
                var hull=Part(i).ContactHull;
                if(hull!=null&&hull.Length>0&&!cat.IsKicking)
                {
                    var matrix=_root.worldToLocalMatrix*_parts[i].Renderer.transform.localToWorldMatrix;
                    float min=float.PositiveInfinity;
                    for(int p=0;p<hull.Length;p++)min=Mathf.Min(min,matrix.MultiplyPoint3x4(new Vector3(hull[p].x-.5f,hull[p].y,0)).y);
                    _bones[i].localPosition+=Vector3.up*(.008f+lift-min);
                }
            }

            // 4. Expressive arms: ALWAYS swing visibly outside the torso (never tucked behind the belly!)
            if(handsFree)
            {
                for(int i=2;i<=3;i++)
                {
                    float side=i==2?-1f:1f;
                    float angle;
                    if(skidding)angle=side*(32f+Mathf.Sin(_clock*52f+i)*14f);
                    else if(fast)angle=side*18f+Mathf.Sin(gait+(i==2?0:Mathf.PI))*20f;
                    else if(cat.IsTrickSmug)angle=side*(18f+Mathf.Sin(_clock*11.5f+i)*8f);
                    else angle=side*11f+Mathf.Sin(gait+(i==2?0:Mathf.PI))*11f*movement+Mathf.Sin(_clock*3.6f+i)*2.5f*(1f-movement);
                    SetArmPose(i,_restRotations[i]*Quaternion.Euler(0,0,angle),Vector3.one);
                }
            }

            // 5. Tail whip & S-curve
            float tailFrequency=cat.IsTrickSmug?19f:fast?12f:2.6f;
            float tailAmp=cat.IsTrickSmug?26f:fast?16f:12f;
            _bones[6].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*tailFrequency)*tailAmp*(movement+.42f)+(fast?-12f:0f));
            _tailWave?.Tick(_clock,tailFrequency,tune.TailWaveAmplitude*(cat.IsTrickSmug?2.1f:fast?1.45f:1.15f));

            // 6. Signature 3-Beat Overhead Cat Slap (Anticipation -> Explosive Smear Whip-Down -> Elastic Recoil)
            if(handsFree&&_source.EmptyAttackPoseAge<tune.SlapPoseDuration&&!cat.IsOverloaded)
            {
                int limb=_source.CatSlapSide<0?2:3;int offLimb=limb==2?3:2;float side=limb==2?-1f:1f;
                float t=Mathf.Clamp01(_source.EmptyAttackPoseAge/Mathf.Max(.01f,tune.SlapPoseDuration));
                Vector3 handTarget;float bodyTwist,bodySquashY,pawStretch=1f;
                if(t<.24f)
                {
                    float u=t/.24f;float ease=1f-(1f-u)*(1f-u);
                    handTarget=new Vector3(side*.16f,Mathf.Lerp(.08f,.64f,ease),0);
                    bodyTwist=-side*8f*ease;bodySquashY=1f+.08f*ease;
                }
                else if(t<.56f)
                {
                    float u=(t-.24f)/.32f;float whip=u*u*u;
                    handTarget=new Vector3(side*Mathf.Lerp(.16f,.32f,whip),Mathf.Lerp(.64f,-.46f,whip),0);
                    bodyTwist=side*Mathf.Lerp(-8f,12f,whip);bodySquashY=Mathf.Lerp(1.08f,.88f,whip);
                    pawStretch=1f+Mathf.Sin(u*Mathf.PI)*.25f;
                }
                else
                {
                    float u=(t-.56f)/.44f;float damp=Mathf.Exp(-u*4.5f)*Mathf.Cos(u*Mathf.PI*2f);
                    handTarget=new Vector3(side*Mathf.Lerp(.32f,.12f,u),Mathf.Lerp(-.46f,-.08f,u)+damp*.06f,0);
                    bodyTwist=side*12f*(1f-u)*damp;bodySquashY=1f-.08f*(1f-u)*damp;
                }
                rootLean+=bodyTwist;
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1f/Mathf.Sqrt(Mathf.Max(.5f,bodySquashY)),bodySquashY,1));
                SyncAttachmentsToBelly(false);
                float hissPop=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
                _bones[0].localScale=Vector3.Scale(_bones[0].localScale,new Vector3(1f+hissPop*.075f,1f+hissPop*.055f,1));
                _bones[0].localRotation*=Quaternion.Euler(0,0,bodyTwist*.45f+Mathf.Sin(_clock*82f)*3.8f*hissPop);
                AimArm(limb,_root.TransformPoint(_posedShoulders[limb]+handTarget));
                if(pawStretch>1.01f)_bones[limb].localScale=new Vector3(_bones[limb].localScale.x,Mathf.Min(1.28f,_bones[limb].localScale.y*pawStretch),1);
                SetArmPose(offLimb,_restRotations[offLimb]*Quaternion.Euler(0,0,-side*(20f+Mathf.Abs(bodyTwist))),Vector3.one);
            }

            if(weak){_bones[0].localPosition+=Vector3.down*.05f;_bones[0].localRotation=Quaternion.Euler(0,0,-8);}

            // 7. Exhausted 3-slap Overload: heavy gasping collapse with Head, Collar & Shoulders 100% welded!
            if(cat.IsOverloaded)
            {
                float gasp=Mathf.Sin(_clock*11.5f);float gasp01=gasp*.5f+.5f;
                float sy=Mathf.Lerp(.70f,.80f,gasp01);
                rootLean=Mathf.Sin(_clock*5.75f)*3f;
                _bones[1].localPosition=_rest[1]+Vector3.down*(.055f-.018f*gasp01);
                _bones[1].localScale=new Vector3(1.04f-.02f*gasp01,sy,1);
                SyncAttachmentsToBelly(true);
                _bones[0].localScale=new Vector3(1.04f,.98f,1);
                _bones[0].localRotation=Quaternion.Euler(0,0,gasp*3.5f);
                var armScale=new Vector3(.92f,.84f,1);
                for(int i=2;i<=3;i++)SetArmPose(i,_restRotations[i]*Quaternion.Euler(0,0,(i==2?-1:1)*(6f+gasp*3.5f)),armScale);
                _bones[4].localRotation=Quaternion.Euler(0,0,-22f);_bones[5].localRotation=Quaternion.Euler(0,0,22f);
                _bones[6].localRotation=Quaternion.Euler(0,0,-22f+Mathf.Sin(_clock*7f)*6f);
            }

            if(_source.IsBuryLitterPerforming&&handsFree)for(int i=2;i<=3;i++)AimArm(i,_root.TransformPoint(_posedShoulders[i]+new Vector3((i==2?-1:1)*.18f,-.45f+Mathf.Sin(_clock*40+i*Mathf.PI)*.10f,0)));

            // 8. Mid-Air Cat Face-Kick Escape: hip-pivoted double hind kick (hips stay welded to belly!)
            if(cat.IsKicking)
            {
                rootLean=24f;
                _bones[1].localScale=new Vector3(.94f,1.08f,1);
                SyncAttachmentsToBelly(false);
                _bones[0].localRotation=Quaternion.Euler(0,0,-12f);
                for(int i=4;i<=5;i++)
                {
                    float hipH=_sizes[i].y*.82f;
                    var hip=_rest[i]+Vector3.up*hipH;
                    var rot=Quaternion.Euler(0,0,i==4?-42f:-56f);
                    _bones[i].localRotation=rot;
                    _bones[i].localScale=new Vector3(1,1.10f,1);
                    _bones[i].localPosition=hip-rot*(Vector3.up*(hipH*1.10f));
                }
                if(handsFree)for(int i=2;i<=3;i++)SetArmPose(i,_restRotations[i]*Quaternion.Euler(0,0,(i==2?-1:1)*34f),Vector3.one);
                _bones[6].localRotation=Quaternion.Euler(0,0,28f);
            }
            if(skidding){_bones[4].localRotation=Quaternion.Euler(0,0,-24f);_bones[5].localRotation=Quaternion.Euler(0,0,-22f);}
            _root.localRotation=Quaternion.Euler(0,0,rootLean);
        }
        private void AimArm(int index,Vector3 endpoint)
        {
            var point=_root.InverseTransformPoint(endpoint);
            var delta=ArmShoulderOffset(index);var shoulder=_posedShoulders[index];var direction=point-shoulder;
            float length=new Vector2(direction.x,direction.y).magnitude;
            float stretch=Mathf.Sqrt(Mathf.Max(0,length*length-delta.x*delta.x))/Mathf.Max(.01f,Mathf.Abs(delta.y));
            var scale=new Vector3(1,Mathf.Clamp(stretch,.92f,1.28f),1);var scaled=Vector3.Scale(delta,scale);
            float angle=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-Mathf.Atan2(-scaled.y,-scaled.x)*Mathf.Rad2Deg;
            SetArmPose(index,Quaternion.Euler(0,0,angle),scale);
        }
        private Vector3 ArmShoulderOffset(int index){var part=Part(index);var grip=_set.UseAuthoredLimbAnchors?part.GripUV:new Vector2(.5f,0);return Vector3.up*Vector2.Scale(part.ShoulderUV-grip,_sizes[index]).magnitude;}
        private void SetArmPose(int index,Quaternion rotation,Vector3 scale)
        {
            var delta=ArmShoulderOffset(index);var shoulder=_posedShoulders[index];
            // Derive the old grip-origin from the fixed shoulder. Never snap that origin to the item.
            _bones[index].localPosition=shoulder-rotation*Vector3.Scale(delta,scale);_bones[index].localRotation=rotation;_bones[index].localScale=scale;
        }
        public Vector3 ArmShoulderWorldPosition(bool right){if(Articulated)return (right?ArmR:ArmL).position;int i=right?3:2;return _bones[i].TransformPoint(ArmShoulderOffset(i));}
        public Vector3 ArmRestShoulderWorldPosition(bool right){if(Articulated)return Articulated.ShoulderWorld(right);int i=right?3:2;return _root.TransformPoint(_posedShoulders[i]);}
        private void TickQuadruped(float dt,float phase,float movement)
        {
            var props=_owner?_owner.ComedyProps:null;bool holding=_owner&&(_owner.HeldItem!=null||_owner.CarriedOpponent)||(props&&props.PawPose==EPawPose.HeldItem)||(props&&props.PawPose==EPawPose.Opponent);
            bool loaf=_owner&&(_owner.IsRestingAtChair||_owner.IsRestingSpectator);bool flat=_owner&&_owner.HasStatus(EAnimalStatus.Crushed);var cat=_owner?_owner.Cat:null;
            _catUpright=Mathf.MoveTowards(_catUpright,holding&&!loaf&&!flat?1:0,dt*8);
            var factor=new Vector2(_source.Width/Mathf.Max(.1f,_set.ReferenceSize.x),_source.Height/Mathf.Max(.1f,_set.ReferenceSize.y));
            Vector3 Fit(Vector3 p)=>new(p.x*factor.x,p.y*factor.y,p.z);
            _bones[0].localPosition=Vector3.Lerp(_rest[0],Fit(_set.UprightHeadPosition),_catUpright)+Vector3.up*(Mathf.Sin(phase*2)*.012f*movement);
            _bones[1].localPosition=Vector3.Lerp(_rest[1],Fit(_set.UprightBellyPosition),_catUpright)+new Vector3(_belly.x*.3f,_belly.y*.5f,0);
            _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(Mathf.Lerp(1,.72f,_catUpright),Mathf.Lerp(1,1.28f,_catUpright),1));
            _posedShoulders[2]=Vector3.Lerp(_shoulders[2],Fit(_set.UprightShoulderL),_catUpright);_posedShoulders[3]=Vector3.Lerp(_shoulders[3],Fit(_set.UprightShoulderR),_catUpright);
            bool weak=_owner&&_owner.StudyStatus&&_owner.StudyStatus.IsWeak;if(weak)movement*=.45f;
            bool fast=SprintLegsVisible&&!loaf&&!flat;var tune=CatCombatTuning.Current;if(fast){movement=Mathf.Max(movement,.85f);_catGaitPhase+=dt*8*tune.SprintLegFrequency;}else _catGaitPhase=phase*.65f;float gait=_catGaitPhase;
            if(fast&&_catUpright<.1f){_bones[1].localPosition+=Vector3.down*tune.SprintBodyLowering;_bones[1].localRotation=Quaternion.Euler(0,0,-tune.SprintBodyLean);_bones[0].localPosition+=new Vector3(.025f,-.018f,0);}
            for(int i=2;i<=5;i++)
            {
                float step=Mathf.Sin(gait+((i==2||i==5)?0:Mathf.PI));
                if(i<=3){var q=_restRotations[i]*Quaternion.Euler(0,0,step*(fast?tune.SprintForelegAngle:24)*movement*(1-_catUpright));SetArmPose(i,q,Vector3.one);}
                else{_bones[i].localRotation=Quaternion.Euler(0,0,step*(fast?tune.SprintHindlegAngle:23)*movement);_bones[i].localPosition=Vector3.Lerp(_rest[i],Fit(i==4?_set.UprightLegLPosition:_set.UprightLegRPosition),_catUpright)+Vector3.up*Mathf.Max(0,step)*(fast?.085f:.06f)*movement;}
            }
            _bones[6].localPosition=Vector3.Lerp(_rest[6],Fit(_set.UprightTailPosition),_catUpright);_bones[6].localScale=Vector3.Lerp(Vector3.one,new Vector3(_set.UprightTailScale.x,_set.UprightTailScale.y,1),_catUpright);
            float tailFrequency=cat&&cat.IsTrickSmug?17:cat&&cat.IsWheelRunning?10:2.3f;_bones[6].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*tailFrequency)*(cat&&cat.IsTrickSmug?22:8)*(movement+.25f));if(_tailWave!=null)_tailWave.Tick(_clock,tailFrequency,CatCombatTuning.Current.TailWaveAmplitude*(cat&&cat.IsTrickSmug?2:1));
            if(weak){_bones[0].localPosition+=new Vector3(.02f,-.07f,0);_bones[0].localRotation=Quaternion.Euler(0,0,-8);_bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1,.92f,1));}
            if(_source.EmptyAttackPoseAge<CatCombatTuning.Current.SlapPoseDuration&&!holding&&!loaf)
            {
                int limb=_source.CatSlapSide<0?2:3;float t=_source.EmptyAttackPoseAge/CatCombatTuning.Current.SlapPoseDuration;
                var shoulder=_posedShoulders[limb];var point=shoulder+new Vector3(-.25f, t<.30f?Mathf.Lerp(.1f,.55f,t/.30f):Mathf.Lerp(.55f,-.35f,(t-.30f)/.70f),-.07f);
                AimArm(limb,_root.TransformPoint(point));
            }
            if(loaf)
            {
                _bones[1].localPosition=new Vector3(_rest[1].x,.04f,_rest[1].z);
                _bones[1].localScale=Vector3.Scale(_bones[1].localScale,new Vector3(1.10f,.72f,1));
                for(int i=2;i<=5;i++){_bones[i].localScale=Vector3.one*CatCombatTuning.Current.LoafLegScale;_bones[i].localPosition=new Vector3(_rest[i].x*.45f,.27f,.016f);}
                _bones[0].localPosition+=new Vector3(.015f,-.08f,0);_bones[0].localRotation=Quaternion.Euler(0,0,Mathf.Sin(_clock*.8f)*2+Mathf.Sin(_clock*7)*.5f);
            }
            if(cat&&cat.IsOverloaded)
            {
                _bones[1].localScale=new Vector3(1.15f,.62f,1);_bones[0].localPosition=_rest[0]+Vector3.down*.13f;
                for(int i=2;i<=5;i++)_bones[i].localRotation=_restRotations[i]*Quaternion.Euler(0,0,(i%2==0?-1:1)*55);
            }
            if(cat&&cat.ActionState==1){_bones[1].localPosition+=Vector3.right*Mathf.Sin(cat.ActionAge*75)*.035f;_bones[6].localRotation=Quaternion.Euler(0,0,Mathf.Sin(cat.ActionAge*75)*16);}
            if(cat&&(cat.IsLaserSkidding||cat.IsRunSkidding)){float look=Mathf.Sign(_root.InverseTransformPoint(cat.IsRunSkidding?_owner.transform.position+cat.RunFacing:cat.ActionFocus).x-_bones[0].localPosition.x);_bones[0].localRotation=Quaternion.Euler(0,look*20,look*12+Mathf.Sin(_clock*45)*3);_bones[0].localPosition+=Vector3.right*look*.04f;_bones[1].localPosition+=Vector3.right*Mathf.Sin(_clock*70)*.018f;}
            if(cat&&(cat.IsRunSkidding||cat.IsLaserSkidding)){if(!holding){SetArmPose(2,_restRotations[2]*Quaternion.Euler(0,0,-25),Vector3.one);SetArmPose(3,_restRotations[3]*Quaternion.Euler(0,0,-25),Vector3.one);}_bones[4].localRotation=Quaternion.Euler(0,0,-28);_bones[5].localRotation=Quaternion.Euler(0,0,-28);}
            if(cat&&cat.IsKicking){_root.localRotation=Quaternion.Euler(0,0,-14);_bones[4].localRotation=Quaternion.Euler(0,0,-70);_bones[5].localRotation=Quaternion.Euler(0,0,-85);}
        }
        internal static Quaternion ArmRestRotation(LayeredPaperPart part,Vector2 size,bool authored){var d=Vector2.Scale(part.ShoulderUV-(authored?part.GripUV:new Vector2(.5f,0)),size);return Quaternion.FromToRotation(Vector3.up,new Vector3(d.x,d.y,0));}
        private void LateUpdate(){if(IsEditAuthoringMode())return;float dt=Application.isPlaying?ComedyLabController.VisualDeltaTime:0;if(IsActive)TickRig(dt);else if(_boss)_boss.TickPresentation(dt,ComedyLabController.PreviewTime);}
        private static void ReleaseMesh(Mesh mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
        private void OnDestroy(){if(_biteFangs&&--_biteFangsRefs<=0){_biteFangsRefs=0;if(_biteFangsMat){if(Application.isPlaying)Destroy(_biteFangsMat);else DestroyImmediate(_biteFangsMat);_biteFangsMat=null;}}_tailWave?.Dispose();for(int i=0;i<_spriteMeshes.Length;i++)if(_spriteMeshes[i])ReleaseMesh(_spriteMeshes[i]);}
    }
}

