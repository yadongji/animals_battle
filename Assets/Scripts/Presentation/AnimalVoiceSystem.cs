using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.Presentation
{
    public enum EVoiceEvent
    {
        Idle = 0,
        Skill = 1,
        Throw = 2,
        Hurt = 3,
        WallSlam = 4,
        Sleep = 5,
        EatGood = 6,
        EatBad = 7,
        Eliminated = 8,
        Emote5001 = 9,
        Emote5002 = 10,
        Emote5003 = 11,
        Emote5004 = 12,
        Emote5005 = 13,
        Burp = 14,
        Bury = 15,
        Hiss = 16
    }

    /// <summary>
    /// 角色语音与外置自定义语音包系统：
    /// 1. 自动扫描并热加载 StreamingAssets/VoicePacks/&lt;animal&gt;/ 下的 .wav / .ogg / .mp3；
    /// 2. 游玩中按 F9 一键热重载语音包，无需重启 Unity；
    /// 3. 内置防吵闹混音（优先级抢占 + 全局并发上限 + 单角色冷却 + 同条防连播）；
    /// 4. 未放入外置音频前自动使用 5 种动物专属程序化音色 + 轻量梗台词气泡兜底。
    /// </summary>
    public sealed class AnimalVoiceSystem : MonoBehaviour
    {
        public static AnimalVoiceSystem Instance { get; private set; }

        [Header("混音与防吵闹配置")]
        [Range(0f, 1.5f)] public float VoiceVolume = 0.95f;
        [Range(1, 4)] public int MaxConcurrentVoices = 2;
        [Range(0.3f, 6f)] public float PerAnimalCooldown = 2.0f;
        [Range(5f, 30f)] public float IdleChatterMinInterval = 10f;
        [Range(8f, 40f)] public float IdleChatterMaxInterval = 18f;
        public bool EnableIdleChatter = true;
        public bool EnableProceduralFallback = true;
        public bool ShowFallbackSubtitle = true;

        public int LoadedExternalClipCount { get; private set; }
        public int PlayCount { get; private set; }
        public bool IsReloading { get; private set; }
        public bool IsAnyVoicePlaying{get{for(int i=0;i<_channels.Length;i++)if(_channels[i]!=null&&_channels[i].Source&&_channels[i].Source.isPlaying)return true;return false;}}

        private sealed class VoiceChannel
        {
            public AudioSource Source;
            public int EntityId;
            public int Priority;
            public float EndsAt;
            public bool IsLocalPlayer;
            public float BasePitch=1;
            public EVoiceEvent Event;
        }

        private sealed class AnimalCooldownState
        {
            public float NextNormalAllowedAt;
            public float NextIdleAt;
            public int LastPriority;
        }

        private const int MaxPoolChannels = 4;
        private readonly VoiceChannel[] _channels = new VoiceChannel[MaxPoolChannels];
        private readonly Dictionary<int, List<AudioClip>> _externalClips = new();
        private readonly Dictionary<int, AudioClip> _fallbackClips = new();
        private readonly Dictionary<int, int> _lastClipIndex = new();
        private readonly Dictionary<int, AnimalCooldownState> _cooldowns = new();
        private readonly List<AudioClip> _ownedExternalClips = new();
        private readonly List<AudioClip> _ownedFallbackClips = new();
        private Coroutine _reloadCoroutine;

        private static readonly (int ConfigId, string Folder)[] AnimalFolders =
        {
            (1001, "panda"),
            (1002, "beetle"),
            (1003, "rat"),
            (1004, "cat"),
            (1005, "seagull"),
            (0, "common")
        };

        private static readonly (string Prefix, EVoiceEvent Event)[] FilePrefixes =
        {
            ("burp", EVoiceEvent.Burp),
            ("bury", EVoiceEvent.Bury),
            ("hiss", EVoiceEvent.Hiss),
            ("slap", EVoiceEvent.Hiss),
            ("emote_5001", EVoiceEvent.Emote5001),
            ("emote_laugh", EVoiceEvent.Emote5001),
            ("emote_5002", EVoiceEvent.Emote5002),
            ("emote_cry", EVoiceEvent.Emote5002),
            ("emote_5003", EVoiceEvent.Emote5003),
            ("emote_question", EVoiceEvent.Emote5003),
            ("emote_5004", EVoiceEvent.Emote5004),
            ("emote_rage", EVoiceEvent.Emote5004),
            ("emote_5005", EVoiceEvent.Emote5005),
            ("emote_thumbs", EVoiceEvent.Emote5005),
            ("wallslam", EVoiceEvent.WallSlam),
            ("wall_slam", EVoiceEvent.WallSlam),
            ("eliminated", EVoiceEvent.Eliminated),
            ("ko", EVoiceEvent.Eliminated),
            ("eat_good", EVoiceEvent.EatGood),
            ("eat_bad", EVoiceEvent.EatBad),
            ("skill", EVoiceEvent.Skill),
            ("throw", EVoiceEvent.Throw),
            ("hurt", EVoiceEvent.Hurt),
            ("sleep", EVoiceEvent.Sleep),
            ("idle", EVoiceEvent.Idle)
        };

        public static string VoicePacksRoot => Path.Combine(Application.streamingAssetsPath, "VoicePacks");

        public static bool HasCustomClip(int animalConfigId, EVoiceEvent voiceEvent)
        {
            if (!Instance) return false;
            return Instance.TryGetClipList(animalConfigId, voiceEvent, out var list) && list.Count > 0;
        }

        public AudioClip PickCustomClip(int animalConfigId, EVoiceEvent voiceEvent) => SelectExternalClip(animalConfigId, voiceEvent);

        public static bool HasCustomEmoteClip(int animalConfigId, int emoteId)
        {
            if (!Instance || !TryMapEmoteEvent(emoteId, out var ev)) return false;
            return HasCustomClip(animalConfigId, ev);
        }

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (Camera.main && !FindFirstObjectByType<AudioListener>())
                Camera.main.gameObject.AddComponent<AudioListener>();

            for (int i = 0; i < MaxPoolChannels; i++)
            {
                var node = new GameObject("AnimalVoiceChannel_" + i);
                node.transform.SetParent(transform, false);
                var src = node.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.45f;
                src.minDistance = 4f;
                src.maxDistance = 30f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.dopplerLevel = 0f;
                _channels[i] = new VoiceChannel { Source = src };
            }

            BuildProceduralFallbacks();
        }

        private void OnEnable()
        {
            var bus = EventBus.Instance;
            bus.Subscribe<WorldPresentationResetEvent>(OnReset);
            bus.Subscribe<HitFeedbackEvent>(OnHitFeedback);
            bus.Subscribe<OpponentThrownEvent>(OnOpponentThrown);
            bus.Subscribe<ItemThrownEvent>(OnItemThrown);
            bus.Subscribe<AnimalStatusEvent>(OnAnimalStatus);
            bus.Subscribe<AnimalAbilityCue>(OnAbilityCue);
            bus.Subscribe<FoodMorphEvent>(OnFoodMorph);
            bus.Subscribe<AnimalEliminatedEvent>(OnEliminated);
            bus.Subscribe<AnimalEmoteEvent>(OnEmote);
            bus.Subscribe<PandaBananaFallEvent>(OnPandaBananaFall);
        }

        private void Start()
        {
            ReloadVoicePacks(announce: false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
                ReloadVoicePacks(announce: true);

            if (!EnableIdleChatter || GameEntry.LegacyValidation) return;
            var world = ArenaWorld.Instance;
            if (!world || !world.InCombat || world.Animals == null) return;

            float now = Time.unscaledTime;
            for (int i = 0; i < world.Animals.Count; i++)
            {
                var actor = world.Animals[i];
                if (!actor || !actor.IsAlive || actor.CurrentStatus == EAnimalStatus.Sleep || actor.IsCarried) continue;
                var state = GetCooldownState(actor.EntityId, now);
                if (now >= state.NextIdleAt)
                {
                    state.NextIdleAt = now + UnityEngine.Random.Range(IdleChatterMinInterval, IdleChatterMaxInterval);
                    TryPlayVoice(actor, EVoiceEvent.Idle);
                }
            }
        }

        public void ReloadVoicePacks(bool announce = true)
        {
            if (_reloadCoroutine != null) StopCoroutine(_reloadCoroutine);
            _reloadCoroutine = StartCoroutine(ReloadVoicePacksRoutine(announce));
        }

        private IEnumerator ReloadVoicePacksRoutine(bool announce)
        {
            IsReloading = true;
            ClearExternalClips();

            string root = VoicePacksRoot;
            if (!Directory.Exists(root))
            {
                IsReloading = false;
                if (announce) AnnounceReload(0);
                yield break;
            }

            int loaded = 0;
            for (int i = 0; i < AnimalFolders.Length; i++)
            {
                int configId = AnimalFolders[i].ConfigId;
                string dir = Path.Combine(root, AnimalFolders[i].Folder);
                if (!Directory.Exists(dir)) continue;

                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AnimalVoiceSystem] 无法扫描目录 {dir}: {ex.Message}");
                    continue;
                }

                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int f = 0; f < files.Length; f++)
                {
                    string filePath = files[f];
                    string ext = Path.GetExtension(filePath);
                    if (!TryGetAudioType(ext, out var audioType)) continue;
                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    if (!TryParseEventFromFileName(fileName, out var voiceEvent)) continue;

                    string uri;
                    try { uri = new Uri(filePath).AbsoluteUri; }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[AnimalVoiceSystem] 无效路径 {filePath}: {ex.Message}");
                        continue;
                    }

                    using var request = UnityWebRequestMultimedia.GetAudioClip(uri, audioType);
                    yield return request.SendWebRequest();

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning($"[AnimalVoiceSystem] 加载语音失败 {filePath}: {request.error}");
                        continue;
                    }

                    var clip = DownloadHandlerAudioClip.GetContent(request);
                    if (!clip) continue;
                    clip.name = $"{AnimalFolders[i].Folder}/{Path.GetFileName(filePath)}";
                    int key = MakeKey(configId, voiceEvent);
                    if (!_externalClips.TryGetValue(key, out var list))
                    {
                        list = new List<AudioClip>();
                        _externalClips[key] = list;
                    }
                    list.Add(clip);
                    _ownedExternalClips.Add(clip);
                    loaded++;
                }
            }

            LoadedExternalClipCount = loaded;
            IsReloading = false;
            _reloadCoroutine = null;

            Debug.Log($"[AnimalVoiceSystem] 外置语音包加载完成: 共 {loaded} 条自定义音频 (目录: {root})");
            if (announce) AnnounceReload(loaded);
        }

        private void AnnounceReload(int count)
        {
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            if (!local) return;
            EventBus.Instance.Publish(new CardTriggeredEvent
            {
                EntityId = local.EntityId,
                CardId = 0,
                OriginEntityId = local.EntityId,
                ShortText = count > 0 ? $"语音包热重载: {count}条" : "语音包目录为空(使用内置音色)",
                TextOnly = true
            });
        }

        private void OnReset(WorldPresentationResetEvent data)
        {
            for (int i = 0; i < _channels.Length; i++)
            {
                var ch = _channels[i];
                if (ch?.Source) ch.Source.Stop();
                if (ch != null) { ch.EntityId = 0; ch.Priority = 0; ch.EndsAt = 0f; }
            }
            _cooldowns.Clear();
        }

        private void OnHitFeedback(HitFeedbackEvent e)
        {
            if (e.Kind == EHitFeedbackKind.WallSlam)
            {
                TryPlayVoiceById(e.TargetId, EVoiceEvent.WallSlam);
                return;
            }
            if (e.Damage > 0.01f)
                TryPlayVoiceById(e.TargetId, EVoiceEvent.Hurt);
        }

        private void OnOpponentThrown(OpponentThrownEvent e) => TryPlayVoiceById(e.ThrowerId, EVoiceEvent.Throw);

        private void OnItemThrown(ItemThrownEvent e) => TryPlayVoiceById(e.ThrowerId, EVoiceEvent.Throw);

        private void OnAnimalStatus(AnimalStatusEvent e)
        {
            var actor=ArenaWorldApi.GetActor(e.EntityId);
            if(actor)foreach(var ch in _channels)if(ch!=null&&ch.Source&&ch.EntityId==e.EntityId)ch.Source.pitch=ch.BasePitch*(actor.HasStatus(EAnimalStatus.Crushed)?ArenaCombatFeedbackTuning.Current.CrushedVoicePitch:1);
            if (e.Status == EAnimalStatus.Sleep)
                TryPlayVoiceById(e.EntityId, EVoiceEvent.Sleep);
        }

        private void OnAbilityCue(AnimalAbilityCue cue)
        {
            switch (cue.Kind)
            {
                case 1:
                    var eater=ArenaWorldApi.GetActor(cue.EntityId);
                    if(eater&&!eater.HasStatus(EAnimalStatus.Sleep))TryPlayVoiceById(cue.EntityId, EVoiceEvent.EatGood);
                    break;
                case 2: // 哈基米应激哈气
                case 4: // 屎壳郎推球/搓KPI
                case 5: // 海鸥俯冲/偷东西
                    TryPlayVoiceById(cue.EntityId, EVoiceEvent.Skill);
                    break;
                case 3: // 吃错食物呸
                    TryPlayVoiceById(cue.EntityId, EVoiceEvent.EatBad);
                    break;
                case 6: // 坐椅子摸鱼
                    if (!string.IsNullOrEmpty(cue.Text) && cue.Text.Contains("坐下"))
                        TryPlayVoiceById(cue.EntityId, EVoiceEvent.Sleep);
                    break;
                case 7: // 摸鱼被抓
                    TryPlayVoiceById(cue.EntityId, EVoiceEvent.Hurt);
                    break;
                case 8: // 吞食变身
                    TryPlayVoiceById(cue.EntityId, EVoiceEvent.EatGood);
                    break;
            }
        }

        private void OnFoodMorph(FoodMorphEvent e){if(e.Duration>1.01f)TryPlayVoiceById(e.EntityId,EVoiceEvent.EatGood);}

        private void OnEliminated(AnimalEliminatedEvent e) => TryPlayVoiceById(e.EntityId, EVoiceEvent.Eliminated);

        private void OnPandaBananaFall(PandaBananaFallEvent e) => TryPlayVoiceById(e.EntityId, EVoiceEvent.Hurt);

        private void OnEmote(AnimalEmoteEvent e)
        {
            if (TryMapEmoteEvent(e.EmoteId, out var voiceEvent))
                TryPlayVoiceById(e.EntityId, voiceEvent, onlyIfExternal: true);
        }

        public bool TryPlayVoiceById(int entityId, EVoiceEvent voiceEvent, bool onlyIfExternal = false)
        {
            var actor = ArenaWorldApi.GetActor(entityId);
            return actor && TryPlayVoice(actor, voiceEvent, onlyIfExternal);
        }

        public bool TryPlayVoice(AnimalEntity actor, EVoiceEvent voiceEvent, bool onlyIfExternal = false)
        {
            if (!actor) return false;
            var tuning = ArenaCombatFeedbackTuning.Current;
            if (tuning && !tuning.EnableAudio) return false;

            int priority = GetPriority(voiceEvent);
            float now = Time.unscaledTime;
            var state = GetCooldownState(actor.EntityId, now);

            // 同角色防刷屏：低/同优先级受冷却限制；高优先级事件（如撞墙/淘汰/技能）可打断冷却
            bool isInterrupt = priority > state.LastPriority && IsActorCurrentlySpeaking(actor.EntityId, now);
            if (voiceEvent != EVoiceEvent.Eliminated && now < state.NextNormalAllowedAt && priority <= state.LastPriority)
                return false;

            bool usedExternal = false;
            AudioClip clip = SelectExternalClip(actor.AnimalConfigId, voiceEvent);
            if (clip)
            {
                usedExternal = true;
            }
            else
            {
                if (onlyIfExternal || !EnableProceduralFallback) return false;
                clip = SelectFallbackClip(actor.AnimalConfigId, voiceEvent);
            }

            if (!clip) return false;

            bool isLocal = ArenaWorld.Instance && ArenaWorld.Instance.LocalPlayer == actor;
            var channel = AcquireChannel(actor.EntityId, priority, isLocal, now);
            if (channel == null) return false;

            var src = channel.Source;
            src.Stop();
            src.transform.position = actor.transform.position + Vector3.up * 0.9f;
            src.clip = clip;
            src.loop=voiceEvent==EVoiceEvent.Bury;
            src.pitch = usedExternal
                ? UnityEngine.Random.Range(0.97f, 1.03f)
                : UnityEngine.Random.Range(0.92f, 1.08f);
            channel.BasePitch=src.pitch;
            if(actor.HasStatus(EAnimalStatus.Crushed))src.pitch*=ArenaCombatFeedbackTuning.Current.CrushedVoicePitch;
            float volScale = voiceEvent == EVoiceEvent.Idle ? 0.72f : 1.0f;
            src.volume = Mathf.Clamp01(VoiceVolume * volScale * (usedExternal ? 1.0f : 0.62f));
            src.Play();

            channel.EntityId = actor.EntityId;
            channel.Event=voiceEvent;
            channel.Priority = priority;
            channel.IsLocalPlayer = isLocal;
            channel.EndsAt = now + Mathf.Clamp(clip.length / Mathf.Max(0.2f, src.pitch), 0.15f, 6f);
            if(voiceEvent==EVoiceEvent.Bury)channel.EndsAt=now+P0BGameplayTuning.Current.CatBuryDuration;

            float cd = voiceEvent == EVoiceEvent.Idle
                ? 1.2f
                : isInterrupt ? PerAnimalCooldown * 0.75f : PerAnimalCooldown;
            state.NextNormalAllowedAt = now + cd;
            state.LastPriority = priority;
            PlayCount++;

            // 仅在尚未放入外置自定义音频时，对缺乏原有飘字的事件展示轻量喜剧台词提示
            if (!usedExternal && ShowFallbackSubtitle && !tuning.HideStatusTextCues && !GameEntry.LegacyValidation)
                TryShowFallbackLine(actor, voiceEvent);

            return true;
        }

        public void StopVoiceEvent(int entityId,EVoiceEvent voiceEvent)
        {foreach(var channel in _channels)if(channel!=null&&channel.EntityId==entityId&&channel.Event==voiceEvent){channel.Source.Stop();channel.Source.loop=false;channel.EndsAt=0;if(_cooldowns.TryGetValue(entityId,out var state)){state.LastPriority=0;state.NextNormalAllowedAt=Time.unscaledTime;}}}
        public bool IsPlayingEvent(int entityId,EVoiceEvent voiceEvent)
        {foreach(var channel in _channels)if(channel!=null&&channel.EntityId==entityId&&channel.Event==voiceEvent&&channel.Source.isPlaying)return true;return false;}
        private VoiceChannel AcquireChannel(int entityId, int priority, bool isLocal, float now)
        {
            int limit = Mathf.Clamp(MaxConcurrentVoices, 1, MaxPoolChannels);

            // 1) 同角色正在发声：若新事件优先级更高，直接复用该声道打断旧语音
            for (int i = 0; i < limit; i++)
            {
                var ch = _channels[i];
                if (ch.EntityId == entityId && ch.Source.isPlaying && now < ch.EndsAt)
                    return priority >= ch.Priority ? ch : null;
            }

            // 2) 找空闲声道
            for (int i = 0; i < limit; i++)
            {
                var ch = _channels[i];
                if (!ch.Source.isPlaying || now >= ch.EndsAt) return ch;
            }

            // 3) 声道全满：按优先级与是否本地玩家尝试抢占最不重要的一路
            VoiceChannel victim = null;
            int victimScore = int.MaxValue;
            int candidateScore = priority * 10 + (isLocal ? 3 : 0);
            for (int i = 0; i < limit; i++)
            {
                var ch = _channels[i];
                int score = ch.Priority * 10 + (ch.IsLocalPlayer ? 3 : 0);
                if (score < victimScore)
                {
                    victimScore = score;
                    victim = ch;
                }
            }

            return candidateScore > victimScore ? victim : null;
        }

        private bool IsActorCurrentlySpeaking(int entityId, float now)
        {
            int limit = Mathf.Clamp(MaxConcurrentVoices, 1, MaxPoolChannels);
            for (int i = 0; i < limit; i++)
            {
                var ch = _channels[i];
                if (ch.EntityId == entityId && ch.Source.isPlaying && now < ch.EndsAt)
                    return true;
            }
            return false;
        }

        private AnimalCooldownState GetCooldownState(int entityId, float now)
        {
            if (!_cooldowns.TryGetValue(entityId, out var state))
            {
                state = new AnimalCooldownState
                {
                    NextNormalAllowedAt = 0f,
                    NextIdleAt = now + UnityEngine.Random.Range(4f, IdleChatterMaxInterval),
                    LastPriority = 0
                };
                _cooldowns[entityId] = state;
            }
            return state;
        }

        private AudioClip SelectExternalClip(int animalConfigId, EVoiceEvent voiceEvent)
        {
            if (TryGetClipList(animalConfigId, voiceEvent, out var list) && list.Count > 0)
                return PickNonRepeating(MakeKey(animalConfigId, voiceEvent), list);
            if (animalConfigId != 0 && TryGetClipList(0, voiceEvent, out var common) && common.Count > 0)
                return PickNonRepeating(MakeKey(0, voiceEvent), common);
            return null;
        }

        private AudioClip PickNonRepeating(int key, List<AudioClip> list)
        {
            if (list.Count == 1) return list[0];
            _lastClipIndex.TryGetValue(key, out int lastIdx);
            int idx = UnityEngine.Random.Range(0, list.Count);
            if (idx == lastIdx) idx = (idx + 1 + UnityEngine.Random.Range(0, list.Count - 1)) % list.Count;
            _lastClipIndex[key] = idx;
            return list[idx];
        }

        private bool TryGetClipList(int animalConfigId, EVoiceEvent voiceEvent, out List<AudioClip> list)
            => _externalClips.TryGetValue(MakeKey(animalConfigId, voiceEvent), out list);

        private AudioClip SelectFallbackClip(int animalConfigId, EVoiceEvent voiceEvent)
        {
            int bucket = voiceEvent switch
            {
                EVoiceEvent.Skill or EVoiceEvent.Throw => 1,
                EVoiceEvent.Hurt or EVoiceEvent.WallSlam or EVoiceEvent.Eliminated => 2,
                EVoiceEvent.Sleep => 3,
                _ => 0
            };
            int key = MakeKey(animalConfigId, (EVoiceEvent)bucket);
            if (_fallbackClips.TryGetValue(key, out var clip)) return clip;
            _fallbackClips.TryGetValue(MakeKey(1001, (EVoiceEvent)bucket), out clip);
            return clip;
        }

        private static void TryShowFallbackLine(AnimalEntity actor, EVoiceEvent ev)
        {
            string line = GetFallbackSubtitle(actor.AnimalConfigId, ev);
            if (string.IsNullOrEmpty(line)) return;
            EventBus.Instance.Publish(new CardTriggeredEvent
            {
                EntityId = actor.EntityId,
                CardId = 0,
                OriginEntityId = actor.EntityId,
                ShortText = line,
                TextOnly = true
            });
        }

        private static string GetFallbackSubtitle(int configId, EVoiceEvent ev)
        {
            // Skill/EatGood/EatBad 已有 AnimalAbilityCue 飘字，仅补充 Throw/WallSlam/Eliminated/Idle
            switch (configId)
            {
                case 1001: // 大熊猫：憨憨懒散风
                    return ev switch
                    {
                        EVoiceEvent.Throw => "嘿咻~ 走你!",
                        EVoiceEvent.WallSlam => "哎哟我的屁股!",
                        EVoiceEvent.Eliminated => "摆烂了 Zzz…",
                        EVoiceEvent.Idle => "有竹子吃吗~",
                        _ => null
                    };
                case 1002: // 屎壳郎：热血打工人/豪迈风
                    return ev switch
                    {
                        EVoiceEvent.Throw => "干就完了!",
                        EVoiceEvent.WallSlam => "我的KPI啊!",
                        EVoiceEvent.Eliminated => "下班了兄弟们!",
                        EVoiceEvent.Idle => "奥里给! 冲!",
                        _ => null
                    };
                case 1003: // 鼠鼠：卑微惊慌风
                    return ev switch
                    {
                        EVoiceEvent.Throw => "接招吧爷!",
                        EVoiceEvent.WallSlam => "鼠鼠我呀要碎了!",
                        EVoiceEvent.Eliminated => "寄了寄了!",
                        EVoiceEvent.Idle => "吱吱…别打我",
                        _ => null
                    };
                case 1004: // 哈基米：暴躁应激猫风
                    return ev switch
                    {
                        EVoiceEvent.Throw => "喵的给我飞!",
                        EVoiceEvent.WallSlam => "哈啊!! 炸毛了!",
                        EVoiceEvent.Eliminated => "曼波…退场!",
                        EVoiceEvent.Idle => "哈基米~ 喵!",
                        _ => null
                    };
                case 1005: // 优雅海鸥：整蛊抢薯条风
                    return ev switch
                    {
                        EVoiceEvent.Throw => "品尝优雅吧!",
                        EVoiceEvent.WallSlam => "羽毛乱了!",
                        EVoiceEvent.Eliminated => "撤退 呱!",
                        EVoiceEvent.Idle => "薯条? 归我了!",
                        _ => null
                    };
                default:
                    return null;
            }
        }

        private void BuildProceduralFallbacks()
        {
            // 为 5 种动物各合成 4 组特征音色：0=Idle/Eat, 1=Skill/Throw, 2=Hurt/KO, 3=Sleep
            int[] animals = { 1001, 1002, 1003, 1004, 1005 };
            for (int a = 0; a < animals.Length; a++)
            {
                int id = animals[a];
                for (int b = 0; b < 4; b++)
                {
                    var clip = SynthesizeSpeciesVoice(id, b);
                    _fallbackClips[MakeKey(id, (EVoiceEvent)b)] = clip;
                    _ownedFallbackClips.Add(clip);
                }
            }
        }

        private static AudioClip SynthesizeSpeciesVoice(int configId, int moodBucket)
        {
            const int rate = 22050;
            float duration = moodBucket == 3 ? 0.34f : moodBucket == 1 ? 0.24f : moodBucket == 2 ? 0.22f : 0.19f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            var rng = new System.Random(configId * 31 + moodBucket * 7);

            float baseFreq = configId switch
            {
                1001 => 195f, // 熊猫：低沉憨憨
                1002 => 260f, // 屎壳郎：浑厚带颗粒感
                1003 => 760f, // 鼠鼠：高频尖细吱吱
                1004 => 510f, // 哈基米：猫叫滑音
                1005 => 640f, // 海鸥：清亮滑翔鸣叫
                _ => 320f
            };

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float n = i / (float)count;
                float env = Mathf.Sin(Mathf.PI * n);
                float freq = baseFreq;

                if (moodBucket == 1) // Skill/Throw: 上扬有力
                    freq *= configId == 1002 ? (1.0f + 0.35f * Mathf.Sin(n * Mathf.PI * 2f)) : Mathf.Lerp(0.85f, 1.38f, n);
                else if (moodBucket == 2) // Hurt/WallSlam: 急速下坠颤音
                    freq *= Mathf.Lerp(1.35f, 0.55f, n) + 0.12f * Mathf.Sin(n * 38f);
                else if (moodBucket == 3) // Sleep: 呼噜颤音
                    freq *= 0.65f + 0.15f * Mathf.Sin(n * Mathf.PI * 6f);
                else // Idle: 俏皮双音节
                    freq *= (n < 0.45f ? 0.95f : 1.18f) + 0.08f * Mathf.Sin(n * 22f);

                phase += 2f * Mathf.PI * freq / rate;
                float body = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2.02f) * 0.22f;
                float grit = configId == 1002 || configId == 1004
                    ? (float)(rng.NextDouble() * 2.0 - 1.0) * (moodBucket == 1 ? 0.22f : 0.1f)
                    : 0f;

                float pulse = configId == 1003 ? (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(n * Mathf.PI * 3f))) : 1f;
                samples[i] = Mathf.Clamp((body + grit) * env * pulse * 0.68f, -1f, 1f);
            }

            var clip = AudioClip.Create($"ProcVoice_{configId}_{moodBucket}", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static int GetPriority(EVoiceEvent ev) => ev switch
        {
            EVoiceEvent.Eliminated => 5,
            EVoiceEvent.WallSlam or EVoiceEvent.Burp or EVoiceEvent.Bury => 4,
            EVoiceEvent.Skill or EVoiceEvent.Throw
                or EVoiceEvent.Emote5001 or EVoiceEvent.Emote5002
                or EVoiceEvent.Emote5003 or EVoiceEvent.Emote5004
                or EVoiceEvent.Emote5005 => 3,
            EVoiceEvent.EatGood or EVoiceEvent.EatBad or EVoiceEvent.Sleep or EVoiceEvent.Hurt => 2,
            _ => 1
        };

        private static bool TryMapEmoteEvent(int emoteId, out EVoiceEvent voiceEvent)
        {
            int normalized = EmoteArtLibrary.NormalizeEmoteId(emoteId);
            switch (normalized)
            {
                case 5001: voiceEvent = EVoiceEvent.Emote5001; return true;
                case 5002: voiceEvent = EVoiceEvent.Emote5002; return true;
                case 5003: voiceEvent = EVoiceEvent.Emote5003; return true;
                case 5004: voiceEvent = EVoiceEvent.Emote5004; return true;
                case 5005: voiceEvent = EVoiceEvent.Emote5005; return true;
                default: voiceEvent = EVoiceEvent.Idle; return false;
            }
        }

        private static bool TryGetAudioType(string ext, out AudioType audioType)
        {
            if (string.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase)) { audioType = AudioType.WAV; return true; }
            if (string.Equals(ext, ".ogg", StringComparison.OrdinalIgnoreCase)) { audioType = AudioType.OGGVORBIS; return true; }
            if (string.Equals(ext, ".mp3", StringComparison.OrdinalIgnoreCase)) { audioType = AudioType.MPEG; return true; }
            audioType = AudioType.UNKNOWN;
            return false;
        }

        private static bool TryParseEventFromFileName(string fileName, out EVoiceEvent voiceEvent)
        {
            if (string.IsNullOrWhiteSpace(fileName)) { voiceEvent = EVoiceEvent.Idle; return false; }
            string lower = fileName.Trim().ToLowerInvariant();
            for (int i = 0; i < FilePrefixes.Length; i++)
            {
                string prefix = FilePrefixes[i].Prefix;
                if (lower == prefix || lower.StartsWith(prefix + "_") || lower.StartsWith(prefix + "-") || lower.StartsWith(prefix + " "))
                {
                    voiceEvent = FilePrefixes[i].Event;
                    return true;
                }
            }
            voiceEvent = EVoiceEvent.Idle;
            return false;
        }

        private static int MakeKey(int configId, EVoiceEvent ev) => configId * 100 + (int)ev;

        private void ClearExternalClips()
        {
            _externalClips.Clear();
            _lastClipIndex.Clear();
            for (int i = 0; i < _ownedExternalClips.Count; i++)
                if (_ownedExternalClips[i]) Destroy(_ownedExternalClips[i]);
            _ownedExternalClips.Clear();
            LoadedExternalClipCount = 0;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var bus = EventBus.Instance;
            bus.Unsubscribe<WorldPresentationResetEvent>(OnReset);
            bus.Unsubscribe<HitFeedbackEvent>(OnHitFeedback);
            bus.Unsubscribe<OpponentThrownEvent>(OnOpponentThrown);
            bus.Unsubscribe<ItemThrownEvent>(OnItemThrown);
            bus.Unsubscribe<AnimalStatusEvent>(OnAnimalStatus);
            bus.Unsubscribe<AnimalAbilityCue>(OnAbilityCue);
            bus.Unsubscribe<FoodMorphEvent>(OnFoodMorph);
            bus.Unsubscribe<AnimalEliminatedEvent>(OnEliminated);
            bus.Unsubscribe<AnimalEmoteEvent>(OnEmote);
            bus.Unsubscribe<PandaBananaFallEvent>(OnPandaBananaFall);
            ClearExternalClips();
            for (int i = 0; i < _ownedFallbackClips.Count; i++)
                if (_ownedFallbackClips[i]) Destroy(_ownedFallbackClips[i]);
            _ownedFallbackClips.Clear();
        }
    }
}
