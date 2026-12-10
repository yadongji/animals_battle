using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.UI
{
    public sealed class AirdropToastView:MonoBehaviour
    {
        private GameObject _root;private Text _label;
        public void Initialize()
        {
            var rt=ArenaUiPrimitives.Rect("AirdropToastView",UIManager.Instance.GetLayerRoot(EUILayer.Toast),new Vector2(.5f,1),new Vector2(0,-143),new Vector2(1050,100),new Vector2(.5f,1));
            _root=rt.gameObject;ArenaUiPrimitives.Panel(rt,LambStyleUiTheme.PanelCharcoal);
            _label=ArenaUiPrimitives.Label("AirdropAlert",rt,new Vector2(18,-5),new Vector2(1014,90),40);_label.color=LambStyleUiTheme.GoldAccent;
            _root.AddComponent<UIReferenceCollector>().Register("AirdropAlert",_label);_root.SetActive(false);
            EventBus.Instance.Subscribe<AirdropSnapshot>(OnSnapshot);
        }
        private void OnSnapshot(AirdropSnapshot snapshot)=>XLuaManager.Instance?.PresentAirdrop(this,snapshot);
        public void SetAlert(string text,bool visible){_label.text=text;_root.SetActive(visible);}
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<AirdropSnapshot>(OnSnapshot);
    }
}
