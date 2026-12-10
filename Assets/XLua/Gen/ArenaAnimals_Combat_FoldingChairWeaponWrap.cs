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
    public class ArenaAnimalsCombatFoldingChairWeaponWrap 
    {
        public static void __Register(RealStatePtr L)
        {
			ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			System.Type type = typeof(ArenaAnimals.Combat.FoldingChairWeapon);
			Utils.BeginObjectRegister(type, L, translator, 0, 5, 2, 0);
			
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "OnPickedUp", _m_OnPickedUp);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryMeleeAttack", _m_TryMeleeAttack);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "TryBlock", _m_TryBlock);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "AddBonusDurability", _m_AddBonusDurability);
			Utils.RegisterFunc(L, Utils.METHOD_IDX, "OnHitEntity", _m_OnHitEntity);
			
			
			Utils.RegisterFunc(L, Utils.GETTER_IDX, "CurrentDurability", _g_get_CurrentDurability);
            Utils.RegisterFunc(L, Utils.GETTER_IDX, "MaxDurability", _g_get_MaxDurability);
            
			
			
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
					
					var gen_ret = new ArenaAnimals.Combat.FoldingChairWeapon();
					translator.Push(L, gen_ret);
                    
					return 1;
				}
				
			}
			catch(System.Exception gen_e) {
				return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
			}
            return LuaAPI.luaL_error(L, "invalid arguments to ArenaAnimals.Combat.FoldingChairWeapon constructor!");
            
        }
        
		
        
		
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnPickedUp(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _holder = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                    gen_to_be_invoked.OnPickedUp( _holder );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryMeleeAttack(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _wielder = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    
                        var gen_ret = gen_to_be_invoked.TryMeleeAttack( _wielder );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_TryBlock(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _wielder = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    ArenaAnimals.Combat.DamageContext _incoming = (ArenaAnimals.Combat.DamageContext)translator.GetObject(L, 3, typeof(ArenaAnimals.Combat.DamageContext));
                    
                        var gen_ret = gen_to_be_invoked.TryBlock( _wielder, _incoming );
                        LuaAPI.lua_pushboolean(L, gen_ret);
                    
                    
                    
                    return 1;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_AddBonusDurability(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    int _extra = LuaAPI.xlua_tointeger(L, 2);
                    
                    gen_to_be_invoked.AddBonusDurability( _extra );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _m_OnHitEntity(RealStatePtr L)
        {
		    try {
            
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
            
            
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
            
            
                
                {
                    ArenaAnimals.Combat.AnimalEntity _target = (ArenaAnimals.Combat.AnimalEntity)translator.GetObject(L, 2, typeof(ArenaAnimals.Combat.AnimalEntity));
                    UnityEngine.Vector3 _point;translator.Get(L, 3, out _point);
                    
                    gen_to_be_invoked.OnHitEntity( _target, _point );
                    
                    
                    
                    return 0;
                }
                
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            
        }
        
        
        
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_CurrentDurability(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.CurrentDurability);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        [MonoPInvokeCallbackAttribute(typeof(LuaCSFunction))]
        static int _g_get_MaxDurability(RealStatePtr L)
        {
		    try {
                ObjectTranslator translator = ObjectTranslatorPool.Instance.Find(L);
			
                ArenaAnimals.Combat.FoldingChairWeapon gen_to_be_invoked = (ArenaAnimals.Combat.FoldingChairWeapon)translator.FastGetCSObj(L, 1);
                LuaAPI.xlua_pushinteger(L, gen_to_be_invoked.MaxDurability);
            } catch(System.Exception gen_e) {
                return LuaAPI.luaL_error(L, "c# exception:" + gen_e);
            }
            return 1;
        }
        
        
        
		
		
		
		
    }
}
