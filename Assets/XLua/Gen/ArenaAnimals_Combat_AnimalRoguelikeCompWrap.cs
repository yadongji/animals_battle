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
    public class ArenaAnimalsCombatAnimalRoguelikeCompWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.AnimalRoguelikeComp);
			Utils.BeginObjectRegister(type, L, translator, 0, 1, 12, 12);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ResetModifiers", _m_ResetModifiers);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "Registered", _g_get_Registered);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HoldDurationMultiplier", _g_get_HoldDurationMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ThrowDistanceOverride", _g_get_ThrowDistanceOverride);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "PreventKnockback", _g_get_PreventKnockback);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "InfiniteStamina", _g_get_InfiniteStamina);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ShowLastHpBadge", _g_get_ShowLastHpBadge);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "PddLockRemaining", _g_get_PddLockRemaining);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "PddCooldownRemaining", _g_get_PddCooldownRemaining);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CarnivalBuffRemaining", _g_get_CarnivalBuffRemaining);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "OverloadStacks", _g_get_OverloadStacks);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "OverloadMoveMultiplier", _g_get_OverloadMoveMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "OverloadAttackMultiplier", _g_get_OverloadAttackMultiplier);
            
			Utils.RegisterFunc(L, Utils.SETTER_IDX, "Registered", _s_set_Registered);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "HoldDurationMultiplier", _s_set_HoldDurationMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ThrowDistanceOverride", _s_set_ThrowDistanceOverride);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "PreventKnockback", _s_set_PreventKnockback);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "InfiniteStamina", _s_set_InfiniteStamina);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ShowLastHpBadge", _s_set_ShowLastHpBadge);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "PddLockRemaining", _s_set_PddLockRemaining);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "PddCooldownRemaining", _s_set_PddCooldownRemaining);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CarnivalBuffRemaining", _s_set_CarnivalBuffRemaining);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "OverloadStacks", _s_set_OverloadStacks);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "OverloadMoveMultiplier", _s_set_OverloadMoveMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "OverloadAttackMultiplier", _s_set_OverloadAttackMultiplier);
            
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 1, 0, 0);
			
			
            
			
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            
			try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
				if(LuaAPI.lua_gettop(L) == 1)
				{
					
					var gen_ret = new ArenaAnimals.Combat.AnimalRoguelikeComp();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.AnimalRoguelikeComp constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ResetModifiers(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.ResetModifiers(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Registered(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.Registered);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HoldDurationMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.HoldDurationMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ThrowDistanceOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ThrowDistanceOverride);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_PreventKnockback(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.PreventKnockback);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_InfiniteStamina(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.InfiniteStamina);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ShowLastHpBadge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.ShowLastHpBadge);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_PddLockRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.PddLockRemaining);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_PddCooldownRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.PddCooldownRemaining);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CarnivalBuffRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CarnivalBuffRemaining);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_OverloadStacks(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.OverloadStacks);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_OverloadMoveMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.OverloadMoveMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_OverloadAttackMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.OverloadAttackMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_Registered(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.Registered = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_HoldDurationMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.HoldDurationMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ThrowDistanceOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ThrowDistanceOverride = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_PreventKnockback(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.PreventKnockback = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_InfiniteStamina(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.InfiniteStamina = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ShowLastHpBadge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ShowLastHpBadge = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_PddLockRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.PddLockRemaining = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_PddCooldownRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.PddCooldownRemaining = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CarnivalBuffRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CarnivalBuffRemaining = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_OverloadStacks(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.OverloadStacks = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_OverloadMoveMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.OverloadMoveMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_OverloadAttackMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalRoguelikeComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalRoguelikeComp)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.OverloadAttackMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
		
		
		
		
    }
}
