using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.UI
{
    [DefaultExecutionOrder(310)]
    public sealed class WorldCombatTextView:MonoBehaviour
    {
        private sealed class FloatSlot{public Text Label;public Vector3 Position;public float Start,Duration,Amount;public Color Color;public bool Active,Number,Healing,Status;public int Entity;}
        private readonly float[,] _cardUntil=new float[6,15];
        private FloatSlot[] _pool;private int _next,_round;private readonly Vector3[] _heads=new Vector3[6];private RectTransform _root;private Camera _camera;
        public int EmittedCount{get;private set;}public string LastText{get;private set;}
        public int ActiveCount{get{int n=0;if(_pool!=null)foreach(var s in _pool)if(s.Active)n++;return n;}}
        public void Initialize()
        {
            _root=(RectTransform)transform;_camera=Camera.main;_pool=new FloatSlot[ArenaCombatFeedbackTuning.Current.FloatingTextPoolSize];var refs=gameObject.AddComponent<UIReferenceCollector>();
            for(int i=0;i<_pool.Length;i++)
            {
                var label=ArenaUiPrimitives.Label("CombatFloat"+i,transform,Vector2.zero,new Vector2(390,65),28);label.rectTransform.anchorMin=label.rectTransform.anchorMax=Vector2.one*.5f;label.rectTransform.pivot=Vector2.one*.5f;
                var outline=label.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.025f,.035f,.05f,.9f);outline.effectDistance=new Vector2(1.2f,-1.2f);
                label.gameObject.SetActive(false);_pool[i]=new FloatSlot{Label=label};refs.Register("Float"+i,label);
            }
            EventBus.Instance.Subscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);
            EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<CardTriggeredEvent>(OnCard);
            EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);
        }
        private void OnAbility(AnimalAbilityCue cue){bool activeProp=cue.Kind==115||ItemBattleRules.Enabled&&(cue.Kind==100||cue.Kind==101||cue.Kind==105||cue.Kind==110||cue.Kind==112||cue.Kind==113);if((activeProp||!ArenaCombatFeedbackTuning.Current.HideStatusTextCues)&&!string.IsNullOrEmpty(cue.Text))Show(cue.Position+Vector3.up*.25f,cue.Text,cue.Kind==1||cue.Kind==6?new Color(.4f,1,.65f):new Color(1,.83f,.3f),28).Status=!activeProp;}
        private void OnActor(WorldActorPresentationEvent data){if(data.RoundId==_round&&data.EntityId>0&&data.EntityId<_heads.Length)_heads[data.EntityId]=data.HeadPosition;}
        private void OnReset(WorldPresentationResetEvent data){_round=data.RoundId;System.Array.Clear(_heads,0,_heads.Length);System.Array.Clear(_cardUntil,0,_cardUntil.Length);foreach(var s in _pool){s.Active=false;s.Label.gameObject.SetActive(false);}}
        private Vector3 Head(int id,Vector3 fallback)=>id>0&&id<_heads.Length&&_heads[id]!=Vector3.zero?_heads[id]:fallback;
        private void OnHit(HitFeedbackEvent hit)
        {
            bool heavy=hit.Kind==EHitFeedbackKind.HeavyMelee||hit.Kind==EHitFeedbackKind.Weapon||hit.Kind==EHitFeedbackKind.WallSlam||hit.Kind==EHitFeedbackKind.BodySlam;
            var local=ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;
            bool localVictim=local&&hit.TargetId==local.EntityId;
            if(hit.Damage>0)
            {
                var dmgColor=localVictim?new Color(1f,.22f,.22f):heavy?new Color(1,.85f,.22f):Color.white;
                int dmgSize=localVictim?(heavy?44:34):(heavy?39:29);
                Number(hit.TargetId,Head(hit.TargetId,hit.Position),hit.Damage,false,dmgColor,dmgSize);
            }
            if(hit.TargetHealing>0)Number(hit.TargetId,Head(hit.TargetId,hit.Position),hit.TargetHealing,true,new Color(.3f,1,.56f),30);
            if(hit.AttackerHealing>0)Number(hit.AttackerId,Head(hit.AttackerId,hit.AttackerPosition),hit.AttackerHealing,true,new Color(.3f,1,.56f),30);
        }
        private void OnCard(CardTriggeredEvent card)
        {
            if(string.IsNullOrEmpty(card.ShortText))return;
            if(ArenaCombatFeedbackTuning.Current.HideStatusTextCues&&(card.CardId==3012||card.CardId==3013||
                (card.CardId==0&&!card.ShortText.Contains("语音包")&&!card.ShortText.Contains("F9"))))return;
            int index=card.CardId-3000;
            if(!card.TextOnly&&card.EntityId>0&&card.EntityId<6&&index>=0&&index<15)
            {if(Time.unscaledTime<_cardUntil[card.EntityId,index])return;_cardUntil[card.EntityId,index]=Time.unscaledTime+.3f;}
            var color=card.CardId==3002||card.CardId==3009?new Color(.3f,1,.56f):card.CardId==3001?new Color(1,.35f,.32f):card.CardId==3014?Color.cyan:new Color(1,.84f,.25f);
            Show(Head(card.EntityId,Vector3.up*2)+Vector3.up*.4f,card.ShortText,color,31).Status=card.CardId==3012||card.CardId==3013||
                (card.CardId==0&&!card.ShortText.Contains("语音包")&&!card.ShortText.Contains("F9"));
        }
        private void Number(int entity,Vector3 position,float amount,bool healing,Color color,int size)
        {
            foreach(var slot in _pool)
            {
                if(!slot.Active||!slot.Number||slot.Entity!=entity||slot.Healing!=healing||Time.unscaledTime-slot.Start>.10f)continue;
                slot.Amount+=amount;slot.Label.text=(healing?"+":"-")+Mathf.CeilToInt(slot.Amount);LastText=slot.Label.text;
                if(size>slot.Label.fontSize){slot.Label.fontSize=size;slot.Color=color;}return;
            }
            var created=Show(position,(healing?"+":"-")+Mathf.CeilToInt(amount),color,size);created.Number=true;created.Entity=entity;created.Healing=healing;created.Amount=amount;
        }
        private FloatSlot Show(Vector3 position,string text,Color color,int size)
        {
            var slot=_pool[_next++%_pool.Length];slot.Position=position+Vector3.right*((_next%3-1)*.18f);slot.Start=Time.unscaledTime;slot.Duration=ArenaCombatFeedbackTuning.Current.FloatingTextDuration;
            slot.Color=color;slot.Active=true;slot.Number=false;slot.Status=false;slot.Label.text=text;slot.Label.fontSize=size;slot.Label.color=color;slot.Label.gameObject.SetActive(true);EmittedCount++;LastText=text;return slot;
        }
        private void LateUpdate()
        {
            if(!_camera)_camera=Camera.main;if(!_camera)return;var tuning=ArenaCombatFeedbackTuning.Current;
            foreach(var slot in _pool)
            {
                if(!slot.Active)continue;if(slot.Status&&tuning.HideStatusTextCues){slot.Active=false;slot.Label.gameObject.SetActive(false);continue;}float t=(Time.unscaledTime-slot.Start)/Mathf.Max(.01f,slot.Duration);
                if(t>=1){slot.Active=false;slot.Label.gameObject.SetActive(false);continue;}
                var point=_camera.WorldToViewportPoint(slot.Position+Vector3.up*(t*tuning.FloatingTextRise));slot.Label.gameObject.SetActive(point.z>0);
                slot.Label.rectTransform.anchoredPosition=new Vector2((point.x-.5f)*_root.rect.width,(point.y-.5f)*_root.rect.height);
                var color=slot.Color;color.a=Mathf.Clamp01((1-t)*2.5f);slot.Label.color=color;slot.Label.rectTransform.localScale=Vector3.one*(1+.18f*Mathf.Exp(-t*14));
            }
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCard);}
    }
}
