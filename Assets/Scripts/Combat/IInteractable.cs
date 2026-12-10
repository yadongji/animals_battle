using System.Collections.Generic;
using UnityEngine;
namespace ArenaAnimals.Combat
{
    public interface IInteractable
    {
        string PromptText{get;}int Priority{get;}Vector3 InteractionPoint{get;}
        bool CanInteract(AnimalEntity actor);void OnInteract(AnimalEntity actor);
    }
    public static class SceneInteractions
    {
        public static readonly List<IInteractable> Objects=new();
        public static void Register(IInteractable value){if(value!=null&&!Objects.Contains(value))Objects.Add(value);}
        public static void Unregister(IInteractable value)=>Objects.Remove(value);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset()=>Objects.Clear();
    }
}
