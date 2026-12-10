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
    public class ArenaAnimalsCombatAnimalEntityWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.AnimalEntity);
			Utils.BeginObjectRegister(type, L, translator, 0, 18, 49, 5);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "CanInteract", _m_CanInteract);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "OnInteract", _m_OnInteract);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Initialize", _m_Initialize);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Tick", _m_Tick);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "BeginFoodMorph", _m_BeginFoodMorph);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Consume", _m_Consume);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "HasStatus", _m_HasStatus);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetStatus", _m_SetStatus);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ClearStatus", _m_ClearStatus);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ApplyHpDelta", _m_ApplyHpDelta);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ApplySpeed", _m_ApplySpeed);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ApplyScaleDelta", _m_ApplyScaleDelta);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ApplyKnockback", _m_ApplyKnockback);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "SetCarried", _m_SetCarried);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "GetCardLevel", _m_GetCardLevel);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryTriggerEmote", _m_TryTriggerEmote);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "EquipItem", _m_EquipItem);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "ReleaseHeldItem", _m_ReleaseHeldItem);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "EntityId", _g_get_EntityId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "AnimalConfigId", _g_get_AnimalConfigId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MaxHp", _g_get_MaxHp);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CurrentHp", _g_get_CurrentHp);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MoveSpeed", _g_get_MoveSpeed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Mass", _g_get_Mass);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ThrowPower", _g_get_ThrowPower);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MaxHoldOpponentDuration", _g_get_MaxHoldOpponentDuration);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CollisionRadius", _g_get_CollisionRadius);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "StandingHeight", _g_get_StandingHeight);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MeleeDamageMultiplier", _g_get_MeleeDamageMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodMorphItemId", _g_get_FoodMorphItemId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodMorphRemaining", _g_get_FoodMorphRemaining);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsAlive", _g_get_IsAlive);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsRestingSpectator", _g_get_IsRestingSpectator);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "RestSeatIndex", _g_get_RestSeatIndex);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsCarried", _g_get_IsCarried);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsInvulnerable", _g_get_IsInvulnerable);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CanAct", _g_get_CanAct);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "RestChair", _g_get_RestChair);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "PromptText", _g_get_PromptText);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Priority", _g_get_Priority);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "InteractionPoint", _g_get_InteractionPoint);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CanBeLifted", _g_get_CanBeLifted);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CurrentStatus", _g_get_CurrentStatus);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Body", _g_get_Body);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Stamina", _g_get_Stamina);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Movement", _g_get_Movement);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Carry", _g_get_Carry);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Attack", _g_get_Attack);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Panda", _g_get_Panda);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Beetle", _g_get_Beetle);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Cat", _g_get_Cat);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Seagull", _g_get_Seagull);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Debt", _g_get_Debt);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Flight", _g_get_Flight);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "VisualRig", _g_get_VisualRig);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Roguelike", _g_get_Roguelike);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "GameplayScale", _g_get_GameplayScale);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Definition", _g_get_Definition);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HeldItem", _g_get_HeldItem);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CarriedOpponent", _g_get_CarriedOpponent);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "EquippedCardIds", _g_get_EquippedCardIds);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "EffectiveSpeed", _g_get_EffectiveSpeed);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SpecialGauge", _g_get_SpecialGauge);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ItemThrowSpeedMultiplier", _g_get_ItemThrowSpeedMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ItemThrowArcMultiplier", _g_get_ItemThrowArcMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MeleeAttackCooldown", _g_get_MeleeAttackCooldown);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ItemThrowCooldown", _g_get_ItemThrowCooldown);
            
			Utils.RegisterFunc(L, Utils.SETTER_IDX, "SpecialGauge", _s_set_SpecialGauge);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ItemThrowSpeedMultiplier", _s_set_ItemThrowSpeedMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ItemThrowArcMultiplier", _s_set_ItemThrowArcMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "MeleeAttackCooldown", _s_set_MeleeAttackCooldown);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ItemThrowCooldown", _s_set_ItemThrowCooldown);
            
			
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
					
					var gen_ret = new ArenaAnimals.Combat.AnimalEntity();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.AnimalEntity constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_CanInteract(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                        var gen_ret = gen_to_be_invoked.CanInteract( _actor );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnInteract(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _actor = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    gen_to_be_invoked.OnInteract( _actor );
                    
                    
                    
                    return 0;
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
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _entityId = LuaAPI.xlua_tointeger(L, 2);
                    int _animalConfigId = LuaAPI.xlua_tointeger(L, 3);
                    
                    gen_to_be_invoked.Initialize( _entityId, _animalConfigId );
                    
                    
                    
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
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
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
        static int _m_BeginFoodMorph(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _foodId = LuaAPI.xlua_tointeger(L, 2);
                    float _duration = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    gen_to_be_invoked.BeginFoodMorph( _foodId, _duration );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Consume(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.PlayerInputCommand _command;translator.Get(L, 2, out _command);
                    float _dt = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    gen_to_be_invoked.Consume( _command, _dt );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_HasStatus(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.EAnimalStatus _status;translator.Get(L, 2, out _status);
                    
                        var gen_ret = gen_to_be_invoked.HasStatus( _status );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetStatus(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.EAnimalStatus _status;translator.Get(L, 2, out _status);
                    float _seconds = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    gen_to_be_invoked.SetStatus( _status, _seconds );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ClearStatus(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.EAnimalStatus _status;translator.Get(L, 2, out _status);
                    
                    gen_to_be_invoked.ClearStatus( _status );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplyHpDelta(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _delta = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.ApplyHpDelta( _delta );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplySpeed(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _multiplier = (float)LuaAPI.lua_tonumber(L, 2);
                    float _seconds = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    gen_to_be_invoked.ApplySpeed( _multiplier, _seconds );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplyScaleDelta(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    float _delta = (float)LuaAPI.lua_tonumber(L, 2);
                    
                    gen_to_be_invoked.ApplyScaleDelta( _delta );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ApplyKnockback(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    UnityEngine.Vector3 _direction;translator.Get(L, 2, out _direction);
                    float _force = (float)LuaAPI.lua_tonumber(L, 3);
                    
                    gen_to_be_invoked.ApplyKnockback( _direction, _force );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_SetCarried(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    bool _value = LuaAPI.lua_toboolean(L, 2);
                    
                    gen_to_be_invoked.SetCarried( _value );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_GetCardLevel(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _cardId = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.GetCardLevel( _cardId );
                        LuaAPI.xlua_pushinteger(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryTriggerEmote(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _id = LuaAPI.xlua_tointeger(L, 2);
                    
                        var gen_ret = gen_to_be_invoked.TryTriggerEmote( _id );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_EquipItem(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.IThrowableItem _item = (ArenaAnimals.Combat.IThrowableItem)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.IThrowableItem));
                    
                    gen_to_be_invoked.EquipItem( _item );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_ReleaseHeldItem(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    
                        var gen_ret = gen_to_be_invoked.ReleaseHeldItem(  );
                        translator.PushAny(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_EntityId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.EntityId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_AnimalConfigId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.AnimalConfigId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MaxHp(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MaxHp);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CurrentHp(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CurrentHp);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MoveSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MoveSpeed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Mass(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.Mass);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ThrowPower(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ThrowPower);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MaxHoldOpponentDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MaxHoldOpponentDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CollisionRadius(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.CollisionRadius);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_StandingHeight(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.StandingHeight);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MeleeDamageMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MeleeDamageMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodMorphItemId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.FoodMorphItemId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodMorphRemaining(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.FoodMorphRemaining);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsAlive(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsAlive);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsRestingSpectator(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsRestingSpectator);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_RestSeatIndex(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.RestSeatIndex);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsCarried(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsCarried);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsInvulnerable(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsInvulnerable);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CanAct(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.CanAct);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_RestChair(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.RestChair);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_PromptText(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushstring(L, gen_to_be_invoked.PromptText);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Priority(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.Priority);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_InteractionPoint(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.PushUnityEngineVector3(L, gen_to_be_invoked.InteractionPoint);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CanBeLifted(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.CanBeLifted);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CurrentStatus(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.PushArenaAnimalsCombatEAnimalStatus(L, gen_to_be_invoked.CurrentStatus);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Body(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Body);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Stamina(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Stamina);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Movement(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Movement);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Carry(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Carry);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Attack(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Attack);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Panda(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Panda);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Beetle(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Beetle);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Cat(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Cat);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Seagull(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Seagull);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Debt(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Debt);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Flight(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Flight);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_VisualRig(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.VisualRig);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Roguelike(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Roguelike);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_GameplayScale(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.GameplayScale);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Definition(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Definition);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HeldItem(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.PushAny(L, gen_to_be_invoked.HeldItem);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CarriedOpponent(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.CarriedOpponent);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_EquippedCardIds(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.EquippedCardIds);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_EffectiveSpeed(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.EffectiveSpeed);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SpecialGauge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SpecialGauge);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ItemThrowSpeedMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ItemThrowSpeedMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ItemThrowArcMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ItemThrowArcMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MeleeAttackCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MeleeAttackCooldown);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ItemThrowCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ItemThrowCooldown);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SpecialGauge(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SpecialGauge = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ItemThrowSpeedMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ItemThrowSpeedMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ItemThrowArcMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ItemThrowArcMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_MeleeAttackCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.MeleeAttackCooldown = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ItemThrowCooldown(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.AnimalEntity gen_to_be_invoked = (ArenaAnimals.Combat.AnimalEntity)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ItemThrowCooldown = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
		
		
		
		
    }
}
