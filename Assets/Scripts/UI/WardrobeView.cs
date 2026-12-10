using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;using ArenaAnimals.Network;
using ArenaAnimals.Combat;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.UI
{
    public sealed class WardrobeView:MonoBehaviour
    {
        public static WardrobeView Instance{get;private set;}
        private GameObject _panel,_rewardPanel,_battleShortcut;private readonly Button[] _skinButtons=new Button[2];private readonly Text[] _skinLabels=new Text[2];private Text _balance,_rewardText,_notice;private readonly Button[] _items=new Button[4];private readonly Text[] _labels=new Text[4];private int _phase=-1;private ECosmeticSlot _slot;private readonly Button[] _tabs=new Button[4];
        public bool IsOpen=>_panel&&_panel.activeSelf;public bool RewardVisible=>_rewardPanel&&_rewardPanel.activeSelf;public string CurrencyCaption=>_balance?_balance.text:"";
#if ENABLE_XLUA
        private LuaFunction _present,_accessoryPresent;
#endif
        public void Initialize()
        {
            Instance=this;
#if ENABLE_XLUA
            if(XLuaManager.Instance.IsLuaActive){var values=XLuaManager.Instance.Env.DoString("return require('UI.UI_Wardrobe')");using(var module=(LuaTable)values[0]){_present=module.Get<LuaFunction>("Present");_accessoryPresent=module.Get<LuaFunction>("PresentAccessories");}}
#endif
            var p=ArenaUiPrimitives.Rect("WardrobePopup",UIManager.Instance.GetLayerRoot(EUILayer.Popup),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1120,590),new Vector2(.5f,.5f));_panel=p.gameObject;ArenaUiPrimitives.Panel(p,LambStyleUiTheme.PanelCharcoal,true);p.gameObject.AddComponent<ArenaCameraUiFocus>();
            var wTitle=ArenaUiPrimitives.Label("Title",p,new Vector2(24,-22),new Vector2(1072,55),32,"搞笑衣帽间");wTitle.color=LambStyleUiTheme.GoldAccent;_balance=ArenaUiPrimitives.Label("CoinBalance",p,new Vector2(24,-83),new Vector2(1072,38),23);_balance.color=LambStyleUiTheme.ParchmentCream;
            string[] slots={"头顶","脸眼","脖颈","背部"};for(int tab=0;tab<4;tab++){int pick=tab;_tabs[tab]=ArenaUiPrimitives.Button("AccessorySlot_"+tab,p,new Vector2(28+tab*272,-126),new Vector2(248,38),slots[tab]);_tabs[tab].onClick.AddListener(()=>SelectSlot(pick));} for(byte id=1;id<=4;id++){byte pick=id;var b=ArenaUiPrimitives.Button("WardrobeItem_"+id,p,new Vector2(28+(id-1)*272,-180),new Vector2(248,168),"");b.onClick.AddListener(()=>Choose(pick));_items[id-1]=b;_labels[id-1]=b.GetComponentInChildren<Text>();_labels[id-1].fontSize=22;}
            for(byte id=0;id<=1;id++){byte pick=id;var skin=ArenaUiPrimitives.Button("CatSkin_"+id,p,new Vector2(28+id*544,-371),new Vector2(520,91),"");skin.onClick.AddListener(()=>ChooseCatSkin(pick));_skinButtons[id]=skin;_skinLabels[id]=skin.GetComponentInChildren<Text>();_skinLabels[id].fontSize=20;}
            var shortcut=ArenaUiPrimitives.Rect("BattleWardrobeShortcut",UIManager.Instance.GetLayerRoot(EUILayer.HUD),new Vector2(1,.5f),new Vector2(-24,30),new Vector2(216,38),new Vector2(1,.5f));_battleShortcut=shortcut.gameObject;ArenaUiPrimitives.Button("BattleWardrobeButton",shortcut,Vector2.zero,new Vector2(216,38),"衣帽间 / 猫皮肤").onClick.AddListener(Open);_battleShortcut.SetActive(false);
            var none=ArenaUiPrimitives.Button("UnequipHat",p,new Vector2(28,-509),new Vector2(245,48),"卸下当前槽饰品");none.onClick.AddListener(()=>Choose(0));
            var close=ArenaUiPrimitives.Button("CloseWardrobe",p,new Vector2(848,-509),new Vector2(245,48),"收好衣帽间");LambStyleUiTheme.StyleButton(close,LambStyleUiTheme.CrimsonAccent,LambStyleUiTheme.WarmText);close.onClick.AddListener(Close);_notice=ArenaUiPrimitives.Label("WardrobeNotice",p,new Vector2(280,-505),new Vector2(560,54),18,"四槽通用贴纸 · 挨重击会打歪或飞走 · 下轮复原。");_panel.SetActive(false);
            var reward=ArenaUiPrimitives.Rect("MatchCoinReward",UIManager.Instance.GetLayerRoot(EUILayer.HUD),new Vector2(.5f,0),new Vector2(0,185),new Vector2(850,74),new Vector2(.5f,0));_rewardPanel=reward.gameObject;ArenaUiPrimitives.Panel(reward,LambStyleUiTheme.PanelWarm);_rewardText=ArenaUiPrimitives.Label("RewardCaption",reward,new Vector2(10,-5),new Vector2(830,64),24);_rewardText.color=LambStyleUiTheme.GoldAccent;_rewardPanel.SetActive(false);
            EventBus.Instance.Subscribe<WardrobeChangedEvent>(OnChanged);EventBus.Instance.Subscribe<HudSnapshot>(OnHud);Refresh();
        }
        public void Open(){Refresh();_panel.SetActive(true);_panel.transform.SetAsLastSibling();}
        public void Close()=>_panel.SetActive(false);
        public void Choose(byte id){bool ok=ArenaWardrobeSystem.Instance.TryPurchaseAndEquipAccessory(_slot,id);_notice.text=ok?"已保存；联机大厅将同步你的头饰。":"摸鱼币还不够，打完三轮再来看看。";Refresh();}
        public void ChooseCatSkin(byte id){bool ok=ArenaWardrobeSystem.Instance.TryPurchaseAndEquipCatSkin(id);_notice.text=ok?"已保存，仅 1004 圆头耄耋更换外观。":"摸鱼币不足或保存繁忙，请稍后再试。";Refresh();}
        public void SetCatSkin(int id,string caption,bool enabled){if(id<0||id>1)return;_skinLabels[id].text=caption;_skinButtons[id].interactable=enabled;}
        private void OnChanged(WardrobeChangedEvent e)=>Refresh();
        private void OnHud(HudSnapshot h){if(_phase==h.Phase)return;_phase=h.Phase;_battleShortcut.SetActive(GameEntry.Instance.NetService.IsMultiplayerSession&&h.Phase==(int)EMatchPhase.Combat&&!ComedyLabController.IsActive);_rewardPanel.SetActive(h.Phase==(int)EMatchPhase.MatchSummary&&!ComedyLabController.IsActive);if(h.Phase==(int)EMatchPhase.Combat&&GameEntry.Instance.NetService.IsMultiplayerSession)Close();}
        private void Refresh()
        {
            var s=ArenaWardrobeSystem.Instance;if(!s)return;
#if ENABLE_XLUA
            if(_present!=null){_present.Call(this,s.Balance,s.OwnedMask,(int)s.EquippedHat,s.EarnedThisMatch,s.OwnedCatSkinMask,(int)s.EquippedCatSkin);RefreshAccessories();return;}
#endif
            SetWallet("摸鱼币余额  "+s.Balance,"本局获得 +"+s.EarnedThisMatch+" 摸鱼币 · 余额 "+s.Balance);
            SetCatSkin(0,"纤细小橘 · 默认免费",s.EquippedCatSkin!=0);SetCatSkin(1,"大橘为重 · 1004 专属 · "+(s.OwnsCatSkin(1)?"已解锁":"180 币解锁"),s.EquippedCatSkin!=1&&(s.OwnsCatSkin(1)||s.Balance>=s.CatSkinPrice(1)));
            string[] names={"纸板小皇冠","博士方帽","粉色大蝴蝶结","头顶咸鱼干"};for(byte id=1;id<=4;id++)SetItem(id,names[id-1]+"\n"+(s.EquippedHat==id?"已佩戴":s.Owns(id)?"佩戴":s.Price(id)+" 币解锁"),s.EquippedHat!=id&&(s.Owns(id)||s.Balance>=s.Price(id)));
            RefreshAccessories();
        }
        public void SelectSlot(int slot){_slot=(ECosmeticSlot)Mathf.Clamp(slot,0,3);Refresh();} private void RefreshAccessories(){var store=ArenaWardrobeSystem.Instance;for(int i=0;i<4;i++){_items[i].gameObject.SetActive(_slot==ECosmeticSlot.HeadTopSlot||i<2);LambStyleUiTheme.StyleButton(_tabs[i],i==(int)_slot?LambStyleUiTheme.CrimsonAccent:LambStyleUiTheme.ButtonBase,LambStyleUiTheme.WarmText);}if(_slot==ECosmeticSlot.HeadTopSlot)return;
#if ENABLE_XLUA
if(_accessoryPresent!=null){_accessoryPresent.Call(this,(int)_slot,store.Balance,store.AccessoryOwnedMask(_slot),(int)store.EquippedCosmetics.Get(_slot));return;}
#endif
for(byte id=1;id<=2;id++)SetItem(id,"通用饰品 "+id+(store.EquippedCosmetics.Get(_slot)==id?" · 已佩戴":" · 佩戴"),store.EquippedCosmetics.Get(_slot)!=id&&(store.OwnsAccessory(_slot,id)||store.Balance>=store.AccessoryPrice(_slot,id)));} public void SetWallet(string balance,string reward){_balance.text=balance;_rewardText.text=reward;}
        public void SetItem(int id,string caption,bool enabled){if(id<1||id>4)return;_labels[id-1].text=caption;_items[id-1].interactable=enabled;}
        public void ReleaseLua()
        {
#if ENABLE_XLUA
            _accessoryPresent?.Dispose();_accessoryPresent=null;_present?.Dispose();_present=null;
#endif
        }
        private void OnDestroy(){ReleaseLua();EventBus.Instance.Unsubscribe<WardrobeChangedEvent>(OnChanged);EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);if(Instance==this)Instance=null;}
    }
}
