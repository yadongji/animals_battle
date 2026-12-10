using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Presentation
{
    // A pooled chest-height fan plus three thick claw arcs. Its overlay material keeps palms legible through the paper body.
    public sealed class PaperPalmSwingVFX:MonoBehaviour
    {
        private const int Segments=28;
        internal enum SwingKind{Palm,CatDownstroke,PandaVortex,RoosterSidewave}
        internal SwingKind LastKind{get;private set;}
        internal float LastReach{get;private set;}
        private sealed class Swing
        {
            public GameObject Root;public Mesh Mesh;public MeshRenderer Renderer;public AnimalEntity Owner;public PaperBillboardVisual Paper;
            public readonly Vector3[] Vertices=new Vector3[(Segments+1)*2];public readonly Color[] Colors=new Color[(Segments+1)*2];
            public readonly Vector3[][] Strokes={new Vector3[Segments+1],new Vector3[Segments+1],new Vector3[Segments+1]};
            public readonly LineRenderer[] Claws=new LineRenderer[3],Outlines=new LineRenderer[3];public readonly MaterialPropertyBlock Block=new();
            public Vector3 Direction;public float Start,Reach,Duration,Windup;public int Combo;public bool Active;public SwingKind Kind;
        }
        private readonly Swing[] _pool=new Swing[12];private int _next;
        private Transform _poolRoot;public Transform PoolRoot=>_poolRoot;
        public int EmittedCount{get;private set;}public int LastCombo{get;private set;}
        public int ActiveCount{get{int n=0;foreach(var s in _pool)if(s!=null&&s.Active)n++;return n;}}
        private void Awake()
        {
            var material=ArenaCombatFeedbackTuning.Current.PalmSwingMaterial;
            _poolRoot=new GameObject("PalmSwingEffects").transform;_poolRoot.SetParent(transform,false);
            var triangles=new int[Segments*6];
            for(int i=0;i<Segments;i++){int v=i*2,j=i*6;triangles[j]=v;triangles[j+1]=v+1;triangles[j+2]=v+2;triangles[j+3]=v+1;triangles[j+4]=v+3;triangles[j+5]=v+2;}
            for(int i=0;i<_pool.Length;i++)
            {
                var s=new Swing();s.Root=new GameObject("PalmSwingPool_"+i);s.Root.transform.SetParent(_poolRoot,false);
                s.Mesh=new Mesh{name="PooledPalmFan"};s.Mesh.MarkDynamic();s.Mesh.vertices=s.Vertices;s.Mesh.triangles=triangles;s.Root.AddComponent<MeshFilter>().sharedMesh=s.Mesh;
                s.Renderer=s.Root.AddComponent<MeshRenderer>();s.Renderer.sharedMaterial=material;s.Renderer.shadowCastingMode=ShadowCastingMode.Off;s.Renderer.receiveShadows=false;s.Renderer.sortingOrder=30;
                for(int c=0;c<3;c++){s.Outlines[c]=Line(s.Root.transform,"ClawOutline"+c,material,31);s.Claws[c]=Line(s.Root.transform,"WhiteClaw"+c,material,32);}
                s.Root.SetActive(false);_pool[i]=s;
            }
        }
        private static LineRenderer Line(Transform parent,string name,Material material,int order)
        {
            var node=new GameObject(name);node.transform.SetParent(parent,false);var line=node.AddComponent<LineRenderer>();line.useWorldSpace=false;
            line.sharedMaterial=material;line.positionCount=Segments+1;line.numCapVertices=3;line.numCornerVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.sortingOrder=order;return line;
        }
        private void OnEnable(){EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);}
        private void OnAttack(AnimalAttackEvent data)
        {
            if(data.IsWeapon)return;var owner=ArenaWorldApi.GetActor(data.EntityId);if(!owner||owner.AnimalConfigId==1002)return;
            var s=_pool[_next++%_pool.Length];s.Owner=owner;s.Paper=owner.GetComponentInChildren<PaperBillboardVisual>();s.Combo=Mathf.Clamp(data.ComboIndex<=0?1:data.ComboIndex,1,3);
            s.Kind=owner.AnimalConfigId==1004?SwingKind.CatDownstroke:owner.AnimalConfigId==1001?SwingKind.PandaVortex:owner.AnimalConfigId==1005?SwingKind.RoosterSidewave:SwingKind.Palm;
            s.Direction=Vector3.ProjectOnPlane(data.AttackDirection.sqrMagnitude>.001f?data.AttackDirection:owner.transform.forward,Vector3.up).normalized;
            // Derive left from the event's authoritative facing, not an older interpolated proxy rotation.
            if(s.Kind==SwingKind.RoosterSidewave)s.Direction=Vector3.Cross(s.Direction,Vector3.up).normalized;
            var tuning=ArenaCombatFeedbackTuning.Current;s.Windup=s.Kind==SwingKind.Palm?tuning.PalmWindupDuration:0;
            s.Duration=s.Kind==SwingKind.PandaVortex?(s.Combo==3?AllStarCombatTuning.Current.PandaHeavySpinDuration:AllStarCombatTuning.Current.PandaSpinDuration):s.Kind==SwingKind.CatDownstroke?(s.Combo==3?.28f:.22f):s.Kind==SwingKind.RoosterSidewave?.3f:tuning.PalmArcDuration;
            s.Start=Time.unscaledTime;s.Reach=data.Reach>0?data.Reach:ConfigTables.Tuning.MeleeReach;s.Active=true;s.Root.SetActive(false);LastCombo=s.Combo;LastKind=s.Kind;LastReach=s.Reach;EmittedCount++;
        }
        private void LateUpdate()
        {
            var tuning=ArenaCombatFeedbackTuning.Current;
            foreach(var s in _pool)
            {
                if(s==null||!s.Active)continue;float age=Time.unscaledTime-s.Start-s.Windup;
                if(!s.Owner||!s.Owner.IsAlive||age>=s.Duration){s.Active=false;s.Root.SetActive(false);continue;}
                if(age<0)continue;s.Root.SetActive(true);
                float t=Mathf.Clamp01(age/Mathf.Max(.01f,s.Duration));float fade=t<.35f?1:1-Mathf.SmoothStep(0,1,(t-.35f)/.65f);float reveal=Mathf.Clamp01(age/.075f);
                bool heavy=s.Combo==3;float radius=Mathf.Max(.8f,s.Reach-s.Owner.CollisionRadius*.8f)*(heavy?1.25f:1);
                float width=tuning.PalmArcWidth*(heavy?1.8f:1);float half=tuning.PalmArcHalfAngle*(heavy?1.15f:1);float direction=s.Combo==2?-1:1;
                var foot=s.Owner.transform.position-Vector3.up*s.Owner.StandingHeight;
                if(s.Kind!=SwingKind.Palm){DrawSpecial(s,foot,t,fade,reveal);continue;}
                s.Root.transform.SetPositionAndRotation(foot+Vector3.up*(tuning.PalmArcHeight*s.Owner.GameplayScale)+s.Direction*(s.Owner.CollisionRadius+.12f)+(s.Paper?s.Paper.AttackVisualOffset:Vector3.zero),Quaternion.LookRotation(s.Direction));
                for(int i=0;i<=Segments;i++)
                {
                    float f=i/(float)Segments;float a=Mathf.Lerp(-half,-half+2*half*reveal,f)*direction*Mathf.Deg2Rad;var radial=new Vector3(Mathf.Sin(a),.04f*Mathf.Sin(f*Mathf.PI),Mathf.Cos(a));
                    float inner=heavy?radius*.35f:radius*.75f;
                    s.Vertices[i*2]=radial*inner;s.Vertices[i*2+1]=radial*radius;
                    float edge=Mathf.Sin(f*Mathf.PI);s.Colors[i*2]=heavy?new Color(1,.12f,.025f,.38f*edge):new Color(1,1,1,.08f*edge);
                    s.Colors[i*2+1]=heavy?new Color(1,.76f,.06f,.74f*edge):new Color(1,1,1,.26f*edge);
                    for(int c=0;c<3;c++)s.Strokes[c][i]=radial*radius*(.68f+c*.16f)+Vector3.up*(c*.025f);
                }
                s.Mesh.SetVertices(s.Vertices);s.Mesh.SetColors(s.Colors);s.Mesh.bounds=new Bounds(Vector3.zero,Vector3.one*12);
                s.Block.SetColor("_Color",new Color(1,1,1,fade));s.Renderer.SetPropertyBlock(s.Block);
                for(int c=0;c<3;c++)
                {
                    var color=heavy?(c==1?new Color(1,.2f,.025f):new Color(1,.87f,.16f)):Color.white;
                    s.Claws[c].startColor=s.Claws[c].endColor=color;s.Claws[c].widthMultiplier=width;
                    s.Outlines[c].startColor=s.Outlines[c].endColor=new Color(.025f,.035f,.055f,.8f);s.Outlines[c].widthMultiplier=width+.045f;
                    s.Claws[c].SetPositions(s.Strokes[c]);s.Outlines[c].SetPositions(s.Strokes[c]);s.Claws[c].SetPropertyBlock(s.Block);s.Outlines[c].SetPropertyBlock(s.Block);
                }
            }
        }
        private static void DrawSpecial(Swing s,Vector3 foot,float t,float fade,float reveal)
        {
            bool heavy=s.Combo==3,wind=s.Kind==SwingKind.PandaVortex,cat=s.Kind==SwingKind.CatDownstroke;
            float radius=s.Reach,height=s.Owner.VisualRig.TotalVisualScale*(cat?1.55f:1.1f);
            s.Root.transform.SetPositionAndRotation(foot+Vector3.up*.04f,Quaternion.LookRotation(s.Direction));
            float dirSign=s.Combo==2?-1f:1f;
            float catTilt=s.Combo==1?-32f:s.Combo==2?32f:0f;
            float tiltRad=catTilt*Mathf.Deg2Rad,cosTilt=Mathf.Cos(tiltRad),sinTilt=Mathf.Sin(tiltRad);
            for(int i=0;i<=Segments;i++)
            {
                float f=i/(float)Segments;
                float edge=Mathf.Sin(f*Mathf.PI);
                if(wind)
                {
                    // 黑白水墨挥刀扇形斩击：1/2 段左右大刀横斩，3 段 360° 老板狂风大斩！
                    float span=heavy?340f:245f;
                    float spinLead=t*(heavy?260f:135f);
                    float angleDeg=(-span*.5f+span*reveal*f+spinLead)*dirSign;
                    float angle=angleDeg*Mathf.Deg2Rad;
                    float r=radius*Mathf.Lerp(.72f,1.08f,Mathf.Clamp01(t*3.8f));
                    float bladeThick=Mathf.Lerp(heavy?.42f:.34f,heavy?.62f:.52f,f)*Mathf.Pow(edge,.45f);
                    float ySlash=height*.54f+Mathf.Sin(angle)*height*.14f*dirSign;
                    var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    s.Vertices[i*2]=radial*(r*(1f-bladeThick))+Vector3.up*(ySlash-.02f);
                    s.Vertices[i*2+1]=radial*r+Vector3.up*(ySlash+.02f);
                    // 内圈墨黑水墨刀腹 → 外圈雪白寒光刀锋
                    s.Colors[i*2]=new Color(.04f,.04f,.06f,.86f*edge);
                    s.Colors[i*2+1]=new Color(.98f,.99f,1f,.94f*edge);
                    // 三道黑白双色刀风弧线（外白锋、中墨黑、内银风）
                    for(int c=0;c<3;c++)
                    {
                        float cr=r*(c==0?1.02f:c==1?.82f:.64f);
                        float cy=ySlash+(c==0?.05f:c==1?.01f:-.03f);
                        s.Strokes[c][i]=radial*cr+Vector3.up*cy;
                    }
                }
                else if(cat)
                {
                    // 三道鲜红锋利弧线：1 段左上→右下斜劈，2 段右上→左下反劈，3 段正中霸气三连大红爪斩！
                    float arcAngle=Mathf.Lerp(-1.18f,1.18f*reveal*2f-1.18f,f);
                    float z=Mathf.Cos(arcAngle)*radius*(heavy?1.06f:.92f)+.18f;
                    float localY=Mathf.Sin(-arcAngle)*radius*(heavy?.72f:.58f);
                    float centerY=height*.62f;
                    float curveX=Mathf.Sin(f*Mathf.PI)*.14f*dirSign;
                    float spread=heavy?.24f:.19f;
                    // 极淡血红刀气底面，突出三道鲜红弧线本身
                    s.Vertices[i*2]=new Vector3(curveX-spread*cosTilt,centerY+localY-spread*sinTilt,z-.06f);
                    s.Vertices[i*2+1]=new Vector3(curveX+spread*cosTilt,centerY+localY+spread*sinTilt,z+.06f);
                    s.Colors[i*2]=new Color(.92f,.06f,.10f,.14f*edge);
                    s.Colors[i*2+1]=new Color(1f,.22f,.24f,.24f*edge);
                    for(int c=0;c<3;c++)
                    {
                        float offset=(c-1)*spread;
                        float lag=(c==1?0f:.06f);
                        float lx=curveX+offset*cosTilt+localY*sinTilt*.55f;
                        float ly=centerY+localY*cosTilt-offset*sinTilt+(c==1?.05f:0f);
                        float lz=z+lag+(1f-Mathf.Abs(c-1))*.08f;
                        s.Strokes[c][i]=new Vector3(lx,ly,lz);
                    }
                }
                else
                {
                    float angle=Mathf.Lerp(-Mathf.PI*.5f,Mathf.PI*.5f*2*reveal-Mathf.PI*.5f,f);
                    var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    s.Vertices[i*2]=radial*radius*.52f+Vector3.up*height*.53f;s.Vertices[i*2+1]=radial*radius+Vector3.up*height*.53f;
                    for(int c=0;c<3;c++)s.Strokes[c][i]=radial*radius*(.74f+c*.13f)+Vector3.up*height*(.48f+c*.11f);
                    var gold=heavy?new Color(1,.56f,.08f):new Color(1,.91f,.62f);
                    s.Colors[i*2]=new Color(gold.r,gold.g,gold.b,.1f);s.Colors[i*2+1]=new Color(gold.r,gold.g,gold.b,.35f);
                }
            }
            s.Mesh.SetVertices(s.Vertices);s.Mesh.SetColors(s.Colors);s.Mesh.bounds=new Bounds(Vector3.up*height*.5f,new Vector3(radius*2+1,height*3,radius*2+1));
            s.Block.SetColor("_Color",new Color(1,1,1,fade));s.Renderer.SetPropertyBlock(s.Block);
            for(int c=0;c<3;c++)
            {
                Color color,outlineColor;
                float width;
                if(wind)
                {
                    // 黑白水墨三弧：外锋雪白 + 中段纯黑水墨 + 内风银白
                    color=c==1?new Color(.04f,.04f,.06f,1f):c==0?Color.white:new Color(.88f,.91f,.96f,.92f);
                    outlineColor=c==1?new Color(.98f,.98f,1f,.95f):new Color(.03f,.03f,.05f,1f);
                    width=(c==0?.13f:c==1?.16f:.085f)*(heavy?1.35f:1f);
                }
                else if(cat)
                {
                    // 猫猫三拳：全三道鲜红锋利弧线 + 深红黑勾边
                    color=c==1?new Color(1f,.16f,.22f,1f):new Color(.94f,.07f,.14f,1f);
                    outlineColor=new Color(.14f,.01f,.03f,.96f);
                    width=(c==1?.105f:.082f)*(heavy?1.35f:1f);
                }
                else
                {
                    color=c==1?Color.white:new Color(1,.9f,.57f);
                    outlineColor=new Color(.025f,.025f,.03f,1);
                    width=.14f*(heavy?1.5f:1);
                }
                s.Claws[c].startColor=s.Claws[c].endColor=color;s.Claws[c].widthMultiplier=width;
                s.Outlines[c].startColor=s.Outlines[c].endColor=outlineColor;s.Outlines[c].widthMultiplier=width+.052f;
                s.Claws[c].SetPositions(s.Strokes[c]);s.Outlines[c].SetPositions(s.Strokes[c]);s.Claws[c].SetPropertyBlock(s.Block);s.Outlines[c].SetPropertyBlock(s.Block);
            }
        }
        private void OnReset(WorldPresentationResetEvent data){foreach(var s in _pool)if(s!=null){s.Active=false;s.Root.SetActive(false);}}
        private void OnDisable(){EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);}
        private void OnDestroy(){foreach(var s in _pool)if(s!=null&&s.Mesh)Destroy(s.Mesh);}
    }
}
