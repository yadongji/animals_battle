using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
namespace ArenaAnimals.UI
{
    [DefaultExecutionOrder(310)]
    public sealed class WorldInteractionPromptView:MonoBehaviour
    {
        private Text _label;private InteractionPromptSnapshot _snapshot;private RectTransform _root,_badge,_key;private Image _card;private Camera _camera;
        private Vector3 _healthHead;private bool _hasHealthHead;private float _shownAt;
        [Min(0)]public float HeadOffsetPixels=64;
        [Range(0,20)]public float SwayDegrees=12;
        [Range(0,12)]public float BobPixels=5;
        public void Initialize()
        {
            _root=(RectTransform)transform;_camera=Camera.main;
            _badge=ArenaUiPrimitives.Rect("InteractionKeyBadge",transform,Vector2.one*.5f,Vector2.zero,new Vector2(220,82),Vector2.one*.5f);
            _key=ArenaUiPrimitives.Rect("Keycap",_badge,new Vector2(.5f,1),Vector2.zero,new Vector2(66,58),new Vector2(.5f,1));
            _card=_key.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(_card,LambStyleUiTheme.GoldAccent,true);_card.raycastTarget=false;
            var key=ArenaUiPrimitives.Label("InteractionKey",_key,new Vector2(0,-1),new Vector2(66,56),36,"E");key.color=LambStyleUiTheme.InkBlack;key.fontStyle=FontStyle.Bold;
            var stroke=key.GetComponent<Outline>();if(stroke)stroke.enabled=false;
            _label=ArenaUiPrimitives.Label("InteractionPrompt",_badge,new Vector2(0,-61),new Vector2(220,21),14);_label.color=LambStyleUiTheme.ParchmentCream;_label.raycastTarget=false;
            gameObject.AddComponent<UIReferenceCollector>().Register("InteractionPrompt",_label);_badge.gameObject.SetActive(false);_label.gameObject.SetActive(false);
            EventBus.Instance.Subscribe<InteractionPromptSnapshot>(OnPrompt);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Subscribe<WorldActorPresentationEvent>(OnActor);
        }
        private void OnPrompt(InteractionPromptSnapshot s)
        {
            if(s.Visible&&!_snapshot.Visible)_shownAt=Time.unscaledTime;
            _snapshot=s;_label.text=s.Text;_card.color=s.IsPickupCandidate?LambStyleUiTheme.GoldAccent:LambStyleUiTheme.ParchmentCream;
            if(!s.Visible){_badge.gameObject.SetActive(false);_label.gameObject.SetActive(false);}
        }
        private void OnActor(WorldActorPresentationEvent s)
        {int local=GameEntry.Instance&&GameEntry.Instance.NetService!=null?GameEntry.Instance.NetService.LocalEntityId:1;if(s.EntityId==local){_hasHealthHead=s.Alive;_healthHead=s.HeadPosition;}}
        private void OnReset(WorldPresentationResetEvent s){_snapshot=default;_hasHealthHead=false;_badge.gameObject.SetActive(false);_label.gameObject.SetActive(false);}
        private void LateUpdate()=>TickPresentation(Time.unscaledTime);
        internal void TickPresentation(float now)
        {
            if(!_camera)_camera=Camera.main;
            Vector3 head=_snapshot.PlayerHeadPosition!=Vector3.zero?_snapshot.PlayerHeadPosition:_snapshot.Position+Vector3.up*.35f;
            var p=_camera?_camera.WorldToViewportPoint(head):Vector3.zero;
            bool visible=_snapshot.Visible&&_camera&&p.z>0&&p.x>-.05f&&p.x<1.05f&&p.y>-.05f&&p.y<1.05f;
            if(_badge.gameObject.activeSelf!=visible)_badge.gameObject.SetActive(visible);if(_label.gameObject.activeSelf!=visible)_label.gameObject.SetActive(visible);if(!visible)return;
            float x=(p.x-.5f)*_root.rect.width,y=(p.y-.5f)*_root.rect.height;
            float offset=HeadOffsetPixels;
            if(_hasHealthHead)
            {
                var bar=_camera.WorldToViewportPoint(_healthHead);
                // Existing health/name cards are 50 canvas pixels tall. Include the complete
                // caption, scale breath and bob envelope, including raised durian/bump anchors.
                if(bar.z>0)offset=Mathf.Max(offset,(bar.y-p.y)*_root.rect.height+50+_badge.rect.height*.55f+BobPixels+8);
            }
            _badge.anchoredPosition=new Vector2(x,y+offset+Mathf.Sin(now*5.2f)*BobPixels);
            _key.localEulerAngles=new Vector3(0,0,Mathf.Sin(now*7.5f)*SwayDegrees);
            float u=Mathf.Clamp01((now-_shownAt)/.16f),back=u-1,ease=1+2.70158f*back*back*back+1.70158f*back*back;
            float scale=Mathf.LerpUnclamped(.6f,1,ease)*(1+Mathf.Sin(now*10.4f)*.06f);_badge.localScale=Vector3.one*scale;
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<InteractionPromptSnapshot>(OnPrompt);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Unsubscribe<WorldActorPresentationEvent>(OnActor);}
    }
}
