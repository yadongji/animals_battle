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
    public class ArenaAnimalsConfigP0BGameplayTuningWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Config.P0BGameplayTuning);
			Utils.BeginObjectRegister(type, L, translator, 0, 0, 32, 32);
			
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "SleepHealInterval", _g_get_SleepHealInterval);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SleepHealFraction", _g_get_SleepHealFraction);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallMaxScale", _g_get_BallMaxScale);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallGrowthRate", _g_get_BallGrowthRate);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallSpeed", _g_get_BallSpeed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallDamage", _g_get_BallDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallKnockback", _g_get_BallKnockback);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BallRebuildTime", _g_get_BallRebuildTime);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "BeetleExposedDamage", _g_get_BeetleExposedDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatThreatRadius", _g_get_CatThreatRadius);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatGaugeRate", _g_get_CatGaugeRate);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatHitGauge", _g_get_CatHitGauge);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatPulseRadius", _g_get_CatPulseRadius);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatPulseForce", _g_get_CatPulseForce);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatRecoil", _g_get_CatRecoil);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatCooldown", _g_get_CatCooldown);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CatPulseStun", _g_get_CatPulseStun);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullDuration", _g_get_GullDuration);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullSpeed", _g_get_GullSpeed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullHeight", _g_get_GullHeight);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullCooldown", _g_get_GullCooldown);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullMissStuck", _g_get_GullMissStuck);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullImpactDamage", _g_get_GullImpactDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GullImpactForce", _g_get_GullImpactForce);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodGroundCap", _g_get_FoodGroundCap);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodInterval", _g_get_FoodInterval);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodTelegraph", _g_get_FoodTelegraph);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChairHealInterval", _g_get_ChairHealInterval);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChairHealPerSecond", _g_get_ChairHealPerSecond);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChairStaminaPerTick", _g_get_ChairStaminaPerTick);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChairStun", _g_get_ChairStun);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChairCooldown", _g_get_ChairCooldown);
            
			Utils.RegisterFunc(L, Utils.SETTER_IDX, "SleepHealInterval", _s_set_SleepHealInterval);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "SleepHealFraction", _s_set_SleepHealFraction);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallMaxScale", _s_set_BallMaxScale);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallGrowthRate", _s_set_BallGrowthRate);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallSpeed", _s_set_BallSpeed);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallDamage", _s_set_BallDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallKnockback", _s_set_BallKnockback);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BallRebuildTime", _s_set_BallRebuildTime);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "BeetleExposedDamage", _s_set_BeetleExposedDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatThreatRadius", _s_set_CatThreatRadius);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatGaugeRate", _s_set_CatGaugeRate);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatHitGauge", _s_set_CatHitGauge);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatPulseRadius", _s_set_CatPulseRadius);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatPulseForce", _s_set_CatPulseForce);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatRecoil", _s_set_CatRecoil);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatCooldown", _s_set_CatCooldown);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CatPulseStun", _s_set_CatPulseStun);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullDuration", _s_set_GullDuration);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullSpeed", _s_set_GullSpeed);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullHeight", _s_set_GullHeight);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullCooldown", _s_set_GullCooldown);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullMissStuck", _s_set_GullMissStuck);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullImpactDamage", _s_set_GullImpactDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "GullImpactForce", _s_set_GullImpactForce);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodGroundCap", _s_set_FoodGroundCap);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodInterval", _s_set_FoodInterval);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodTelegraph", _s_set_FoodTelegraph);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChairHealInterval", _s_set_ChairHealInterval);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChairHealPerSecond", _s_set_ChairHealPerSecond);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChairStaminaPerTick", _s_set_ChairStaminaPerTick);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChairStun", _s_set_ChairStun);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChairCooldown", _s_set_ChairCooldown);
            
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 1, 1, 0);
			
			
            
			Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "Current", _g_get_Current);
            
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            
			try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
				if(LuaAPI.lua_gettop(L) == 1)
				{
					
					var gen_ret = new ArenaAnimals.Config.P0BGameplayTuning();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Config.P0BGameplayTuning constructor!");
            
        }
        
		
        
		
        
        
        
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Current(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    translator.Push(L, ArenaAnimals.Config.P0BGameplayTuning.Current);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SleepHealInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SleepHealInterval);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SleepHealFraction(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SleepHealFraction);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallMaxScale(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallMaxScale);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallGrowthRate(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallGrowthRate);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallSpeed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallKnockback(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallKnockback);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BallRebuildTime(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BallRebuildTime);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_BeetleExposedDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.BeetleExposedDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatThreatRadius(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatThreatRadius);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatGaugeRate(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatGaugeRate);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatHitGauge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatHitGauge);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatPulseRadius(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatPulseRadius);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatPulseForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatPulseForce);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatRecoil(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatRecoil);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatCooldown);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CatPulseStun(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CatPulseStun);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullSpeed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullHeight(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullHeight);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullCooldown);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullMissStuck(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullMissStuck);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullImpactDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullImpactDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GullImpactForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GullImpactForce);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodGroundCap(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.FoodGroundCap);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.FoodInterval);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodTelegraph(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.FoodTelegraph);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChairHealInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChairHealInterval);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChairHealPerSecond(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChairHealPerSecond);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChairStaminaPerTick(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChairStaminaPerTick);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChairStun(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChairStun);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChairCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChairCooldown);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SleepHealInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SleepHealInterval = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SleepHealFraction(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SleepHealFraction = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallMaxScale(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallMaxScale = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallGrowthRate(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallGrowthRate = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallSpeed = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallKnockback(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallKnockback = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BallRebuildTime(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BallRebuildTime = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_BeetleExposedDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.BeetleExposedDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatThreatRadius(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatThreatRadius = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatGaugeRate(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatGaugeRate = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatHitGauge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatHitGauge = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatPulseRadius(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatPulseRadius = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatPulseForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatPulseForce = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatRecoil(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatRecoil = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatCooldown = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CatPulseStun(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CatPulseStun = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullDuration = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullSpeed = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullHeight(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullHeight = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullCooldown = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullMissStuck(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullMissStuck = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullImpactDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullImpactDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_GullImpactForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.GullImpactForce = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodGroundCap(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodGroundCap = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodInterval = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodTelegraph(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodTelegraph = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChairHealInterval(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChairHealInterval = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChairHealPerSecond(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChairHealPerSecond = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChairStaminaPerTick(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChairStaminaPerTick = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChairStun(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChairStun = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChairCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Config.P0BGameplayTuning gen_to_be_invoked = (ArenaAnimals.Config.P0BGameplayTuning)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChairCooldown = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
		
		
		
		
    }
}
