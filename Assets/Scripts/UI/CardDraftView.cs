using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.UI
{
    // UGUI container only; offers, selection limits, descriptions and confirmation live in Lua.
    // 咩咩启示录 × 原神 精装塔罗卡牌布局：50% 超大道具主图 + 30% 醒目道具名/次数CD + 20% 极简一句话描述
    public sealed class CardDraftView:MonoBehaviour
    {
        private GameObject _root;
        private UIReferenceCollector _references;
        private readonly int[] _ids=new int[3];
        private readonly Image[] _cards=new Image[3],_stripes=new Image[3],_artBackplates=new Image[3],_artHalos=new Image[3],_catPills=new Image[3];
        private readonly Text[] _titles=new Text[3],_descriptions=new Text[3],_categories=new Text[3],_selected=new Text[3];
        private readonly RawImage[] _icons=new RawImage[3];
        private ArenaAnimals.Presentation.PaperItemVisualCatalog _catalog;
        private Text _header,_timer;
        private Button _keep;
        public bool IsOpen=>_root&&_root.activeSelf;
        public void Initialize()
        {
            var root=ArenaUiPrimitives.Rect("CardDraftView",UIManager.Instance.GetLayerRoot(EUILayer.Popup),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1920,1080),new Vector2(.5f,.5f));
            root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            _root=root.gameObject;
            var bg=root.gameObject.AddComponent<Image>();bg.color=new Color(0.075f,0.058f,0.052f,0.92f);bg.raycastTarget=true;
            _catalog=Resources.Load<ArenaAnimals.Presentation.PaperItemVisualCatalog>("PaperItemVisualCatalog");
            _references=_root.AddComponent<UIReferenceCollector>();_root.AddComponent<ArenaCameraUiFocus>();

            // 顶部原神×咩咩精装标题横幅
            var headerBand=ArenaUiPrimitives.Rect("DraftHeaderBand",root,new Vector2(.5f,1),new Vector2(0,-42),new Vector2(920,126),new Vector2(.5f,1));
            var hImg=headerBand.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(hImg,LambStyleUiTheme.PanelCharcoal,true);hImg.raycastTarget=false;
            _header=ArenaUiPrimitives.Label("DraftHeader",headerBand,new Vector2(20,-12),new Vector2(880,54),40,"恶搞道具赛 · 3 选 1");_header.color=LambStyleUiTheme.GoldAccent;
            LambStyleUiTheme.AddDiamondDivider(headerBand,new Vector2(180,-68),560f);
            _timer=ArenaUiPrimitives.Label("DraftCountdown",headerBand,new Vector2(20,-80),new Vector2(880,36),22,"点击一张道具立即开战");_timer.color=LambStyleUiTheme.ParchmentCream;
            _references.Register("DraftHeader",_header);_references.Register("DraftCountdown",_timer);

            // 3 张大号精装塔罗卡牌（每张 404 × 560：上部 50% = 280px 大图区，中部 30% = 168px 名字+标签区，下部 20% = 112px 极简描述区）
            const float cardW=404f,cardH=560f,gap=54f;
            float startX=(1920f-(cardW*3f+gap*2f))*0.5f;
            for(int i=0;i<3;i++)
            {
                int slot=i;
                var card=ArenaUiPrimitives.Rect("Card"+i,root,new Vector2(0,1),new Vector2(startX+i*(cardW+gap),-204f),new Vector2(cardW,cardH),new Vector2(0,1));
                var cardImg=card.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(cardImg,LambStyleUiTheme.PanelCharcoal,true);cardImg.raycastTarget=true;
                _cards[i]=cardImg;
                var button=card.gameObject.AddComponent<Button>();button.targetGraphic=_cards[i];
                var cb=button.colors;cb.normalColor=Color.white;cb.highlightedColor=new Color(1.14f,1.10f,1.03f,1f);cb.pressedColor=new Color(.88f,.84f,.78f,1f);button.colors=cb;
                button.onClick.AddListener(()=>XLuaManager.Instance?.DraftAction(this,_ids[slot]));_references.Register("Card"+i,button);

                // 顶部主题色装饰条
                _stripes[i]=ArenaUiPrimitives.Panel(ArenaUiPrimitives.Rect("Archetype",card,new Vector2(0,1),new Vector2(14,-10),new Vector2(cardW-28f,8f),new Vector2(0,1)),LambStyleUiTheme.GoldAccent);

                // ===== 【50% 大图展示区】(y: -26 ~ -296, 高度 270px) =====
                var artFrame=ArenaUiPrimitives.Rect("ArtShowcase",card,new Vector2(.5f,1),new Vector2(0,-26f),new Vector2(cardW-36f,268f),new Vector2(.5f,1));
                var artBg=artFrame.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(artBg,LambStyleUiTheme.PanelDeep,false);artBg.raycastTarget=false;_artBackplates[i]=artBg;
                var haloRt=ArenaUiPrimitives.Rect("ArtHalo",artFrame,new Vector2(.5f,.5f),new Vector2(0,-4f),new Vector2(214f,214f),new Vector2(.5f,.5f));
                var haloImg=haloRt.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCircleBadge(haloImg,new Color(0.96f,0.78f,0.34f,0.22f),false);haloImg.raycastTarget=false;_artHalos[i]=haloImg;
                var picture=ArenaUiPrimitives.Rect("PropIcon",artFrame,new Vector2(.5f,.5f),new Vector2(0,-4f),new Vector2(228f,228f),new Vector2(.5f,.5f));
                _icons[i]=picture.gameObject.AddComponent<RawImage>();_icons[i].raycastTarget=false;_icons[i].enabled=false;

                // 左上角次数 / CD 徽章胶囊
                var pillRt=ArenaUiPrimitives.Rect("CategoryPill",artFrame,new Vector2(0,1),new Vector2(10,-10),new Vector2(182f,34f),new Vector2(0,1));
                var pillImg=pillRt.gameObject.AddComponent<Image>();LambStyleUiTheme.StylePillTrack(pillImg,new Color(0.16f,0.13f,0.11f,0.95f));pillImg.raycastTarget=false;_catPills[i]=pillImg;
                _categories[i]=ArenaUiPrimitives.Label("Category",pillRt,Vector2.zero,new Vector2(182f,34f),17);_categories[i].color=LambStyleUiTheme.GoldSoft;

                // ===== 【30% 道具名 & 行动标识区】(y: -304 ~ -456, 高度 152px) =====
                LambStyleUiTheme.AddDiamondDivider(card,new Vector2(36f,-304f),cardW-72f);
                _titles[i]=ArenaUiPrimitives.Label("Title",card,new Vector2(18f,-324f),new Vector2(cardW-36f,68f),38);_titles[i].color=LambStyleUiTheme.WarmText;
                var tagRt=ArenaUiPrimitives.Rect("ActionBadge",card,new Vector2(.5f,1),new Vector2(0,-402f),new Vector2(cardW-88f,38f),new Vector2(.5f,1));
                var tagBg=tagRt.gameObject.AddComponent<Image>();LambStyleUiTheme.StylePillTrack(tagBg,LambStyleUiTheme.PanelWarm);tagBg.raycastTarget=false;
                _selected[i]=ArenaUiPrimitives.Label("Selected",tagRt,Vector2.zero,new Vector2(cardW-88f,38f),18);_selected[i].color=LambStyleUiTheme.GoldAccent;

                // ===== 【20% 极简描述区】(y: -456 ~ -546, 高度 90px) =====
                var descBox=ArenaUiPrimitives.Rect("DescBox",card,new Vector2(.5f,1),new Vector2(0,-454f),new Vector2(cardW-36f,88f),new Vector2(.5f,1));
                var descBg=descBox.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(descBg,new Color(0.11f,0.088f,0.078f,0.92f),false);descBg.raycastTarget=false;
                _descriptions[i]=ArenaUiPrimitives.Label("Effect",descBox,new Vector2(14f,-6f),new Vector2(cardW-64f,76f),21);_descriptions[i].color=LambStyleUiTheme.ParchmentCream;

                _references.Register("CardTitle"+i,_titles[i]);_references.Register("CardEffect"+i,_descriptions[i]);
            }

            // 底部操作按钮（居中并排/纵排整齐）
            var confirm=ArenaUiPrimitives.Button("ConfirmDraft",root,new Vector2(772,-810),new Vector2(376,68),"随 机 抽 一 个 开 战");LambStyleUiTheme.StyleButton(confirm,LambStyleUiTheme.CrimsonAccent,LambStyleUiTheme.WarmText);
            confirm.onClick.AddListener(()=>XLuaManager.Instance?.DraftAction(this,-1));_references.Register("ConfirmDraft",confirm);
            _keep=ArenaUiPrimitives.Button("KeepBuild",root,new Vector2(790,-898),new Vector2(340,54),"免费换一批（剩余 1 次）");LambStyleUiTheme.StyleButton(_keep,LambStyleUiTheme.GoldAccent,LambStyleUiTheme.DarkText);
            _keep.onClick.AddListener(()=>XLuaManager.Instance?.DraftAction(this,-2));_references.Register("RerollDraft",_keep);

            _root.SetActive(false);EventBus.Instance.Subscribe<DraftSnapshot>(OnSnapshot);
        }
        private void OnSnapshot(DraftSnapshot snapshot)=>XLuaManager.Instance?.PresentDraft(this,snapshot);
        public void SetVisible(bool visible){if(_root&&_root.activeSelf!=visible)_root.SetActive(visible);}
        public void SetHeader(string title,string timer,bool canKeep){_header.text=title;_timer.text=timer;_keep.gameObject.SetActive(canKeep);}
        public void SetCard(int slot,int id,string title,string effect,string category,string htmlColor,bool selected)
        {
            if(slot<0||slot>=3)return;_ids[slot]=id;_titles[slot].text=title;_descriptions[slot].text=effect;_categories[slot].text=category;
            Color accent=LambStyleUiTheme.GoldAccent;
            if(ColorUtility.TryParseHtmlString(htmlColor,out var parsed))accent=parsed;
            _stripes[slot].color=accent;
            if(_artHalos[slot])_artHalos[slot].color=new Color(accent.r,accent.g,accent.b,0.24f);
            _cards[slot].color=selected?LambStyleUiTheme.SlotLocal:LambStyleUiTheme.PanelCharcoal;
            _selected[slot].color=selected?LambStyleUiTheme.GoldAccent:LambStyleUiTheme.GoldSoft;
            _selected[slot].text=selected?"↑ 同名升星 · 点击开战":"点击即选定开战";
            bool prop=ArenaAnimals.Config.ItemBattleRules.IsDraftProp(id);
            _icons[slot].enabled=prop;
            if(prop)
            {
                _icons[slot].texture=_catalog?_catalog.Find(id-600)?.Texture:null;
                _selected[slot].text="[Q] 随身装备 · 点击开战";
            }
        }
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<DraftSnapshot>(OnSnapshot);
    }
}
