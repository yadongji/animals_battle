using UnityEngine;
using UnityEngine.EventSystems;
namespace ArenaAnimals.UI
{
    // A persistent lobby toolbar must not steal gameplay focus; only editing its input does.
    public sealed class ArenaCameraUiFocusOnSelect:MonoBehaviour,ISelectHandler,IDeselectHandler
    {
        public void OnSelect(BaseEventData data)=>ArenaCameraUiFocus.SetFocus(GetInstanceID(),true);
        public void OnDeselect(BaseEventData data)=>ArenaCameraUiFocus.SetFocus(GetInstanceID(),false);
        private void OnDisable()=>ArenaCameraUiFocus.SetFocus(GetInstanceID(),false);
    }
}
