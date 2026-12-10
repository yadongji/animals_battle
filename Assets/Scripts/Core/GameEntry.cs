using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.UI;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.Core
{
    [DefaultExecutionOrder(-1000)]
    public sealed class GameEntry : MonoBehaviour
    {
        public static GameEntry Instance { get; private set; }
        public static bool LegacyValidation => ArenaAnimals.Tests.ArenaValidationMode.IsLegacySuite;
        public INetService NetService { get; private set; }
        public MatchFlowController Match { get; private set; }
        public XLuaManager Lua { get; private set; }
        public ClientWorldReplicator Replicator { get; private set; }
        public MultiplayerSessionController NetworkSession{get;private set;}
        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CleanupStrayEditPreviews();
            ConfigTables.Load();
            gameObject.AddComponent<ObjectPoolManager>();
#if ENABLE_MIRROR
            NetService = gameObject.AddComponent<MirrorSteamNetService>();
#else
            NetService = new LocalLoopbackNetService();
#endif
            NetService.Initialize(); NetService.StartSoloHost();
            Lua = gameObject.AddComponent<XLuaManager>(); Lua.Initialize();
            var ui = gameObject.AddComponent<UIManager>(); ui.Initialize();
            var achievements=gameObject.AddComponent<ArenaAchievementSystem>();
            achievements.SetSteamSink(new SteamAchievementSink(GetComponent<SteamRuntimeContext>()));
            Match = gameObject.AddComponent<MatchFlowController>(); Match.Initialize(NetService);
            var world = GetComponent<ArenaWorld>() ?? gameObject.AddComponent<ArenaWorld>(); world.Initialize();
            gameObject.AddComponent<ArenaMapManager>().Initialize();
            Replicator = gameObject.AddComponent<ClientWorldReplicator>(); Replicator.Initialize(NetService);
            NetworkSession=gameObject.AddComponent<MultiplayerSessionController>();NetworkSession.Initialize(NetService);
            gameObject.AddComponent<ArenaWardrobeSystem>().Initialize();
            gameObject.AddComponent<ArenaAirdropController>();
            ArenaAnimals.Presentation.ArenaThirdPersonCamera.Ensure(Camera.main);
            gameObject.AddComponent<ArenaAnimals.Presentation.SpectatorController>();
            gameObject.AddComponent<ArenaPlayerInput>();
            gameObject.AddComponent<ArenaHudView>().Initialize();gameObject.AddComponent<CombatGuidanceSource>();gameObject.AddComponent<CombatGuidanceView>().Initialize();gameObject.AddComponent<ArenaAnimals.Tests.ModularAccessoriesSmokeCheck>();gameObject.AddComponent<ArenaAnimals.Tests.ModularAccessoriesNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaMapSelectionView>().Initialize();
            gameObject.AddComponent<ArenaAnimals.Presentation.MatchPodiumPresenter>();
            gameObject.AddComponent<AchievementWallView>().Initialize();
            gameObject.AddComponent<AnimalRosterView>().Initialize();
            gameObject.AddComponent<ArenaAnimals.Tests.AllStarCombatSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.AllStarNetworkSmokeCheck>();
            gameObject.AddComponent<ChillWarmOverlayView>().Initialize();
            gameObject.AddComponent<LocalPlayerHurtFeedbackView>().Initialize();
            gameObject.AddComponent<ArenaAnimals.Presentation.ArenaKoSlowMoController>().Initialize();
            gameObject.AddComponent<CardDraftView>().Initialize();
            gameObject.AddComponent<AirdropToastView>().Initialize();
            gameObject.AddComponent<CarryWindowView>().Initialize();
            gameObject.AddComponent<EmoteWheelView>().Initialize();
            gameObject.AddComponent<MultiplayerLobbyView>().Initialize();
            gameObject.AddComponent<GameModeHubView>().Initialize();
            gameObject.AddComponent<WardrobeView>().Initialize();
            gameObject.AddComponent<NetworkStatusHudView>().Initialize(NetService);
            gameObject.AddComponent<ArenaAnimals.Tests.MultiplayerLobbySmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SteamP2PFallbackSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SteamLiveHostSmokeCheck>();
            var worldHud=ui.GetLayerRoot(EUILayer.WorldHUD).gameObject;
            worldHud.AddComponent<WorldHealthBarView>().Initialize();worldHud.AddComponent<WorldCombatTextView>().Initialize();
            worldHud.AddComponent<WorldInteractionPromptView>().Initialize();
            worldHud.AddComponent<WorldBiteEscapePromptView>().Initialize();
            worldHud.AddComponent<WorldEmoteBubbleView>().Initialize();
            gameObject.AddComponent<ArenaAnimals.Presentation.InteractionPromptSource>();
            gameObject.AddComponent<ArenaAnimals.Presentation.BitePresentationSource>();
            gameObject.AddComponent<ArenaAnimals.Tests.RoosterShoulderPromptSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PandaSpinSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SpecializedCombatSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PickupFoodSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ChairChestnutSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ChairChestnutNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CharacterFeelSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CharacterFeelNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SceneHierarchySmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.DropAirdropSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ItemBattleAudio>();
            gameObject.AddComponent<ArenaAnimals.Tests.ItemBattleBatch1SmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ItemBattleBatch1NetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ItemBattleBatch2SmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SquirrelGreedSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.GlueLiquidSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ShibaPounceSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.RoosterRangedMageSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.TntBushSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.TntBushNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.RoosterRangedMageNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ShibaPounceNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.GlueLiquidNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SquirrelGreedNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ItemBattleBatch2NetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PickupFoodNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SpecializedCombatNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PandaSpinNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Presentation.AnimalAbilityPresentation>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ComedyStatusVfxController>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ComedyLabController>();
            gameObject.AddComponent<ArenaAnimals.Tests.ComedyLabSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CatBurySmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.DurianChairSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.VisualPolishSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.OvernightMilestoneSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CarryGripSlamSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.RainbowPawsSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.StudyDeskAndLayeredRigSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CommercialPandaSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CommercialCatSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CatMobilitySkinSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CatV2StencilSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CatMobilityNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ChaosPropsSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.WardrobeSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ChaosPropVfxController>();
            gameObject.AddComponent<ArenaAnimals.Tests.PandaBossRollSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.OvernightNetworkSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Presentation.CombatParticlePool>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ArenaCombatAudio>();
            gameObject.AddComponent<ArenaAnimals.Presentation.ArenaDynamicMusicDirector>();
            gameObject.AddComponent<ArenaAnimals.Presentation.AnimalVoiceSystem>();
            gameObject.AddComponent<ArenaAnimals.Presentation.PaperPalmSwingVFX>();
            gameObject.AddComponent<ArenaAnimals.Presentation.RoguelikeFeedbackVFX>();
            gameObject.AddComponent<ArenaImpactPresentation>();
            gameObject.AddComponent<RuntimeSmokeCheck>();
            gameObject.AddComponent<WallSlamSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.AnimalVisualSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ArenaCameraSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PaperVisualSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PaperComedySmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.P0ASessionSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.P0ASessionSoakCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CombatJuiceSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.PddPalmSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.SpectatorSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.P0BSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ChargeCombatSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.ProgressiveRogueSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.CameraIronSmokeCheck>();
            gameObject.AddComponent<ArenaAnimals.Tests.P1MultiplayerAndEmoteSmokeCheck>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<ArenaAnimals.Tests.PddPalmPracticeTools>();
            gameObject.AddComponent<ArenaAnimals.Tests.SpectatorPracticeTools>();
            gameObject.AddComponent<ArenaAnimals.Tests.P0BPracticeTools>();
            gameObject.AddComponent<ArenaAnimals.Tests.ChargeCombatPracticeTools>();
            gameObject.AddComponent<ArenaAnimals.Tests.CameraIronPracticeTools>();
#endif
            Debug.Log("[GameEntry] SoloHost / MirrorKCP / PhysX / xLua / config / UI initialized.");
        }
        public void SwitchToSoloMode()
        {
            NetworkSession?.LeaveNetworkLobby();
            Replicator?.ClearAll();
            NetService?.StartSoloHost();
            Match?.StartNewMatch(true);
        }
        public void StartMultiplayerHost()
        {
            Replicator?.ClearAll();
            NetService?.StartListenServer(5);
            if(NetService.IsConnected&&!NetService.Lobby.InLobby)Match?.StartNewMatch(false);
        }
        public void JoinMultiplayerRoom(string address)
        {
            ArenaWorld.Instance?.ClearForRemoteClient();
            Replicator?.ClearAll();
            NetService?.JoinRoom(address);
        }
        public void DisbandMatchAndReturnToHub()
        {
            ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance?.ResetImmediate();
            ArenaAnimals.Presentation.MatchPodiumPresenter.Instance?.Clear();
            NetworkSession?.LeaveNetworkLobby();
            if (NetService != null && NetService.IsMultiplayerSession)
            {
                NetService.Shutdown();
                NetService.StartSoloHost();
            }
            Match?.EnterLobby();
            ArenaWorld.Instance?.ClearForRemoteClient();
            Replicator?.ClearAll();
            Lua?.ResetRound();
            EventBus.Instance.Publish(new WorldPresentationResetEvent { RoundId = Match ? Match.DraftId : 0 });
            EventBus.Instance.Publish(new HudSnapshot { Phase = (int)ArenaAnimals.Combat.EMatchPhase.Lobby, AnimalConfigId = 1001, Total = 5, TotalRounds = 3 });
            GameModeHubView.Instance?.Open();
        }
        private void Update()
        {
            NetService?.Tick(Time.deltaTime); Lua?.Tick(Time.deltaTime); Match?.Tick(Time.deltaTime);
        }
        private void OnDestroy()
        {
            if (Instance != this) return;
            GetComponent<MultiplayerLobbyView>()?.ReleaseLua();
            GetComponent<WardrobeView>()?.ReleaseLua();GetComponent<ArenaWardrobeSystem>()?.ReleaseLua();
            NetService?.Shutdown(); Lua?.Shutdown(); EventBus.Instance.ClearAll(); Instance = null;
        }
        private static void CleanupStrayEditPreviews()
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go) continue;
#if UNITY_EDITOR
                if (UnityEditor.EditorUtility.IsPersistent(go)) continue;
#endif
                if (go.name == "FiveAnimal_EditPreview_VisualOnly" || go.name.StartsWith("EditPreview_", System.StringComparison.Ordinal))
                {
                    go.SetActive(false);
                    Destroy(go);
                }
            }
        }
    }
}
