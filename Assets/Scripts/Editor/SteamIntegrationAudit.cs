using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArenaAnimals.Editor
{
    public static class SteamIntegrationAudit
    {
        public static void VerifyCompilation()
        {
            bool steam=false,fizzy=false,mirror=false,xlua=false;
#if ENABLE_STEAMWORKS
            steam=true;
#endif
#if ENABLE_FIZZY_STEAMWORKS
            fizzy=true;
#endif
#if ENABLE_MIRROR
            mirror=true;
#endif
#if ENABLE_XLUA
            xlua=true;
#endif
            bool loaded=AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name=="FizzySteamworks");
            if(loaded!=(steam&&fizzy&&mirror))throw new Exception("Fizzy assembly guard does not match enabled feature macros.");
            string report=$"PASS steam={steam} fizzy={fizzy} mirror={mirror} xlua={xlua} loadedFizzy={loaded}\n";
            Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/steam-compile-audit.txt",report);Debug.Log("[SteamIntegrationAudit] "+report);
        }
    }
}
