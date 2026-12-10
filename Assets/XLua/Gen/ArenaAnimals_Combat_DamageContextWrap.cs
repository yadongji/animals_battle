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
    public class ArenaAnimalsCombatDamageContextWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.DamageContext);
			Utils.BeginObjectRegister(type, L, translator, 0, 2, 41, 41);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "HasTag", _m_HasTag);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "Reset", _m_Reset);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "Attacker", _g_get_Attacker);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Target", _g_get_Target);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ItemConfigId", _g_get_ItemConfigId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "Tags", _g_get_Tags);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "RawDamage", _g_get_RawDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FinalDamage", _g_get_FinalDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HealTargetAmount", _g_get_HealTargetAmount);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HealAttackerAmount", _g_get_HealAttackerAmount);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "LifeStealRatio", _g_get_LifeStealRatio);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ActualDamage", _g_get_ActualDamage);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ActualTargetHealing", _g_get_ActualTargetHealing);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ActualAttackerHealing", _g_get_ActualAttackerHealing);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FeedbackKind", _g_get_FeedbackKind);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ComboIndex", _g_get_ComboIndex);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ActionId", _g_get_ActionId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodOverride", _g_get_FoodOverride);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodAccepted", _g_get_FoodAccepted);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodPhase", _g_get_FoodPhase);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodMorphItemId", _g_get_FoodMorphItemId);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChargeTier", _g_get_ChargeTier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "FoodMorphDuration", _g_get_FoodMorphDuration);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "ChargePowerMultiplier", _g_get_ChargePowerMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "RestoreTargetStamina", _g_get_RestoreTargetStamina);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SuppressDebt", _g_get_SuppressDebt);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "WasResolved", _g_get_WasResolved);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "KnockbackDirection", _g_get_KnockbackDirection);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "KnockbackForce", _g_get_KnockbackForce);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "StatusToApply", _g_get_StatusToApply);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "StatusDuration", _g_get_StatusDuration);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsBlocked", _g_get_IsBlocked);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsParried", _g_get_IsParried);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "TargetScaleDelta", _g_get_TargetScaleDelta);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "IsMelee", _g_get_IsMelee);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "WakeTarget", _g_get_WakeTarget);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SpeedMultiplier", _g_get_SpeedMultiplier);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "SpeedDuration", _g_get_SpeedDuration);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "CanBeBlocked", _g_get_CanBeBlocked);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HasVelocityOverride", _g_get_HasVelocityOverride);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "VelocityOverride", _g_get_VelocityOverride);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "HitPoint", _g_get_HitPoint);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MotionLockDuration", _g_get_MotionLockDuration);
            
			Utils.RegisterFunc(L, Utils.SETTER_IDX, "Attacker", _s_set_Attacker);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "Target", _s_set_Target);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ItemConfigId", _s_set_ItemConfigId);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "Tags", _s_set_Tags);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "RawDamage", _s_set_RawDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FinalDamage", _s_set_FinalDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "HealTargetAmount", _s_set_HealTargetAmount);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "HealAttackerAmount", _s_set_HealAttackerAmount);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "LifeStealRatio", _s_set_LifeStealRatio);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ActualDamage", _s_set_ActualDamage);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ActualTargetHealing", _s_set_ActualTargetHealing);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ActualAttackerHealing", _s_set_ActualAttackerHealing);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FeedbackKind", _s_set_FeedbackKind);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ComboIndex", _s_set_ComboIndex);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ActionId", _s_set_ActionId);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodOverride", _s_set_FoodOverride);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodAccepted", _s_set_FoodAccepted);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodPhase", _s_set_FoodPhase);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodMorphItemId", _s_set_FoodMorphItemId);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChargeTier", _s_set_ChargeTier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "FoodMorphDuration", _s_set_FoodMorphDuration);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "ChargePowerMultiplier", _s_set_ChargePowerMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "RestoreTargetStamina", _s_set_RestoreTargetStamina);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "SuppressDebt", _s_set_SuppressDebt);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "WasResolved", _s_set_WasResolved);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "KnockbackDirection", _s_set_KnockbackDirection);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "KnockbackForce", _s_set_KnockbackForce);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "StatusToApply", _s_set_StatusToApply);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "StatusDuration", _s_set_StatusDuration);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "IsBlocked", _s_set_IsBlocked);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "IsParried", _s_set_IsParried);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "TargetScaleDelta", _s_set_TargetScaleDelta);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "IsMelee", _s_set_IsMelee);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "WakeTarget", _s_set_WakeTarget);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "SpeedMultiplier", _s_set_SpeedMultiplier);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "SpeedDuration", _s_set_SpeedDuration);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "CanBeBlocked", _s_set_CanBeBlocked);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "HasVelocityOverride", _s_set_HasVelocityOverride);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "VelocityOverride", _s_set_VelocityOverride);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "HitPoint", _s_set_HitPoint);
            Utils.RegisterFunc(L, Utils.SETTER_IDX, "MotionLockDuration", _s_set_MotionLockDuration);
            
			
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
					
					var gen_ret = new ArenaAnimals.Combat.DamageContext();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.DamageContext constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_HasTag(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.EDamageTag _tag;translator.Get(L, 2, out _tag);
                    
                        var gen_ret = gen_to_be_invoked.HasTag( _tag );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_Reset(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
            
            
			    int gen_param_count = LuaAPI.lua_gettop(L);
            
                if(gen_param_count == 9&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 2)&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 3)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 4)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 5)&& translator.Assignable<ArenaAnimals.Combat.EDamageTag>(L, 6)&& translator.Assignable<UnityEngine.Vector3>(L, 7)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 8)&& LuaTypes.LUA_TBOOLEAN == LuaAPI.lua_type(L, 9)) 
                {
                    ArenaAnimals.Combat.AnimalEntity _attacker = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.AnimalEntity _target = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 3, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _itemId = LuaAPI.xlua_tointeger(L, 4);
                    float _damage = (float)LuaAPI.lua_tonumber(L, 5);
                    ArenaAnimals.Combat.EDamageTag _tags;translator.Get(L, 6, out _tags);
                    UnityEngine.Vector3 _direction;translator.Get(L, 7, out _direction);
                    float _force = (float)LuaAPI.lua_tonumber(L, 8);
                    bool _melee = LuaAPI.lua_toboolean(L, 9);
                    
                    gen_to_be_invoked.Reset( _attacker, _target, _itemId, _damage, _tags, _direction, _force, _melee );
                    
                    
                    
                    return 0;
                }
                if(gen_param_count == 8&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 2)&& translator.Assignable<ArenaAnimals.Combat.AnimalEntity>(L, 3)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 4)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 5)&& translator.Assignable<ArenaAnimals.Combat.EDamageTag>(L, 6)&& translator.Assignable<UnityEngine.Vector3>(L, 7)&& LuaTypes.LUA_TNUMBER == LuaAPI.lua_type(L, 8)) 
                {
                    ArenaAnimals.Combat.AnimalEntity _attacker = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.AnimalEntity _target = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 3, typeof(ArenaAnimals.Combat.AnimalEntity));
                    int _itemId = LuaAPI.xlua_tointeger(L, 4);
                    float _damage = (float)LuaAPI.lua_tonumber(L, 5);
                    ArenaAnimals.Combat.EDamageTag _tags;translator.Get(L, 6, out _tags);
                    UnityEngine.Vector3 _direction;translator.Get(L, 7, out _direction);
                    float _force = (float)LuaAPI.lua_tonumber(L, 8);
                    
                    gen_to_be_invoked.Reset( _attacker, _target, _itemId, _damage, _tags, _direction, _force );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.DamageContext.Reset!");
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Attacker(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Attacker);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Target(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.Push(L, gen_to_be_invoked.Target);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ItemConfigId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.ItemConfigId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_Tags(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushArenaAnimalsCombatEDamageTag(L, gen_to_be_invoked.Tags);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_RawDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.RawDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FinalDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.FinalDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HealTargetAmount(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.HealTargetAmount);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HealAttackerAmount(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.HealAttackerAmount);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_LifeStealRatio(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.LifeStealRatio);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ActualDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ActualDamage);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ActualTargetHealing(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ActualTargetHealing);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ActualAttackerHealing(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ActualAttackerHealing);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FeedbackKind(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushArenaAnimalsCombatEHitFeedbackKind(L, gen_to_be_invoked.FeedbackKind);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ComboIndex(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.ComboIndex);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ActionId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.ActionId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.FoodOverride);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodAccepted(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.FoodAccepted);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodPhase(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.FoodPhase);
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
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.FoodMorphItemId);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChargeTier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.ChargeTier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_FoodMorphDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.FoodMorphDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_ChargePowerMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.ChargePowerMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_RestoreTargetStamina(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.RestoreTargetStamina);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SuppressDebt(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.SuppressDebt);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_WasResolved(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.WasResolved);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_KnockbackDirection(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushUnityEngineVector3(L, gen_to_be_invoked.KnockbackDirection);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_KnockbackForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.KnockbackForce);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_StatusToApply(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushArenaAnimalsCombatEAnimalStatus(L, gen_to_be_invoked.StatusToApply);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_StatusDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.StatusDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsBlocked(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsBlocked);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsParried(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsParried);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_TargetScaleDelta(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.TargetScaleDelta);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_IsMelee(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.IsMelee);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_WakeTarget(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.WakeTarget);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SpeedMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SpeedMultiplier);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_SpeedDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.SpeedDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CanBeBlocked(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.CanBeBlocked);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HasVelocityOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushboolean(L, gen_to_be_invoked.HasVelocityOverride);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_VelocityOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushUnityEngineVector3(L, gen_to_be_invoked.VelocityOverride);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_HitPoint(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                translator.PushUnityEngineVector3(L, gen_to_be_invoked.HitPoint);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MotionLockDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                LuaAPI.lua_pushnumber(L, gen_to_be_invoked.MotionLockDuration);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_Attacker(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.Attacker = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_Target(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.Target = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ItemConfigId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ItemConfigId = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_Tags(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                ArenaAnimals.Combat.EDamageTag gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.Tags = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_RawDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.RawDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FinalDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FinalDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_HealTargetAmount(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.HealTargetAmount = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_HealAttackerAmount(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.HealAttackerAmount = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_LifeStealRatio(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.LifeStealRatio = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ActualDamage(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ActualDamage = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ActualTargetHealing(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ActualTargetHealing = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ActualAttackerHealing(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ActualAttackerHealing = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FeedbackKind(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                ArenaAnimals.Combat.EHitFeedbackKind gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.FeedbackKind = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ComboIndex(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ComboIndex = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ActionId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ActionId = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodOverride = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodAccepted(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodAccepted = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodPhase(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodPhase = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodMorphItemId(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodMorphItemId = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChargeTier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChargeTier = LuaAPI.xlua_tointeger(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_FoodMorphDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.FoodMorphDuration = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_ChargePowerMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.ChargePowerMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_RestoreTargetStamina(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.RestoreTargetStamina = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SuppressDebt(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SuppressDebt = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_WasResolved(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.WasResolved = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_KnockbackDirection(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                UnityEngine.Vector3 gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.KnockbackDirection = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_KnockbackForce(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.KnockbackForce = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_StatusToApply(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                ArenaAnimals.Combat.EAnimalStatus gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.StatusToApply = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_StatusDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.StatusDuration = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_IsBlocked(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.IsBlocked = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_IsParried(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.IsParried = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_TargetScaleDelta(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.TargetScaleDelta = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_IsMelee(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.IsMelee = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_WakeTarget(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.WakeTarget = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SpeedMultiplier(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SpeedMultiplier = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_SpeedDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.SpeedDuration = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_CanBeBlocked(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.CanBeBlocked = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_HasVelocityOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.HasVelocityOverride = LuaAPI.lua_toboolean(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_VelocityOverride(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                UnityEngine.Vector3 gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.VelocityOverride = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_HitPoint(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                UnityEngine.Vector3 gen_value;translator.Get(L, 2, out gen_value);
				gen_to_be_invoked.HitPoint = gen_value;
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _s_set_MotionLockDuration(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.DamageContext gen_to_be_invoked = (ArenaAnimals.Combat.DamageContext)translator.FastGetCSObj(L, 1);
                gen_to_be_invoked.MotionLockDuration = (float)LuaAPI.lua_tonumber(L, 2);
            
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 0;
        }
        
		
		
		
		
    }
}
