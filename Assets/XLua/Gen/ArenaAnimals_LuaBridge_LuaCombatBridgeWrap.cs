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
    public class ArenaAnimalsLuaBridgeLuaCombatBridgeWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.LuaBridge.LuaCombatBridge);
			Utils.BeginObjectRegister(type, L, translator, 0, 0, 0, 0);
			
			
			
			
			
			
			Utils.EndObjectRegister(type, L, translator, null, null,
			    null, null, null);

		    Utils.BeginClassRegister(type, L, __CreateInstance, 20, 0, 0);
			Utils.RegisterFunc(L, Utils.CLS_IDX, "ApplyAnimalRules", _m_ApplyAnimalRules_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "NotifyCardEnded", _m_NotifyCardEnded_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "NotifyCardTriggered", _m_NotifyCardTriggered_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "NotifyCardTriggeredFrom", _m_NotifyCardTriggeredFrom_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "SetCardAura", _m_SetCardAura_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnDamageResolved", _m_OnDamageResolved_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnOpponentGrabbed", _m_OnOpponentGrabbed_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnBuffPickedUp", _m_OnBuffPickedUp_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "RegisterActor", _m_RegisterActor_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "EquipCards", _m_EquipCards_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "UnregisterActor", _m_UnregisterActor_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnStatusChanged", _m_OnStatusChanged_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnDodgeOrKnockback", _m_OnDodgeOrKnockback_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnItemPickedUp", _m_OnItemPickedUp_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnWeaponBroken", _m_OnWeaponBroken_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "ApplyReactionMatrix", _m_ApplyReactionMatrix_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "RunCardDealDamageHooks", _m_RunCardDealDamageHooks_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "RunCardTakeDamageHooks", _m_RunCardTakeDamageHooks_xlua_st_);
            Utils.RegisterFunc(L, Utils.CLS_IDX, "OnItemCollide", _m_OnItemCollide_xlua_st_);
            
			
            
			
			
			
			Utils.EndClassRegister(type, L, translator);
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int __CreateInstance(RealStatePtr L)
        {
            return LuaAPI.luaL_error(L, "ArenaAnimals.LuaBridge.LuaCombatBridge does not have a constructor!");
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplyAnimalRules_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.DamageContext _ctx = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.DamageContext));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.ApplyAnimalRules( _ctx );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_NotifyCardEnded_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _entityId = LuaAPI.xlua_tointeger(L, 1);
                    int _cardId = LuaAPI.xlua_tointeger(L, 2);
                    string _shortText = LuaAPI.lua_tostring(L, 3);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardEnded( _entityId, _cardId, _shortText );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_NotifyCardTriggered_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _entityId = LuaAPI.xlua_tointeger(L, 1);
                    int _cardId = LuaAPI.xlua_tointeger(L, 2);
                    string _shortText = LuaAPI.lua_tostring(L, 3);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered( _entityId, _cardId, _shortText );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_NotifyCardTriggeredFrom_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _entityId = LuaAPI.xlua_tointeger(L, 1);
                    int _cardId = LuaAPI.xlua_tointeger(L, 2);
                    int _originEntityId = LuaAPI.xlua_tointeger(L, 3);
                    string _shortText = LuaAPI.lua_tostring(L, 4);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggeredFrom( _entityId, _cardId, _originEntityId, _shortText );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetCardAura_xlua_st_(RealStatePtr L)
        {
		    try {
            
            
            
                
                {
                    int _entityId = LuaAPI.xlua_tointeger(L, 1);
                    int _effectId = LuaAPI.xlua_tointeger(L, 2);
                    bool _active = LuaAPI.lua_toboolean(L, 3);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.SetCardAura( _entityId, _effectId, _active );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnDamageResolved_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.DamageContext _ctx = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.DamageContext));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnDamageResolved( _ctx );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnOpponentGrabbed_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnOpponentGrabbed( _actor );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnBuffPickedUp_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _kind = LuaAPI.xlua_tointeger(L, 2);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnBuffPickedUp( _actor, _kind );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RegisterActor_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.RegisterActor( _actor );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_EquipCards_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.EquipCards( _actor );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_UnregisterActor_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.UnregisterActor( _actor );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnStatusChanged_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnStatusChanged( _actor );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnDodgeOrKnockback_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _reason = LuaAPI.xlua_tointeger(L, 2);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnDodgeOrKnockback( _actor, _reason );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnItemPickedUp_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.FoldingChairWeapon _item = (ArenaAnimals.Combat.FoldingChairWeapon)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.FoldingChairWeapon));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnItemPickedUp( _actor, _item );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnWeaponBroken_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.FoldingChairWeapon _item = (ArenaAnimals.Combat.FoldingChairWeapon)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.FoldingChairWeapon));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnWeaponBroken( _actor, _item );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplyReactionMatrix_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.DamageContext _ctx = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.DamageContext));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.ApplyReactionMatrix( _ctx );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RunCardDealDamageHooks_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.DamageContext _ctx = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.DamageContext));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.RunCardDealDamageHooks( _ctx );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_RunCardTakeDamageHooks_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    ArenaAnimals.Combat.DamageContext _ctx = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 1, typeof(ArenaAnimals.Combat.DamageContext));
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.RunCardTakeDamageHooks( _ctx );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnItemCollide_xlua_st_(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
            
                
                {
                    int _thrower = LuaAPI.xlua_tointeger(L, 1);
                    int _itemA = LuaAPI.xlua_tointeger(L, 2);
                    int _itemB = LuaAPI.xlua_tointeger(L, 3);
                    UnityEngine.Vector3 _point;translator.Get(L, 4, out _point);
                    
                    ArenaAnimals.LuaBridge.LuaCombatBridge.OnItemCollide( _thrower, _itemA, _itemB, _point );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        
        
		
		
		
		
    }
}
