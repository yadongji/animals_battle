using System;
using System.IO;
using System.Text;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.UI;
using ArenaAnimals.GameMode;
using ArenaAnimals.Config;
#if ENABLE_XLUA
using XLua;
#endif

namespace ArenaAnimals.LuaBridge
{
    public sealed class XLuaManager : MonoBehaviour
    {
        public static XLuaManager Instance { get; private set; }
        public bool IsLuaActive { get; private set; }
        // An addressable/asset-bundle provider can be installed before Initialize, without changing callers.
        public Func<string, byte[]> ExternalLoader { get; set; }
#if ENABLE_XLUA
        public LuaEnv Env { get; private set; }
        internal Action<DamageContext> Reaction, DealDamage, TakeDamage,DamageResolved;
        internal Action<DamageContext> AnimalRules;
        internal Action<AnimalEntity> OpponentGrabbed;
        internal Action<int, int, int, Vector3> ItemCollide;
        internal Action<AnimalEntity> ActorRegistered,ActorRemoved,CardsEquipped,StatusChanged;
        internal Action<AnimalEntity,int> DodgeOrKnockback,BuffPickedUp;
        internal Action<AnimalEntity,FoldingChairWeapon> ItemPickedUp,WeaponBroken;
        private Action _resetRound,_prepareDraft,_combatStarted,_roundEnded,_autoConfirm;
        private Action<float> _gameplayTick;
        private Action<int,float,float> _eliminated;
        private Action<CardDraftView,DraftSnapshot> _draft;
        private Action<CardDraftView,int> _draftAction;
        private Action<AirdropToastView,AirdropSnapshot> _airdrop;
        private Action<ArenaHudView, HudSnapshot> _hud;
        private Action<ArenaHudView, string> _uiAction;
        private Action<ArenaHudView,SpectatorSnapshot> _spectator;
        private LuaFunction _resolveEmoteSlot;
#endif
        private float _gcTimer;
#if ENABLE_XLUA
        private float _gameplayAccumulator;
#endif
        public void Initialize()
        {
            Instance = this;
#if ENABLE_XLUA
            Env = new LuaEnv(); Env.AddLoader(CustomLuaLoader);
            Env.Global.Set("ITEM_BATTLE_ENABLED",ItemBattleRules.Enabled);
            Env.DoString("require('Main')", "ArenaBootstrap");
            Reaction = Env.Global.GetInPath<Action<DamageContext>>("CombatHooks.ApplyReactionMatrix");
            AnimalRules=Env.Global.GetInPath<Action<DamageContext>>("CombatHooks.ApplyAnimalRules");
            DealDamage = Env.Global.GetInPath<Action<DamageContext>>("CombatHooks.OnDealDamage");
            TakeDamage = Env.Global.GetInPath<Action<DamageContext>>("CombatHooks.OnTakeDamage");
            DamageResolved=Env.Global.GetInPath<Action<DamageContext>>("CombatHooks.OnDamageResolved");
            OpponentGrabbed=Env.Global.GetInPath<Action<AnimalEntity>>("CombatHooks.OnOpponentGrabbed");
            ItemCollide = Env.Global.GetInPath<Action<int, int, int, Vector3>>("CombatHooks.OnItemCollide");
            _hud = Env.Global.GetInPath<Action<ArenaHudView, HudSnapshot>>("UIHooks.OnHud");
            _uiAction = Env.Global.GetInPath<Action<ArenaHudView, string>>("UIHooks.OnAction");
            _spectator=Env.Global.GetInPath<Action<ArenaHudView,SpectatorSnapshot>>("UIHooks.OnSpectator");
            _resolveEmoteSlot=Env.Global.GetInPath<LuaFunction>("UIHooks.ResolveEmoteSlot");
            ActorRegistered=Env.Global.GetInPath<Action<AnimalEntity>>("CombatHooks.RegisterActor");
            ActorRemoved=Env.Global.GetInPath<Action<AnimalEntity>>("CombatHooks.RemoveActor");
            CardsEquipped=Env.Global.GetInPath<Action<AnimalEntity>>("CombatHooks.EquipCards");
            StatusChanged=Env.Global.GetInPath<Action<AnimalEntity>>("CombatHooks.OnStatusChanged");
            DodgeOrKnockback=Env.Global.GetInPath<Action<AnimalEntity,int>>("CombatHooks.OnDodgeOrKnockback");
            BuffPickedUp=Env.Global.GetInPath<Action<AnimalEntity,int>>("CombatHooks.BuffPickedUp");
            ItemPickedUp=Env.Global.GetInPath<Action<AnimalEntity,FoldingChairWeapon>>("CombatHooks.OnItemPickedUp");
            WeaponBroken=Env.Global.GetInPath<Action<AnimalEntity,FoldingChairWeapon>>("CombatHooks.OnWeaponBroken");
            _resetRound=Env.Global.GetInPath<Action>("SessionHooks.ResetRound");
            _prepareDraft=Env.Global.GetInPath<Action>("SessionHooks.PrepareDraft");
            _combatStarted=Env.Global.GetInPath<Action>("SessionHooks.CombatStarted");
            _roundEnded=Env.Global.GetInPath<Action>("SessionHooks.RoundEnded");
            _autoConfirm=Env.Global.GetInPath<Action>("SessionHooks.AutoConfirm");
            _gameplayTick=Env.Global.GetInPath<Action<float>>("SessionHooks.Tick");
            _eliminated=Env.Global.GetInPath<Action<int,float,float>>("SessionHooks.OnEliminated");
            _draft=Env.Global.GetInPath<Action<CardDraftView,DraftSnapshot>>("UIHooks.OnDraft");
            _draftAction=Env.Global.GetInPath<Action<CardDraftView,int>>("UIHooks.OnDraftAction");
            _airdrop=Env.Global.GetInPath<Action<AirdropToastView,AirdropSnapshot>>("UIHooks.OnAirdrop");
            IsLuaActive = true;
            Debug.Log("[XLuaManager] Main.lua + generated configs + combat/UI hooks ready.");
#else
            Debug.Log("[XLuaManager] Stub mode: Lua reactions/cards unavailable; physics remains playable.");
#endif
        }
        public void PresentHud(ArenaHudView view, HudSnapshot snapshot)
        {
#if ENABLE_XLUA
            _hud?.Invoke(view, snapshot);
#else
            view.SetHud("白模测试", snapshot.Hp, snapshot.MaxHp, snapshot.Stamina, snapshot.Gauge,
                $"存活 {snapshot.Alive}/{snapshot.Total}   {snapshot.Remaining:0}s", "", "", snapshot.Phase >= (int)EMatchPhase.RoundEnd);
#endif
        }
        public void UiAction(ArenaHudView view, string action)
        {
#if ENABLE_XLUA
            _uiAction?.Invoke(view, action);
#else
            if(action=="continue"){view.RequestContinue();return;}
            view.RequestStart(action == "rat" ? 1003 : 1001, action == "brawl" ? 4 : 1);
#endif
        }
        public int ResolveEmoteSlot(float angleDegrees)
        {
#if ENABLE_XLUA
            if (_resolveEmoteSlot != null)
            {
                var res = _resolveEmoteSlot.Call(angleDegrees);
                if (res != null && res.Length > 0 && res[0] != null) return Convert.ToInt32(res[0]);
            }
#endif
            return 0;
        }
        public void PresentSpectator(ArenaHudView view,SpectatorSnapshot snapshot)
        {
#if ENABLE_XLUA
            _spectator?.Invoke(view,snapshot);
#else
            view.SetSpectatorHud(snapshot.Active,snapshot.Overview?"全景吃瓜视角 · 休息席观战中":$"正在观战：{snapshot.TargetName}  (HP {snapshot.Hp:0} / {snapshot.MaxHp:0})",
                "左键 / D 下一名 · A 上一名 · 右键 / 空格 切换全景视角 · T 表情"+(snapshot.CanSkip?" · Enter 跳过本轮（单人）":""));
#endif
        }
        public void ResetRound()
        {
#if ENABLE_XLUA
            _gameplayAccumulator=0;
            _resetRound?.Invoke();
#endif
        }
        public void PrepareDraft()
        {
#if ENABLE_XLUA
            Env.Global.Set("ITEM_BATTLE_ENABLED",ItemBattleRules.Enabled);
            _prepareDraft?.Invoke();
#endif
        }
        public void AnimalEliminated(int id,Vector3 position)
        {
#if ENABLE_XLUA
            if(ArenaWorld.IsAuthoritative)_eliminated?.Invoke(id,position.x,position.z);
#endif
        }
        public void CombatStarted()
        {
#if ENABLE_XLUA
            _combatStarted?.Invoke();
#endif
        }
        public void RoundEnded()
        {
#if ENABLE_XLUA
            _roundEnded?.Invoke();
#endif
        }
        public void AutoConfirmDraft()
        {
#if ENABLE_XLUA
            _autoConfirm?.Invoke();
#endif
        }
        public void PresentDraft(CardDraftView view,DraftSnapshot snapshot)
        {
#if ENABLE_XLUA
            _draft?.Invoke(view,snapshot);
#else
            view.SetVisible(false);
#endif
        }
        public void DraftAction(CardDraftView view,int id)
        {
#if ENABLE_XLUA
            _draftAction?.Invoke(view,id);GameEntry.Instance.Match.PublishDraft();
#endif
        }
        public void PresentAirdrop(AirdropToastView view,AirdropSnapshot snapshot)
        {
#if ENABLE_XLUA
            _airdrop?.Invoke(view,snapshot);
#else
            view.SetAlert("",false);
#endif
        }
        public void AdvanceGameplay(float seconds)
        {
#if ENABLE_XLUA
            if(!ArenaWorld.IsAuthoritative||!ArenaWorldApi.InCombat)return;
            float interval=Mathf.Max(.02f,ArenaSessionTuning.Current.LuaTickInterval);
            _gameplayAccumulator+=Mathf.Clamp(seconds,0,600);
            while(_gameplayAccumulator>=interval){_gameplayAccumulator-=interval;_gameplayTick?.Invoke(interval);}
#endif
        }
        public void Tick(float dt)
        {
            AdvanceGameplay(dt);
#if ENABLE_XLUA
            _gcTimer += dt;
            if (_gcTimer >= 1f) { _gcTimer = 0; Env?.Tick(); }
#endif
        }
#if ENABLE_XLUA
        private byte[] CustomLuaLoader(ref string module)
        {
            if (string.IsNullOrWhiteSpace(module) || module.Contains("..") || module.Contains(":") || module.StartsWith("/") || module.StartsWith("\\"))
                throw new InvalidOperationException("Invalid Lua module path: " + module);
            var normalized = module.Replace('.', '/');
            var bytes = ExternalLoader?.Invoke(normalized);
            if (bytes != null) return bytes;
#if UNITY_EDITOR
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "LuaScripts")) + Path.DirectorySeparatorChar;
            var file = Path.GetFullPath(Path.Combine(root, normalized + ".lua"));
            if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Lua module escaped script root");
            if (File.Exists(file)) { module = file; return File.ReadAllBytes(file); }
#endif
            // Generated .lua.txt TextAssets are included in builds. No dependency on the source Assets folder.
            var packed = Resources.Load<TextAsset>("LuaScripts/" + normalized + ".lua");
            return packed ? packed.bytes : null;
        }
#endif
        public void Shutdown()
        {
#if ENABLE_XLUA
            Reaction = DealDamage = TakeDamage = DamageResolved = null;OpponentGrabbed=null; ItemCollide = null; _hud = null; _uiAction = null;
            AnimalRules=null;
            ActorRegistered=ActorRemoved=CardsEquipped=StatusChanged=null;DodgeOrKnockback=BuffPickedUp=null;ItemPickedUp=WeaponBroken=null;
            _resetRound=_prepareDraft=_combatStarted=_roundEnded=_autoConfirm=null;_gameplayTick=null;_draft=null;_draftAction=null;_airdrop=null;
            _spectator=null;_eliminated=null;_resolveEmoteSlot?.Dispose();_resolveEmoteSlot=null;
            if (Env != null)
            {
                // Delegate bridges hold weak references; collect them only during shutdown.
                GC.Collect(); GC.WaitForPendingFinalizers(); Env.FullGc(); Env.Tick(); Env.Dispose(); Env = null;
            }
#endif
            IsLuaActive = false;
            if (Instance == this) Instance = null;
        }
    }
}
