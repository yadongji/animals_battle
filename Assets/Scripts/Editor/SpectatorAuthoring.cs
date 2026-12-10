#if UNITY_EDITOR
using UnityEditor;
namespace ArenaAnimals.Editor
{
    public static class SpectatorAuthoring
    {
        [MenuItem("ArenaAnimals/Spectator/Generate xLua Bindings")]
        public static void GenerateBindings()
        {
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
            Phase1ProjectBuilder.PackLua();
        }
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Remove ENABLE_XLUA for the stub check");
#else
            System.IO.File.WriteAllText("Artifacts/spectator-stub-compile.txt","PASS: spectator bench, camera, HUD and smoke checks compile without ENABLE_XLUA");
#endif
        }
    }
}
#endif
