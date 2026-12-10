using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.GameMode
{
    // World pickup/physics implementation; the Lua scheduler selects events and durations.
    public sealed class ArenaAirdropController:MonoBehaviour
    {
        public static ArenaAirdropController Instance{get;private set;}
        public readonly System.Collections.Generic.List<ArenaBuffPickup> Pickups=new();
        private void Awake()=>Instance=this;
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalEliminatedEvent>(OnEliminated);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalEliminatedEvent>(OnEliminated);
        private void OnEliminated(AnimalEliminatedEvent data)
        {if(isActiveAndEnabled&&ArenaWorld.IsAuthoritative&&ArenaWorld.Instance.InCombat)XLuaManager.Instance.AnimalEliminated(data.EntityId,data.ArenaPosition);}
        public void DropBuffBall(int kind)=>DropBall(kind,Vector3.up*6);
        public void DropBall(int kind,Vector3 position)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat)return;
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=kind==2?"肉鸽强化球_Lv+1":"决胜金球_5s";ArenaSceneLayers.StampInteractable(go);
            go.transform.SetParent(ArenaWorld.Instance.InteractableGroup);go.transform.position=position;go.transform.localScale=Vector3.one*.9f;
            var body=go.AddComponent<Rigidbody>();body.mass=.5f;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.interpolation=RigidbodyInterpolation.Interpolate;
            var trigger=new GameObject("BuffPickupTrigger");trigger.transform.SetParent(go.transform,false);
            var collider=trigger.AddComponent<SphereCollider>();collider.radius=.85f;collider.isTrigger=true;
            var pickup=trigger.AddComponent<ArenaBuffPickup>();pickup.Kind=kind;pickup.Root=go;
            Pickups.Add(pickup);
            var material=new Material(Shader.Find("Standard"));material.color=kind==2?new Color(.25f,.85f,1):new Color(1,.72f,.12f);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",material.color*1.5f);
            go.GetComponent<Renderer>().sharedMaterial=material;pickup.OwnedMaterial=material;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=material.color;light.range=3;light.intensity=1.5f;
            var label=new GameObject("RewardLabel").AddComponent<TextMesh>();label.transform.SetParent(go.transform,false);label.transform.localPosition=Vector3.up;label.text=kind==2?"强化 +1":"决胜 5s";label.characterSize=.16f;label.fontSize=48;label.anchor=TextAnchor.LowerCenter;label.color=material.color;
            label.font=ArenaAnimals.UI.ArenaHudView.SharedFont;label.GetComponent<Renderer>().sharedMaterial=label.font.material;
            go.AddComponent<ArenaRewardLabel>();
        }
        private void OnDestroy(){if(Instance==this)Instance=null;}
    }
    public sealed class ArenaBuffPickup:MonoBehaviour
    {
        public int Kind;public GameObject Root;public Material OwnedMaterial;
        private bool _claimed;
        private float _remaining;
        private void Awake()=>_remaining=ArenaAnimals.Config.ConfigTables.Tuning.ItemLifetime;
        private void Update()
        {
            if(!ArenaWorld.IsAuthoritative||!Root)return;
            var world=ArenaWorld.Instance;if(!world||!world.InCombat)return;
            _remaining-=Time.deltaTime;
            if(_remaining<=0||Root.transform.position.y< -8){Root.SetActive(false);Destroy(Root);}
        }
        private void OnTriggerEnter(Collider other)
        {
            if(_claimed||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat)return;
            var actor=other.GetComponent<AnimalEntity>();if(!actor||!actor.IsAlive||actor.IsCarried)return;
            _claimed=true;Root.SetActive(false);
            LuaCombatBridge.OnBuffPickedUp(actor,Kind);
            Destroy(Root);
        }
        private void OnDisable(){if(ArenaAirdropController.Instance)ArenaAirdropController.Instance.Pickups.Remove(this);}
        private void OnDestroy(){if(OwnedMaterial)Destroy(OwnedMaterial);}
    }
    public sealed class ArenaRewardLabel:MonoBehaviour
    {
        private Transform _label;private Camera _camera;
        private void Start(){_label=transform.Find("RewardLabel");_camera=Camera.main;}
        private void LateUpdate(){if(!_camera)_camera=Camera.main;if(_label&&_camera){_label.rotation=_camera.transform.rotation;_label.position=transform.position+Vector3.up*1.0f;}}
    }
}
