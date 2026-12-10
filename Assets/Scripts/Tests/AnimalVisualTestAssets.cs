using UnityEngine;

namespace ArenaAnimals.Tests
{
    // Small deterministic verification fixtures; loaded only by the opt-in visual integration suite.
    public sealed class AnimalVisualTestAssets : ScriptableObject
    {
        public GameObject ImportedFbx, PhysicsModel, SkinnedModel, AuthoredCharacter;
        public RuntimeAnimatorController WalkOnlyController, MappedController, WrongTypesController;
    }
}
