using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 咩咩启示录 × 原神 风格【成就殿堂】UI：
    /// 顶部总达成率金条 + 左侧原神式分类导航目录 + 右侧可滚动画卷卡片（圆勋章 + 真实进度条 + 达成金章 + 累计战绩）。
    /// 完整保留全部既有公开 API、事件订阅与 UIReferenceCollector 键名。
    /// </summary>
    public sealed class AchievementWallView : MonoBehaviour
    {
        public static AchievementWallView Instance { get; private set; }
        public static bool IsOpen => Instance && Instance._window && Instance._window.activeSelf;

        private const int TotalCount = 11;
        // 分类映射：0=全部, 1=道具整活, 2=动物绝活, 3=极限操作
        private static readonly int[] CategoryOf = { 1, 2, 1, 3, 1, 2, 2, 2, 3, 3, 1 };
        private static readonly string[] CategoryTitles = { "全部成就", "道具整活", "动物绝活", "极限操作" };
        private static readonly string[] CategorySubtitles = { "全部欢乐战损记录", "折凳 / 榴莲 / 飞盘 / 颜料", "五只动物招牌整活", "三连弹 / 摸鱼 / 极限反杀" };
        private static readonly string[] MedalGlyphs = { "凳", "砂", "榴", "弹", "盘", "嗝", "滚", "咬", "椅", "胃", "彩" };
        private static readonly Color[] MedalColors =
        {
            new(0.95f, 0.56f, 0.24f), // 折凳
            new(0.92f, 0.72f, 0.26f), // 铲屎官
            new(0.54f, 0.80f, 0.28f), // 榴莲
            new(0.32f, 0.76f, 0.94f), // 台球
            new(0.96f, 0.44f, 0.58f), // 飞盘
            new(0.46f, 0.84f, 0.58f), // 饱嗝
            new(0.86f, 0.86f, 0.90f), // 熊猫滚
            new(0.94f, 0.62f, 0.28f), // 柴犬
            new(0.36f, 0.80f, 0.74f), // 摸鱼椅
            new(0.94f, 0.36f, 0.36f), // 铁胃
            new(0.76f, 0.48f, 0.96f), // 调色盘
        };

        private GameObject _window, _newStrip;
        private Text _count, _overallText, _listHeader;
        private Image _overallFill;
        private RectTransform _scrollContent;
        private int _activeCategory;

        private readonly Image[] _tabBgs = new Image[4];
        private readonly Text[] _tabCounts = new Text[4];
        private readonly Image[] _tabFills = new Image[4];

        private readonly GameObject[] _cardRoots = new GameObject[TotalCount];
        private readonly Image[] _cardBgs = new Image[TotalCount];
        private readonly Image[] _medalBgs = new Image[TotalCount];
        private readonly Text[] _medalTexts = new Text[TotalCount];
        private readonly Text[] _rows = new Text[TotalCount];
        private readonly Text[] _descs = new Text[TotalCount];
        private readonly Text[] _lifetimes = new Text[TotalCount];
        private readonly Image[] _progressFills = new Image[TotalCount];
        private readonly Image[] _stampBgs = new Image[TotalCount];
        private readonly Text[] _stampTexts = new Text[TotalCount];

        private readonly Text[] _badges = new Text[TotalCount];
        private int _lastPhase = -1;
        private UIReferenceCollector _references;

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = anchor;
            root.pivot = pivot;
            root.anchoredPosition = position;
            root.sizeDelta = size;
            return root;
        }

        private static Image Panel(RectTransform r, Color color, bool raycast = false)
        {
            var image = r.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(image, color, true);
            image.raycastTarget = raycast;
            return image;
        }

        private Text Label(string name, Transform root, string text, Vector2 position, Vector2 size, int font = 19, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rect = Rect(name, root, new Vector2(0, 1), new Vector2(0, 1), position, size);
            var t = rect.gameObject.AddComponent<Text>();
            t.font = ArenaHudView.SharedFont;
            t.fontSize = font;
            t.text = text;
            t.color = LambStyleUiTheme.WarmText;
            t.alignment = align;
            t.raycastTarget = false;
            LambStyleUiTheme.StyleText(t, LambStyleUiTheme.WarmText, bold: true, outline: true);
            _references.Register(name, t);
            return t;
        }

        private void Button(RectTransform r, string text, UnityEngine.Events.UnityAction action)
        {
            var image = r.gameObject.AddComponent<Image>();
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var label = Label(r.name + "Caption", r, text, Vector2.zero, r.sizeDelta, 17, TextAnchor.MiddleCenter);
            LambStyleUiTheme.StyleButton(button, LambStyleUiTheme.PanelWarm, LambStyleUiTheme.WarmText);
        }

        public void Initialize()
        {
            Instance = this;
            _references = gameObject.AddComponent<UIReferenceCollector>();
            var ui = UIManager.Instance;

            // 右上 HUD 成就墙按钮（保持原有位置与键名）
            var count = Rect("AchievementWallButton", ui.GetLayerRoot(EUILayer.HUD), Vector2.one, Vector2.one, new Vector2(-28, -154), new Vector2(190, 40));
            Button(count, "成就墙 (0/11)", Toggle);
            _count = _references.Get<Text>(count.name + "Caption");

            // ===== 全屏半透暖黑遮罩 + 居中 1340×820 精装大窗 =====
            var backdrop = Rect("AchievementWall", ui.GetLayerRoot(EUILayer.Popup), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            backdrop.anchorMax = Vector2.one; backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            var bdImg = backdrop.gameObject.AddComponent<Image>();
            bdImg.color = new Color(0.068f, 0.052f, 0.046f, 0.91f);
            bdImg.raycastTarget = true;
            _window = backdrop.gameObject;
            _window.AddComponent<ArenaCameraUiFocus>();

            var window = Rect("AchievementPanel", backdrop, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1340f, 820f));
            var winBg = window.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(winBg, LambStyleUiTheme.PanelCharcoal, true);
            winBg.raycastTarget = true;

            // 顶部奖杯圆徽 + 主标题 + 总进度胶囊
            var trophyRt = Rect("HeaderTrophy", window, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28f, -20f), new Vector2(62f, 62f));
            var trophyImg = trophyRt.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCircleBadge(trophyImg, LambStyleUiTheme.GoldAccent, true);
            trophyImg.raycastTarget = false;
            var starLbl = Label("HeaderStar", trophyRt, "★", Vector2.zero, new Vector2(62f, 62f), 32, TextAnchor.MiddleCenter);
            LambStyleUiTheme.StyleText(starLbl, LambStyleUiTheme.DarkText, bold: true, outline: false);

            var heading = Label("AchievementHeading", window, "成就殿堂  ·  欢乐战损录", new Vector2(106f, -18f), new Vector2(560f, 40f), 32);
            heading.color = LambStyleUiTheme.GoldAccent;
            var subHead = Label("AchievementSub", window, "留点战损，带点快乐 · 全圆盘喜剧名场面收藏册", new Vector2(106f, -56f), new Vector2(560f, 24f), 15);
            subHead.color = LambStyleUiTheme.MutedText;

            // 顶部右侧总完成度进度条（原神风总达成率）
            var summaryBox = Rect("OverallSummary", window, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-132f, -22f), new Vector2(360f, 58f));
            var sumImg = summaryBox.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(sumImg, LambStyleUiTheme.PanelDeep, false);
            sumImg.raycastTarget = false;
            _overallText = Label("OverallCount", summaryBox, "总达成率  0 / 11  (0%)", new Vector2(14f, -6f), new Vector2(332f, 24f), 16, TextAnchor.MiddleLeft);
            _overallText.color = LambStyleUiTheme.GoldSoft;
            var oTrack = Rect("OverallTrack", summaryBox, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14f, -34f), new Vector2(332f, 14f));
            LambStyleUiTheme.StylePillTrack(oTrack.gameObject.AddComponent<Image>(), LambStyleUiTheme.TrackBg);
            var oFillRt = Rect("OverallFill", oTrack, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3f, -3f), new Vector2(326f, 8f));
            _overallFill = oFillRt.gameObject.AddComponent<Image>();
            _overallFill.sprite = LambStyleUiTheme.SolidSprite;
            _overallFill.type = Image.Type.Filled;
            _overallFill.fillMethod = Image.FillMethod.Horizontal;
            _overallFill.color = LambStyleUiTheme.GoldAccent;
            _overallFill.raycastTarget = false;

            var close = Rect("CloseAchievements", window, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f, -28f), new Vector2(90f, 46f));
            Button(close, "关 闭", Close);
            LambStyleUiTheme.StyleButton(close.GetComponent<Button>(), LambStyleUiTheme.CrimsonAccent, LambStyleUiTheme.WarmText);

            LambStyleUiTheme.AddDiamondDivider(window, new Vector2(28f, -92f), 1284f);

            // ===== 左侧原神风分类导航栏 (x: 28, w: 286) =====
            var rail = Rect("CategoryRail", window, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28f, -118f), new Vector2(286f, 672f));
            var railBg = rail.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(railBg, LambStyleUiTheme.PanelDeep, false);
            railBg.raycastTarget = false;

            var railTitle = Label("RailTitle", rail, "成就分类", new Vector2(18f, -14f), new Vector2(250f, 30f), 19);
            railTitle.color = LambStyleUiTheme.GoldSoft;

            for (int c = 0; c < 4; c++)
            {
                int cat = c;
                var tab = Rect("CategoryTab_" + c, rail, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14f, -54f - c * 116f), new Vector2(258f, 102f));
                var tImg = tab.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCard(tImg, LambStyleUiTheme.PanelWarm, false);
                tImg.raycastTarget = true;
                _tabBgs[c] = tImg;

                var tBtn = tab.gameObject.AddComponent<Button>();
                tBtn.targetGraphic = tImg;
                tBtn.onClick.AddListener(() => SelectCategory(cat));

                var tName = Label("TabTitle_" + c, tab, CategoryTitles[c], new Vector2(16f, -10f), new Vector2(150f, 30f), 21);
                tName.color = LambStyleUiTheme.WarmText;
                _tabCounts[c] = Label("TabCount_" + c, tab, "0/0", new Vector2(166f, -12f), new Vector2(78f, 26f), 16, TextAnchor.MiddleRight);
                _tabCounts[c].color = LambStyleUiTheme.GoldAccent;

                var tSub = Label("TabSub_" + c, tab, CategorySubtitles[c], new Vector2(16f, -42f), new Vector2(226f, 22f), 13);
                tSub.color = LambStyleUiTheme.MutedText;

                var tr = Rect("TabTrack_" + c, tab, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16f, -74f), new Vector2(226f, 12f));
                LambStyleUiTheme.StylePillTrack(tr.gameObject.AddComponent<Image>(), LambStyleUiTheme.TrackBg);
                var tf = Rect("TabFill_" + c, tr, new Vector2(0, 1), new Vector2(0, 1), new Vector2(2f, -2f), new Vector2(222f, 8f));
                _tabFills[c] = tf.gameObject.AddComponent<Image>();
                _tabFills[c].sprite = LambStyleUiTheme.SolidSprite;
                _tabFills[c].type = Image.Type.Filled;
                _tabFills[c].fillMethod = Image.FillMethod.Horizontal;
                _tabFills[c].color = LambStyleUiTheme.GoldAccent;
                _tabFills[c].raycastTarget = false;
            }

            var railFoot = Label("RailFoot", rail, "✦ 滚轮可浏览更多成就\n✦ 解锁自动同步本地存档", new Vector2(18f, -584f), new Vector2(250f, 64f), 14);
            railFoot.color = LambStyleUiTheme.MutedText;

            // ===== 右侧成就画卷列表（ScrollRect 可流畅滚轮浏览） =====
            var listFrame = Rect("AchievementListFrame", window, new Vector2(0, 1), new Vector2(0, 1), new Vector2(334f, -118f), new Vector2(978f, 672f));
            var lfBg = listFrame.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(lfBg, LambStyleUiTheme.PanelDeep, false);
            lfBg.raycastTarget = true;

            _listHeader = Label("ListHeader", listFrame, "全部成就  ·  按解锁状态排列", new Vector2(20f, -12f), new Vector2(938f, 32f), 20);
            _listHeader.color = LambStyleUiTheme.GoldSoft;

            var viewport = Rect("Viewport", listFrame, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14f, -52f), new Vector2(950f, 606f));
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0.01f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            _scrollContent = Rect("Content", viewport, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(950f, 1280f));
            var scroll = listFrame.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _scrollContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            for (int i = 0; i < TotalCount; i++)
            {
                var card = Rect("AchievementCard_" + i, _scrollContent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6f, -6f - i * 114f), new Vector2(936f, 104f));
                _cardRoots[i] = card.gameObject;
                var cBg = card.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCard(cBg, LambStyleUiTheme.PanelWarm, true);
                cBg.raycastTarget = false;
                _cardBgs[i] = cBg;

                // 左侧咩咩风圆形彩色勋章
                var medal = Rect("Medal_" + i, card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18f, 0f), new Vector2(72f, 72f));
                _medalBgs[i] = medal.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCircleBadge(_medalBgs[i], MedalColors[i], true);
                _medalBgs[i].raycastTarget = false;
                _medalTexts[i] = Label("MedalGlyph_" + i, medal, MedalGlyphs[i], Vector2.zero, new Vector2(72f, 72f), 28, TextAnchor.MiddleCenter);

                // 中部标题 + 描述 + 圆角进度条
                _rows[i] = Label("AchievementRow_" + i, card, "", new Vector2(106f, -8f), new Vector2(610f, 30f), 22);
                _descs[i] = Label("AchievementDesc_" + i, card, "", new Vector2(106f, -40f), new Vector2(610f, 24f), 16);
                _descs[i].color = LambStyleUiTheme.ParchmentCream;

                var pTrack = Rect("ProgressTrack_" + i, card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(106f, -72f), new Vector2(360f, 16f));
                LambStyleUiTheme.StylePillTrack(pTrack.gameObject.AddComponent<Image>(), LambStyleUiTheme.TrackBg);
                var pFill = Rect("ProgressFill_" + i, pTrack, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3f, -3f), new Vector2(354f, 10f));
                _progressFills[i] = pFill.gameObject.AddComponent<Image>();
                _progressFills[i].sprite = LambStyleUiTheme.SolidSprite;
                _progressFills[i].type = Image.Type.Filled;
                _progressFills[i].fillMethod = Image.FillMethod.Horizontal;
                _progressFills[i].color = LambStyleUiTheme.MintAccent;
                _progressFills[i].raycastTarget = false;

                _lifetimes[i] = Label("AchievementLifetime_" + i, card, "", new Vector2(480f, -68f), new Vector2(236f, 24f), 14);
                _lifetimes[i].color = LambStyleUiTheme.MutedText;

                // 右侧状态金章
                var stamp = Rect("Stamp_" + i, card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18f, 0f), new Vector2(178f, 44f));
                _stampBgs[i] = stamp.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StylePillTrack(_stampBgs[i], LambStyleUiTheme.TrackBg);
                _stampBgs[i].raycastTarget = false;
                _stampTexts[i] = Label("StampTxt_" + i, stamp, "", Vector2.zero, new Vector2(178f, 44f), 17, TextAnchor.MiddleCenter);
            }

            // ===== 结算新解锁成就横幅（精装金边美化） =====
            var strip = Rect("NewAchievementStrip", ui.GetLayerRoot(EUILayer.Window), new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 25), new Vector2(1320, 260));
            _newStrip = strip.gameObject;
            var sImg = strip.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(sImg, LambStyleUiTheme.PanelCharcoal, true);
            sImg.raycastTarget = false;
            var newHead = Label("NewAchievementHeading", strip, "★  本 局 新 解 锁 欢 乐 成 就", new Vector2(22, -10), new Vector2(1270, 32), 23);
            newHead.color = LambStyleUiTheme.GoldAccent;
            for (int i = 0; i < TotalCount; i++)
            {
                var card = Rect("AchievementMedalCard_" + i, strip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18 + (i % 5) * 260, -48 - (i / 5) * 72), new Vector2(250, 64));
                Panel(card, LambStyleUiTheme.PanelWarm);
                var icon = Rect("MedalIcon", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(34, 34));
                var mImg = icon.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCircleBadge(mImg, MedalColors[i], false);
                mImg.raycastTarget = false;
                _badges[i] = Label("NewAchievementBadge_" + i, card, "", new Vector2(52, -4), new Vector2(192, 56), 14);
                card.gameObject.SetActive(false);
            }

            _window.SetActive(false);
            _newStrip.SetActive(false);
            RefreshAll();
            EventBus.Instance.Subscribe<AchievementChangedEvent>(OnChanged);
            EventBus.Instance.Subscribe<HudSnapshot>(OnHud);
            EventBus.Instance.Subscribe<PodiumPresentationEvent>(OnPodium);
        }

        private void SelectCategory(int category)
        {
            _activeCategory = Mathf.Clamp(category, 0, 3);
            RelayoutVisibleCards();
            RefreshCategoryTabs();
        }

        private void RefreshAll()
        {
            for (int i = 0; i < TotalCount; i++) Refresh(i);
            RefreshSummaryAndTabs();
            RelayoutVisibleCards();
        }

        private void RefreshSummaryAndTabs()
        {
            var sys = ArenaAchievementSystem.Instance;
            int unlocked = sys.UnlockedCount;
            int pct = Mathf.RoundToInt(unlocked * 100f / TotalCount);
            if (_count) _count.text = "成就墙 (" + unlocked + "/" + TotalCount + ")";
            if (_overallText) _overallText.text = "总达成率  " + unlocked + " / " + TotalCount + "  (" + pct + "%)";
            if (_overallFill) _overallFill.fillAmount = unlocked / (float)TotalCount;
            RefreshCategoryTabs();
        }

        private void RefreshCategoryTabs()
        {
            var sys = ArenaAchievementSystem.Instance;
            for (int c = 0; c < 4; c++)
            {
                int catUnlocked = 0, catTotal = 0;
                for (int i = 0; i < TotalCount; i++)
                {
                    if (c == 0 || CategoryOf[i] == c)
                    {
                        catTotal++;
                        if (sys.Records[i].unlocked) catUnlocked++;
                    }
                }
                if (_tabCounts[c]) _tabCounts[c].text = catUnlocked + " / " + catTotal;
                if (_tabFills[c]) _tabFills[c].fillAmount = catTotal > 0 ? catUnlocked / (float)catTotal : 0f;
                if (_tabBgs[c]) _tabBgs[c].color = c == _activeCategory ? new Color(0.32f, 0.24f, 0.16f, 1f) : LambStyleUiTheme.PanelWarm;
            }
            if (_listHeader) _listHeader.text = CategoryTitles[_activeCategory] + "  ·  " + CategorySubtitles[_activeCategory];
        }

        private void RelayoutVisibleCards()
        {
            if (!_scrollContent) return;
            var sys = ArenaAchievementSystem.Instance;
            int visibleIdx = 0;
            // 先排已解锁，再排未解锁，原神式清爽排序
            for (int pass = 0; pass < 2; pass++)
            {
                bool wantUnlocked = pass == 0;
                for (int i = 0; i < TotalCount; i++)
                {
                    bool match = _activeCategory == 0 || CategoryOf[i] == _activeCategory;
                    if (!match) { _cardRoots[i].SetActive(false); continue; }
                    if (sys.Records[i].unlocked != wantUnlocked) continue;
                    _cardRoots[i].SetActive(true);
                    var rt = (RectTransform)_cardRoots[i].transform;
                    rt.anchoredPosition = new Vector2(6f, -6f - visibleIdx * 114f);
                    visibleIdx++;
                }
            }
            _scrollContent.sizeDelta = new Vector2(950f, Mathf.Max(606f, visibleIdx * 114f + 16f));
            _scrollContent.anchoredPosition = Vector2.zero;
        }

        private void Refresh(int i)
        {
            var sys = ArenaAchievementSystem.Instance;
            var record = sys.Records[i];
            float goal = Mathf.Max(1f, ArenaAchievementSystem.Goals[i]);
            float ratio = record.unlocked ? 1f : Mathf.Clamp01(record.progress / goal);

            _rows[i].text = (record.unlocked ? "★  " : "◇  ") + ArenaAchievementSystem.Names[i];
            _rows[i].color = record.unlocked ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.WarmText;
            _descs[i].text = ArenaAchievementSystem.Descriptions[i];
            _lifetimes[i].text = "生涯累计：" + sys.LifetimeTotals[i].ToString("0") + " 次";

            if (_progressFills[i])
            {
                _progressFills[i].fillAmount = ratio;
                _progressFills[i].color = record.unlocked ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.MintAccent;
            }
            if (_cardBgs[i])
                _cardBgs[i].color = record.unlocked ? new Color(0.25f, 0.20f, 0.14f, 0.99f) : LambStyleUiTheme.PanelWarm;
            if (_medalBgs[i])
                _medalBgs[i].color = record.unlocked ? MedalColors[i] : new Color(0.22f, 0.19f, 0.18f, 1f);
            if (_medalTexts[i])
            {
                _medalTexts[i].text = record.unlocked ? MedalGlyphs[i] : "?";
                _medalTexts[i].color = record.unlocked ? LambStyleUiTheme.WarmText : LambStyleUiTheme.MutedText;
            }
            if (_stampBgs[i])
                _stampBgs[i].color = record.unlocked ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.TrackBg;
            if (_stampTexts[i])
            {
                _stampTexts[i].text = record.unlocked ? "✓ 已 达 成" : record.progress.ToString("0") + " / " + goal.ToString("0");
                LambStyleUiTheme.StyleText(_stampTexts[i], record.unlocked ? LambStyleUiTheme.DarkText : LambStyleUiTheme.MutedText, bold: true, outline: !record.unlocked);
            }
        }

        private void OnChanged(AchievementChangedEvent e)
        {
            Refresh(e.Index);
            RefreshSummaryAndTabs();
            if (IsOpen) RelayoutVisibleCards();
        }

        private void OnHud(HudSnapshot h)
        {
            if (h.Phase == _lastPhase) return;
            _lastPhase = h.Phase;
            if (h.Phase == (int)EMatchPhase.MatchSummary) ShowNew();
            else _newStrip.SetActive(false);
        }

        private void ShowNew()
        {
            var achievements = ArenaAchievementSystem.Instance;
            _newStrip.SetActive(achievements.NewThisMatch.Count > 0);
            for (int i = 0; i < TotalCount; i++)
            {
                bool show = i < achievements.NewThisMatch.Count;
                _badges[i].transform.parent.gameObject.SetActive(show);
                if (show)
                {
                    int index = achievements.NewThisMatch[i];
                    _badges[i].text = "★ " + ArenaAchievementSystem.Names[index] + "\n" + ArenaAchievementSystem.Descriptions[index];
                    _badges[i].color = LambStyleUiTheme.GoldAccent;
                }
            }
        }

        private void OnPodium(PodiumPresentationEvent e)
        {
            UIManager.Instance.GetLayerRoot(EUILayer.WorldHUD).gameObject.SetActive(!e.Active);
            if (e.Active) ShowNew();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else
            {
                RefreshAll();
                _window.transform.SetAsLastSibling();
                _window.SetActive(true);
            }
        }

        public void Close()
        {
            if (_window) _window.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        private void OnDestroy()
        {
            Close();
            EventBus.Instance.Unsubscribe<AchievementChangedEvent>(OnChanged);
            EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);
            EventBus.Instance.Unsubscribe<PodiumPresentationEvent>(OnPodium);
            if (Instance == this) Instance = null;
        }
    }
}
