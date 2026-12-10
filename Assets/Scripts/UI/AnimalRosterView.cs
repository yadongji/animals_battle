using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Config;
using ArenaAnimals.LuaBridge;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.UI
{
    public sealed class AnimalRosterView:MonoBehaviour
    {
        private GameObject _panel;private readonly Text[] _rows=new Text[5];
        public void Initialize()
        {
            var ui=UIManager.Instance;var button=ArenaUiPrimitives.Button("AnimalRosterButton",ui.GetLayerRoot(EUILayer.HUD),Vector2.zero,new Vector2(190,40),"动物图鉴");var br=(RectTransform)button.transform;br.anchorMin=br.anchorMax=Vector2.one;br.pivot=Vector2.one;br.anchoredPosition=new Vector2(-28,-206);button.onClick.AddListener(Toggle);
            var panel=ArenaUiPrimitives.Rect("AnimalRoster",ui.GetLayerRoot(EUILayer.Popup),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1060,640),new Vector2(.5f,.5f));_panel=panel.gameObject;ArenaUiPrimitives.Panel(panel,LambStyleUiTheme.PanelCharcoal,true);panel.gameObject.AddComponent<ArenaCameraUiFocus>();
            var title=ArenaUiPrimitives.Label("Title",panel,new Vector2(28,-16),new Vector2(880,48),28,"全明星五角色 · 动物图鉴");title.color=LambStyleUiTheme.GoldAccent;
            var close=ArenaUiPrimitives.Button("CloseRoster",panel,new Vector2(945,-20),new Vector2(90,40),"关闭");LambStyleUiTheme.StyleButton(close,LambStyleUiTheme.CrimsonAccent,LambStyleUiTheme.WarmText);close.onClick.AddListener(Toggle);
            for(int i=0;i<5;i++)
            {
                int id=1001+i;
                var card=ArenaUiPrimitives.Rect("RosterCard_"+id,panel,new Vector2(0,1),new Vector2(24,-78-i*108),new Vector2(1012,98),new Vector2(0,1));
                ArenaUiPrimitives.Panel(card,LambStyleUiTheme.PanelWarm);
                var portraitBg=ArenaUiPrimitives.Rect("PortraitFrame_"+id,card,new Vector2(0,.5f),new Vector2(12,0),new Vector2(84,84),new Vector2(0,.5f));
                ArenaUiPrimitives.Panel(portraitBg,LambStyleUiTheme.TrackBg);
                var pRt=ArenaUiPrimitives.Rect("Portrait_"+id,portraitBg,new Vector2(.5f,.5f),Vector2.zero,new Vector2(76,76),new Vector2(.5f,.5f));
                var pImg=pRt.gameObject.AddComponent<Image>();pImg.preserveAspect=true;pImg.raycastTarget=false;pImg.sprite=LambStyleUiTheme.GetAnimalPortrait(id);pImg.enabled=pImg.sprite!=null;
                _rows[i]=ArenaUiPrimitives.Label("Roster_"+id,card,new Vector2(110,-6),new Vector2(886,86),21,ConfigTables.Animals[id].display_name);_rows[i].alignment=TextAnchor.MiddleLeft;
            }
#if ENABLE_XLUA
            var env=XLuaManager.Instance?XLuaManager.Instance.Env:null;
            if(env!=null){var values=env.DoString("return require('UI.UI_AnimalRoster')");using(var catalog=values[0] as LuaTable)using(var describe=catalog?.Get<LuaFunction>("Describe")){if(describe!=null)for(int i=0;i<5;i++){var result=describe.Call(1001+i);if(result.Length>0&&result[0] is string value)_rows[i].text=value;}}}
#endif
            _panel.SetActive(false);
        }
        public void Toggle(){if(!_panel)return;bool active=!_panel.activeSelf;_panel.SetActive(active);if(active)_panel.transform.SetAsLastSibling();}
    }
}