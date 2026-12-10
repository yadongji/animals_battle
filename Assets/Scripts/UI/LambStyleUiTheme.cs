using UnityEngine;
using UnityEngine.UI;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 《咩咩启示录（Cult of the Lamb）》极简粗黑描边贴纸风 UI 视觉主题引擎。
    /// 零外部资源依赖，程序化生成抗锯齿 9-Slice 圆角粗黑描边卡片、立体贴纸按钮与胶囊血条底框；
    /// 运行期 0 GC，不改动任何既有 UI 节点名、引用键或 Lua 接口。
    /// </summary>
    internal static class LambStyleUiTheme
    {
        // 核心暖调绘本配色（彻底告别冷蓝科幻底色）
        internal static readonly Color InkBlack = new(0.082f, 0.067f, 0.063f, 1f);
        internal static readonly Color ShadowInk = new(0.06f, 0.045f, 0.04f, 0.78f);
        internal static readonly Color BackdropDark = new(0.095f, 0.075f, 0.068f, 0.96f);
        internal static readonly Color PanelCharcoal = new(0.145f, 0.118f, 0.106f, 0.97f);
        internal static readonly Color PanelWarm = new(0.205f, 0.165f, 0.145f, 0.98f);
        internal static readonly Color SlotIdle = new(0.19f, 0.155f, 0.138f, 0.98f);
        internal static readonly Color SlotHuman = new(0.26f, 0.21f, 0.175f, 0.99f);
        internal static readonly Color SlotLocal = new(0.21f, 0.36f, 0.28f, 0.99f);
        internal static readonly Color ParchmentCream = new(0.975f, 0.935f, 0.855f, 1f);
        internal static readonly Color CrimsonAccent = new(0.86f, 0.23f, 0.20f, 1f);
        internal static readonly Color GoldAccent = new(0.96f, 0.73f, 0.22f, 1f);
        internal static readonly Color MintAccent = new(0.32f, 0.85f, 0.56f, 1f);
        internal static readonly Color WarmText = new(0.985f, 0.955f, 0.895f, 1f);
        internal static readonly Color MutedText = new(0.79f, 0.72f, 0.63f, 1f);
        internal static readonly Color DarkText = new(0.11f, 0.085f, 0.075f, 1f);
        internal static readonly Color ButtonBase = new(0.245f, 0.195f, 0.172f, 1f);
        internal static readonly Color TrackBg = new(0.115f, 0.092f, 0.085f, 0.96f);
        // 原神×咩咩 暖金精装点缀色（轻奢羊皮纸 + 暖金描边 + 翡翠/靛蓝模式标识）
        internal static readonly Color GoldTrim = new(0.89f, 0.72f, 0.34f, 0.95f);
        internal static readonly Color GoldSoft = new(0.96f, 0.86f, 0.56f, 1f);
        internal static readonly Color ParchmentCard = new(0.235f, 0.188f, 0.160f, 0.99f);
        internal static readonly Color PanelDeep = new(0.118f, 0.095f, 0.086f, 0.98f);
        internal static readonly Color TealAccent = new(0.24f, 0.72f, 0.74f, 1f);
        internal static readonly Color VioletAccent = new(0.56f, 0.42f, 0.84f, 1f);

        private static Sprite _cardSprite, _goldCardSprite, _buttonSprite, _pillSprite, _circleSprite, _solidSprite;
        private static readonly Sprite[] _portraits = new Sprite[6];

        internal static Sprite GetAnimalPortrait(int animalConfigId)
        {
            int idx = animalConfigId - 1000;
            if (idx < 1 || idx >= _portraits.Length) return null;
            if (_portraits[idx]) return _portraits[idx];
            string path = "Portraits/Portrait_" + animalConfigId;
            var spr = Resources.Load<Sprite>(path);
            if (!spr)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex) spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            _portraits[idx] = spr;
            return spr;
        }

        internal static Sprite CardSprite => _cardSprite ? _cardSprite : _cardSprite = BuildRoundedBorderSprite("LambCard9Slice", 64, 64, 15f, 4.5f, 0f, 20);
        internal static Sprite GoldCardSprite => _goldCardSprite ? _goldCardSprite : _goldCardSprite = BuildGoldTrimCardSprite("LambGenshinGoldCard9Slice", 64, 64, 15f, 4.0f, 2.2f, 22);
        internal static Sprite ButtonSprite => _buttonSprite ? _buttonSprite : _buttonSprite = BuildRoundedBorderSprite("LambButton9Slice", 64, 64, 14f, 4.5f, 4.5f, 20);
        internal static Sprite PillSprite => _pillSprite ? _pillSprite : _pillSprite = BuildRoundedBorderSprite("LambPill9Slice", 48, 32, 11f, 3.2f, 0f, 13);
        internal static Sprite CircleSprite => _circleSprite ? _circleSprite : _circleSprite = BuildCircleBadgeSprite("LambCircleBadge", 64, 4.2f);
        internal static Sprite SolidSprite
        {
            get
            {
                if (_solidSprite) return _solidSprite;
                var tex = Texture2D.whiteTexture;
                _solidSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                return _solidSprite;
            }
        }

        internal static Image StyleCard(Image image, Color fillColor, bool addShadow = true)
        {
            if (!image) return image;
            image.sprite = CardSprite;
            image.type = Image.Type.Sliced;
            image.color = fillColor;
            if (addShadow && !image.GetComponent<Shadow>())
            {
                var shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = ShadowInk;
                shadow.effectDistance = new Vector2(4f, -5f);
            }
            return image;
        }

        /// <summary>咩咩粗黑外框 + 原神细暖金内框的双层精装卡片。</summary>
        internal static Image StyleGoldCard(Image image, Color fillColor, bool addShadow = true)
        {
            if (!image) return image;
            image.sprite = GoldCardSprite;
            image.type = Image.Type.Sliced;
            image.color = fillColor;
            if (addShadow && !image.GetComponent<Shadow>())
            {
                var shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = ShadowInk;
                shadow.effectDistance = new Vector2(5f, -6f);
            }
            return image;
        }

        internal static Image StyleCircleBadge(Image image, Color fillColor, bool addShadow = true)
        {
            if (!image) return image;
            image.sprite = CircleSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = fillColor;
            if (addShadow && !image.GetComponent<Shadow>())
            {
                var shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = ShadowInk;
                shadow.effectDistance = new Vector2(2f, -3f);
            }
            return image;
        }

        /// <summary>原神风居中菱形金色分割线（─── ◆ ───），零外部贴图依赖。</summary>
        internal static RectTransform AddDiamondDivider(Transform parent, Vector2 pos, float width, Color? lineColor = null)
        {
            var col = lineColor ?? new Color(GoldTrim.r, GoldTrim.g, GoldTrim.b, 0.58f);
            var root = ArenaUiPrimitives.Rect("GoldDivider", parent, new Vector2(0, 1), pos, new Vector2(width, 14f), new Vector2(0, 1));
            float half = Mathf.Max(8f, (width - 22f) * 0.5f);
            var left = ArenaUiPrimitives.Rect("LineL", root, new Vector2(0, 0.5f), Vector2.zero, new Vector2(half, 2f), new Vector2(0, 0.5f));
            var li = left.gameObject.AddComponent<Image>(); li.color = col; li.raycastTarget = false;
            var right = ArenaUiPrimitives.Rect("LineR", root, new Vector2(1, 0.5f), Vector2.zero, new Vector2(half, 2f), new Vector2(1, 0.5f));
            var ri = right.gameObject.AddComponent<Image>(); ri.color = col; ri.raycastTarget = false;
            var dia = ArenaUiPrimitives.Rect("Diamond", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f), new Vector2(0.5f, 0.5f));
            dia.localRotation = Quaternion.Euler(0, 0, 45f);
            var di = dia.gameObject.AddComponent<Image>(); di.color = GoldAccent; di.raycastTarget = false;
            return root;
        }

        internal static Image StylePillTrack(Image image, Color? fillColor = null)
        {
            if (!image) return image;
            image.sprite = PillSprite;
            image.type = Image.Type.Sliced;
            image.color = fillColor ?? TrackBg;
            return image;
        }

        internal static Button StyleButton(Button button, Color? baseColor = null, Color? labelColor = null)
        {
            if (!button) return button;
            var img = button.targetGraphic as Image ?? button.GetComponent<Image>();
            var fill = baseColor ?? ButtonBase;
            if (img)
            {
                img.sprite = ButtonSprite;
                img.type = Image.Type.Sliced;
                img.color = fill;
                if (!img.GetComponent<Shadow>())
                {
                    var shadow = img.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = ShadowInk;
                    shadow.effectDistance = new Vector2(3f, -4f);
                }
            }

            var colors = button.colors;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.12f, 1.04f, 1f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.74f, 1f);
            colors.selectedColor = new Color(1.08f, 1.04f, 0.98f, 1f);
            colors.disabledColor = new Color(0.58f, 0.54f, 0.52f, 0.72f);
            button.colors = colors;

            var label = button.GetComponentInChildren<Text>(true);
            if (label) StyleText(label, labelColor ?? WarmText, bold: true, outline: labelColor == null || labelColor.Value.r > 0.5f);
            return button;
        }

        internal static Text StyleText(Text label, Color color, bool bold = true, bool outline = true)
        {
            if (!label) return label;
            label.color = color;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            var existing = label.GetComponent<Outline>();
            if (outline)
            {
                var stroke = existing ? existing : label.gameObject.AddComponent<Outline>();
                stroke.effectColor = InkBlack;
                stroke.effectDistance = new Vector2(1.75f, -1.75f);
            }
            else if (existing)
            {
                Object.Destroy(existing);
            }
            return label;
        }

        /// <summary>生成抗锯齿圆角粗黑描边 9-Slice 贴图（内部纯白以便 Image.color 自由着色，外框纯黑粗描边）。</summary>
        private static Sprite BuildRoundedBorderSprite(string name, int w, int h, float radius, float borderThickness, float bottomLip, int sliceBorder)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            float hx = w * 0.5f - 1.5f;
            float hy = h * 0.5f - 1.5f;
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) - (hx - radius);
                    float dy = Mathf.Abs(y - cy) - (hy - radius);
                    float outsideDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                    float insideDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
                    float sdf = outsideDist + insideDist - radius;

                    float outerAlpha = Mathf.Clamp01(0.6f - sdf);
                    if (outerAlpha <= 0.005f)
                    {
                        px[y * w + x] = new Color32(20, 17, 16, 0);
                        continue;
                    }

                    // 内部纯白区域距离（底部若带立体厚度唇边，则底部内缩 bottomLip）
                    float innerSdf = sdf + borderThickness;
                    float fillT = Mathf.Clamp01(0.6f - innerSdf);
                    bool inLip = bottomLip > 0.1f && y < borderThickness + bottomLip;

                    byte r, g, b;
                    if (fillT <= 0.01f)
                    {
                        // 粗黑描边
                        r = 21; g = 17; b = 16;
                    }
                    else
                    {
                        float shade = inLip ? 0.78f : 1f;
                        float fr = Mathf.Lerp(21f, 255f * shade, fillT);
                        float fg = Mathf.Lerp(17f, 255f * shade, fillT);
                        float fb = Mathf.Lerp(16f, 255f * shade, fillT);
                        r = (byte)Mathf.Clamp(Mathf.RoundToInt(fr), 0, 255);
                        g = (byte)Mathf.Clamp(Mathf.RoundToInt(fg), 0, 255);
                        b = (byte)Mathf.Clamp(Mathf.RoundToInt(fb), 0, 255);
                    }
                    px[y * w + x] = new Color32(r, g, b, (byte)Mathf.RoundToInt(outerAlpha * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
        }

        /// <summary>咩咩粗黑外框 + 原神精致暖金内描边的 9-Slice 精装卡面。</summary>
        private static Sprite BuildGoldTrimCardSprite(string name, int w, int h, float radius, float inkThickness, float goldThickness, int sliceBorder)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float hx = w * 0.5f - 1.5f, hy = h * 0.5f - 1.5f, cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) - (hx - radius);
                    float dy = Mathf.Abs(y - cy) - (hy - radius);
                    float sdf = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float outerAlpha = Mathf.Clamp01(0.6f - sdf);
                    if (outerAlpha <= 0.005f) { px[y * w + x] = new Color32(20, 17, 16, 0); continue; }
                    float goldStart = sdf + inkThickness;
                    float fillStart = sdf + inkThickness + goldThickness;
                    float goldT = Mathf.Clamp01(0.6f - goldStart);
                    float fillT = Mathf.Clamp01(0.6f - fillStart);
                    // Ink (#151110) -> Warm Gold Trim (#F3C45A, slightly brightened so multiplying by charcoal keeps rich gold gleam) -> Pure White Fill
                    float fr = Mathf.Lerp(21f, 255f, goldT);
                    float fg = Mathf.Lerp(17f, 224f, goldT);
                    float fb = Mathf.Lerp(16f, 128f, goldT);
                    fr = Mathf.Lerp(fr, 255f, fillT);
                    fg = Mathf.Lerp(fg, 255f, fillT);
                    fb = Mathf.Lerp(fb, 255f, fillT);
                    px[y * w + x] = new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(fr), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(fg), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(fb), 0, 255), (byte)Mathf.RoundToInt(outerAlpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
        }

        /// <summary>抗锯齿粗黑描边圆徽章贴图。</summary>
        private static Sprite BuildCircleBadgeSprite(string name, int size, float borderThickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f, r = size * 0.5f - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - r;
                    float alpha = Mathf.Clamp01(0.6f - dist);
                    if (alpha <= 0.005f) { px[y * size + x] = new Color32(20, 17, 16, 0); continue; }
                    float fillT = Mathf.Clamp01(0.6f - (dist + borderThickness));
                    byte cr = (byte)Mathf.RoundToInt(Mathf.Lerp(21f, 255f, fillT));
                    byte cg = (byte)Mathf.RoundToInt(Mathf.Lerp(17f, 255f, fillT));
                    byte cb = (byte)Mathf.RoundToInt(Mathf.Lerp(16f, 255f, fillT));
                    px[y * size + x] = new Color32(cr, cg, cb, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
