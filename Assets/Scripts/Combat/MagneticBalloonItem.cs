using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Combat
{
    public sealed class MagneticBalloonItem:ThrowableItemBase
    {
        private Transform _visual;private Renderer _skin;private MaterialPropertyBlock _block;private readonly LineRenderer[] _arcs=new LineRenderer[3];private static readonly int Flash=Shader.PropertyToID("_FlashAmount");private AnimalEntity _fuseOwner;private bool _armed,_exploded;private float _fuse,_beep;
        private readonly DamageContext _blast=new();
        public bool Armed=>_armed;public float FuseRemaining=>_fuse;public bool Warning{get;private set;}
        protected override void OnConfigured()
        {
            _visual=ChaosPropGeometry.MakeBalloon(transform);_skin=_visual.Find("RedBalloon").GetComponent<Renderer>();_block=new MaterialPropertyBlock();
            for(int i=0;i<3;i++){var arc=ArenaVisuals.Line("WarningLightning_"+i,_visual,new Color(1,1,.25f),.032f);arc.useWorldSpace=false;arc.positionCount=5;for(int p=0;p<5;p++){float a=i*Mathf.PI*2/3+p*.27f;float r=p%2==0?.48f:.65f;arc.SetPosition(p,new Vector3(Mathf.Cos(a)*r,.35f+Mathf.Sin(a)*r,0));}arc.enabled=false;_arcs[i]=arc;}
        }
        public override void OnPickedUp(AnimalEntity holder){if(!ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;base.OnPickedUp(holder);if(!_armed){_armed=true;_fuse=ChaosPropTuning.Current.BalloonFuse;_fuseOwner=holder;}}
        public override void OnThrown(AnimalEntity owner,Vector3 velocity){if(!_armed){_armed=true;_fuse=ChaosPropTuning.Current.BalloonFuse;_fuseOwner=owner;}base.OnThrown(owner,velocity);}
        protected override void Update(){base.Update();if(ArenaWorld.IsAuthoritative&&ArenaWorld.Instance&&ArenaWorld.Instance.InCombat)TickFuse(Time.deltaTime);TickVisual(Time.deltaTime);}
        internal void TickFuse(float dt)
        {if(!_armed||_exploded)return;_fuse-=dt;if(_fuse<=0)Explode();}
        private void FixedUpdate()
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!_armed||_exploded)return;
            Warning=false;if(!Holder)return;var t=ChaosPropTuning.Current;
            foreach(var enemy in ArenaWorld.Instance.Animals)
            {
                if(!enemy||!enemy.IsAlive||enemy==Holder||enemy.IsCarried)continue;
                var delta=Vector3.ProjectOnPlane(enemy.transform.position-Holder.transform.position,Vector3.up);float distance=delta.magnitude;
                if(distance>=t.MagneticRange)continue;Warning=true;
                if(!Holder.Body.isKinematic)Holder.Body.AddForce(delta.normalized*t.MagneticAcceleration,ForceMode.Acceleration);
                if(!enemy.Body.isKinematic)enemy.Body.AddForce(-delta.normalized*t.MagneticAcceleration*.65f,ForceMode.Acceleration);
                if(distance<Holder.CollisionRadius+enemy.CollisionRadius+.25f){Explode();break;}
            }
        }
        internal void TickVisual(float dt)
        {
            if(!_visual||_exploded)return;float pulse=_armed?Mathf.Sin(Time.unscaledTime*(Warning?34:10))*.06f:0;
            _visual.localScale=Vector3.one*(1+pulse);_block.SetFloat(Flash,Warning&&Mathf.Sin(Time.unscaledTime*34)>0?.7f:0);_skin.SetPropertyBlock(_block);for(int i=0;i<_arcs.Length;i++)_arcs[i].enabled=Warning;_beep-=dt;
            if(_armed&&Warning&&_beep<=0){_beep=.16f;EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=Holder?Holder.EntityId:0,Kind=43,Position=transform.position,Duration=.08f});}
        }
        public void ApplyRemote(bool armed,float fuse,bool warning){_armed=armed;_fuse=fuse;Warning=warning;}
        public override void OnHitEntity(AnimalEntity target,Vector3 point){if(ArenaWorld.IsAuthoritative)Explode();}
        public void Explode()
        {
            if(_exploded||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance)return;_exploded=true;var t=ChaosPropTuning.Current;
            Vector3 center=Holder?Holder.transform.position:transform.position;var source=_fuseOwner?_fuseOwner:Thrower;
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=source?source.EntityId:0,Kind=40,Position=center,Duration=.65f});
            foreach(var actor in ArenaWorld.Instance.Animals)
            {
                if(!actor||!actor.IsAlive||actor.IsCarried||(actor.transform.position-center).sqrMagnitude>t.BlastRadius*t.BlastRadius)continue;
                var direction=Vector3.ProjectOnPlane(actor.transform.position-center,Vector3.up);
                if(direction.sqrMagnitude<.01f)direction=source?-source.transform.forward:Vector3.back;
                _blast.Reset(source,actor,ItemConfigId,t.BlastDamage,EDamageTag.Physical|EDamageTag.BodySlam,direction,t.BlastImpulse);
                _blast.CanBeBlocked=false;_blast.HitPoint=actor.VisualRig.HeadAnchor.position;DamagePipeline.Resolve(_blast);
            }
            if(Holder&&ReferenceEquals(Holder.HeldItem,this))Holder.ReleaseHeldItem();gameObject.SetActive(false);Destroy(gameObject);
        }
    }
}
