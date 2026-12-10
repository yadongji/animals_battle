using UnityEngine;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 所有 UI 面板的 C# 容器基类；具体交互逻辑交由对应 Lua 脚本（LuaViewModule）驱动。
    /// </summary>
    [RequireComponent(typeof(UIReferenceCollector))]
    public class UIPanelBase : MonoBehaviour
    {
        [Header("Panel Meta")]
        public string PanelName;
        public EUILayer Layer = EUILayer.Window;
        public string LuaViewModule;

        public UIReferenceCollector Collector { get; private set; }

        protected virtual void OnEnable() => RefreshCameraFocus();
        protected virtual void OnDisable() => ArenaCameraUiFocus.SetFocus(GetInstanceID(), false);
        private void RefreshCameraFocus() => ArenaCameraUiFocus.SetFocus(GetInstanceID(),
            isActiveAndEnabled && (Layer == EUILayer.Window || Layer == EUILayer.Popup));

        protected virtual void Awake()
        {
            Collector = GetComponent<UIReferenceCollector>();
        }

        public virtual void OnOpen(object args = null)
        {
            gameObject.SetActive(true);
            RefreshCameraFocus();
        }

        public virtual void OnClose()
        {
            gameObject.SetActive(false);
        }
    }
}
