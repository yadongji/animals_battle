using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.UI
{
    public sealed class ActivePropHudView:MonoBehaviour
    {
        private GameObject _root;private RawImage _icon;private Text _name,_uses,_cd;private Image _cover,_keyBadge;
        private ActivePropHudSnapshot _state;private int _lastId=-1,_lastUses=-1,_lastCd=-1;private readonly string[] _times=new string[601],_charges=new string[33];private PaperItemVisualCatalogProxy _catalog;private Sprite _coverSprite;
        // UI only owns snapshots and presentation resources, never AnimalEntity. 0 B GC in TickPresentation().
        public static void Create()
        {
            var go=new GameObject("ActivePropHudView",typeof(RectTransform));go.transform.SetParent(UIManager.Instance.GetLayerRoot(EUILayer.HUD),false);var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;go.AddComponent<ActivePropHudView>().Initialize();
        }
        private void Initialize()
        {
            for(int i=0;i<_times.Length;i++)_times[i]=(i*.1f).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"s";
            for(int i=0;i<_charges.Length;i++)_charges[i]="剩余 ×"+i;
            _catalog=new PaperItemVisualCatalogProxy();
            var card=ArenaUiPrimitives.Rect("Q_随身恶搞道具",transform,new Vector2(1,0),new Vector2(-28,186),new Vector2(304,114),new Vector2(1,0));_root=card.gameObject;
            var image=card.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(image,LambStyleUiTheme.PanelCharcoal,true);image.raycastTarget=false;

            // 左侧精装道具大图框
            var iconFrame=ArenaUiPrimitives.Rect("PropIconFrame",card,new Vector2(0,.5f),new Vector2(14,0),new Vector2(88,88),new Vector2(0,.5f));
            var frameBg=iconFrame.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(frameBg,LambStyleUiTheme.PanelDeep,false);frameBg.raycastTarget=false;
            var icon=ArenaUiPrimitives.Rect("PropIcon",iconFrame,new Vector2(.5f,.5f),Vector2.zero,new Vector2(78,78),new Vector2(.5f,.5f));_icon=icon.gameObject.AddComponent<RawImage>();_icon.raycastTarget=false;
            var cover=ArenaUiPrimitives.Rect("CooldownCover",iconFrame,new Vector2(0,1),new Vector2(4,-4),new Vector2(80,80),new Vector2(0,1));_cover=cover.gameObject.AddComponent<Image>();_cover.color=new Color(0.06f,0.04f,0.04f,.72f);_cover.type=Image.Type.Filled;_cover.fillMethod=Image.FillMethod.Vertical;_cover.raycastTarget=false;
            _coverSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),Vector2.one*.5f);_cover.sprite=_coverSprite;

            // 左上角金色圆键帽 [Q]
            var qBadge=ArenaUiPrimitives.Rect("QKeyCap",iconFrame,new Vector2(0,1),new Vector2(-8,8),new Vector2(34,34),new Vector2(0,1));
            _keyBadge=qBadge.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCircleBadge(_keyBadge,LambStyleUiTheme.GoldAccent,true);_keyBadge.raycastTarget=false;
            var qTxt=ArenaUiPrimitives.Label("QKeyLabel",qBadge,Vector2.zero,new Vector2(34,34),18,"Q");LambStyleUiTheme.StyleText(qTxt,LambStyleUiTheme.DarkText,bold:true,outline:false);

            // 右侧大标题 + 次数 + CD
            _name=ArenaUiPrimitives.Label("Q_Name",card,new Vector2(114,-14),new Vector2(176,32),22,"随身道具");_name.alignment=TextAnchor.MiddleLeft;_name.color=LambStyleUiTheme.GoldAccent;
            _uses=ArenaUiPrimitives.Label("Q_Uses",card,new Vector2(114,-48),new Vector2(176,28),18);_uses.alignment=TextAnchor.MiddleLeft;_uses.color=LambStyleUiTheme.MintAccent;
            _cd=ArenaUiPrimitives.Label("Q_Cooldown",card,new Vector2(114,-78),new Vector2(176,24),15);_cd.alignment=TextAnchor.MiddleLeft;_cd.color=LambStyleUiTheme.MutedText;

            var refs=gameObject.AddComponent<UIReferenceCollector>();refs.Register("ActivePropName",_name);refs.Register("ActivePropUses",_uses);refs.Register("ActivePropCooldown",_cd);
            EventBus.Instance.Subscribe<ActivePropHudSnapshot>(OnSlot);_root.SetActive(false);
        }
        private void OnSlot(ActivePropHudSnapshot snapshot)=>_state=snapshot;
        internal void TickPresentation()
        {
            if(_root.activeSelf!=_state.Visible)_root.SetActive(_state.Visible);if(!_state.Visible)return;
            if(_lastId!=_state.ItemId){_lastId=_state.ItemId;_name.text=ItemBattleTuning.Name(_state.ItemId);_icon.texture=_catalog.Texture(_state.ItemId);_icon.enabled=_icon.texture;}
            if(_lastUses!=_state.Uses){_lastUses=_state.Uses;_uses.text=_state.Uses<=0?"已耗尽":_charges[Mathf.Clamp(_state.Uses,0,32)];_uses.color=_state.Uses<=0?LambStyleUiTheme.MutedText:LambStyleUiTheme.MintAccent;_icon.color=_state.Uses<=0?Color.gray:Color.white;_keyBadge.color=_state.Uses<=0?LambStyleUiTheme.ButtonBase:LambStyleUiTheme.GoldAccent;}
            int tick=Mathf.Clamp(Mathf.CeilToInt(_state.Cooldown*10),0,600);if(tick!=_lastCd){_lastCd=tick;_cd.text=tick>0?_times[tick]:_state.Uses>0?"按 Q / LB 释放":"捡地上道具补给";}
            _cover.fillAmount=_state.MaximumCooldown>0?Mathf.Clamp01(_state.Cooldown/_state.MaximumCooldown):0;
        }
        private void LateUpdate()=>TickPresentation();
        private void OnDestroy(){EventBus.Instance.Unsubscribe<ActivePropHudSnapshot>(OnSlot);if(_coverSprite)Destroy(_coverSprite);}
        private sealed class PaperItemVisualCatalogProxy
        {
            private readonly ArenaAnimals.Presentation.PaperItemVisualCatalog _data=Resources.Load<ArenaAnimals.Presentation.PaperItemVisualCatalog>("PaperItemVisualCatalog");
            public Texture Texture(int id)=>_data?_data.Find(id)?.Texture:null;
        }
    }
    [DefaultExecutionOrder(215)]public sealed class ActivePropHudSource:MonoBehaviour
    {
        private void LateUpdate()=>TickPresentation();
        internal void TickPresentation()
        {
            var world=ArenaWorld.Instance;var actor=world?world.LocalPlayer:null;var state=actor?actor.ActiveProp:null;
            EventBus.Instance.Publish(new ActivePropHudSnapshot{Visible=ItemBattleRules.Enabled&&world&&world.InCombat&&actor&&actor.IsAlive,ItemId=state?state.ItemId:0,Uses=state?state.UsesRemaining:0,Cooldown=state?state.CooldownRemaining:0,MaximumCooldown=state?ItemBattleTuning.Current.Cooldown(state.ItemId):0});
        }
    }
}
