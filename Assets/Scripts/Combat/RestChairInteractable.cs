using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class RestChairInteractable:MonoBehaviour,IInteractable
    {
        public AnimalEntity Occupant{get;private set;}public float CooldownRemaining{get;private set;}
        private float _healTimer;private Transform _model;private bool _priorKinematic;public float DestroyedRemaining{get;private set;}
        public bool CanDemolish=>DestroyedRemaining<=0;
        public string PromptText=>DestroyedRemaining>0?"椅子被拆了":Occupant?"E 起身":"E 坐下摸鱼 / 柴柴拆家";public int Priority=>100;public Vector3 InteractionPoint=>transform.position+Vector3.up*1.2f;
        public bool CanInteract(AnimalEntity actor)=>actor&&actor.IsAlive&&!actor.IsCarried&&DestroyedRemaining<=0&&(actor.Beetle||(CooldownRemaining<=0&&(!Occupant||Occupant==actor)))&&(actor.CanAct||Occupant==actor);
        public void OnInteract(AnimalEntity actor)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat||!CanInteract(actor))return;
            if(actor.Beetle){Demolish(actor);return;}
            if(Occupant==actor){Leave();return;}
            AnimalBeetlePassiveComp.DetachFor(actor,false);
            Occupant=actor;actor.RestChair=this;actor.Carry.DropAll();actor.Movement.ResetControl();_priorKinematic=actor.Body.isKinematic;
            if(!actor.Body.isKinematic){actor.Body.linearVelocity=Vector3.zero;actor.Body.angularVelocity=Vector3.zero;}actor.Body.isKinematic=true;
            var p=transform.position+Vector3.up*(actor.StandingHeight+.55f);actor.transform.SetPositionAndRotation(p,transform.rotation);actor.Body.position=p;actor.Body.rotation=transform.rotation;
            _healTimer=0;AnimalEffects.Cue(actor,6,"坐下摸鱼~",.6f);
        }
        public void Leave()
        {
            var actor=Occupant;Occupant=null;if(!actor)return;actor.RestChair=null;actor.Body.isKinematic=_priorKinematic||!actor.IsAlive;
            if(actor.IsAlive){var p=transform.position+transform.forward*1.2f+Vector3.up*actor.StandingHeight;actor.Body.position=p;actor.transform.position=p;}
        }
        public void Interrupt()
        {
            var actor=Occupant;if(!actor)return;Leave();CooldownRemaining=P0BGameplayTuning.Current.ChairCooldown;
            EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=actor.EntityId,Kind=EComedyMetric.ChairInterrupted});
            AnimalEffects.Status(actor,EAnimalStatus.Stun,P0BGameplayTuning.Current.ChairStun);AnimalEffects.Cue(actor,7,"摸鱼被抓!",.8f);
        }
        public bool Demolish(AnimalEntity actor)
        {
            if(!ArenaWorld.IsAuthoritative||!actor||!actor.Beetle||!actor.CanAct||!CanDemolish)return false;
            Leave();DestroyedRemaining=AllStarCombatTuning.Current.ChairDisableDuration;CooldownRemaining=DestroyedRemaining;
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=actor.EntityId,Kind=56,Position=transform.position+Vector3.up*.5f,Duration=.7f,Text="拆家成功!"});return true;
        }
        public void ApplyRemoteDestroyed(float remaining){DestroyedRemaining=Mathf.Max(0,remaining);CooldownRemaining=DestroyedRemaining;ApplyDestroyedPose();}
        private void ApplyDestroyedPose(){if(!_model)return;_model.localRotation=Quaternion.Euler(0,0,DestroyedRemaining>0?96:CooldownRemaining>0?85:0);_model.localScale=DestroyedRemaining>0?new Vector3(1.15f,.3f,1.1f):Vector3.one;}
        public static RestChairInteractable Create(Transform parent,float radius)
        {
            if(parent&&parent.name!="Interactables")parent=ArenaSceneLayers.FindOrCreateContainer(parent,ArenaSceneLayers.Interactables);
            var go=new GameObject("RestChair · 摸鱼小椅子");ArenaSceneLayers.StampInteractable(go);go.transform.SetParent(parent);go.transform.position=new Vector3(-.85f,0,-.52f)*(radius-2.1f);go.transform.rotation=Quaternion.LookRotation(-go.transform.position.normalized);
            var chair=go.AddComponent<RestChairInteractable>();chair._model=new GameObject("ChairModel").transform;chair._model.SetParent(go.transform,false);
            ArenaVisuals.Primitive("座板",PrimitiveType.Cube,chair._model,new Vector3(0,.5f,0),new Vector3(1.1f,.18f,.9f),new Color(.45f,.8f,.7f));
            ArenaVisuals.Primitive("靠背",PrimitiveType.Cube,chair._model,new Vector3(0,.95f,-.4f),new Vector3(1.1f,.8f,.12f),new Color(.45f,.8f,.7f));
            foreach(float x in new[]{-.4f,.4f})ArenaVisuals.Primitive("凳腿",PrimitiveType.Cube,chair._model,new Vector3(x,.25f,0),new Vector3(.1f,.5f,.7f),Color.gray);
            return chair;
        }
        private void OnEnable()=>SceneInteractions.Register(this);
        private void OnDisable(){Leave();SceneInteractions.Unregister(this);}
        private void FixedUpdate()=>Tick(Time.fixedDeltaTime);
        public void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat)return;
            var flat=Vector3.ProjectOnPlane(transform.position,Vector3.up);float limit=ArenaWorld.Instance.Radius-1.6f;
            if(flat.magnitude>limit){transform.position=flat.normalized*limit;if(Occupant){var p=transform.position+Vector3.up*(Occupant.StandingHeight+.55f);Occupant.Body.position=p;Occupant.transform.position=p;}}
            CooldownRemaining=Mathf.Max(0,CooldownRemaining-dt);DestroyedRemaining=Mathf.Max(0,DestroyedRemaining-dt);ApplyDestroyedPose();
            if(Occupant)
            {if(!Occupant.IsAlive){Leave();return;}_healTimer+=dt;if(_healTimer+.00001f>=P0BGameplayTuning.Current.ChairHealInterval){_healTimer=0;AnimalEffects.Action(Occupant,2);AnimalEffects.Cue(Occupant,6,"惬意~",.5f);}}
        }
    }
}
