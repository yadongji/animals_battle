using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Presentation
{
    // Bounded one-shot pulses only. Logical buffs use HUD badges, never ambient line rings.
    public sealed class RoguelikeFeedbackVFX:MonoBehaviour
    {
        private sealed class Pulse{public LineRenderer Line;public readonly Vector3[] Points=new Vector3[48];public int Entity,Effect;public float Started;public bool Active;}
        private readonly Pulse[] _pulses=new Pulse[16];private readonly float[,] _last=new float[6,16];private int _index;
        private Material _material;private CombatParticlePool _particles;
        public int TriggeredCount{get;private set;}public int LastCardId{get;private set;}
        public int ActiveAuras(int effect)=>0;
        public int ActivePulses{get{int count=0;foreach(var p in _pulses)if(p!=null&&p.Active)count++;return count;}}
        public static Color ColorFor(int id)=>id==3001?new Color(1,.2f,.25f):id==3002?new Color(.9f,.06f,.2f):id==3005?new Color(1,.38f,.08f):id==3006?new Color(.65f,.24f,1):id==3009?new Color(.35f,1,.18f):id==3012?new Color(1,.93f,.1f):id==3013?new Color(1,.76f,.15f):id==3014?Color.cyan:new Color(.3f,.85f,1);
        private void Awake()
        {
            _material=new Material(Shader.Find("Sprites/Default"));_particles=GetComponent<CombatParticlePool>();
            for(int i=0;i<_pulses.Length;i++)
            {
                var go=new GameObject("CardPulse"+i);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=_material;
                line.useWorldSpace=true;line.loop=true;line.positionCount=48;line.widthMultiplier=.11f;line.numCornerVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
                _pulses[i]=new Pulse{Line=line};
            }
            ResetTimes();
        }
        private void ResetTimes(){for(int e=0;e<6;e++)for(int c=0;c<16;c++)_last[e,c]=-100;}
        private void OnEnable(){EventBus.Instance.Subscribe<CardTriggeredEvent>(OnTrigger);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);}
        private void OnTrigger(CardTriggeredEvent cue)
        {
            if(cue.TextOnly)return;int slot=cue.CardId==4002?15:cue.CardId-3000;if(cue.EntityId<1||cue.EntityId>5||slot<0||slot>=16)return;
            if(Time.unscaledTime-_last[cue.EntityId,slot]<.25f)return;_last[cue.EntityId,slot]=Time.unscaledTime;
            var actor=ArenaWorldApi.GetActor(cue.EntityId);if(!actor||!actor.IsAlive)return;
            TriggeredCount++;LastCardId=cue.CardId;var pulse=_pulses[_index++%_pulses.Length];pulse.Entity=cue.EntityId;pulse.Effect=cue.CardId;pulse.Started=Time.unscaledTime;pulse.Active=true;
            _particles?.Burst(actor.transform.position+Vector3.up*.25f,ColorFor(cue.CardId),6,1.6f);
        }
        private void OnReset(WorldPresentationResetEvent data){foreach(var p in _pulses){p.Active=false;p.Line.enabled=false;}ResetTimes();_particles?.Clear();}
        private void LateUpdate()
        {
            float duration=Mathf.Clamp(ArenaCombatFeedbackTuning.Current.CardPulseDuration,.05f,.28f);
            foreach(var p in _pulses)
            {
                if(!p.Active)continue;float t=(Time.unscaledTime-p.Started)/duration;var actor=ArenaWorldApi.GetActor(p.Entity);
                if(t>=1||!actor||!actor.IsAlive){p.Active=false;p.Line.enabled=false;continue;}
                p.Line.enabled=true;float radius=Mathf.Lerp(.35f,p.Effect==3005?2.2f:actor.CollisionRadius+.6f,t);var center=actor.transform.position-Vector3.up*actor.StandingHeight+Vector3.up*.09f;
                for(int i=0;i<p.Points.Length;i++){float a=i/(float)p.Points.Length*Mathf.PI*2;p.Points[i]=center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;}
                p.Line.SetPositions(p.Points);var color=ColorFor(p.Effect);color.a=1-t;p.Line.startColor=p.Line.endColor=color;
            }
        }
        private void OnDisable(){EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnTrigger);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);}
        private void OnDestroy(){if(_material)Destroy(_material);}
    }
}