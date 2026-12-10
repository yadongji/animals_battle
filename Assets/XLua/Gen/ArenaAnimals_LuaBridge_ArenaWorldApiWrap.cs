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
    public class ArenaAnimalsLuaBridgeArenaWorldApiWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.LuaBridge.ArenaWorldApi);
			Utils.BeginObjectRegister(type, L, translator, 0, 0, 0, 0);
			
			
			
			
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 15, 10, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "GetActor", _m_GetActor_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "IsAllowedCard", _m_IsAllowedCard_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "TryUseDraftReroll", _m_TryUseDraftReroll_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "GrantDraftCard", _m_GrantDraftCard_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SetDraftOffer", _m_SetDraftOffer_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "ConfirmDraft", _m_ConfirmDraft_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "EquipActorCards", _m_EquipActorCards_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SpawnCardItem", _m_SpawnCardItem_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "Pulse", _m_Pulse_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SpawnGroundItem", _m_SpawnGroundItem_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "ShowAirdrop", _m_ShowAirdrop_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "DropItem", _m_DropItem_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "DropBuffBall", _m_DropBuffBall_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "DropOverloadBall", _m_DropOverloadBall_xlua_st_);
            
			
            
			Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "InCombat", _g_get_InCombat);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "ProgressionEnabled", _g_get_ProgressionEnabled);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "PlayerCount", _g_get_PlayerCount);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "DraftId", _g_get_DraftId);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "Phase", _g_get_Phase);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "Radius", _g_get_Radius);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "MaxThrowDistance", _g_get_MaxThrowDistance);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "AirdropInterval", _g_get_AirdropInterval);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "AirdropWarning", _g_get_AirdropWarning);
            Utils.RegisterFunc(L, Utils.CLS_GETTER_IDX, "AliveCount", _g_get_AliveCount);
            
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            return LuaAPI.luaL_error(L, "ArenaAnimals.LuaBridge.ArenaWorldApi does not have a constructor!");
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_GetActor_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    int _id = LuaAPI.xlua_tointeger(L, 1);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor( _id );
                        translator.Push(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_IsAllowedCard_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _id = LuaAPI.xlua_tointeger(L, 1);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.IsAllowedCard( _id );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryUseDraftReroll_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _draftId = LuaAPI.xlua_tointeger(L, 1);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.TryUseDraftReroll( _draftId );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_GrantDraftCard_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _id = LuaAPI.xlua_tointeger(L, 1);
                    int _card = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.GrantDraftCard( _id, _card );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetDraftOffer_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _a = LuaAPI.xlua_tointeger(L, 1);
                    int _b = LuaAPI.xlua_tointeger(L, 2);
                    int _c = LuaAPI.xlua_tointeger(L, 3);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.SetDraftOffer( _a, _b, _c );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ConfirmDraft_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _draftId = LuaAPI.xlua_tointeger(L, 1);
                    int _card = LuaAPI.xlua_tointeger(L, 2);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.ConfirmDraft( _draftId, _card );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_EquipActorCards_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _id = LuaAPI.xlua_tointeger(L, 1);
                    int _a = LuaAPI.xlua_tointeger(L, 2);
                    int _b = LuaAPI.xlua_tointeger(L, 3);
                    int _c = LuaAPI.xlua_tointeger(L, 4);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.EquipActorCards( _id, _a, _b, _c );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SpawnCardItem_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _ownerId = LuaAPI.xlua_tointeger(L, 1);
                    int _itemId = LuaAPI.xlua_tointeger(L, 2);
                    float _angle = (float)LuaAPI.lua_tonumber(L, 3);
                    float _speed = (float)LuaAPI.lua_tonumber(L, 4);
                    float _lift = (float)LuaAPI.lua_tonumber(L, 5);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.SpawnCardItem( _ownerId, _itemId, _angle, _speed, _lift );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Pulse_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    int _ownerId = LuaAPI.xlua_tointeger(L, 1);
                    UnityEngine.Vector3 _position;translator.Get(L, 2, out _position);
                    float _radius = (float)LuaAPI.lua_tonumber(L, 3);
                    float _damage = (float)LuaAPI.lua_tonumber(L, 4);
                    float _force = (float)LuaAPI.lua_tonumber(L, 5);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.Pulse( _ownerId, _position, _radius, _damage, _force );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SpawnGroundItem_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _ownerId = LuaAPI.xlua_tointeger(L, 1);
                    int _itemId = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = ArenaAnimals.LuaBridge.ArenaWorldApi.SpawnGroundItem( _ownerId, _itemId );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ShowAirdrop_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _eventId = LuaAPI.xlua_tointeger(L, 1);
                    float _remaining = (float)LuaAPI.lua_tonumber(L, 2);
                    bool _warning = LuaAPI.lua_toboolean(L, 3);
                    float _effectRemaining = (float)LuaAPI.lua_tonumber(L, 4);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.ShowAirdrop( _eventId, _remaining, _warning, _effectRemaining );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_DropItem_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _itemId = LuaAPI.xlua_tointeger(L, 1);
                    float _x = (float)LuaAPI.lua_tonumber(L, 2);
                    float _z = (float)LuaAPI.lua_tonumber(L, 3);
                    float _height = (float)LuaAPI.lua_tonumber(L, 4);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.DropItem( _itemId, _x, _z, _height );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_DropBuffBall_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _kind = LuaAPI.xlua_tointeger(L, 1);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.DropBuffBall( _kind );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_DropOverloadBall_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    float _x = (float)LuaAPI.lua_tonumber(L, 1);
                    float _z = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    ArenaAnimals.LuaBridge.ArenaWorldApi.DropOverloadBall( _x, _z );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_InCombat(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushboolean(L, ArenaAnimals.LuaBridge.ArenaWorldApi.InCombat);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ProgressionEnabled(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushboolean(L, ArenaAnimals.LuaBridge.ArenaWorldApi.ProgressionEnabled);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_PlayerCount(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.xlua_pushinteger(L, ArenaAnimals.LuaBridge.ArenaWorldApi.PlayerCount);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_DraftId(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.xlua_pushinteger(L, ArenaAnimals.LuaBridge.ArenaWorldApi.DraftId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Phase(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.xlua_pushinteger(L, ArenaAnimals.LuaBridge.ArenaWorldApi.Phase);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Radius(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushnumber(L, ArenaAnimals.LuaBridge.ArenaWorldApi.Radius);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MaxThrowDistance(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushnumber(L, ArenaAnimals.LuaBridge.ArenaWorldApi.MaxThrowDistance);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_AirdropInterval(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushnumber(L, ArenaAnimals.LuaBridge.ArenaWorldApi.AirdropInterval);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_AirdropWarning(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.lua_pushnumber(L, ArenaAnimals.LuaBridge.ArenaWorldApi.AirdropWarning);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_AliveCount(RealStatePtr L)
        {
		    try {
            
			    LuaAPI.xlua_pushinteger(L, ArenaAnimals.LuaBridge.ArenaWorldApi.AliveCount);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
		
		
    }
}
