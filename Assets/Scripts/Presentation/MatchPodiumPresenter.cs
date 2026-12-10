using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    /// <summary>Copies final cosmetics into presentation-only meshes. Never revives or moves a physical actor.</summary>
    public sealed class MatchPodiumPresenter:MonoBehaviour
    {
        private sealed class Remains
        {
            public PodiumRemainsSnapshot Net;public Texture2D Body;public FaceExpressionSet Faces;public Material Material;public Mesh Mesh;
            public LayeredPaperRig Layered;public bool FullHead;public float Width,Height,RollRadius=.72f,DisplayScale=1;public Quaternion RollRotation=Quaternion.identity;public Vector3 FaceOffset;public Vector2 FaceScale;public Color Tint=Color.white;
        }
        private sealed class Avatar
        {
            public Transform Root,Pose,Chair,Bump,StarA,StarB,StarC;public PaperFaceLayer Face;public FaceExpressionSet Faces;public PodiumRemainsSnapshot Net;
            public Transform HugPaws,IdlePaws,ArmL,ArmR,NeckHead;public float ChairRemaining;public LayeredPaperPartSet Parts;public Vector2 PartFactor;
            public PaperStandeeRenderer LayeredHead;public FullHeadPeekingPupils Peeking;public BossAccessoryLayer Boss;
        }
        public static MatchPodiumPresenter Instance{get;private set;}
        public bool IsActive=>_root;
        public Transform PodiumRoot=>_root;
        public readonly int[] TopEntityIds=new int[3];
        private readonly Remains[] _remains=new Remains[6];private readonly Avatar[] _avatars=new Avatar[3];private readonly int[] _order=new int[5];
        private Transform _root,_focus;private GameObject _hiddenWorldRoot;private float _age;private bool _preview;private bool _pendingShowAfterSlowMo;private int _round;private MaterialPropertyBlock _block;
        private static readonly int BaseColor=Shader.PropertyToID("_BaseColor");
        public PodiumRemainsSet NetworkRemains
        {
            get{var set=new PodiumRemainsSet{Ready=IsActive&&!_preview};for(int i=1;i<6;i++){var s=_remains[i].Net;s.Award=ArenaAchievementSystem.Instance?ArenaAchievementSystem.Instance.AwardIndex(i):-1;set.Set(i,s);}return set;}
        }
        private void Awake()
        {
            Instance=this;_block=new MaterialPropertyBlock();for(int i=0;i<6;i++)_remains[i]=new Remains();
            EventBus.Instance.Subscribe<ActorFinalAppearanceEvent>(OnFinalAppearance);EventBus.Instance.Subscribe<ArenaMatchLifecycleEvent>(OnMatch);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRound);
            EventBus.Instance.Subscribe<BossAccessoryChangedEvent>(OnBoss);EventBus.Instance.Subscribe<CosmeticAppearanceEvent>(OnCosmetic);
        }
        private AnimalEntity Actor(int id)
        {
            if(!ArenaWorld.IsAuthoritative)return GameEntry.Instance?.Replicator?.GetProxy(id);
            if(ArenaWorld.Instance)foreach(var a in ArenaWorld.Instance.Animals)if(a.EntityId==id)return a;return null;
        }
        private void OnFinalAppearance(ActorFinalAppearanceEvent e){if(e.EntityId<1||e.EntityId>5)return;if(e.AdditionalFlags!=0)_remains[e.EntityId].Net.Flags|=e.AdditionalFlags;else Capture(e.EntityId);}
        private void OnCosmetic(CosmeticAppearanceEvent e){if(e.EntityId<1||e.EntityId>5)return;_remains[e.EntityId].Net.Cosmetics=e.Loadout;}
        private void OnBoss(BossAccessoryChangedEvent e)
        {
            if(e.EntityId<1||e.EntityId>5)return;_remains[e.EntityId].Net.BossState=e.State;
            // A lethal impact can resolve its feedback after the podium has already copied the actor.
            ApplyBossToAvatar(e.EntityId,e.State);
        }
        private void ApplyBossToAvatar(int id,byte state)
        {
            if(!_root)return;
            for(int i=0;i<3;i++)
            {
                var avatar=_avatars[i];if(avatar==null||avatar.Net.EntityId!=id||avatar.Net.BossState==state)continue;avatar.Net.BossState=state;
                var boss=avatar.Pose.GetComponentInChildren<BossAccessoryLayer>(true);if(boss){if(state==1)boss.ResetIntact();else boss.ApplyRemote(state);}
                // A late break only changes the props; retain the frozen smug or exceptional expression.
            }
        }
        private void Capture(int id)
        {
            var actor=Actor(id);if(!actor)return;var paper=actor.GetComponentInChildren<PaperBillboardVisual>();if(!paper)return;
            var r=_remains[id];int flags=16;if(actor.HasStatus(EAnimalStatus.Crushed))flags|=1;if(paper.IsRetchPerforming)flags|=2;if(actor.ComedyProps&&actor.ComedyProps.BrokenChairRemaining>0)flags|=4;
            if(ArenaWorld.Instance)foreach(var item in ArenaWorld.Instance.Items)if(item is DurianItem fruit&&fruit.PinnedTo==actor){flags|=8;break;}
            if(actor.Chaos&&actor.Chaos.FaceRemaining>0)flags|=128;
            if(paper.IsPandaRollVisual)flags|=32;if(actor.ComedyProps&&actor.ComedyProps.BandageRemaining>0)flags|=64;
            r.Net=new PodiumRemainsSnapshot{EntityId=id,AnimalId=actor.AnimalConfigId,Flags=flags,Expression=(int)(paper.FaceLayer?paper.FaceLayer.CurrentExpression:EFaceExpression.Normal),FoodId=actor.FoodMorphItemId,Scale=actor.GameplayScale,Award=ArenaAchievementSystem.Instance?ArenaAchievementSystem.Instance.AwardIndex(id):-1};
            r.DisplayScale=actor.VisualRig.PresentationScale;r.Net.StainMask=actor.Stains?actor.Stains.StainMask:0;r.Net.EraseRemaining=actor.Stains?actor.Stains.EraseRemaining:0;r.Net.BossState=actor.BossAccessoryState;r.Net.Cosmetics=actor.Cosmetics;r.Net.CatSkinId=actor.CatSkinId;r.Layered=paper.LayeredRig&&paper.LayeredRig.Parts?paper.LayeredRig:null;r.FullHead=r.Layered&&(r.Layered.FullHeadActive||(r.Layered.Parts&&r.Layered.Parts.UseFullHeadExpressions));if(r.FullHead)r.Net.Expression=(int)r.Layered.CurrentHeadExpression;
            r.Body=paper.Standee.CurrentTexture;r.Faces=paper.FaceExpressions;r.Material=paper.PaperMaterial;r.Mesh=paper.QuadMesh;r.Width=paper.Width;r.Height=paper.Height;r.FaceOffset=paper.FaceOffset;r.FaceScale=paper.FaceScale;
            if(paper.RollBallVisual){r.RollRadius=paper.RollBallVisual.Radius;r.RollRotation=paper.RollBallVisual.CurrentRotation;}
            if(_block==null)_block=new MaterialPropertyBlock();paper.Standee.Renderer.GetPropertyBlock(_block);r.Tint=_block.GetColor(BaseColor);if((flags&2)!=0)r.Tint=new Color(.55f,.92f,.35f);
        }
        private void OnRound(WorldPresentationResetEvent e){int round=GameEntry.Instance&&GameEntry.Instance.Match?GameEntry.Instance.Match.CurrentRound:0;if(round!=_round){_round=round;for(int i=1;i<6;i++)_remains[i].Net=default;}}
        private void OnMatch(ArenaMatchLifecycleEvent e){if(e.Starting){_pendingShowAfterSlowMo=false;Clear();for(int i=1;i<6;i++)_remains[i].Net=default;}else if(!GameEntry.LegacyValidation){if(ArenaWorld.IsHumanPlaySession&&ArenaKoSlowMoController.IsFinalFinishActive)_pendingShowAfterSlowMo=true;else Show(false);}}
        public void ApplyRemote(PodiumRemainsSet set,MatchScoreSet scores)
        {
            if(ArenaWorld.IsAuthoritative)return;
            for(int id=1;id<6;id++){var data=set.Get(id);if((data.Flags&16)==0)continue;Actor(id)?.CatSkin?.Apply(data.CatSkinId);Capture(id);_remains[id].Net=data;ApplyBossToAvatar(id,data.BossState);if((data.Flags&2)!=0)_remains[id].Tint=new Color(.55f,.92f,.35f);GameEntry.Instance.Match.Scores[id]=scores.Get(id);}
            if(set.Ready&&!IsActive){if(ArenaWorld.IsHumanPlaySession&&ArenaKoSlowMoController.IsFinalFinishActive)_pendingShowAfterSlowMo=true;else Show(false);}else if(!set.Ready&&(IsActive||_pendingShowAfterSlowMo)){_pendingShowAfterSlowMo=false;Clear();}
        }
        public PodiumRemainsSnapshot GetRemains(int id)=>id>0&&id<6?_remains[id].Net:default;
        private void Show(bool preview)
        {
            if(_root)return;_preview=preview;_age=0;
            int count=0;for(int i=1;i<6;i++)if(Actor(i)){if((_remains[i].Net.Flags&16)==0)Capture(i);if(ArenaWorld.IsAuthoritative)_remains[i].Net.Award=ArenaAchievementSystem.Instance?ArenaAchievementSystem.Instance.AwardIndex(i):-1;_order[count++]=i;}
            var match=GameEntry.Instance?GameEntry.Instance.Match:null;
            for(int i=0;i<count;i++)for(int j=i+1;j<count;j++)
            {
                int aId=_order[i],bId=_order[j];
                int sa=match?match.Scores[aId]:0,sb=match?match.Scores[bId]:0;
                bool bBetter=sb>sa;
                if(!bBetter&&sb==sa&&match)
                {
                    int ra=match.Ranks[aId]>0?match.Ranks[aId]:99;
                    int rb=match.Ranks[bId]>0?match.Ranks[bId]:99;
                    bBetter=rb<ra;
                }
                if(bBetter){_order[i]=bId;_order[j]=aId;}
            }
            _root=new GameObject("MatchPodium_PresentationOnly").transform;_root.position=new Vector3(0,-2.5f,-3);
            _focus=new GameObject("PodiumCameraFocus").transform;_focus.SetParent(_root,false);_focus.localPosition=Vector3.up*1.8f;
            for(int rank=0;rank<Mathf.Min(3,count);rank++)
            {
                int id=_order[rank];TopEntityIds[rank]=id;float x=rank==0?0:rank==1?-2.4f:2.4f,height=rank==0?1.65f:rank==1?1.05f:.65f;
                int totalScore=match?match.Scores[id]:0;
                var color=rank==0?new Color(1,.7f,.12f):rank==1?new Color(.68f,.79f,.85f):new Color(.74f,.4f,.16f);
                ArenaVisuals.Primitive("Rank_"+(rank+1),PrimitiveType.Cube,_root,new Vector3(x,height*.5f,0),new Vector3(2.2f,height,1.8f),color);
                Label((rank+1).ToString(),new Vector3(x,height*.5f+(rank==2?.10f:.18f),-.92f),rank==2?.065f:.085f,Color.white);
                Label("总分 "+totalScore+" 分",new Vector3(x,Mathf.Max(.24f,height*.5f-(rank==2?.18f:.26f)),-.92f),.030f,new Color(1f,.97f,.82f));
                _avatars[rank]=CreateAvatar(id,new Vector3(x,height,0));Label(ArenaAchievementSystem.AwardTitle(_remains[id].Net.Award),new Vector3(x,.10f,-1.1f),.024f,new Color(1,.92f,.65f));
            }
            for(int i=1;i<6;i++){var a=Actor(i);if(a)a.gameObject.SetActive(false);}
            if(ArenaWorld.IsAuthoritative&&ArenaWorld.Instance&&ArenaWorld.Instance.RoundRoot){_hiddenWorldRoot=ArenaWorld.Instance.RoundRoot.gameObject;_hiddenWorldRoot.SetActive(false);}else GameEntry.Instance?.Replicator?.SetPresentationActive(false);
            Confetti();var camera=Camera.main?Camera.main.GetComponent<ArenaThirdPersonCamera>():null;if(camera)camera.SetPodiumView(_focus);
            EventBus.Instance.Publish(new PodiumPresentationEvent{Active=true});
        }
        private Avatar CreateAvatar(int id,Vector3 position)
        {
            var r=_remains[id];var a=new Avatar{Net=r.Net,Faces=r.Faces};a.Root=new GameObject("Remains_"+id).transform;a.Root.SetParent(_root,false);a.Root.localPosition=position;
            a.Pose=new GameObject("PreservedPaperPose").transform;a.Pose.SetParent(a.Root,false);bool flat=(r.Net.Flags&1)!=0;
            var paper=a.Pose.gameObject.AddComponent<PaperStandeeRenderer>();paper.PaperMaterial=r.Material;paper.QuadMesh=r.Mesh;paper.Width=r.Width;paper.Height=r.Height;paper.EnsureGeometry();paper.SetAppearance(r.Body,r.Tint,0,Color.white);
            a.Face=new GameObject("PreservedModularFace").AddComponent<PaperFaceLayer>();a.Face.transform.SetParent(a.Pose,false);a.Face.Configure(r.Material,r.Mesh,r.FaceOffset,r.FaceScale);a.Face.SetCrushedPresentation(flat,0,flat?.39f:1);a.Face.SetExpression(r.Faces,(r.Net.Flags&4)!=0?EFaceExpression.HeadacheSquint:flat?EFaceExpression.CrushedPeek:(EFaceExpression)r.Net.Expression,r.Tint,0,Color.white);if((r.Net.Flags&32)!=0)a.Face.gameObject.SetActive(false);
            a.Pose.localScale=flat?new Vector3(1.5f,.39f,1):Vector3.one;a.Root.localScale=Vector3.one*(Mathf.Max(.4f,r.Net.Scale)*r.DisplayScale);
            if((r.Net.Flags&4)!=0){a.ChairRemaining=ArenaAnimals.Config.DurianComedyTuning.Current.BrokenChairDuration;a.Chair=ComedyPropGeometry.MakeBrokenChair(a.Root);a.Bump=ComedyPropGeometry.MakeCartoonBump(a.Root);a.Bump.localPosition=Vector3.up*r.Height*(flat?.39f:1);a.StarA=a.Bump.Find("BumpStar_0");a.StarB=a.Bump.Find("BumpStar_1");a.StarC=a.Bump.Find("BumpStar_2");a.HugPaws=ComedyPropGeometry.MakeHeadHugPaws(a.Root,r.Net.AnimalId);a.HugPaws.localPosition=a.Bump.localPosition;a.HugPaws.localScale=new Vector3(1,flat?.45f:1,1);if(r.Layered)a.HugPaws.gameObject.SetActive(false);}
            if((r.Net.Flags&8)!=0){var fruit=ComedyPropGeometry.MakeDurian(a.Root);var tuning=ArenaAnimals.Config.DurianComedyTuning.Current;fruit.localPosition=Vector3.up*r.Height*.94f*(flat?.39f:1)+tuning.GetHeadPinOffset(r.Net.AnimalId);fruit.localScale*=tuning.GetHeadPinScale(r.Net.AnimalId);fruit.localRotation=Quaternion.Euler(12,0,32);}
            if((r.Net.Flags&32)==0&&!r.Layered){a.IdlePaws=ComedyPropGeometry.MakeCarryHoldPaws(a.Pose,r.Net.AnimalId);a.IdlePaws.Find("CarryPawLeft").localPosition=new Vector3(-r.Width*.46f,r.Height*.38f,-.08f);a.IdlePaws.Find("CarryPawRight").localPosition=new Vector3(r.Width*.46f,r.Height*.38f,-.08f);if(a.Chair)a.IdlePaws.gameObject.SetActive(false);}
            if((r.Net.Flags&64)!=0){var plaster=ComedyPropGeometry.MakeForeheadBandage(a.Pose);plaster.localPosition=new Vector3(.11f,r.Height*.94f-.1f,-.09f);plaster.localRotation=Quaternion.Euler(0,0,-22);}
            if(r.Layered&&r.Layered.Parts&&(r.Net.Flags&32)==0){paper.Renderer.enabled=false;r.Layered.CreateFrozenCopy(a.Pose,r.Tint,r.Net.EraseRemaining>0?1:0,(r.Net.Flags&4)!=0?EFaceExpression.HeadacheSquint:(EFaceExpression)r.Net.Expression,r.Net.BossState);}a.Face.SetFullHeadPresentation(r.FullHead);
            if((r.Net.Flags&32)!=0){paper.Renderer.enabled=false;a.Face.gameObject.SetActive(false);PandaRollBallVisual.CreateFrozen(a.Pose,r.RollRadius,r.RollRotation);}
            if(r.Layered&&a.Chair)
            {
                a.Parts=r.Layered.Parts;a.PartFactor=new Vector2(r.Width/a.Parts.ReferenceSize.x,r.Height/a.Parts.ReferenceSize.y);a.ArmL=a.Pose.Find("ArmL");a.ArmR=a.Pose.Find("ArmR");var head=a.Pose.Find("Head");
                if(head){a.LayeredHead=head.Find("PreservedArt").GetComponent<PaperStandeeRenderer>();a.Boss=head.GetComponent<BossAccessoryLayer>();if(flat&&r.FullHead){a.Peeking=head.GetComponent<FullHeadPeekingPupils>();if(!a.Peeking){a.Peeking=head.gameObject.AddComponent<FullHeadPeekingPupils>();a.Peeking.Configure(a.Parts,Vector2.Scale(a.Parts.Head.Size,a.PartFactor),r.Material,r.Mesh);a.Peeking.Tick(false,0,r.Tint,0,Color.white);}}}
            }
            if(a.Chair){a.NeckHead=r.Layered?a.Pose.Find("Head"):null;FitAvatarChair(a,r.Height,0);}
            if((r.Net.Flags&128)!=0){var parts=r.Layered?r.Layered.Parts:null;var factor=parts?new Vector2(r.Width/parts.ReferenceSize.x,r.Height/parts.ReferenceSize.y):Vector2.one;var mount=AnimalVisualRig.EnsureFrozenHeadMount(a.Pose,parts,factor,r.Height);var suction=ChaosPropGeometry.MakeHeadPlunger(mount,"PlungerFace_Podium");suction.localScale=Vector3.one*.8f;}
            {var parts=r.Layered?r.Layered.Parts:null;var factor=parts?new Vector2(r.Width/parts.ReferenceSize.x,r.Height/parts.ReferenceSize.y):Vector2.one;AnimalHatVisual.CreateFrozenLoadout(a.Pose,r.Net.Cosmetics,parts,factor,r.Width,r.Height,r.Material,r.Mesh);}
            PaperStainOverlayComp.CreateFrozen(a.Pose,r.Net.StainMask,r.Material,r.Mesh,r.Width,r.Height);paper.SetErasure(r.Net.EraseRemaining>0?1:0);
            return a;
        }
        private static void FitAvatarChair(Avatar avatar,float height,float clock)
        {
            var neck=ComedyPropGeometry.BrokenChairNeckPosition(avatar.NeckHead,avatar.Pose,height);
            // The podium root already carries GameplayScale; pose Y carries biscuit compression.
            ComedyPropGeometry.FitBrokenChair(avatar.Chair,neck,avatar.Pose.rotation,1,Mathf.Abs(avatar.Pose.localScale.y),clock);
        }
        private void Label(string title,Vector3 point,float scale,Color color)
        {
            var text=new GameObject("PodiumAwardLabel").AddComponent<TextMesh>();text.transform.SetParent(_root,false);text.transform.localPosition=point;text.transform.localScale=Vector3.one*scale;text.text=title;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.fontSize=52;text.characterSize=1;text.color=color;text.font=ArenaAnimals.UI.ArenaHudView.SharedFont;text.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
        }
        private void Confetti()
        {
            var node=new GameObject("PooledPodiumConfetti");node.transform.SetParent(_root,false);node.transform.localPosition=Vector3.up*4;var ps=node.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.playOnAwake=false;main.maxParticles=220;main.startLifetime=3.5f;main.startSize=.09f;main.startSpeed=2.6f;main.gravityModifier=.23f;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.24f,.38f),new Color(.2f,.95f,1));
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(7,.2f,1);shape.randomDirectionAmount=1;main.startSpeed=new ParticleSystem.MinMaxCurve(1.5f,4.5f);main.gravityModifier=.6f;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.red,0),new GradientColorKey(Color.yellow,.25f),new GradientColorKey(Color.green,.5f),new GradientColorKey(Color.cyan,.75f),new GradientColorKey(Color.magenta,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});main.startColor=new ParticleSystem.MinMaxGradient{mode=ParticleSystemGradientMode.RandomColor,gradient=gradient};var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,160)});var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=Resources.Load<PaperComedyResources>("PaperComedyResources").DustMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;ps.Play();
        }
        public void TickPresentation(float dt)
        {
            if(!_root)return;_age+=dt;_root.position=new Vector3(0,Mathf.Lerp(-2.5f,0,Mathf.SmoothStep(0,1,_age/.7f)),-3);
            for(int i=0;i<3;i++)
            {
                var a=_avatars[i];if(a==null)continue;bool flat=(a.Net.Flags&1)!=0;
                if(a.ChairRemaining>0){a.ChairRemaining=Mathf.Max(0,a.ChairRemaining-dt);if(a.ChairRemaining<=0)FinishChairPresentation(a,flat);}
                a.Pose.localRotation=Quaternion.Euler(0,0,Mathf.Sin(_age*3+i)*2);
                if(a.Chair&&a.ChairRemaining>0)FitAvatarChair(a,_remains[a.Net.EntityId].Height,_age);
                a.Face.SetCrushedPresentation(flat,_age,flat?.39f:1);
                a.Face.SetExpression(a.Faces,a.ChairRemaining>0?EFaceExpression.HeadacheSquint:flat?EFaceExpression.CrushedPeek:(EFaceExpression)a.Net.Expression,(a.Net.Flags&2)!=0?new Color(.55f,.92f,.35f):Color.white,0,Color.white);
                if(a.Bump&&a.ChairRemaining>0)
                {
                    float total=ArenaAnimals.Config.DurianComedyTuning.Current.BrokenChairDuration,elapsed=total-a.ChairRemaining;
                    // Remains display the restrained completed swelling, without replaying its inflation.
                    a.Bump.localScale=ComedyPropGeometry.BumpScale(elapsed,total,true);
                    ComedyPropGeometry.PoseBumpStar(a.StarA,0,_age,elapsed,true);
                    ComedyPropGeometry.PoseBumpStar(a.StarB,1,_age,elapsed,true);
                    ComedyPropGeometry.PoseBumpStar(a.StarC,2,_age,elapsed,true);
                }
            }
        }
        private static void FinishChairPresentation(Avatar a,bool flat)
        {
            if(a.Chair)a.Chair.gameObject.SetActive(false);if(a.Bump)a.Bump.gameObject.SetActive(false);if(a.HugPaws)a.HugPaws.gameObject.SetActive(false);if(a.IdlePaws)a.IdlePaws.gameObject.SetActive(true);
            if(flat||a.Net.Expression==(int)EFaceExpression.HeadacheSquint)a.Net.Expression=(int)(flat?EFaceExpression.CrushedPeek:EFaceExpression.Normal);
            if(!a.Parts)return;
            if(a.Parts.UseArticulatedCat)ArticulatedCatRig.RelaxFrozenForelimbs(a.Pose,a.Parts,a.PartFactor);
            else for(int i=0;i<2;i++){var arm=i==0?a.ArmL:a.ArmR;if(!arm)continue;var rest=i==0?a.Parts.ArmL.Position:a.Parts.ArmR.Position;arm.localPosition=new Vector3(rest.x*a.PartFactor.x,rest.y*a.PartFactor.y,rest.z);var part=i==0?a.Parts.ArmL:a.Parts.ArmR;arm.localRotation=LayeredPaperRig.ArmRestRotation(part,Vector2.Scale(part.Size,a.PartFactor),a.Parts.UseAuthoredLimbAnchors);arm.localScale=Vector3.one;}
            var expression=(EFaceExpression)a.Net.Expression;
            if(a.Parts.EnableBossAccessories&&a.Net.BossState!=0&&expression==EFaceExpression.Normal)a.Net.Expression=(int)(expression=EFaceExpression.AttackOrSmug);
            if(a.LayeredHead&&a.Parts.UseFullHeadExpressions)a.LayeredHead.SetAppearance(a.Parts.FullHeads.Resolve(expression),Color.white,0,Color.white);if(a.Boss){a.Boss.SetExpression(expression);a.Boss.SetFrozenHandsFree();}
            if(a.Peeking){a.Peeking.Tick(expression==EFaceExpression.CrushedPeek,0,Color.white,0,Color.white);a.Peeking.AutoAnimate=true;}
        }
        private void LateUpdate(){if(_pendingShowAfterSlowMo&&!ArenaKoSlowMoController.IsFinalFinishActive){_pendingShowAfterSlowMo=false;Show(false);}TickPresentation(Time.unscaledDeltaTime);}
        public void Clear()
        {
            _pendingShowAfterSlowMo=false;
            if(_root)Destroy(_root.gameObject);_root=null;_focus=null;for(int i=0;i<3;i++)_avatars[i]=null;
            if(_hiddenWorldRoot)_hiddenWorldRoot.SetActive(true);_hiddenWorldRoot=null;GameEntry.Instance?.Replicator?.SetPresentationActive(true);
            for(int i=1;i<6;i++){var a=Actor(i);if(a)a.gameObject.SetActive(true);}
            if(Camera.main&&Camera.main.TryGetComponent<ArenaThirdPersonCamera>(out var camera))camera.SetPodiumView(null);EventBus.Instance.Publish(new PodiumPresentationEvent{Active=false});
        }
        private void OnDestroy(){Clear();EventBus.Instance.Unsubscribe<BossAccessoryChangedEvent>(OnBoss);EventBus.Instance.Unsubscribe<CosmeticAppearanceEvent>(OnCosmetic);EventBus.Instance.Unsubscribe<ActorFinalAppearanceEvent>(OnFinalAppearance);EventBus.Instance.Unsubscribe<ArenaMatchLifecycleEvent>(OnMatch);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRound);if(Instance==this)Instance=null;}
    }
}
