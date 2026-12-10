using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
namespace ArenaAnimals.UI
{
    // Fixed pool; consumes snapshots only, never stores an AnimalEntity or its Transform.
    [DefaultExecutionOrder(300)]
    public sealed class WorldHealthBarView:MonoBehaviour
    {
        private sealed class Slot
        {
            public RectTransform Root,BadgeRect,CarryRect;public Text Name,Badge,Carry;public Image Health,White;
            public WorldActorPresentationEvent Data;public CarryWindowEvent CarryData;
            public float Ratio,WhiteRatio,DelayUntil;public bool Initialized;public int LastTenth=-1;
            public RectTransform ChargeRoot,ChargeCap;public Image ChargeFill;public Text ChargeLabel;public int LastChargeCode=-1;
            public RectTransform NutRoot;public Text Nuts;public int LastNuts=-1;
        }
        private readonly Slot[] _slots=new Slot[6];private Camera _camera;private RectTransform _root;
        private Sprite _solid;private int _round;
        private static readonly string[] NutLabels={"","1","2","3","4","5"};
        internal bool NutBadgeVisible(int id)=>_slots[id].NutRoot.gameObject.activeInHierarchy;
        internal Text NutLabel(int id)=>_slots[id].Nuts;
        public int VisibleBars{get;private set;}
        public float BufferedRatio(int id)=>_slots[id].WhiteRatio;
        public bool BadgeVisible(int id)=>_slots[id].Data.LastHpBadge&&_slots[id].Root.gameObject.activeSelf;
        public bool ChargeVisible(int id)=>_slots[id].ChargeRoot.gameObject.activeInHierarchy;
        public float ChargeAmount(int id)=>_slots[id].ChargeFill.fillAmount;
        public void Initialize()
        {
            _root=(RectTransform)transform;_camera=Camera.main;var refs=gameObject.AddComponent<UIReferenceCollector>();
            var tex=Texture2D.whiteTexture;_solid=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f);
            var size=ArenaCombatFeedbackTuning.Current.HealthBarSize;
            for(int id=1;id<_slots.Length;id++)
            {
                var rt=ArenaUiPrimitives.Rect("HealthBar_"+id,transform,Vector2.one*.5f,Vector2.zero,new Vector2(210,50),new Vector2(.5f,0));
                var name=ArenaUiPrimitives.Label("AnimalName",rt,Vector2.zero,new Vector2(210,24),18);
                var bar=ArenaUiPrimitives.Rect("HpTrack",rt,new Vector2(0,1),new Vector2((210-size.x)*.5f,-29),new Vector2(size.x,Mathf.Max(size.y,13f)),new Vector2(0,1));
                LambStyleUiTheme.StylePillTrack(bar.gameObject.AddComponent<Image>(),LambStyleUiTheme.TrackBg);
                var white=Fill("DelayedWhite",bar,LambStyleUiTheme.ParchmentCream);var hp=Fill("Health",bar,id==1?LambStyleUiTheme.MintAccent:LambStyleUiTheme.CrimsonAccent);white.enabled=id!=1;
                var badge=ArenaUiPrimitives.Label("LastHP",rt,new Vector2(40,-22),new Vector2(95,28),21);badge.alignment=TextAnchor.MiddleLeft;badge.text="0.01%";
                var carry=ArenaUiPrimitives.Rect("CarrySeconds_"+id,transform,Vector2.one*.5f,Vector2.zero,new Vector2(110,38),Vector2.one*.5f);
                var timer=ArenaUiPrimitives.Label("Countdown",carry,Vector2.zero,new Vector2(110,38),27);timer.color=new Color(1,.8f,.18f);
                _slots[id]=new Slot{Root=rt,Name=name,Badge=badge,BadgeRect=badge.rectTransform,Health=hp,White=white,CarryRect=carry,Carry=timer};
                var nuts=ArenaUiPrimitives.Rect("ChestnutBadge",rt,new Vector2(.5f,1),new Vector2(116,7),new Vector2(72,36),new Vector2(.5f,0));var nutCard=nuts.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(nutCard,LambStyleUiTheme.ParchmentCream,true);nutCard.raycastTarget=false;
                var picture=ArenaUiPrimitives.Rect("ChestnutIcon",nuts,new Vector2(0,1),new Vector2(5,-5),new Vector2(26,26),new Vector2(0,1));var icon=picture.gameObject.AddComponent<RawImage>();icon.raycastTarget=false;var catalog=Resources.Load<ArenaAnimals.Presentation.PaperItemVisualCatalog>("PaperItemVisualCatalog");icon.texture=catalog?catalog.Find(2205)?.Texture:null;icon.enabled=icon.texture;
                var number=ArenaUiPrimitives.Label("ChestnutCount",nuts,new Vector2(30,-1),new Vector2(36,34),27);number.alignment=TextAnchor.MiddleCenter;number.fontStyle=FontStyle.Bold;number.color=LambStyleUiTheme.GoldAccent;
                _slots[id].NutRoot=nuts;_slots[id].Nuts=number;nuts.gameObject.SetActive(false);refs.Register("Chestnuts"+id,number);
                var charge=ArenaUiPrimitives.Rect("ThrowCharge",rt,new Vector2(0,1),new Vector2((210-size.x)*.5f,-43),new Vector2(size.x,6),new Vector2(0,1));ArenaUiPrimitives.Panel(charge,new Color(.06f,.07f,.09f,.95f));
                var chargeFill=Fill("ChargeFill",charge,Color.yellow);var cap=ArenaUiPrimitives.Rect("StaminaCap",charge,new Vector2(0,1),Vector2.zero,new Vector2(2,11),new Vector2(.5f,1));ArenaUiPrimitives.Panel(cap,Color.white);
                var chargeLabel=ArenaUiPrimitives.Label("ChargeTier",charge,new Vector2(-12,-8),new Vector2(160,20),13);
                _slots[id].ChargeRoot=charge;_slots[id].ChargeFill=chargeFill;_slots[id].ChargeCap=cap;_slots[id].ChargeLabel=chargeLabel;charge.gameObject.SetActive(false);refs.Register("Charge"+id,chargeFill);refs.Register("ChargeCap"+id,cap);
                rt.gameObject.SetActive(false);carry.gameObject.SetActive(false);refs.Register("HealthBar"+id,rt);refs.Register("Name"+id,name);refs.Register("HpFill"+id,hp);refs.Register("WhiteFill"+id,white);refs.Register("LastHp"+id,badge);refs.Register("CarryTimer"+id,timer);
            }
            EventBus.Instance.Subscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Subscribe<CarryWindowEvent>(OnCarry);
        }
        private Image Fill(string name,RectTransform parent,Color color)
        {
            float pad=parent.sizeDelta.y>=10f?3f:1f;
            var rt=ArenaUiPrimitives.Rect(name,parent,new Vector2(0,1),new Vector2(pad,-pad),new Vector2(Mathf.Max(4,parent.sizeDelta.x-pad*2),Mathf.Max(3,parent.sizeDelta.y-pad*2)),new Vector2(0,1));
            var image=rt.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
            image.sprite=_solid;image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;return image;
        }
        private void OnActor(WorldActorPresentationEvent data)
        {
            if(data.EntityId<1||data.EntityId>=_slots.Length||data.RoundId!=_round)return;
            var slot=_slots[data.EntityId];float ratio=Mathf.Clamp01(data.Hp/Mathf.Max(.01f,data.MaxHp));
            if(!slot.Initialized){slot.WhiteRatio=ratio;slot.Initialized=true;}
            else if(ratio<slot.Ratio-.0001f)slot.DelayUntil=Time.unscaledTime+ArenaCombatFeedbackTuning.Current.WhiteBarDelay;
            else if(ratio>slot.Ratio)slot.WhiteRatio=Mathf.Max(slot.WhiteRatio,ratio);
            if(slot.Data.Name!=data.Name)slot.Name.text=data.Name;
            slot.Ratio=ratio;slot.Data=data;slot.Health.fillAmount=ratio;
        }
        private void OnCarry(CarryWindowEvent data)
        {if(data.HolderId>0&&data.HolderId<_slots.Length)_slots[data.HolderId].CarryData=data;}
        private void OnReset(WorldPresentationResetEvent data)
        {
            _round=data.RoundId;foreach(var slot in _slots)if(slot!=null){slot.Data=default;slot.CarryData=default;slot.Initialized=false;slot.LastTenth=slot.LastChargeCode=slot.LastNuts=-1;slot.Root.gameObject.SetActive(false);slot.CarryRect.gameObject.SetActive(false);slot.ChargeRoot.gameObject.SetActive(false);slot.NutRoot.gameObject.SetActive(false);}
        }
        private bool Project(Vector3 world,out Vector2 point)
        {
            point=default;if(!_camera)return false;var v=_camera.WorldToViewportPoint(world);
            point=new Vector2((v.x-.5f)*_root.rect.width,(v.y-.5f)*_root.rect.height);return v.z>0&&v.x>-.1f&&v.x<1.1f&&v.y>-.1f&&v.y<1.1f;
        }
        private void LateUpdate()=>TickPresentation(Time.unscaledTime);
        internal void TickPresentation(float now)
        {
            if(!_camera)_camera=Camera.main;VisibleBars=0;var tuning=ArenaCombatFeedbackTuning.Current;
            for(int id=1;id<_slots.Length;id++)
            {
                var slot=_slots[id];if(slot==null)continue;
                bool visible=Project(slot.Data.HeadPosition,out var point)&&slot.Initialized&&slot.Data.Alive;
                slot.Root.gameObject.SetActive(visible);if(visible){VisibleBars++;slot.Root.anchoredPosition=point;}
                int local=GameEntry.Instance&&GameEntry.Instance.NetService!=null?GameEntry.Instance.NetService.LocalEntityId:1;
                bool concealed=id!=local&&ArenaAnimals.GameMode.ItemBattleWorldController.IsHiddenInBush(id);
                slot.Name.gameObject.SetActive(!concealed);slot.Health.transform.parent.gameObject.SetActive(!concealed);
                int nuts=Mathf.Clamp(slot.Data.StoredNuts,0,5);bool alarm=nuts>=AllStarCombatTuning.Current.NutAlarmThreshold;slot.NutRoot.gameObject.SetActive(visible&&nuts>0&&(!concealed||alarm));
                if(slot.LastNuts!=nuts){slot.LastNuts=nuts;slot.Nuts.text=NutLabels[nuts];slot.Nuts.fontSize=alarm?32:27;slot.Nuts.color=alarm?new Color(1,.015f,.035f):new Color(.48f,.25f,.06f);}
                slot.NutRoot.localScale=Vector3.one*(alarm?1.12f+Mathf.Sin(now*19)*.035f:1);slot.NutRoot.localRotation=Quaternion.Euler(0,0,alarm?Mathf.Sin(now*25)*4:0);
                if(Time.unscaledTime>=slot.DelayUntil)slot.WhiteRatio=Mathf.Lerp(slot.WhiteRatio,slot.Ratio,1-Mathf.Exp(-tuning.WhiteBarSmoothness*Time.unscaledDeltaTime));
                slot.White.fillAmount=slot.WhiteRatio;slot.Badge.enabled=slot.Data.LastHpBadge&&!concealed;
                slot.Badge.color=new Color(1,.16f,.22f,.4f+.6f*Mathf.PingPong(Time.unscaledTime*3,1));
                slot.BadgeRect.anchoredPosition=new Vector2((210-tuning.HealthBarSize.x)*.5f+Mathf.Max(4,tuning.HealthBarSize.x*slot.Ratio),-22);
                slot.ChargeRoot.gameObject.SetActive(visible&&slot.Data.ChargeActive&&!concealed);
                if(slot.Data.ChargeActive)
                {
                    float charge=slot.Data.Charge;slot.ChargeFill.fillAmount=charge;slot.ChargeCap.anchoredPosition=new Vector2(tuning.HealthBarSize.x*slot.Data.ChargeCap,2);
                    var color=charge<.5f?Color.Lerp(Color.yellow,new Color(1,.5f,.05f),charge*2):Color.Lerp(new Color(1,.5f,.05f),new Color(1,.08f,.04f),(charge-.5f)*2);
                    if(charge>=.999f)color.a=.65f+.35f*Mathf.PingPong(Time.unscaledTime*8,1);slot.ChargeFill.color=color;
                    int limit=Mathf.RoundToInt(slot.Data.ChargeCap*3),code=limit*10+slot.Data.ChargeTier;if(slot.LastChargeCode!=code){slot.LastChargeCode=code;slot.ChargeLabel.text=slot.Data.ChargeTier+"档 · 上限"+limit+"格";}
                }
                var carry=slot.CarryData;Vector2 carryPoint=default;bool carryVisible=carry.Active&&Project(carry.WorldPosition+(_camera?_camera.transform.right:Vector3.right)*.65f+Vector3.up*.35f,out carryPoint);
                slot.CarryRect.gameObject.SetActive(carryVisible);
                if(carryVisible)
                {
                    slot.CarryRect.anchoredPosition=carryPoint;int tenth=Mathf.CeilToInt(carry.Remaining*10);
                    if(tenth!=slot.LastTenth){slot.LastTenth=tenth;slot.Carry.text=(tenth*.1f).ToString("0.0")+"s";}
                    slot.Carry.color=carry.Duration>1.5f?new Color(1,.82f,.14f):Color.white;
                }
            }
        }
        private void OnDestroy()
        {EventBus.Instance.Unsubscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Unsubscribe<CarryWindowEvent>(OnCarry);if(_solid)Destroy(_solid);}
    }
}
