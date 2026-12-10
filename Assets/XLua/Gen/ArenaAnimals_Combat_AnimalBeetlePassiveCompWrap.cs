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
    public class ArenaAnimalsCombatAnimalBeetlePassiveCompWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.AnimalBeetlePassiveComp);
			Utils.BeginObjectRegister(type, L, translator, 0, 6, 3, 0);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "HasBall", _m_HasBall);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Initialize", _m_Initialize);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Tick", _m_Tick);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryAbility", _m_TryAbility);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "GrowBall", _m_GrowBall);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "BreakBall", _m_BreakBall);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "Ball", _g_get_Ball);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "RebuildRemaining", _g_get_RebuildRemaining);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsRebuilding", _g_get_IsRebuilding);
            
			
			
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
					
					var gen_ret = new ArenaAnimals.Combat.AnimalBeetlePassiveComp();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.AnimalBeetlePassiveComp constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_HasBall(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                        var gen_ret = gen_to_be_invoked.HasBall(  );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Initialize(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _owner = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    gen_to_be_invoked.Initialize( _owner );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Tick(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _dt = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.Tick( _dt );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryAbility(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                        var gen_ret = gen_to_be_invoked.TryAbility(  );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_GrowBall(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _amount = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.GrowBall( _amount );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_BreakBall(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.BreakBall(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Ball(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Ball);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_RebuildRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.RebuildRemaining);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsRebuilding(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalBeetlePassiveComp gen_to_be_invoked = (ArenaAnimals.Combat.AnimalBeetlePassiveComp)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsRebuilding);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
		
		
    }
}
