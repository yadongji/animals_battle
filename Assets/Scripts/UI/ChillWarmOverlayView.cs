using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
namespace ArenaAnimals.UI
{
    /// <summary>Four faint HUD edges, behind the existing red hurt feedback. No world or actor references.</summary>
    public sealed class ChillWarmOverlayView:MonoBehaviour
    {
        private readonly Image[] _edges=new Image[4];private readonly Vector3[] _home=new Vector3[4];private bool _warm;private float _alpha,_shatter;
        public float WarmAlpha=>_alpha;
        public void Initialize()
        {
            var parent=UIManager.Instance.GetLayerRoot(EUILayer.HUD);
            for(int i=0;i<4;i++){var rect=AchievementWallView.Rect("WarmSunlightEdge_"+i,parent,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);rect.anchorMin=i==0?Vector2.zero:i==1?new Vector2(0,1):i==2?Vector2.zero:new Vector2(1,0);rect.anchorMax=i<2?new Vector2(1,rect.anchorMin.y):new Vector2(rect.anchorMin.x,1);rect.pivot=i==1?new Vector2(0,1):i==3?new Vector2(1,0):Vector2.zero;rect.sizeDelta=i<2?new Vector2(0,95):new Vector2(90,0);var image=rect.gameObject.AddComponent<Image>();image.raycastTarget=false;image.color=new Color(1,.72f,.18f,0);_edges[i]=image;_home[i]=rect.localPosition;rect.SetAsFirstSibling();}
            EventBus.Instance.Subscribe<ArenaMusicMoodEvent>(OnMood);
        }
        private void OnMood(ArenaMusicMoodEvent e){_warm=e.Warm;if(e.Shattered)_shatter=.22f;}
        public void TickOverlay(float dt)
        {
            _alpha=Mathf.Lerp(_alpha,_warm?ArenaAudioMixProfile.Current.WarmEdgeAlpha:0,1-Mathf.Exp(-8*dt));_shatter=Mathf.Max(0,_shatter-dt);
            for(int i=0;i<4;i++){var image=_edges[i];if(!image)continue;image.color=new Color(1,.72f,.18f,_alpha*(_shatter>0?.4f:1));image.rectTransform.anchoredPosition=_shatter>0?new Vector2(i==2?-1:i==3?1:0,i==0?-1:i==1?1:0)*((.22f-_shatter)*180):Vector2.zero;}
        }
        private void Update()=>TickOverlay(Time.unscaledDeltaTime);
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<ArenaMusicMoodEvent>(OnMood);
    }
}
