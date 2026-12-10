using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.UI
{
    public sealed class ArenaMapSelectionView:MonoBehaviour
    {
        private Text _title;private readonly Button[] _buttons=new Button[2];
        public void Initialize()
        {
            var panel=ArenaUiPrimitives.Rect("ArenaMapSelector",UIManager.Instance.GetLayerRoot(EUILayer.HUD),new Vector2(1,1),new Vector2(-24,-12),new Vector2(252,76),new Vector2(1,1));LambStyleUiTheme.StyleCard(panel.gameObject.AddComponent<Image>(),new Color(LambStyleUiTheme.PanelCharcoal.r,LambStyleUiTheme.PanelCharcoal.g,LambStyleUiTheme.PanelCharcoal.b,.94f),true);
            _title=ArenaUiPrimitives.Label("MapName",panel,new Vector2(0,-5),new Vector2(252,24),15);_title.color=LambStyleUiTheme.GoldAccent;_title.text="地图 · 经典圆盘";
            for(int i=0;i<2;i++)
            {
                int id=i;var root=ArenaUiPrimitives.Rect("MapButton_"+i,panel,new Vector2(0,1),new Vector2(8+i*122,-36),new Vector2(114,30),new Vector2(0,1));var img=root.gameObject.AddComponent<Image>();img.raycastTarget=true;
                var label=ArenaUiPrimitives.Label("Label",root,Vector2.zero,new Vector2(114,30),14);label.text=i==0?"经典圆盘":"魔鬼学习桌";
                var button=root.gameObject.AddComponent<Button>();button.targetGraphic=img;LambStyleUiTheme.StyleButton(button,LambStyleUiTheme.PanelWarm,LambStyleUiTheme.WarmText);button.onClick.AddListener(()=>EventBus.Instance.Publish(new ArenaMapSelectionRequest{MapId=id}));_buttons[i]=button;
            }
            EventBus.Instance.Subscribe<ArenaMapPresentationEvent>(OnMap);ArenaMapManager.Instance?.PublishPresentation();
        }
        private void OnMap(ArenaMapPresentationEvent state){string text=state.MapId==1?"地图 · 魔鬼学习桌":"地图 · 经典圆盘";if(_title.text!=text)_title.text=text;for(int i=0;i<2;i++)_buttons[i].interactable=state.CanChange&&!GameEntry.Instance.NetService.IsMultiplayerSession;}
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<ArenaMapPresentationEvent>(OnMap);
    }
}
