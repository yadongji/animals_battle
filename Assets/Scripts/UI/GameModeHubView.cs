using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 咩咩启示录 × 原神 风格【模式选择 → 快速匹配 / 好友开黑】一体化大厅。
    /// 先选游戏模式（恶搞道具大乱斗 / 动物躲猫猫预告），再选一键快速匹配或好友开黑建房/加入。
    /// 仅在玩家点击入口时打开，不拦截自动化冒烟测试或既有多人联机协议。
    /// </summary>
    public sealed class GameModeHubView : MonoBehaviour
    {
        public static GameModeHubView Instance { get; private set; }
        public static bool IsOpen => Instance && Instance._root && Instance._root.activeSelf;

        public enum EGameModeChoice
        {
            ItemBrawl = 0,
            HideAndSeek = 1
        }

        private GameObject _root, _matchOverlay;
        private EGameModeChoice _selectedMode = EGameModeChoice.ItemBrawl;
        private int _selectedMap = 1; // 1 = 经典圆盘, 2 = 魔鬼学习桌
        private int _selectedAnimal = 1001;

        private Image _brawlCard, _hideCard, _brawlCheckBg, _hideCheckBg;
        private Text _brawlCheckText, _hideCheckText, _stepHint, _partyTransportLabel, _matchTitle, _matchSub, _matchTimerText;
        private Button _matchBtn, _hostBtn, _joinBtn, _mapClassicBtn, _mapDeskBtn;
        private InputField _roomCodeInput;
        private readonly Image[] _heroRingImgs = new Image[5];
        private readonly Image[] _queueSlotBgs = new Image[5];
        private readonly Image[] _queuePortraits = new Image[5];
        private readonly Text[] _queueLabels = new Text[5];
        private RectTransform _spinnerRing;

        // 轻量匹配状态机（当前单机自动补齐 5 动物；后续接入 Steam Lobby Matchmaking 可直接替换回调）
        private bool _matching;
        private float _matchElapsed;
        private int _matchedCount;
        private float _matchFoundAt = -1f;
        private readonly int[] _queueAnimals = new int[5];

        private INetService _net;
        private ISteamLobbyService _steam;

        public void Initialize()
        {
            Instance = this;
            _net = GameEntry.Instance ? GameEntry.Instance.NetService : null;
            _steam = _net as ISteamLobbyService;

            var layer = UIManager.Instance.GetLayerRoot(EUILayer.Popup);
            var backdrop = ArenaUiPrimitives.Rect("GameModeHubBackdrop", layer, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            backdrop.anchorMax = Vector2.one; backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            var bdImg = backdrop.gameObject.AddComponent<Image>();
            bdImg.color = new Color(0.065f, 0.050f, 0.045f, 0.92f);
            bdImg.raycastTarget = true;
            _root = backdrop.gameObject;
            _root.AddComponent<ArenaCameraUiFocus>();

            // 主精装大面板（1500 × 860）
            var panel = ArenaUiPrimitives.Rect("GameModeHubPanel", backdrop, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 860f), new Vector2(0.5f, 0.5f));
            var pImg = panel.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(pImg, LambStyleUiTheme.PanelCharcoal, true);
            pImg.raycastTarget = true;

            // ===== 顶部标题栏 =====
            var title = ArenaUiPrimitives.Label("HubTitle", panel, new Vector2(36f, -18f), new Vector2(680f, 52f), 36, "游 戏 模 式 大 厅");
            title.alignment = TextAnchor.MiddleLeft;
            title.color = LambStyleUiTheme.GoldAccent;

            _stepHint = ArenaUiPrimitives.Label("HubStepHint", panel, new Vector2(38f, -68f), new Vector2(920f, 30f), 18, "① 选择玩法模式   ▸   ② 极速匹配开打 或 好友开黑建房");
            _stepHint.alignment = TextAnchor.MiddleLeft;
            _stepHint.color = LambStyleUiTheme.MutedText;

            var closeBtn = ArenaUiPrimitives.Button("HubCloseBtn", panel, new Vector2(1372f, -24f), new Vector2(96f, 44f), "关 闭");
            LambStyleUiTheme.StyleButton(closeBtn, LambStyleUiTheme.CrimsonAccent, LambStyleUiTheme.WarmText);
            closeBtn.onClick.AddListener(Close);

            LambStyleUiTheme.AddDiamondDivider(panel, new Vector2(36f, -104f), 1428f);

            // ===== 第一步：两大游戏模式卡片 =====
            var sec1 = ArenaUiPrimitives.Label("Step1Label", panel, new Vector2(38f, -124f), new Vector2(520f, 32f), 21, "① 选择游戏模式");
            sec1.alignment = TextAnchor.MiddleLeft;
            sec1.color = LambStyleUiTheme.GoldSoft;

            BuildBrawlModeCard(panel, new Vector2(36f, -162f));
            BuildHideAndSeekCard(panel, new Vector2(764f, -162f));

            // ===== 第二步：快速匹配 + 好友开黑 双轨入口 =====
            var sec2 = ArenaUiPrimitives.Label("Step2Label", panel, new Vector2(38f, -534f), new Vector2(640f, 32f), 21, "② 开始游戏：极速匹配 / 好友开黑");
            sec2.alignment = TextAnchor.MiddleLeft;
            sec2.color = LambStyleUiTheme.GoldSoft;

            BuildQuickMatchPanel(panel, new Vector2(36f, -572f));
            BuildPartySquadPanel(panel, new Vector2(764f, -572f));

            // ===== 匹配中浮动确认层 =====
            BuildMatchmakingOverlay(panel);

            _root.SetActive(false);
            RefreshSelectionVisuals();
        }

        private void BuildBrawlModeCard(Transform parent, Vector2 pos)
        {
            const float w = 700f, h = 354f;
            var card = ArenaUiPrimitives.Rect("ModeCard_ItemBrawl", parent, new Vector2(0, 1), pos, new Vector2(w, h), new Vector2(0, 1));
            _brawlCard = card.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(_brawlCard, LambStyleUiTheme.ParchmentCard, true);
            _brawlCard.raycastTarget = true;
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = _brawlCard;
            var cb = btn.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.08f, 1.05f, 1.0f, 1f); cb.pressedColor = new Color(0.92f, 0.88f, 0.84f, 1f); btn.colors = cb;
            btn.onClick.AddListener(() => SelectMode(EGameModeChoice.ItemBrawl));

            // 上半视觉横幅（3 只招牌动物 + 恶搞道具贴纸）
            var banner = ArenaUiPrimitives.Rect("BrawlBanner", card, new Vector2(0.5f, 1), new Vector2(0, -16f), new Vector2(w - 32f, 168f), new Vector2(0.5f, 1));
            var bImg = banner.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(bImg, new Color(0.28f, 0.14f, 0.11f, 0.98f), false);
            bImg.raycastTarget = false;

            // 状态胶囊
            var badge = ArenaUiPrimitives.Rect("BrawlStatus", banner, new Vector2(0, 1), new Vector2(14f, -12f), new Vector2(148f, 32f), new Vector2(0, 1));
            var badgeImg = badge.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StylePillTrack(badgeImg, LambStyleUiTheme.MintAccent);
            badgeImg.raycastTarget = false;
            var badgeTxt = ArenaUiPrimitives.Label("BrawlStatusTxt", badge, Vector2.zero, new Vector2(148f, 32f), 16, "可游玩 · 热门");
            LambStyleUiTheme.StyleText(badgeTxt, LambStyleUiTheme.DarkText, bold: true, outline: false);

            // 居中三动物合照 + 左右道具彩蛋
            AddPortraitDecor(banner, 1002, new Vector2(-128f, -6f), new Vector2(118f, 118f), -6f);
            AddPortraitDecor(banner, 1005, new Vector2(128f, -6f), new Vector2(118f, 118f), 6f);
            AddPortraitDecor(banner, 1001, new Vector2(0f, -2f), new Vector2(146f, 146f), 0f);
            AddPropDecor(banner, 2504, new Vector2(-246f, -8f), new Vector2(92f, 92f), -12f);
            AddPropDecor(banner, 2503, new Vector2(246f, -8f), new Vector2(92f, 92f), 12f);

            // 选中状态角标
            var check = ArenaUiPrimitives.Rect("BrawlSelectedPill", banner, new Vector2(1, 1), new Vector2(-14f, -12f), new Vector2(138f, 32f), new Vector2(1, 1));
            _brawlCheckBg = check.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StylePillTrack(_brawlCheckBg, LambStyleUiTheme.GoldAccent);
            _brawlCheckBg.raycastTarget = false;
            _brawlCheckText = ArenaUiPrimitives.Label("BrawlCheckTxt", check, Vector2.zero, new Vector2(138f, 32f), 16, "✓ 当前已选");
            LambStyleUiTheme.StyleText(_brawlCheckText, LambStyleUiTheme.DarkText, bold: true, outline: false);

            // 标题与简介
            var title = ArenaUiPrimitives.Label("BrawlTitle", card, new Vector2(24f, -192f), new Vector2(400f, 44f), 32, "恶搞道具大乱斗");
            title.alignment = TextAnchor.MiddleLeft;
            title.color = LambStyleUiTheme.GoldAccent;

            var desc = ArenaUiPrimitives.Label("BrawlDesc", card, new Vector2(24f, -238f), new Vector2(652f, 46f), 19, "5 人圆盘快节奏混战 · 开局 3 选 1 恶搞道具 · 炸飞 / 死咬 / 火箭烟花，零门槛极度解压！");
            desc.alignment = TextAnchor.MiddleLeft;
            desc.color = LambStyleUiTheme.ParchmentCream;

            // 地图快捷切换栏
            var mapLbl = ArenaUiPrimitives.Label("MapPickLbl", card, new Vector2(24f, -296f), new Vector2(108f, 38f), 18, "选择地图：");
            mapLbl.alignment = TextAnchor.MiddleLeft;
            mapLbl.color = LambStyleUiTheme.MutedText;

            _mapClassicBtn = ArenaUiPrimitives.Button("HubMapClassic", card, new Vector2(132f, -294f), new Vector2(168f, 40f), "经典圆盘");
            _mapClassicBtn.GetComponentInChildren<Text>().fontSize = 18;
            _mapClassicBtn.onClick.AddListener(() => SelectMap(1));

            _mapDeskBtn = ArenaUiPrimitives.Button("HubMapDesk", card, new Vector2(314f, -294f), new Vector2(168f, 40f), "魔鬼学习桌");
            _mapDeskBtn.GetComponentInChildren<Text>().fontSize = 18;
            _mapDeskBtn.onClick.AddListener(() => SelectMap(2));
        }

        private void BuildHideAndSeekCard(Transform parent, Vector2 pos)
        {
            const float w = 700f, h = 354f;
            var card = ArenaUiPrimitives.Rect("ModeCard_HideAndSeek", parent, new Vector2(0, 1), pos, new Vector2(w, h), new Vector2(0, 1));
            _hideCard = card.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(_hideCard, LambStyleUiTheme.PanelWarm, true);
            _hideCard.raycastTarget = true;
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = _hideCard;
            var cb = btn.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.08f, 1.05f, 1.0f, 1f); cb.pressedColor = new Color(0.92f, 0.88f, 0.84f, 1f); btn.colors = cb;
            btn.onClick.AddListener(() => SelectMode(EGameModeChoice.HideAndSeek));

            // 上半深靛紫预告横幅
            var banner = ArenaUiPrimitives.Rect("HideBanner", card, new Vector2(0.5f, 1), new Vector2(0, -16f), new Vector2(w - 32f, 168f), new Vector2(0.5f, 1));
            var bImg = banner.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(bImg, new Color(0.15f, 0.13f, 0.24f, 0.98f), false);
            bImg.raycastTarget = false;

            var badge = ArenaUiPrimitives.Rect("HideStatus", banner, new Vector2(0, 1), new Vector2(14f, -12f), new Vector2(166f, 32f), new Vector2(0, 1));
            var badgeImg = badge.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StylePillTrack(badgeImg, LambStyleUiTheme.VioletAccent);
            badgeImg.raycastTarget = false;
            var badgeTxt = ArenaUiPrimitives.Label("HideStatusTxt", badge, Vector2.zero, new Vector2(166f, 32f), 16, "即将上线 · 预告");
            LambStyleUiTheme.StyleText(badgeTxt, LambStyleUiTheme.WarmText, bold: true, outline: true);

            AddPortraitDecor(banner, 1004, new Vector2(-88f, -6f), new Vector2(132f, 132f), -8f);
            AddPortraitDecor(banner, 1003, new Vector2(92f, -8f), new Vector2(120f, 120f), 8f);
            AddPropDecor(banner, 2505, new Vector2(236f, -10f), new Vector2(88f, 88f), 10f);

            var check = ArenaUiPrimitives.Rect("HideSelectedPill", banner, new Vector2(1, 1), new Vector2(-14f, -12f), new Vector2(138f, 32f), new Vector2(1, 1));
            _hideCheckBg = check.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StylePillTrack(_hideCheckBg, LambStyleUiTheme.ButtonBase);
            _hideCheckBg.raycastTarget = false;
            _hideCheckText = ArenaUiPrimitives.Label("HideCheckTxt", check, Vector2.zero, new Vector2(138f, 32f), 16, "点击预览");
            LambStyleUiTheme.StyleText(_hideCheckText, LambStyleUiTheme.WarmText, bold: true, outline: true);

            var title = ArenaUiPrimitives.Label("HideTitle", card, new Vector2(24f, -192f), new Vector2(440f, 44f), 32, "动物躲猫猫  (Hide & Seek)");
            title.alignment = TextAnchor.MiddleLeft;
            title.color = new Color(0.84f, 0.78f, 1f, 1f);

            var desc = ArenaUiPrimitives.Label("HideDesc", card, new Vector2(24f, -238f), new Vector2(652f, 48f), 19, "1 抓 4 欢乐捉迷藏 · 躲藏者伪装成道具藏匿全场，搜捕者靠听声辩位抓人，还能丢烟雾弹溜之大吉！");
            desc.alignment = TextAnchor.MiddleLeft;
            desc.color = LambStyleUiTheme.MutedText;

            var tag = ArenaUiPrimitives.Label("HideSoonTag", card, new Vector2(24f, -296f), new Vector2(640f, 36f), 17, "✦ 玩法工坊筹备中 · 已预留模式入口与匹配槽位，敬请期待！");
            tag.alignment = TextAnchor.MiddleLeft;
            tag.color = LambStyleUiTheme.GoldSoft;
        }

        private void BuildQuickMatchPanel(Transform parent, Vector2 pos)
        {
            const float w = 700f, h = 256f;
            var box = ArenaUiPrimitives.Rect("QuickMatchPanel", parent, new Vector2(0, 1), pos, new Vector2(w, h), new Vector2(0, 1));
            var bg = box.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(bg, LambStyleUiTheme.PanelDeep, true);
            bg.raycastTarget = false;

            var hdr = ArenaUiPrimitives.Label("QMHdr", box, new Vector2(24f, -14f), new Vector2(360f, 36f), 25, "快速匹配  ·  极速开局");
            hdr.alignment = TextAnchor.MiddleLeft;
            hdr.color = LambStyleUiTheme.GoldAccent;

            var sub = ArenaUiPrimitives.Label("QMSub", box, new Vector2(360f, -18f), new Vector2(316f, 28f), 16, "选好出战动物 · 一键自动补满 5 人");
            sub.alignment = TextAnchor.MiddleRight;
            sub.color = LambStyleUiTheme.MutedText;

            // 5 只动物圆形头像快捷选择条
            string[] shortNames = { "大熊猫", "嘴硬柴", "松鼠", "圆头猫", "篮球鸡" };
            for (int i = 0; i < 5; i++)
            {
                int animalId = 1001 + i;
                var slotRt = ArenaUiPrimitives.Rect("QuickPick_" + animalId, box, new Vector2(0, 1), new Vector2(26f + i * 130f, -58f), new Vector2(114f, 102f), new Vector2(0, 1));
                var ringImg = slotRt.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCard(ringImg, LambStyleUiTheme.PanelWarm, false);
                ringImg.raycastTarget = true;
                _heroRingImgs[i] = ringImg;

                var btn = slotRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = ringImg;
                btn.onClick.AddListener(() => SelectAnimal(animalId));

                var pRt = ArenaUiPrimitives.Rect("Portrait", slotRt, new Vector2(0.5f, 1), new Vector2(0, -6f), new Vector2(68f, 68f), new Vector2(0.5f, 1));
                var pImg = pRt.gameObject.AddComponent<Image>();
                pImg.sprite = LambStyleUiTheme.GetAnimalPortrait(animalId);
                pImg.preserveAspect = true; pImg.raycastTarget = false;

                var nameLbl = ArenaUiPrimitives.Label("Name", slotRt, new Vector2(4f, -74f), new Vector2(106f, 24f), 15, shortNames[i]);
                nameLbl.color = LambStyleUiTheme.WarmText;
            }

            _matchBtn = ArenaUiPrimitives.Button("StartQuickMatchBtn", box, new Vector2(26f, -176f), new Vector2(648f, 60f), "开 始 匹 配  (5 人道具大乱斗)");
            LambStyleUiTheme.StyleButton(_matchBtn, LambStyleUiTheme.CrimsonAccent, LambStyleUiTheme.WarmText);
            _matchBtn.GetComponentInChildren<Text>().fontSize = 24;
            _matchBtn.onClick.AddListener(BeginQuickMatch);
        }

        private void BuildPartySquadPanel(Transform parent, Vector2 pos)
        {
            const float w = 700f, h = 256f;
            var box = ArenaUiPrimitives.Rect("PartySquadPanel", parent, new Vector2(0, 1), pos, new Vector2(w, h), new Vector2(0, 1));
            var bg = box.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(bg, LambStyleUiTheme.PanelDeep, true);
            bg.raycastTarget = false;

            var hdr = ArenaUiPrimitives.Label("PartyHdr", box, new Vector2(24f, -14f), new Vector2(320f, 36f), 25, "好友开黑  ·  私人房间");
            hdr.alignment = TextAnchor.MiddleLeft;
            hdr.color = LambStyleUiTheme.GoldAccent;

            // 传输模式切换胶囊（Steam P2P / KCP 局域网）
            var transBtn = ArenaUiPrimitives.Button("HubTransportBtn", box, new Vector2(416f, -14f), new Vector2(260f, 34f), "联机通道：KCP 局域网 ▾");
            LambStyleUiTheme.StyleButton(transBtn, LambStyleUiTheme.PanelWarm, LambStyleUiTheme.GoldSoft);
            _partyTransportLabel = transBtn.GetComponentInChildren<Text>();
            _partyTransportLabel.fontSize = 15;
            transBtn.onClick.AddListener(() =>
            {
                MultiplayerLobbyView.Instance?.Dispatch("transport");
                RefreshTransportText();
            });

            // 创建开黑房间（房主）
            _hostBtn = ArenaUiPrimitives.Button("HubCreatePartyBtn", box, new Vector2(24f, -64f), new Vector2(652f, 56f), "创建开黑房间（当房主 · 支持 Steam 好友邀请）");
            LambStyleUiTheme.StyleButton(_hostBtn, LambStyleUiTheme.GoldAccent, LambStyleUiTheme.DarkText);
            _hostBtn.GetComponentInChildren<Text>().fontSize = 22;
            _hostBtn.onClick.AddListener(CreatePartyRoom);

            // 加入好友房间输入行
            var joinLbl = ArenaUiPrimitives.Label("JoinCodeLbl", box, new Vector2(26f, -134f), new Vector2(640f, 26f), 16, "已有好友房间码 / 局域网 IP？输入后一键上车：");
            joinLbl.alignment = TextAnchor.MiddleLeft;
            joinLbl.color = LambStyleUiTheme.MutedText;

            var fieldRt = ArenaUiPrimitives.Rect("HubRoomCodeField", box, new Vector2(0, 1), new Vector2(24f, -166f), new Vector2(458f, 52f), new Vector2(0, 1));
            var fBg = fieldRt.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCard(fBg, LambStyleUiTheme.TrackBg, false);
            fBg.raycastTarget = true;
            var fTxt = ArenaUiPrimitives.Label("HubRoomCodeText", fieldRt, new Vector2(16f, 0f), new Vector2(426f, 52f), 20, "127.0.0.1");
            fTxt.alignment = TextAnchor.MiddleLeft;
            _roomCodeInput = fieldRt.gameObject.AddComponent<InputField>();
            _roomCodeInput.targetGraphic = fBg;
            _roomCodeInput.textComponent = fTxt;
            _roomCodeInput.text = "127.0.0.1";
            fieldRt.gameObject.AddComponent<ArenaCameraUiFocusOnSelect>();

            _joinBtn = ArenaUiPrimitives.Button("HubJoinPartyBtn", box, new Vector2(496f, -166f), new Vector2(180f, 52f), "加入开黑");
            LambStyleUiTheme.StyleButton(_joinBtn, LambStyleUiTheme.TealAccent, LambStyleUiTheme.DarkText);
            _joinBtn.GetComponentInChildren<Text>().fontSize = 21;
            _joinBtn.onClick.AddListener(JoinPartyRoom);

            var tip = ArenaUiPrimitives.Label("PartyFootTip", box, new Vector2(26f, -224f), new Vector2(650f, 24f), 14, "支持 2~5 位好友同选动物开黑，未满 5 人空位自动由 AI 动物补齐！");
            tip.alignment = TextAnchor.MiddleLeft;
            tip.color = LambStyleUiTheme.MutedText;
        }

        private void BuildMatchmakingOverlay(Transform parent)
        {
            var overlay = ArenaUiPrimitives.Rect("MatchmakingOverlay", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            overlay.anchorMax = Vector2.one; overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            var ovBg = overlay.gameObject.AddComponent<Image>();
            ovBg.color = new Color(0.055f, 0.042f, 0.038f, 0.94f);
            ovBg.raycastTarget = true;
            _matchOverlay = overlay.gameObject;

            var dialog = ArenaUiPrimitives.Rect("MatchDialog", overlay, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 450f), new Vector2(0.5f, 0.5f));
            var dImg = dialog.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleGoldCard(dImg, LambStyleUiTheme.PanelCharcoal, true);

            // 动态金色脉冲圆环
            var spinRt = ArenaUiPrimitives.Rect("MatchSpinner", dialog, new Vector2(0.5f, 1), new Vector2(0, -32f), new Vector2(54f, 54f), new Vector2(0.5f, 1));
            var spinImg = spinRt.gameObject.AddComponent<Image>();
            LambStyleUiTheme.StyleCircleBadge(spinImg, LambStyleUiTheme.GoldAccent, true);
            spinImg.raycastTarget = false;
            var star = ArenaUiPrimitives.Label("SpinStar", spinRt, Vector2.zero, new Vector2(54f, 54f), 26, "✦");
            LambStyleUiTheme.StyleText(star, LambStyleUiTheme.DarkText, bold: true, outline: false);
            _spinnerRing = spinRt;

            _matchTitle = ArenaUiPrimitives.Label("MatchTitle", dialog, new Vector2(30f, -94f), new Vector2(820f, 46f), 32, "正在匹配 · 恶搞道具大乱斗");
            _matchTitle.color = LambStyleUiTheme.GoldAccent;

            _matchTimerText = ArenaUiPrimitives.Label("MatchTimer", dialog, new Vector2(30f, -142f), new Vector2(820f, 32f), 20, "已等待 00:00  ·  寻找动物对手 (1 / 5)");
            _matchTimerText.color = LambStyleUiTheme.ParchmentCream;

            LambStyleUiTheme.AddDiamondDivider(dialog, new Vector2(140f, -182f), 600f);

            // 5 个圆形匹配席位
            for (int i = 0; i < 5; i++)
            {
                var slot = ArenaUiPrimitives.Rect("QueueSlot_" + i, dialog, new Vector2(0, 1), new Vector2(84f + i * 148f, -206f), new Vector2(120f, 134f), new Vector2(0, 1));
                var sBg = slot.gameObject.AddComponent<Image>();
                LambStyleUiTheme.StyleCard(sBg, LambStyleUiTheme.PanelDeep, false);
                sBg.raycastTarget = false;
                _queueSlotBgs[i] = sBg;

                var pRt = ArenaUiPrimitives.Rect("QueuePortrait", slot, new Vector2(0.5f, 1), new Vector2(0, -10f), new Vector2(86f, 86f), new Vector2(0.5f, 1));
                var pImg = pRt.gameObject.AddComponent<Image>();
                pImg.preserveAspect = true; pImg.raycastTarget = false;
                _queuePortraits[i] = pImg;

                _queueLabels[i] = ArenaUiPrimitives.Label("QueueLbl", slot, new Vector2(4f, -100f), new Vector2(112f, 28f), 16, "寻找中…");
                _queueLabels[i].color = LambStyleUiTheme.MutedText;
            }

            _matchSub = ArenaUiPrimitives.Label("MatchSub", dialog, new Vector2(30f, -348f), new Vector2(820f, 28f), 16, "匹配满 5 位立即开战 · 随时可取消");
            _matchSub.color = LambStyleUiTheme.MutedText;

            var cancelBtn = ArenaUiPrimitives.Button("CancelMatchBtn", dialog, new Vector2(320f, -382f), new Vector2(240f, 48f), "取 消 匹 配");
            LambStyleUiTheme.StyleButton(cancelBtn, LambStyleUiTheme.CrimsonAccent, LambStyleUiTheme.WarmText);
            cancelBtn.GetComponentInChildren<Text>().fontSize = 20;
            cancelBtn.onClick.AddListener(CancelQuickMatch);

            _matchOverlay.SetActive(false);
        }

        private static void AddPortraitDecor(Transform parent, int animalId, Vector2 pos, Vector2 size, float rotZ)
        {
            var rt = ArenaUiPrimitives.Rect("DecorAnimal_" + animalId, parent, new Vector2(0.5f, 0.5f), pos, size, new Vector2(0.5f, 0.5f));
            rt.localRotation = Quaternion.Euler(0, 0, rotZ);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = LambStyleUiTheme.GetAnimalPortrait(animalId);
            img.preserveAspect = true; img.raycastTarget = false;
            img.enabled = img.sprite != null;
        }

        private static void AddPropDecor(Transform parent, int itemId, Vector2 pos, Vector2 size, float rotZ)
        {
            var catalog = Resources.Load<ArenaAnimals.Presentation.PaperItemVisualCatalog>("PaperItemVisualCatalog");
            var tex = catalog ? catalog.Find(itemId)?.Texture : null;
            if (!tex) return;
            var rt = ArenaUiPrimitives.Rect("DecorProp_" + itemId, parent, new Vector2(0.5f, 0.5f), pos, size, new Vector2(0.5f, 0.5f));
            rt.localRotation = Quaternion.Euler(0, 0, rotZ);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
        }

        public void Open()
        {
            if (!_root) return;
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            if (local && local.AnimalConfigId >= 1001 && local.AnimalConfigId <= 1005) _selectedAnimal = local.AnimalConfigId;
            if (ArenaMapManager.Instance) _selectedMap = ArenaMapManager.Instance.CurrentMapId == 1 ? 2 : 1;
            _matching = false; _matchFoundAt = -1f;
            if (_matchOverlay) _matchOverlay.SetActive(false);
            RefreshSelectionVisuals();
            RefreshTransportText();
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
        }

        public void Close()
        {
            CancelQuickMatch();
            if (_root) _root.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        private void SelectMode(EGameModeChoice mode)
        {
            _selectedMode = mode;
            RefreshSelectionVisuals();
        }

        private void SelectMap(int mapId)
        {
            _selectedMap = mapId == 2 ? 2 : 1;
            _selectedMode = EGameModeChoice.ItemBrawl;
            RefreshSelectionVisuals();
        }

        private void SelectAnimal(int animalId)
        {
            _selectedAnimal = Mathf.Clamp(animalId, 1001, 1005);
            RefreshSelectionVisuals();
        }

        private void RefreshSelectionVisuals()
        {
            bool brawl = _selectedMode == EGameModeChoice.ItemBrawl;
            if (_brawlCard) _brawlCard.color = brawl ? new Color(0.28f, 0.21f, 0.16f, 1f) : LambStyleUiTheme.PanelWarm;
            if (_hideCard) _hideCard.color = !brawl ? new Color(0.22f, 0.19f, 0.30f, 1f) : LambStyleUiTheme.PanelWarm;
            if (_brawlCheckBg) _brawlCheckBg.color = brawl ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.ButtonBase;
            if (_brawlCheckText) { _brawlCheckText.text = brawl ? "✓ 当前已选" : "点击选择"; _brawlCheckText.color = brawl ? LambStyleUiTheme.DarkText : LambStyleUiTheme.WarmText; }
            if (_hideCheckBg) _hideCheckBg.color = !brawl ? LambStyleUiTheme.VioletAccent : LambStyleUiTheme.ButtonBase;
            if (_hideCheckText) { _hideCheckText.text = !brawl ? "✦ 预告预览中" : "点击预览"; _hideCheckText.color = LambStyleUiTheme.WarmText; }

            if (_mapClassicBtn) LambStyleUiTheme.StyleButton(_mapClassicBtn, _selectedMap == 1 ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.ButtonBase, _selectedMap == 1 ? LambStyleUiTheme.DarkText : LambStyleUiTheme.WarmText);
            if (_mapDeskBtn) LambStyleUiTheme.StyleButton(_mapDeskBtn, _selectedMap == 2 ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.ButtonBase, _selectedMap == 2 ? LambStyleUiTheme.DarkText : LambStyleUiTheme.WarmText);

            for (int i = 0; i < 5; i++)
            {
                if (!_heroRingImgs[i]) continue;
                bool picked = (1001 + i) == _selectedAnimal;
                _heroRingImgs[i].color = picked ? LambStyleUiTheme.SlotLocal : LambStyleUiTheme.PanelWarm;
            }

            if (_matchBtn)
            {
                _matchBtn.interactable = brawl;
                var lbl = _matchBtn.GetComponentInChildren<Text>();
                if (lbl) lbl.text = brawl ? (_selectedMap == 2 ? "开 始 匹 配  (道具乱斗 · 魔鬼学习桌)" : "开 始 匹 配  (道具乱斗 · 经典圆盘)") : "动物躲猫猫制作中 · 请先切回【恶搞道具大乱斗】";
            }
            if (_hostBtn)
            {
#if ENABLE_MIRROR
                _hostBtn.interactable = brawl;
#else
                _hostBtn.interactable = false;
#endif
            }
            if (_joinBtn)
            {
#if ENABLE_MIRROR
                _joinBtn.interactable = true;
#else
                _joinBtn.interactable = false;
#endif
            }
            if (_stepHint)
                _stepHint.text = brawl
                    ? "当前模式：【恶搞道具大乱斗】  ·  下方可直接极速匹配，或创建/加入好友开黑房"
                    : "当前预览：【动物躲猫猫】即将上线  ·  切回左侧【恶搞道具大乱斗】即可立刻开战！";
        }

        private void RefreshTransportText()
        {
            if (!_partyTransportLabel) return;
            _partyTransportLabel.text = _steam != null && _steam.PreferSteam
                ? (_steam.SteamAvailable ? "通道：Steam 好友 P2P ▾" : "通道：KCP (Steam未就绪) ▾")
                : "通道：KCP 本机 / 局域网 ▾";
        }

        private void BeginQuickMatch()
        {
            if (_selectedMode != EGameModeChoice.ItemBrawl) return;
            _matching = true;
            _matchElapsed = 0f;
            _matchedCount = 1;
            _matchFoundAt = -1f;

            // 构建 5 位全明星队列（第 1 位为自己，其余 4 位为另外 4 只动物）
            _queueAnimals[0] = _selectedAnimal;
            int idx = 1;
            for (int id = 1001; id <= 1005; id++)
                if (id != _selectedAnimal && idx < 5) _queueAnimals[idx++] = id;

            for (int i = 0; i < 5; i++)
            {
                bool ready = i == 0;
                _queueSlotBgs[i].color = ready ? LambStyleUiTheme.SlotLocal : LambStyleUiTheme.PanelDeep;
                _queuePortraits[i].sprite = LambStyleUiTheme.GetAnimalPortrait(_queueAnimals[i]);
                _queuePortraits[i].enabled = ready && _queuePortraits[i].sprite != null;
                _queueLabels[i].text = ready ? "已就绪 · 你" : "寻找中…";
                _queueLabels[i].color = ready ? LambStyleUiTheme.GoldAccent : LambStyleUiTheme.MutedText;
            }
            _matchTitle.text = "正在匹配 · 恶搞道具大乱斗";
            _matchSub.text = "目标地图：" + (_selectedMap == 2 ? "魔鬼学习桌" : "经典圆盘") + "  ·  随时可点击取消";
            _matchOverlay.SetActive(true);
        }

        private void CancelQuickMatch()
        {
            _matching = false;
            _matchFoundAt = -1f;
            if (_matchOverlay) _matchOverlay.SetActive(false);
        }

        private void CreatePartyRoom()
        {
            if (_selectedMode != EGameModeChoice.ItemBrawl) return;
            Close();
            if (MultiplayerLobbyView.Instance)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");
                MultiplayerLobbyView.Instance.SendPick(_selectedAnimal);
                MultiplayerLobbyView.Instance.SendMap(_selectedMap);
            }
        }

        private void JoinPartyRoom()
        {
            string addr = _roomCodeInput && !string.IsNullOrWhiteSpace(_roomCodeInput.text) ? _roomCodeInput.text.Trim() : "127.0.0.1";
            Close();
            if (MultiplayerLobbyView.Instance) MultiplayerLobbyView.Instance.JoinRoomWithAddress(addr);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_matching) CancelQuickMatch();
                else Close();
                return;
            }
            if (!_matching) return;

            _matchElapsed += Time.unscaledDeltaTime;
            if (_spinnerRing) _spinnerRing.localRotation = Quaternion.Euler(0, 0, -_matchElapsed * 150f);

            int targetSlots = Mathf.Clamp(1 + Mathf.FloorToInt(_matchElapsed / 0.45f), 1, 5);
            while (_matchedCount < targetSlots)
            {
                int slot = _matchedCount++;
                _queueSlotBgs[slot].color = LambStyleUiTheme.SlotHuman;
                _queuePortraits[slot].enabled = _queuePortraits[slot].sprite != null;
                _queueLabels[slot].text = "已加入 ✓";
                _queueLabels[slot].color = LambStyleUiTheme.MintAccent;
            }

            int sec = Mathf.FloorToInt(_matchElapsed);
            if (_matchedCount < 5)
            {
                _matchTimerText.text = string.Format("已等待 00:{0:00}  ·  已找到玩家 ({1} / 5)", sec, _matchedCount);
            }
            else if (_matchFoundAt < 0f)
            {
                _matchFoundAt = _matchElapsed;
                _matchTitle.text = "✦ 匹配成功！全员就绪 ✦";
                _matchTimerText.text = "5 / 5 动物集结完毕 · 即将进入恶搞道具赛！";
                _matchSub.text = "祝你好运 · 按 Q 甩出恶搞道具，左键攻击，右键扔东西！";
            }
            else if (_matchElapsed - _matchFoundAt >= 0.65f)
            {
                int mapIndex = _selectedMap == 2 ? 1 : 0;
                int pickedAnimal = _selectedAnimal;
                Close();
                if (GameEntry.Instance)
                {
                    GameEntry.Instance.NetworkSession?.LeaveNetworkLobby();
                    GameEntry.Instance.Replicator?.ClearAll();
                    GameEntry.Instance.NetService?.StartSoloHost();
                    if (ArenaMapManager.Instance) ArenaMapManager.Instance.SelectMap(mapIndex, false);
                    ArenaWorld.Instance?.StartRound(pickedAnimal, 4);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
