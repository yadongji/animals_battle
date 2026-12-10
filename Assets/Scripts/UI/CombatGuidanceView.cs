using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.UI
{
    public sealed class CombatGuidanceView:MonoBehaviour
    {
        private readonly string[] _captions=new string[8];private readonly Image[] _edges=new Image[2];
        private Text _hint,_frenzy;private GameObject _bar;private bool _active;private float _age;
        public bool HintVisible=>_bar&&_bar.activeSelf;public string HintCaption=>_hint?_hint.text:"";public bool FrenzyActive=>_active;
        public void Initialize()
        {
            _captions[0]="";_captions[1]="左键攻击 / E 拾取";_captions[2]="E 举起扔出场外";_captions[3]="左键拍打 / 右键蓄力扔出";_captions[4]="左键吃食物 / 右键蓄力扔出";_captions[5]="右键猛甩 / E 立刻扔出";_captions[6]="等待恢复 / T 表情";_captions[7]="左键/J 快速投篮 / 满体力空格三连击";
            string frenzy="疯狂时刻 · 道具刷新加速！";
#if ENABLE_XLUA
            if(XLuaManager.Instance.IsLuaActive)
            {
                var values=XLuaManager.Instance.Env.DoString("return require('UI.UI_CombatGuidance')");using(var module=(LuaTable)values[0])
                {using(var hint=module.Get<LuaFunction>("Hint"))for(int i=0;i<_captions.Length;i++){var result=hint.Call(i);if(result.Length>0&&result[0] is string text)_captions[i]=text;}using(var caption=module.Get<LuaFunction>("FrenzyCaption")){var result=caption.Call();if(result.Length>0&&result[0] is string text)frenzy=text;}}
            }
#endif
            var hud=UIManager.Instance.GetLayerRoot(EUILayer.HUD);var rect=ArenaUiPrimitives.Rect("DynamicCombatHint",hud,new Vector2(.5f,0),new Vector2(0,37),new Vector2(820,42),new Vector2(.5f,0));_bar=rect.gameObject;
            ArenaUiPrimitives.Panel(rect,new Color(.08f,.07f,.10f,.82f));var bg=rect.GetComponent<Image>();bg.raycastTarget=false;
            _hint=ArenaUiPrimitives.Label("DynamicKeys",rect,new Vector2(10,-3),new Vector2(800,36),20);_hint.alignment=TextAnchor.MiddleCenter;_bar.SetActive(false);
            var toast=ArenaUiPrimitives.Rect("FrenzyToast",UIManager.Instance.GetLayerRoot(EUILayer.Toast),new Vector2(.5f,1),new Vector2(0,-114),new Vector2(650,38),new Vector2(.5f,1));_frenzy=ArenaUiPrimitives.Label("FrenzyCaption",toast,Vector2.zero,new Vector2(650,38),23,frenzy);_frenzy.color=LambStyleUiTheme.GoldAccent;_frenzy.alignment=TextAnchor.MiddleCenter;toast.gameObject.SetActive(false);
            for(int i=0;i<2;i++){var edge=new GameObject(i==0?"FrenzyEdgeLeft":"FrenzyEdgeRight",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));var rt=(RectTransform)edge.transform;rt.SetParent(hud,false);rt.anchorMin=new Vector2(i,0);rt.anchorMax=new Vector2(i,1);rt.pivot=new Vector2(i,.5f);rt.sizeDelta=new Vector2(12,0);_edges[i]=edge.GetComponent<Image>();_edges[i].raycastTarget=false;edge.SetActive(false);}
            EventBus.Instance.Subscribe<CombatGuidanceSnapshot>(OnState);
        }
        internal void OnState(CombatGuidanceSnapshot state)
        {
            _hint.text=_captions[Mathf.Clamp(state.Hint,0,7)];_bar.SetActive(state.Visible);
            if(_active==state.Frenzy)return;_active=state.Frenzy;_age=0;for(int i=0;i<2;i++)_edges[i].gameObject.SetActive(_active);_frenzy.transform.parent.gameObject.SetActive(_active);
        }
        private void Update()=>TickPresentation(Time.unscaledDeltaTime);
        internal void TickPresentation(float dt)
        {
            if(!_active)return;_age+=dt;var tuning=ArenaPaceTuning.Current;float beat=Mathf.Pow(Mathf.Max(0,Mathf.Sin(_age*3.2f)),4);
            for(int i=0;i<2;i++){_edges[i].color=new Color(1,.57f,.17f,tuning.EdgeOpacity*beat);_edges[i].rectTransform.anchoredPosition=new Vector2(Mathf.Sin(_age*37+i)*tuning.EdgeShakePixels*beat,0);}
            if(_age>=tuning.FrenzyToastDuration&&_frenzy.transform.parent.gameObject.activeSelf)_frenzy.transform.parent.gameObject.SetActive(false);
        }
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<CombatGuidanceSnapshot>(OnState);
    }
}
