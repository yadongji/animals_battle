#if USE_UNI_LUA
using LuaAPI = UniLua.Lua;
using RealStatePtr = UniLua.ILuaState;
using LuaCSFunction = UniLua.CSharpFunctionDelegate;
#else
using LuaAPI = XLua.LuaDLL.Lua;
using RealStatePtr = System.IntPtr;
using LuaCSFunction = XLua.LuaDLL.lua_CSFunction;
#endif

using XLua;
using System.Collections.Generic;


namespace XLua.CSObjectWrap
{
    using Utils = XLua.Utils;
    
    public class ArenaAnimalsCombatEAnimalStatusWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(ArenaAnimals.Combat.EAnimalStatus), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(ArenaAnimals.Combat.EAnimalStatus), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(ArenaAnimals.Combat.EAnimalStatus), L, null, 11, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Normal", ArenaAnimals.Combat.EAnimalStatus.Normal);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Stun", ArenaAnimals.Combat.EAnimalStatus.Stun);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Sleep", ArenaAnimals.Combat.EAnimalStatus.Sleep);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Crushed", ArenaAnimals.Combat.EAnimalStatus.Crushed);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Stuck", ArenaAnimals.Combat.EAnimalStatus.Stuck);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Exhausted", ArenaAnimals.Combat.EAnimalStatus.Exhausted);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Fear", ArenaAnimals.Combat.EAnimalStatus.Fear);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Lag460", ArenaAnimals.Combat.EAnimalStatus.Lag460);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Slipping", ArenaAnimals.Combat.EAnimalStatus.Slipping);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Thrown", ArenaAnimals.Combat.EAnimalStatus.Thrown);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(ArenaAnimals.Combat.EAnimalStatus), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushArenaAnimalsCombatEAnimalStatus(L, (ArenaAnimals.Combat.EAnimalStatus)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "Normal"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Normal);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Stun"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Stun);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Sleep"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Sleep);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Crushed"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Crushed);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Stuck"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Stuck);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Exhausted"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Exhausted);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Fear"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Fear);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Lag460"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Lag460);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Slipping"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Slipping);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Thrown"))
                {
                    translator.PushArenaAnimalsCombatEAnimalStatus(L, ArenaAnimals.Combat.EAnimalStatus.Thrown);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for ArenaAnimals.Combat.EAnimalStatus!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for ArenaAnimals.Combat.EAnimalStatus! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class ArenaAnimalsCombatEMatchPhaseWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(ArenaAnimals.Combat.EMatchPhase), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(ArenaAnimals.Combat.EMatchPhase), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(ArenaAnimals.Combat.EMatchPhase), L, null, 7, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Boot", ArenaAnimals.Combat.EMatchPhase.Boot);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Lobby", ArenaAnimals.Combat.EMatchPhase.Lobby);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CardDraft", ArenaAnimals.Combat.EMatchPhase.CardDraft);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Combat", ArenaAnimals.Combat.EMatchPhase.Combat);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "RoundEnd", ArenaAnimals.Combat.EMatchPhase.RoundEnd);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "MatchSummary", ArenaAnimals.Combat.EMatchPhase.MatchSummary);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(ArenaAnimals.Combat.EMatchPhase), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushArenaAnimalsCombatEMatchPhase(L, (ArenaAnimals.Combat.EMatchPhase)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "Boot"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.Boot);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Lobby"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.Lobby);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CardDraft"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.CardDraft);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Combat"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.Combat);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "RoundEnd"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.RoundEnd);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "MatchSummary"))
                {
                    translator.PushArenaAnimalsCombatEMatchPhase(L, ArenaAnimals.Combat.EMatchPhase.MatchSummary);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for ArenaAnimals.Combat.EMatchPhase!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for ArenaAnimals.Combat.EMatchPhase! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class ArenaAnimalsCombatEDamageTagWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(ArenaAnimals.Combat.EDamageTag), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(ArenaAnimals.Combat.EDamageTag), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(ArenaAnimals.Combat.EDamageTag), L, null, 13, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "None", ArenaAnimals.Combat.EDamageTag.None);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Physical", ArenaAnimals.Combat.EDamageTag.Physical);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Smelly", ArenaAnimals.Combat.EDamageTag.Smelly);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Debt", ArenaAnimals.Combat.EDamageTag.Debt);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Fear", ArenaAnimals.Combat.EDamageTag.Fear);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Water", ArenaAnimals.Combat.EDamageTag.Water);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Food", ArenaAnimals.Combat.EDamageTag.Food);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CyberLag", ArenaAnimals.Combat.EDamageTag.CyberLag);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Slip", ArenaAnimals.Combat.EDamageTag.Slip);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "WallSlam", ArenaAnimals.Combat.EDamageTag.WallSlam);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "BodySlam", ArenaAnimals.Combat.EDamageTag.BodySlam);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "CardEffect", ArenaAnimals.Combat.EDamageTag.CardEffect);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(ArenaAnimals.Combat.EDamageTag), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushArenaAnimalsCombatEDamageTag(L, (ArenaAnimals.Combat.EDamageTag)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "None"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.None);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Physical"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Physical);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Smelly"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Smelly);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Debt"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Debt);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Fear"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Fear);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Water"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Water);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Food"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Food);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CyberLag"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.CyberLag);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Slip"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.Slip);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "WallSlam"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.WallSlam);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "BodySlam"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.BodySlam);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "CardEffect"))
                {
                    translator.PushArenaAnimalsCombatEDamageTag(L, ArenaAnimals.Combat.EDamageTag.CardEffect);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for ArenaAnimals.Combat.EDamageTag!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for ArenaAnimals.Combat.EDamageTag! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
    public class ArenaAnimalsCombatEHitFeedbackKindWrap
    {
		public static void __Register(RealStatePtr L)
        {
		    ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
		    Utils.BeginObjectRegister(typeof(ArenaAnimals.Combat.EHitFeedbackKind), L, translator, 0, 0, 0, 0);
			Utils.EndObjectRegister(typeof(ArenaAnimals.Combat.EHitFeedbackKind), L, translator, null, null, null, null, null);
			
			Utils.BeginClassRegister(typeof(ArenaAnimals.Combat.EHitFeedbackKind), L, null, 8, 0, 0);

            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "None", ArenaAnimals.Combat.EHitFeedbackKind.None);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "LightMelee", ArenaAnimals.Combat.EHitFeedbackKind.LightMelee);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "HeavyMelee", ArenaAnimals.Combat.EHitFeedbackKind.HeavyMelee);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Weapon", ArenaAnimals.Combat.EHitFeedbackKind.Weapon);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "Item", ArenaAnimals.Combat.EHitFeedbackKind.Item);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "WallSlam", ArenaAnimals.Combat.EHitFeedbackKind.WallSlam);
            
            Utils.RegisterObject(L, translator, Utils.CLS_IDX, "BodySlam", ArenaAnimals.Combat.EHitFeedbackKind.BodySlam);
            

			Utils.RegisterFunc(L, Utils.CLS_IDX, "__CastFrom", __CastFrom);
            
            Utils.EndClassRegister(typeof(ArenaAnimals.Combat.EHitFeedbackKind), L, translator);
        }
		
		[MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CastFrom(RealStatePtr L)
		{
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			LuaTypes lua_type = LuaAPI.lua_type(L, 1);
            if (lua_type == LuaTypes.LUA_TNUMBER)
            {
                translator.PushArenaAnimalsCombatEHitFeedbackKind(L, (ArenaAnimals.Combat.EHitFeedbackKind)LuaAPI.xlua_tointeger(L, 1));
            }
			
            else if(lua_type == LuaTypes.LUA_TSTRING)
            {

			    if (LuaAPI.xlua_is_eq_str(L, 1, "None"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.None);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "LightMelee"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.LightMelee);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "HeavyMelee"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.HeavyMelee);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Weapon"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.Weapon);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "Item"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.Item);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "WallSlam"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.WallSlam);
                }
				else if (LuaAPI.xlua_is_eq_str(L, 1, "BodySlam"))
                {
                    translator.PushArenaAnimalsCombatEHitFeedbackKind(L, ArenaAnimals.Combat.EHitFeedbackKind.BodySlam);
                }
				else
                {
                    return LuaAPI.luaL_error(L, "invalid string for ArenaAnimals.Combat.EHitFeedbackKind!");
                }

            }
			
            else
            {
                return LuaAPI.luaL_error(L, "invalid lua type for ArenaAnimals.Combat.EHitFeedbackKind! Expect number or string, got + " + lua_type);
            }

            return 1;
		}
	}
    
}