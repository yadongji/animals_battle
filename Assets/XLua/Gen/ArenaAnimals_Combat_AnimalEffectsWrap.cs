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
    public class ArenaAnimalsCombatAnimalEffectsWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.AnimalEffects);
			Utils.BeginObjectRegister(type, L, translator, 0, 0, 0, 0);
			
			
			
			
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 4, 0, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "Action", _m_Action_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Status", _m_Status_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Cue", _m_Cue_xlua_st_);
            
			
            
			
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            return LuaAPI.luaL_error(L, "ArenaAnimals.Combat.AnimalEffects does not have a constructor!");
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Action_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _action = LuaAPI.xlua_tointeger(L, 2);
                    
                    ArenaAnimals.Combat.AnimalEffects.Action( _actor, _action );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Status_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.EAnimalStatus _status;translator.Get(L, 2, out _status);
                    float _seconds = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    ArenaAnimals.Combat.AnimalEffects.Status( _actor, _status, _seconds );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Cue_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
			    int gen_param_count = LuaAPI.lua_gettop(L);
            
                if(gen_param_count == 4&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 1)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 2)&& (LuaAPI.lua_isnil(L, 3) || LuaAPI.lua_type(L, 3) == LuaTypes.LUA_TSTRING)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 4)) 
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _kind = LuaAPI.xlua_tointeger(L, 2);
                    string _text = LuaAPI.lua_tostring(L, 3);
                    float _duration = (float)LuaAPI.lua_tonumber(L, 4);
                    
                    ArenaAnimals.Combat.AnimalEffects.Cue( _actor, _kind, _text, _duration );
                    
                    
                    
                    return 0;
                }
                if(gen_param_count == 3&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 1)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 2)&& (LuaAPI.lua_isnil(L, 3) || LuaAPI.lua_type(L, 3) == LuaTypes.LUA_TSTRING)) 
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _kind = LuaAPI.xlua_tointeger(L, 2);
                    string _text = LuaAPI.lua_tostring(L, 3);
                    
                    ArenaAnimals.Combat.AnimalEffects.Cue( _actor, _kind, _text );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.AnimalEffects.Cue!");
            
        }
        
        
        
        
        
        
		
		
		
		
    }
}
