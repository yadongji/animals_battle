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
    public class ArenaAnimalsUIArenaHudViewWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.UI.ArenaHudView);
			Utils.BeginObjectRegister(type, L, translator, 0, 7, 2, 0);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Initialize", _m_Initialize);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetSpectatorHud", _m_SetSpectatorHud);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "RequestStart", _m_RequestStart);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "RequestContinue", _m_RequestContinue);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetAnimalGaugeCaption", _m_SetAnimalGaugeCaption);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetProgressionHud", _m_SetProgressionHud);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetHud", _m_SetHud);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "SpectatorVisible", _g_get_SpectatorVisible);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SpectatorTitle", _g_get_SpectatorTitle);
            
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 1, 1, 0);
			
			
            
			Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "SharedFont", _g_get_SharedFont);
            
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            
			try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
				if(LuaAPI.lua_gettop(L) == 1)
				{
					
					var gen_ret = new ArenaAnimals.UI.ArenaHudView();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.UI.ArenaHudView constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Initialize(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.Initialize(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetSpectatorHud(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    bool _visible = LuaAPI.lua_toboolean(L, 2);
                    string _title = LuaAPI.lua_tostring(L, 3);
                    string _keys = LuaAPI.lua_tostring(L, 4);
                    
                    gen_to_be_invoked.SetSpectatorHud( _visible, _title, _keys );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RequestStart(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _animalId = LuaAPI.xlua_tointeger(L, 2);
                    int _opponents = LuaAPI.xlua_tointeger(L, 3);
                    
                    gen_to_be_invoked.RequestStart( _animalId, _opponents );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RequestContinue(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                    gen_to_be_invoked.RequestContinue(  );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetAnimalGaugeCaption(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _caption = LuaAPI.lua_tostring(L, 2);
                    
                    gen_to_be_invoked.SetAnimalGaugeCaption( _caption );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetProgressionHud(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _cards = LuaAPI.lua_tostring(L, 2);
                    string _standings = LuaAPI.lua_tostring(L, 3);
                    string _continueCaption = LuaAPI.lua_tostring(L, 4);
                    
                    gen_to_be_invoked.SetProgressionHud( _cards, _standings, _continueCaption );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetHud(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    string _title = LuaAPI.lua_tostring(L, 2);
                    float _hp = (float)LuaAPI.lua_tonumber(L, 3);
                    float _maxHp = (float)LuaAPI.lua_tonumber(L, 4);
                    float _stamina = (float)LuaAPI.lua_tonumber(L, 5);
                    float _gauge = (float)LuaAPI.lua_tonumber(L, 6);
                    string _score = LuaAPI.lua_tostring(L, 7);
                    string _state = LuaAPI.lua_tostring(L, 8);
                    string _result = LuaAPI.lua_tostring(L, 9);
                    bool _ended = LuaAPI.lua_toboolean(L, 10);
                    
                    gen_to_be_invoked.SetHud( _title, _hp, _maxHp, _stamina, _gauge, _score, _state, _result, _ended );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SharedFont(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			    translator.Push(L, ArenaAnimals.UI.ArenaHudView.SharedFont);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SpectatorVisible(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.SpectatorVisible);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SpectatorTitle(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.UI.ArenaHudView gen_to_be_invoked = (ArenaAnimals.UI.ArenaHudView)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushstring(L, gen_to_be_invoked.SpectatorTitle);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
		
		
    }
}
