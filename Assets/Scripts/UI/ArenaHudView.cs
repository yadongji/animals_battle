using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.UI
{
    // Rendering and input forwarding only. Lua formats the HUD and chooses game actions.
    public sealed class ArenaHudView : MonoBehaviour
    {
        private static Font _font;
        private static Sprite _solid;
        public static Font SharedFont => _font ? _font : _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 28);
        private UIReferenceCollector _references;
        private Text _title, _hpText, _score, _state, _resultText;
        private Image _health, _healthTrail, _gauge, _portrait;
        private int _portraitAnimalId;
        private RectTransform _topPanel;
        private Vector2 _topPanelBasePos;
        private float _lastHpRatio = 1f, _trailRatio = 1f, _hurtFlashTimer, _trailHoldTimer;
        private readonly Image[] _stamina = new Image[3];
        private GameObject _result;
        private bool _podiumLayout;
        private float _autoDisbandRemaining = -1f;
        private int _lastDisbandSec = -1;
        private GameObject _combatControls,_spectatorStrip;
        private Text _spectatorTitle,_spectatorKeys;
        public bool SpectatorVisible=>_spectatorStrip&&_spectatorStrip.activeSelf;
        public string SpectatorTitle=>_spectatorTitle?_spectatorTitle.text:"";
        private Text _equipped,_standings,_continueLabel;
        private static readonly Color Ink = LambStyleUiTheme.WarmText, Muted = LambStyleUiTheme.MutedText, Accent = LambStyleUiTheme.MintAccent;
        public void Initialize()
        {
            _references = gameObject.AddComponent<UIReferenceCollector>();
            var root = UIManager.Instance.GetLayerRoot(EUILayer.HUD);
            var top = Rect("左上状态", root, new Vector2(0, 1), new Vector2(24, -20), new Vector2(496, 178), new Vector2(0, 1));
            LambStyleUiTheme.StyleCard(top.gameObject.AddComponent<Image>(), new Color(LambStyleUiTheme.PanelCharcoal.r, LambStyleUiTheme.PanelCharcoal.g, LambStyleUiTheme.PanelCharcoal.b, 0.92f), true);
            _topPanel = top; _topPanelBasePos = top.anchoredPosition;
            var pFrame = Panel("头像底框", top, new Vector2(14, -18), new Vector2(96, 142), LambStyleUiTheme.PanelWarm);
            LambStyleUiTheme.StyleCard(pFrame.GetComponent<Image>(), LambStyleUiTheme.PanelWarm, false);
            var pRt = Rect("角色立绘", pFrame, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 130), new Vector2(0.5f, 0.5f));
            _portrait = pRt.gameObject.AddComponent<Image>(); _portrait.preserveAspect = true; _portrait.raycastTarget = false;
            _portrait.sprite = LambStyleUiTheme.GetAnimalPortrait(1001); _portrait.enabled = _portrait.sprite != null;
            Label("Title", top, "黑帮大熊猫", new Vector2(122, -8), new Vector2(334, 34), 24, LambStyleUiTheme.GoldAccent);
            Label("HPText", top, "140 / 140", new Vector2(122, -45), new Vector2(300, 24), 17, Muted);
            var track = Panel("生命底色", top, new Vector2(122, -74), new Vector2(330, 20), LambStyleUiTheme.TrackBg);
            LambStyleUiTheme.StylePillTrack(track.GetComponent<Image>(), LambStyleUiTheme.TrackBg);
            _healthTrail = Fill("生命扣血白条", track, LambStyleUiTheme.ParchmentCream);
            _health = Fill("生命", track, Accent);
            for (int i = 0; i < 3; i++)
            {
                var bean = Panel("体力豆" + i, top, new Vector2(122 + i * 48, -104), new Vector2(40, 17), LambStyleUiTheme.TrackBg);
                LambStyleUiTheme.StylePillTrack(bean.GetComponent<Image>(), LambStyleUiTheme.TrackBg);
                _stamina[i] = Fill("体力", bean, LambStyleUiTheme.GoldAccent);
            }
            Label("体力说明", top, "体力", new Vector2(274, -100), new Vector2(100, 24), 16, Muted);
            var gaugeTrack = Panel("困意底色", top, new Vector2(122, -138), new Vector2(130, 12), LambStyleUiTheme.TrackBg);
            LambStyleUiTheme.StylePillTrack(gaugeTrack.GetComponent<Image>(), LambStyleUiTheme.TrackBg);
            _gauge = Fill("困意", gaugeTrack, new Color(.74f, .52f, .98f));
            Label("困意说明", top, "困意 / 熊猫专属", new Vector2(260, -132), new Vector2(226, 26), 13, Muted);
            var brand = Rect("游戏标题", root, new Vector2(.5f, 1), new Vector2(0, -23), new Vector2(430, 85), new Vector2(.5f, 1));
            Label("Brand", brand, "大 乱 斗", new Vector2(0, 0), new Vector2(430, 48), 36, Ink, TextAnchor.MiddleCenter);
            Label("Phase", brand, "三轮积分吃鸡  /  三选一逐轮强化", new Vector2(0, -52), new Vector2(430, 25), 15, Muted, TextAnchor.MiddleCenter);
            var right = Rect("右上战况", root, Vector2.one, new Vector2(-28, -24), new Vector2(400, 130), Vector2.one);
            Label("Score", right, "存活 5 / 5", new Vector2(-264, 6), new Vector2(360, 74), 20, Ink, TextAnchor.MiddleRight);
            Button("重新开始", right, "再来一局  R", new Vector2(210, -76), new Vector2(190, 42), "restart");
            var bottom = Rect("底部操作", root, new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(1500, 140), new Vector2(.5f, 0));
            _combatControls=bottom.gameObject;
            Label("State", bottom, "自由行动", Vector2.zero, new Vector2(1500, 32), 21, Accent, TextAnchor.MiddleCenter);
            Label("Controls", bottom, "WASD 移动 · 左键 攻击/吃食物 · E 拾取/抓人/交互 · 右键 蓄力投掷 · 空格 专属技/格挡 · T 表情", new Vector2(0, -43), new Vector2(1500, 30), 18, Ink, TextAnchor.MiddleCenter);
            Label("Hint", bottom, "打晕 → 抓起后 1 秒内扔出 → 砸墙 / 砸人    ·    体力耗空会喘气，停手 0.8 秒开始恢复", new Vector2(0, -79), new Vector2(1500, 25), 15, Muted, TextAnchor.MiddleCenter);
            Label("CameraHint", bottom, "默认鼠标移动旋转视角 · 镜头前向投掷    F1 固定跟随 / 鼠标瞄准    F2 自由视角    Esc 解锁 · 点击场地重新锁定", new Vector2(0, -108), new Vector2(1500, 25), 15, Muted, TextAnchor.MiddleCenter);
            var spectator=Rect("SpectatorStrip",root,new Vector2(.5f,0),new Vector2(0,32),new Vector2(1320,100),new Vector2(.5f,0));
            var spectatorBg=spectator.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(spectatorBg,LambStyleUiTheme.PanelCharcoal,true);spectatorBg.raycastTarget=false;
            Panel("观战金线",spectator,new Vector2(10,-4),new Vector2(1300,4),LambStyleUiTheme.GoldAccent);
            Label("SpectatorTitle",spectator,"",new Vector2(20,-14),new Vector2(1280,36),24,new Color(1,.87f,.45f),TextAnchor.MiddleCenter);
            Label("SpectatorKeys",spectator,"",new Vector2(20,-56),new Vector2(1280,30),17,Ink,TextAnchor.MiddleCenter);
            _spectatorTitle=_references.Get<Text>("SpectatorTitle");_spectatorKeys=_references.Get<Text>("SpectatorKeys");_spectatorStrip=spectator.gameObject;_spectatorStrip.SetActive(false);
            var choose = Rect("试玩切换", root, new Vector2(0, .5f), new Vector2(26, 5), new Vector2(175, 370), new Vector2(0, .5f));
            Label("试试另一种体重", choose, "切换并重开", Vector2.zero, new Vector2(175, 28), 16, Muted);
            Button("PandaButton", choose, "黑帮大熊猫", new Vector2(0, -43), new Vector2(150, 43), "panda");
            Button("RatButton", choose, "冰河松鼠", new Vector2(0, -97), new Vector2(150, 43), "rat");
            Button("BeetleButton",choose,"嘴硬柴柴",new Vector2(0,-151),new Vector2(150,43),"beetle");
            Button("CatButton",choose,"圆头耄耋",new Vector2(0,-205),new Vector2(150,43),"cat");
            Button("GullButton",choose,"篮球鸡哥",new Vector2(0,-259),new Vector2(150,43),"gull");
            Button("BrawlButton", choose, "切换 2 / 5 人", new Vector2(0, -313), new Vector2(150, 43), "brawl");
            var equipped=Rect("当前搭配",root,Vector2.zero,new Vector2(28,30),new Vector2(360,125),Vector2.zero);
            Label("Equipped",equipped,"",Vector2.zero,new Vector2(360,125),20,Accent);
            _equipped=_references.Get<Text>("Equipped");
            var result = Rect("结算", UIManager.Instance.GetLayerRoot(EUILayer.Window), new Vector2(.5f, .5f), Vector2.zero, new Vector2(740, 460), new Vector2(.5f, .5f));
            var bg = result.gameObject.AddComponent<Image>(); LambStyleUiTheme.StyleCard(bg, LambStyleUiTheme.PanelCharcoal, true); bg.raycastTarget = false;
            Label("ResultText", result, "你赢了！", new Vector2(30, -25), new Vector2(680, 60), 31, LambStyleUiTheme.GoldAccent, TextAnchor.MiddleCenter);
            Label("Standings",result,"",new Vector2(70,-100),new Vector2(600,240),24,Ink,TextAnchor.MiddleCenter);
            _standings=_references.Get<Text>("Standings");
            Button("ReplayButton", result, "下一轮", new Vector2(260, -370), new Vector2(220, 58), "continue");
            LambStyleUiTheme.StyleButton(_references.Get<Button>("ReplayButton"), LambStyleUiTheme.CrimsonAccent, LambStyleUiTheme.WarmText);
            _continueLabel=_references.Get<Text>("ReplayButtonLabel");result.gameObject.AddComponent<ArenaCameraUiFocus>();
            _result = result.gameObject; _result.SetActive(false);
            _title = _references.Get<Text>("Title"); _hpText = _references.Get<Text>("HPText");
            _score = _references.Get<Text>("Score"); _state = _references.Get<Text>("State"); _resultText = _references.Get<Text>("ResultText");
            if (!EventSystem.current)
            {
                var system = new GameObject("UI EventSystem"); system.transform.SetParent(transform);
                system.AddComponent<EventSystem>(); system.AddComponent<InputSystemUIInputModule>();
            }
            EventBus.Instance.Subscribe<HudSnapshot>(OnHud);
            if(ArenaAnimals.Config.ItemBattleRules.Enabled){ActivePropHudView.Create();gameObject.AddComponent<ActivePropHudSource>();_references.Get<Text>("Phase").text="恶搞道具赛 · 每轮 3 选 1";_references.Get<Text>("Controls").text="WASD 移动 · 左键 攻击 · 右键 扔东西 · Q 恶搞道具 · E 拾取/吃板栗 · 空格 专属技";_references.Get<Text>("Hint").text="Q 键释放恶搞道具（次数有限）· 左键攻击 · 右键扔东西 · TNT 和捕鼠夹也会伤到自己";}
            EventBus.Instance.Subscribe<SpectatorSnapshot>(OnSpectator);_references.Get<Text>("Controls").gameObject.SetActive(false);_references.Get<Text>("Hint").gameObject.SetActive(false);_references.Get<Text>("CameraHint").gameObject.SetActive(false);
        }
        private void OnSpectator(SpectatorSnapshot snapshot)=>XLuaManager.Instance?.PresentSpectator(this,snapshot);
        public void SetSpectatorHud(bool visible,string title,string keys)
        {_spectatorStrip.SetActive(visible);_combatControls.SetActive(!visible&&!_podiumLayout);_spectatorTitle.text=title;_spectatorKeys.text=keys;}
        private void OnHud(HudSnapshot snapshot)
        {
            ApplySummaryLayout(snapshot.Phase==(int)ArenaAnimals.Combat.EMatchPhase.MatchSummary);_combatControls.SetActive(!_podiumLayout&&!SpectatorVisible);
            XLuaManager.Instance?.PresentHud(this,snapshot);
        }
        private void ApplySummaryLayout(bool podium)
        {
            if(_podiumLayout==podium||!_result)return;_podiumLayout=podium;
            if(podium&&ArenaAnimals.GameMode.ArenaWorld.IsHumanPlaySession){_autoDisbandRemaining=8f;_lastDisbandSec=-1;}
            else{_autoDisbandRemaining=-1f;_lastDisbandSec=-1;}
            var rect=(RectTransform)_result.transform;
            rect.anchorMin=rect.anchorMax=podium?new Vector2(1,0):new Vector2(.5f,.5f);rect.pivot=podium?new Vector2(1,0):new Vector2(.5f,.5f);rect.anchoredPosition=podium?new Vector2(-25,25):Vector2.zero;rect.sizeDelta=podium?new Vector2(420,285):new Vector2(740,460);_result.GetComponent<Image>().color=new Color(LambStyleUiTheme.PanelCharcoal.r,LambStyleUiTheme.PanelCharcoal.g,LambStyleUiTheme.PanelCharcoal.b,podium?.86f:.97f);
            _resultText.rectTransform.anchoredPosition=new Vector2(15,-15);_resultText.rectTransform.sizeDelta=podium?new Vector2(390,40):new Vector2(710,60);_resultText.fontSize=podium?23:31;
            _standings.rectTransform.anchoredPosition=podium?new Vector2(20,-58):new Vector2(70,-100);_standings.rectTransform.sizeDelta=podium?new Vector2(380,145):new Vector2(600,240);_standings.fontSize=podium?17:24;
            var button=_references.Get<Button>("ReplayButton").GetComponent<RectTransform>();button.anchoredPosition=podium?new Vector2(105,-220):new Vector2(260,-370);
        }
        public void RequestStart(int animalId, int opponents) => EventBus.Instance.Publish(new ArenaControlRequest { AnimalId = animalId, OpponentCount = opponents });
        public void RequestContinue()=>EventBus.Instance.Publish(new ArenaControlRequest{NextRound=true});
        public void SetAnimalGaugeCaption(string caption)=>_references.Get<Text>("困意说明").text=caption;
        public void SetProgressionHud(string cards,string standings,string continueCaption)
        {
            _equipped.text=cards;_standings.text=standings;
            if(_podiumLayout&&_autoDisbandRemaining>0f)
            {
                int sec=Mathf.Max(1,Mathf.CeilToInt(_autoDisbandRemaining));
                _continueLabel.text="解散房间 · 返回大厅 ("+sec+"s)";
                _lastDisbandSec=sec;
            }
            else _continueLabel.text=continueCaption;
        }
        public void SetHud(string title, float hp, float maxHp, float stamina, float gauge, string score, string state, string result, bool ended)
        {
            float ratio = maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0f;
            if (ratio < _lastHpRatio - 0.005f)
            {
                _trailRatio = Mathf.Max(_trailRatio, _lastHpRatio);
                _trailHoldTimer = 0.16f;
                _hurtFlashTimer = 0.26f;
            }
            else if (ratio > _lastHpRatio + 0.05f)
            {
                _trailRatio = Mathf.Max(_trailRatio, ratio);
            }
            _lastHpRatio = ratio;
            var localActor = ArenaAnimals.GameMode.ArenaWorld.Instance ? ArenaAnimals.GameMode.ArenaWorld.Instance.LocalPlayer : null;
            if (localActor && _portrait && _portraitAnimalId != localActor.AnimalConfigId)
            {
                _portraitAnimalId = localActor.AnimalConfigId;
                _portrait.sprite = LambStyleUiTheme.GetAnimalPortrait(_portraitAnimalId);
                _portrait.enabled = _portrait.sprite != null;
            }
            _title.text = title; _hpText.text = $"生命  {Mathf.CeilToInt(hp)} / {maxHp:0}";
            _health.fillAmount = ratio; _gauge.fillAmount = gauge / 100f;
            for (int i = 0; i < 3; i++) _stamina[i].fillAmount = Mathf.Clamp01(stamina - i);
            _score.text = score; _state.text = state; _resultText.text = result; _result.SetActive(ended);
        }
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hurtFlashTimer > 0f)
            {
                _hurtFlashTimer = Mathf.Max(0f, _hurtFlashTimer - dt);
                float t = _hurtFlashTimer / 0.26f;
                if (_health) _health.color = Color.Lerp(Accent, new Color(1f, 0.2f, 0.2f), t);
                if (_hpText) _hpText.color = Color.Lerp(Muted, new Color(1f, 0.36f, 0.32f), t);
                if (_topPanel)
                {
                    float shake = Mathf.Sin(Time.unscaledTime * 75f) * 7f * t;
                    _topPanel.anchoredPosition = _topPanelBasePos + new Vector2(shake, 0f);
                }
            }
            else
            {
                if (_health) _health.color = _lastHpRatio <= 0.30f ? new Color(1f, 0.32f, 0.28f) : Accent;
                if (_hpText) _hpText.color = _lastHpRatio <= 0.30f ? new Color(1f, 0.45f, 0.4f) : Muted;
                if (_topPanel) _topPanel.anchoredPosition = _topPanelBasePos;
            }
            if (_healthTrail)
            {
                if (_trailHoldTimer > 0f) _trailHoldTimer = Mathf.Max(0f, _trailHoldTimer - dt);
                else _trailRatio = Mathf.Lerp(_trailRatio, _lastHpRatio, 1f - Mathf.Exp(-9f * dt));
                _healthTrail.fillAmount = Mathf.Max(_lastHpRatio, _trailRatio);
            }
            if (_podiumLayout && _autoDisbandRemaining > 0f && ArenaAnimals.GameMode.ArenaWorld.IsHumanPlaySession)
            {
                _autoDisbandRemaining -= dt;
                int sec = Mathf.Max(0, Mathf.CeilToInt(_autoDisbandRemaining));
                if (sec != _lastDisbandSec && _continueLabel)
                {
                    _lastDisbandSec = sec;
                    _continueLabel.text = sec > 0 ? ("解散房间 · 返回大厅 (" + sec + "s)") : "正在返回大厅…";
                }
                if (_autoDisbandRemaining <= 0f)
                {
                    _autoDisbandRemaining = -1f;
                    GameEntry.Instance?.DisbandMatchAndReturnToHub();
                }
            }
        }
        private RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = position;
            return rt;
        }
        private RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rt = Rect(name, parent, new Vector2(0, 1), position, size, new Vector2(0, 1));
            var image = rt.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return rt;
        }
        private Image Fill(string name, RectTransform parent, Color color)
        {
            float pad = parent.sizeDelta.y >= 11f ? 3f : 2f;
            var rt = Rect(name, parent, new Vector2(0, 1), new Vector2(pad, -pad), new Vector2(Mathf.Max(4f, parent.sizeDelta.x - pad * 2f), Mathf.Max(3f, parent.sizeDelta.y - pad * 2f)), new Vector2(0, 1));
            var image = rt.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            if (!_solid)
            {
                var texture = Texture2D.whiteTexture;
                _solid = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            }
            image.sprite = _solid;
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; return image;
        }
        private void Label(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect(name, parent, new Vector2(0, 1), position, size, new Vector2(0, 1));
            var text = rt.gameObject.AddComponent<Text>(); text.font = SharedFont; text.fontSize = fontSize;
            text.text = value; text.alignment = align; text.raycastTarget = false;
            LambStyleUiTheme.StyleText(text, color, bold: true, outline: true);
            _references.Register(name, text);
        }
        private void Button(string name, Transform parent, string caption, Vector2 position, Vector2 size, string action)
        {
            var rect = Panel(name, parent, position, size, LambStyleUiTheme.ButtonBase);
            var image = rect.GetComponent<Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            Label(name + "Label", rect, caption, Vector2.zero, size, 18, Ink, TextAnchor.MiddleCenter);
            LambStyleUiTheme.StyleButton(button, action == "restart" ? LambStyleUiTheme.CrimsonAccent : LambStyleUiTheme.ButtonBase, Ink);
            button.onClick.AddListener(() =>
            {
                if (action == "continue" && ArenaAnimals.GameMode.ArenaWorld.IsHumanPlaySession &&
                    GameEntry.Instance && GameEntry.Instance.Match &&
                    GameEntry.Instance.Match.CurrentPhase == ArenaAnimals.Combat.EMatchPhase.MatchSummary)
                {
                    _autoDisbandRemaining = -1f;
                    GameEntry.Instance.DisbandMatchAndReturnToHub();
                    return;
                }
                XLuaManager.Instance?.UiAction(this, action);
            });
            _references.Register(name, button);
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);EventBus.Instance.Unsubscribe<SpectatorSnapshot>(OnSpectator);}
    }
}
