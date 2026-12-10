#if ENABLE_XLUA
using System;
using System.Collections.Generic;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.UI;
using UnityEngine;
using XLua;

namespace ArenaAnimals.LuaBridge
{
    public static class ArenaLuaBindings
    {
        [CSharpCallLua]
        public static List<Type> Delegates = new()
        {
            typeof(Action<DamageContext>), typeof(Action<int, int, int, Vector3>),
            typeof(Action<ArenaHudView, HudSnapshot>), typeof(Action<ArenaHudView, string>),
            typeof(Action<ArenaHudView,SpectatorSnapshot>),
            typeof(Action),typeof(Action<float>),typeof(Action<int,float,float>),typeof(Action<AnimalEntity>),typeof(Action<AnimalEntity,int>),typeof(Action<AnimalEntity,FoldingChairWeapon>),
            typeof(Action<CardDraftView,DraftSnapshot>),typeof(Action<CardDraftView,int>),typeof(Action<AirdropToastView,AirdropSnapshot>),
            typeof(Func<float,int>)
        };
        [LuaCallCSharp]
        public static List<Type> Types = new()
        {
            typeof(DamageContext), typeof(AnimalEntity), typeof(ArenaHudView), typeof(HudSnapshot),
            typeof(SpectatorSnapshot),
            typeof(AnimalBeetlePassiveComp),typeof(AnimalCatPassiveComp),typeof(AnimalSeagullPassiveComp),typeof(AnimalEffects),typeof(ArenaAnimals.Config.P0BGameplayTuning),
            typeof(List<int>), typeof(EAnimalStatus), typeof(EMatchPhase), typeof(EDamageTag), typeof(Vector3),
            typeof(ArenaWorldApi),typeof(AnimalRoguelikeComp),typeof(AnimalStaminaComp),typeof(FoldingChairWeapon),
            typeof(LuaCombatBridge),typeof(EHitFeedbackKind),
            typeof(CardDraftView),typeof(DraftSnapshot),typeof(AirdropToastView),typeof(AirdropSnapshot)
        };
    }
}
#endif
