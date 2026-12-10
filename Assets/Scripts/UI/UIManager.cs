using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 极简分层 UI 管理器：负责 5 层 Canvas 节点挂载、面板缓存开关与 Lua 视图生命周期转发。
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private readonly Dictionary<EUILayer, Transform> _layerRoots = new();
        private readonly Dictionary<string, UIPanelBase> _panelCache = new();
        private Transform _uiRoot;

        public void Initialize()
        {
            Instance = this;
            if (_uiRoot != null) return;

            var rootGo = new GameObject("[UIRoot_Canvas]");
            rootGo.transform.SetParent(transform, false);
            var canvas = rootGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = rootGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            rootGo.AddComponent<GraphicRaycaster>();
            _uiRoot = rootGo.transform;

            foreach (EUILayer layer in Enum.GetValues(typeof(EUILayer)))
            {
                var layerGo = new GameObject($"Layer_{layer}");
                var rt = layerGo.AddComponent<RectTransform>();
                rt.SetParent(_uiRoot, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _layerRoots[layer] = rt;
            }
        }

        public UIPanelBase OpenPanel(string panelName, GameObject prefab, EUILayer layer, object args = null)
        {
            if (!_panelCache.TryGetValue(panelName, out var panel) || panel == null)
            {
                if (prefab == null)
                {
                    Debug.LogWarning($"[UIManager] 打开面板失败，缺少 Prefab: {panelName}");
                    return null;
                }
                var go = Instantiate(prefab, _layerRoots[layer], false);
                panel = go.GetComponent<UIPanelBase>() ?? go.AddComponent<UIPanelBase>();
                panel.PanelName = panelName;
                panel.Layer = layer;
                _panelCache[panelName] = panel;
            }

            panel.transform.SetAsLastSibling();
            panel.OnOpen(args);
            return panel;
        }

        public void ClosePanel(string panelName)
        {
            if (_panelCache.TryGetValue(panelName, out var panel) && panel != null)
            {
                panel.OnClose();
            }
        }

        public Transform GetLayerRoot(EUILayer layer)
        {
            return _layerRoots.TryGetValue(layer, out var root) ? root : _uiRoot;
        }
    }
}
