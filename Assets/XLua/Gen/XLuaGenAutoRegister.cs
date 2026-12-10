#if USE_UNI_LUA
using LuaAPI = UniLua.Lua;
using RealStatePtr = UniLua.ILuaState;
using LuaCSFunction = UniLua.CSharpFunctionDelegate;
#else
using LuaAPI = XLua.LuaDLL.Lua;
using RealStatePtr = System.IntPtr;
using LuaCSFunction = XLua.LuaDLL.lua_CSFunction;
#endif

using System;
using System.Collections.Generic;
using System.Reflection;


namespace XLua.CSObjectWrap
{
    public class XLua_Gen_Initer_Register__
	{
        
        
        static void wrapInit0(LuaEnv luaenv, ObjectTranslator translator)
        {
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.DamageContext), ArenaAnimalsCombatDamageContextWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalEntity), ArenaAnimalsCombatAnimalEntityWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.UI.ArenaHudView), ArenaAnimalsUIArenaHudViewWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Core.HudSnapshot), ArenaAnimalsCoreHudSnapshotWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Core.SpectatorSnapshot), ArenaAnimalsCoreSpectatorSnapshotWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalBeetlePassiveComp), ArenaAnimalsCombatAnimalBeetlePassiveCompWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalCatPassiveComp), ArenaAnimalsCombatAnimalCatPassiveCompWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalSeagullPassiveComp), ArenaAnimalsCombatAnimalSeagullPassiveCompWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalEffects), ArenaAnimalsCombatAnimalEffectsWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Config.P0BGameplayTuning), ArenaAnimalsConfigP0BGameplayTuningWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(System.Collections.Generic.List<int>), SystemCollectionsGenericList_1_SystemInt32_Wrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.EAnimalStatus), ArenaAnimalsCombatEAnimalStatusWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.EMatchPhase), ArenaAnimalsCombatEMatchPhaseWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.EDamageTag), ArenaAnimalsCombatEDamageTagWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(UnityEngine.Vector3), UnityEngineVector3Wrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.LuaBridge.ArenaWorldApi), ArenaAnimalsLuaBridgeArenaWorldApiWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalRoguelikeComp), ArenaAnimalsCombatAnimalRoguelikeCompWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.AnimalStaminaComp), ArenaAnimalsCombatAnimalStaminaCompWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.FoldingChairWeapon), ArenaAnimalsCombatFoldingChairWeaponWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.LuaBridge.LuaCombatBridge), ArenaAnimalsLuaBridgeLuaCombatBridgeWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Combat.EHitFeedbackKind), ArenaAnimalsCombatEHitFeedbackKindWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.UI.CardDraftView), ArenaAnimalsUICardDraftViewWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Core.DraftSnapshot), ArenaAnimalsCoreDraftSnapshotWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.UI.AirdropToastView), ArenaAnimalsUIAirdropToastViewWrap.__Register);
        
        
            translator.DelayWrapLoader(typeof(ArenaAnimals.Core.AirdropSnapshot), ArenaAnimalsCoreAirdropSnapshotWrap.__Register);
        
        
        
        }
        
        public static void Init(LuaEnv luaenv, ObjectTranslator translator)
        {
            
            wrapInit0(luaenv, translator);
            
            
        }
	}
}

namespace XLua
{
	internal partial class InternalGlobals_Gen
    {
	    
        private delegate bool TryArrayGet(Type type, RealStatePtr L, ObjectTranslator translator, object obj, int index);
        private delegate bool TryArraySet(Type type, RealStatePtr L, ObjectTranslator translator, object obj, int array_idx, int obj_idx);
	    private static void Init(
            out Dictionary<Type, IEnumerable<MethodInfo>> extensionMethodMap,
            out TryArrayGet genTryArrayGetPtr,
            out TryArraySet genTryArraySetPtr)
		{
            XLua.LuaEnv.AddIniter(XLua.CSObjectWrap.XLua_Gen_Initer_Register__.Init);
            XLua.LuaEnv.AddIniter(XLua.ObjectTranslator_Gen.Init);
		    extensionMethodMap = new Dictionary<Type, IEnumerable<MethodInfo>>()
			{
			    
			};
			
            genTryArrayGetPtr = StaticLuaCallbacks_Wrap.__tryArrayGet;
            genTryArraySetPtr = StaticLuaCallbacks_Wrap.__tryArraySet;
		}
	}
}
