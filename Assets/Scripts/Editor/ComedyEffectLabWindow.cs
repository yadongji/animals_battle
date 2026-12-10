#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Editor
{
    public sealed class ComedyEffectLabWindow : EditorWindow
    {
        private const string AutoEnterKey = "ArenaAnimals_AutoEnterLab";
        private ComedyVfxCatalog _catalog;
        private EComedyVfxSlot _slot;
        private int _candidate;
        private int _selectedTab;
        private bool _showAdvanced;
        private AnimalSkinProfile _skin;
        private Vector2 _scroll;
        private bool _wasReady, _wasActive;
        private ArenaAudioMixProfile _audioProfile;
        private bool _audioFoldout = true;
        private double _nextAudioRepaint;

        private static readonly string[] AnimalTabs = { "黑帮大熊猫", "嘴硬柴柴", "冰河松鼠", "圆头耄耋", "篮球鸡哥" };
        private static readonly string[] MusicLabels = { "日常", "残局", "摸鱼岁月静好", "Boss逼近", "狂欢", "领奖台" };

        private static readonly (string label, string key)[] CommonActions =
        {
            ("恢复待机", "normal"),
            ("走路步态", "gait"),
            ("平A 攻击", "attack"),
            ("投掷道具", "throw"),
            ("空格专属技", "space"),
            ("折凳拍倒", "chair-slam"),
            ("受击爆眼", "pop-eyeballs"),
            ("头顶插榴莲", "durian-head"),
            ("吃食物消化", "digest"),
        };

        private static readonly (string label, string key)[] PropActions =
        {
            ("坐碰碰车", "bumper-car"),
            ("滚雪球", "snowball"),
            ("踩强力胶", "prop-glue"),
            ("被电击炸毛", "prop-taser"),
            ("中冲天火箭", "prop-rocket"),
            ("扔烟雾弹", "prop-smoke"),
            ("扔 TNT 爆炸", "prop-tnt"),
            ("被拍扁饼干", "flat"),
            ("戴皇冠帽", "wardrobe-crown"),
        };

        private static readonly (string label, string key)[][] ExclusiveActions =
        {
            // 1001 黑帮大熊猫
            new[]
            {
                ("3D 肉球翻滚", "panda-roll"),
                ("拍碎老板三件套", "boss-break"),
                ("重置老板三件套", "boss-reset"),
                ("睡觉鼻涕泡", "sleep"),
                ("表情 · 挥凳坏笑", "panda-face-smug"),
                ("表情 · 熏晕凹脸", "panda-face-stink"),
            },
            // 1002 嘴硬柴柴
            new[]
            {
                ("魔王前扑冲刺", "shiba-pounce"),
                ("死咬不放挂件", "shiba-bite"),
                ("破折凳套头跑", "broken-chair"),
                ("臭味熏晕彩虹", "stink"),
                ("双爪举起对手", "carry-opponent"),
                ("撞墙三连弹", "bounce"),
            },
            // 1003 冰河松鼠
            new[]
            {
                ("蹦蹦跳跳步态", "squirrel-hop"),
                ("囤 4 颗松果(红标)", "squirrel-stuff"),
                ("E 一口吞回血", "squirrel-swallow"),
                ("挨打撒一地松果", "squirrel-spill"),
                ("双爪抓大榴莲", "carry-durian"),
                ("扁着走被拍飞", "frisbee"),
            },
            // 1004 圆头耄耋
            new[]
            {
                ("极速三连猫猫拳", "cat-slaps"),
                ("空中后脚蹬脸跳", "cat-kick"),
                ("激光笔追红点急刹", "cat-laser"),
                ("极速残影冲刺", "cat-wheels"),
                ("蜷缩毛球团子", "cat-loaf"),
                ("狂刨猫砂 (1.5s)", "bury"),
            },
            // 1005 篮球鸡哥
            new[]
            {
                ("快速远程投篮", "rooster-kick"),
                ("招牌球+远程投篮", "rooster-basketball"),
                ("满体力回旋三连击", "rooster-dash"),
                ("三分三连弹投篮", "rooster-throw"),
                ("举折凳/道具测试", "chair-held"),
                ("头顶咸鱼外观", "wardrobe-fish"),
            },
        };

        [MenuItem("ArenaAnimals/Comedy Effect Lab (角色动作预览台)")]
        public static void Open()
        {
            var window = GetWindow<ComedyEffectLabWindow>("角色动作预览台");
            window.minSize = new Vector2(640, 520);
            window.Show();
        }

        private void OnEnable()
        {
            ComedyLabAuthoring.EnsureAssets();
            _catalog = AssetDatabase.LoadAssetAtPath<ComedyVfxCatalog>("Assets/Resources/ComedyVfxCatalog.asset");
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnPlayModeChanged(PlayModeStateChange state) => Repaint();

        private void OnEditorUpdate()
        {
            var lab = Application.isPlaying ? ComedyLabController.Instance : null;
            bool ready = lab != null;
            bool active = ready && ComedyLabController.IsActive;
            if (ready && SessionState.GetBool(AutoEnterKey, false))
            {
                SessionState.SetBool(AutoEnterKey, false);
                if (!active) { lab.EnterLab(); active = ComedyLabController.IsActive; }
                Repaint();
            }
            if (ready != _wasReady || active != _wasActive) { _wasReady = ready; _wasActive = active; Repaint(); }
            if (active && _showAdvanced && _audioFoldout && EditorApplication.timeSinceStartup > _nextAudioRepaint)
            {
                _nextAudioRepaint = EditorApplication.timeSinceStartup + 0.1;
                Repaint();
            }
        }

        private void OnFocus() { if (Application.isPlaying) ArenaCameraUiFocus.SetFocus(GetInstanceID(), true); }
        private void OnLostFocus() => ArenaCameraUiFocus.SetFocus(GetInstanceID(), false);

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= OnEditorUpdate;
            ArenaCameraUiFocus.SetFocus(GetInstanceID(), false);
            if (Application.isPlaying && ComedyLabController.IsActive) ComedyLabController.Instance.ExitLab();
        }

        private void OnGUI()
        {
            ArenaCameraUiFocus.SetFocus(GetInstanceID(), Application.isPlaying && focusedWindow == this);
            var lab = Application.isPlaying ? ComedyLabController.Instance : null;
            bool active = lab && ComedyLabController.IsActive;
            if (active) _selectedTab = Mathf.Clamp(lab.SelectedAnimalId - 1001, 0, 4);

            // 顶部极简控制栏
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("角色动作简易预览台（5 角色选项卡）", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                _showAdvanced = GUILayout.Toggle(_showAdvanced, "高级特效/音频调参", EditorStyles.toolbarButton);
            }

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (!Application.isPlaying)
                {
                    if (GUILayout.Button("▶ 启动 Play 并进入动作预览台", GUILayout.Height(34)))
                    {
                        SessionState.SetBool(AutoEnterKey, true);
                        EditorApplication.isPlaying = true;
                    }
                }
                else
                {
                    using (new EditorGUI.DisabledScope(!lab))
                    {
                        if (GUILayout.Button(active ? "退出预览台（恢复正常游戏）" : "▶ 一键进入动作预览台", GUILayout.Height(32)))
                        {
                            if (active) lab.ExitLab();
                            else lab.EnterLab();
                        }
                    }
                }

                using (new EditorGUI.DisabledScope(!active))
                {
                    if (GUILayout.Button("0.25x", GUILayout.Width(54), GUILayout.Height(32))) lab.SetPreviewSpeed(.25f);
                    if (GUILayout.Button("0.5x", GUILayout.Width(48), GUILayout.Height(32))) lab.SetPreviewSpeed(.5f);
                    if (GUILayout.Button("1.0x", GUILayout.Width(48), GUILayout.Height(32))) lab.SetPreviewSpeed(1f);
                }
            }

            if (!active)
            {
                EditorGUILayout.HelpBox(Application.isPlaying
                    ? "点击上方「▶ 一键进入动作预览台」后，即可选择下方 5 个角色直接测试攻击、投掷、坐车和专属动作。"
                    : "点击上方「▶ 启动 Play 并进入动作预览台」将自动运行游戏并进入预览沙盒。", MessageType.Info);
            }

            EditorGUILayout.Space(6);

            // ===== 5 个角色清晰页签 =====
            using (new EditorGUI.DisabledScope(!active))
            {
                int nextTab = GUILayout.Toolbar(_selectedTab, AnimalTabs, GUILayout.Height(36));
                if (nextTab != _selectedTab)
                {
                    _selectedTab = nextTab;
                    lab.SetSpecies(1001 + _selectedTab);
                }
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUI.DisabledScope(!active))
            {
                EditorGUILayout.Space(6);
                DrawActionGrid("一、通用动作（待机 / 走路 / 攻击 / 投掷 / 受击）", lab, CommonActions, 3);
                EditorGUILayout.Space(8);
                DrawActionGrid("二、恶搞道具互动（坐碰碰车 / 滚雪球 / 胶水 / 电击 / 火箭 / 烟雾）", lab, PropActions, 3);
                EditorGUILayout.Space(8);
                DrawActionGrid("三、" + AnimalTabs[_selectedTab] + " 专属动作", lab, ExclusiveActions[_selectedTab], 3);
            }

            if (_showAdvanced)
            {
                EditorGUILayout.Space(12);
                DrawAdvancedPanel(lab, active);
            }

            EditorGUILayout.EndScrollView();
        }

        private static void DrawActionGrid(string title, ComedyLabController lab, (string label, string key)[] actions, int columns)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                for (int i = 0; i < actions.Length; i += columns)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        for (int c = 0; c < columns; c++)
                        {
                            int idx = i + c;
                            if (idx < actions.Length)
                            {
                                if (GUILayout.Button(actions[idx].label, GUILayout.Height(34)))
                                    lab.Demo(actions[idx].key);
                            }
                            else
                            {
                                GUILayout.FlexibleSpace();
                            }
                        }
                    }
                }
            }
        }

        private void DrawAdvancedPanel(ComedyLabController lab, bool active)
        {
            EditorGUILayout.LabelField("高级特效 / 皮肤 / 音频调参（折叠模式）", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!active))
            {
                bool hide = ArenaCombatFeedbackTuning.Current.HideStatusTextCues;
                bool next = EditorGUILayout.ToggleLeft("隐藏头顶状态飘字", hide);
                if (next != hide) lab.SetHideStatusText(next);
                if (active) _skin = lab.CurrentSkinProfile;
                EditorGUI.BeginChangeCheck();
                _skin = (AnimalSkinProfile)EditorGUILayout.ObjectField("皮肤 Profile（空 = 默认）", _skin, typeof(AnimalSkinProfile), false);
                if (EditorGUI.EndChangeCheck()) lab.ApplySkin(_skin);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("切换经典圆盘")) ArenaAnimals.GameMode.ArenaMapManager.Instance?.SelectMap(0, false);
                    if (GUILayout.Button("切换魔鬼学习桌")) ArenaAnimals.GameMode.ArenaMapManager.Instance?.SelectMap(1, false);
                }
            }

            EditorGUILayout.Space(4);
            EditorGUI.BeginChangeCheck();
            _slot = (EComedyVfxSlot)EditorGUILayout.EnumPopup("特效槽位", _slot);
            if (EditorGUI.EndChangeCheck()) _candidate = 0;
            var entry = _catalog ? _catalog.Find(_slot) : null;
            if (entry != null && entry.Candidates.Count > 0)
            {
                using (new EditorGUI.DisabledScope(!active))
                    if (GUILayout.Button("同台并排对比（A / B / C）", GUILayout.Height(28))) lab.Compare(_slot);
                using (new EditorGUILayout.HorizontalScope())
                    for (int i = 0; i < Mathf.Min(3, entry.Candidates.Count); i++)
                    {
                        int index = i;
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            GUILayout.Label(entry.Candidates[i].Name, EditorStyles.wordWrappedLabel);
                            if (GUILayout.Button("编辑")) _candidate = index;
                            using (new EditorGUI.DisabledScope(!active))
                                if (GUILayout.Button("▶ 试播")) lab.PreviewCandidate(_slot, index);
                            if (GUILayout.Button(entry.ActiveIndex == index ? "★ 当前正式版" : "设为正式版"))
                            {
                                Undo.RecordObject(_catalog, "Select comedy effect");
                                entry.ActiveIndex = index;
                                EditorUtility.SetDirty(_catalog);
                                AssetDatabase.SaveAssets();
                            }
                        }
                    }
            }

            DrawAudioMix(active);
        }

        private void DrawAudioMix(bool active)
        {
            _audioFoldout = EditorGUILayout.Foldout(_audioFoldout, "动态 BGM 与混音试听台", true);
            if (! _audioFoldout) return;
            if (!_audioProfile) _audioProfile = AssetDatabase.LoadAssetAtPath<ArenaAudioMixProfile>("Assets/Resources/ArenaAudioMixProfile.asset");
            if (!_audioProfile) return;
            var director = ArenaDynamicMusicDirector.Instance;
            using (new EditorGUI.DisabledScope(!active || !director))
            {
                for (int row = 0; row < 2; row++)
                    using (new EditorGUILayout.HorizontalScope())
                        for (int col = 0; col < 3; col++)
                        {
                            int index = row * 3 + col;
                            if (GUILayout.Button(MusicLabels[index], GUILayout.Height(26))) director.PreviewState((EArenaMusicState)index);
                        }
            }
            EditorGUI.BeginChangeCheck();
            _audioProfile.BaseVolume = EditorGUILayout.Slider("BGM 基准音量", _audioProfile.BaseVolume, 0, 1);
            if (EditorGUI.EndChangeCheck()) { EditorUtility.SetDirty(_audioProfile); AssetDatabase.SaveAssetIfDirty(_audioProfile); }
        }
    }
}
#endif
