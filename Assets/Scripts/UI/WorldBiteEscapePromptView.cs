using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
namespace ArenaAnimals.UI
{
    [DefaultExecutionOrder(315)]
    public sealed class WorldBiteEscapePromptView:MonoBehaviour
    {
        private sealed class Badge
        {public RectTransform Root;public Text Label;public BiteEscapePromptSnapshot State;public Vector3 HealthHead;public bool HasHealthHead;public int Clicks=-1,Required;public float Pop;}
        private readonly Badge[] _badges=new Badge[6];private RectTransform _canvas;private Camera _camera;
        private readonly string[] _captions=new string[13*13];
        internal bool IsVisible(int id)=>id>0&&id<6&&_badges[id].Root.gameObject.activeSelf;
        public void Initialize()
        {
            _canvas=(RectTransform)transform;_camera=Camera.main;
            for(int required=1;required<=12;required++)for(int click=0;click<=12;click++)_captions[required*13+click]=required==1?"左键 (A一下) 打掉狗子!":"强力胶死咬！左键连点 ("+click+"/"+required+")";
            for(int id=1;id<6;id++)
            {
                var b=new Badge();_badges[id]=b;
                b.Root=ArenaUiPrimitives.Rect("BiteEscapeBadge_"+id,transform,Vector2.one*.5f,Vector2.zero,new Vector2(280,49),Vector2.one*.5f);
                var image=b.Root.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(image,LambStyleUiTheme.GoldAccent,true);image.raycastTarget=false;
                b.Label=ArenaUiPrimitives.Label("BiteEscapeText",b.Root,Vector2.zero,new Vector2(268,42),17);b.Label.color=LambStyleUiTheme.InkBlack;b.Label.fontStyle=FontStyle.Bold;b.Label.raycastTarget=false;
                var outline=b.Label.GetComponent<Outline>();if(outline)outline.enabled=false;
                b.Root.gameObject.SetActive(false);
            }
            EventBus.Instance.Subscribe<BiteEscapePromptSnapshot>(OnPrompt);EventBus.Instance.Subscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);
        }
        private void OnPrompt(BiteEscapePromptSnapshot state)
        {
            if(state.EntityId<1||state.EntityId>5)return;var b=_badges[state.EntityId];
            if(state.Visible&&(state.Clicks!=b.Clicks||state.Required!=b.Required))
            {
                b.Pop=Time.unscaledTime;b.Clicks=state.Clicks;
                b.Required=state.Required;b.Label.text=_captions[Mathf.Clamp(state.Required,1,12)*13+Mathf.Clamp(state.Clicks,0,12)];
            }
            b.State=state;if(!state.Visible)b.Root.gameObject.SetActive(false);
        }
        private void OnActor(WorldActorPresentationEvent state)
        {if(state.EntityId<1||state.EntityId>5)return;var b=_badges[state.EntityId];b.HealthHead=state.HeadPosition;b.HasHealthHead=state.Alive;}
        private void OnReset(WorldPresentationResetEvent state){for(int i=1;i<6;i++){_badges[i].State=default;_badges[i].HasHealthHead=false;_badges[i].Root.gameObject.SetActive(false);}}
        private void LateUpdate()=>TickPresentation(Time.unscaledTime);
        internal void TickPresentation(float now)
        {
            if(!_camera)_camera=Camera.main;
            for(int id=1;id<6;id++)
            {
                var b=_badges[id];var p=_camera?_camera.WorldToViewportPoint(b.State.HeadPosition):Vector3.zero;
                bool show=b.State.Visible&&_camera&&p.z>0&&p.x>-.05f&&p.x<1.05f&&p.y>-.05f&&p.y<1.05f;
                if(b.Root.gameObject.activeSelf!=show)b.Root.gameObject.SetActive(show);if(!show)continue;
                float offset=86;if(b.HasHealthHead){var hp=_camera.WorldToViewportPoint(b.HealthHead);if(hp.z>0)offset=Mathf.Max(offset,(hp.y-p.y)*_canvas.rect.height+94);}
                b.Root.anchoredPosition=new Vector2((p.x-.5f)*_canvas.rect.width,(p.y-.5f)*_canvas.rect.height+offset+Mathf.Sin(now*8)*4);
                b.Root.localEulerAngles=new Vector3(0,0,Mathf.Sin(now*13)*8);
                float t=Mathf.Clamp01((now-b.Pop)/.23f);b.Root.localScale=Vector3.one*(1+Mathf.Sin(t*Mathf.PI)*(1-t)*.22f);
            }
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<BiteEscapePromptSnapshot>(OnPrompt);EventBus.Instance.Unsubscribe<WorldActorPresentationEvent>(OnActor);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);}
    }
}
