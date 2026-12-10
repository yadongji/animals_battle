using System.Collections.Generic;
using UnityEngine;

namespace ArenaAnimals.Presentation
{
    /// <summary>
    /// 程序化生成 5 张高辨识度粗白边抽象 LoL 表情气泡贴图（5001~5005），零外部美术依赖。
    /// 后续可直接替换为手绘 PNG 表情包或玩家自定义表情。
    /// </summary>
    public static class EmoteArtLibrary
    {
        public static readonly int[] AllEmoteIds = { 5001, 5002, 5003, 5004, 5005 };

        private static readonly Dictionary<int, Sprite> Sprites = new();
        private static readonly List<Texture2D> Textures = new();

        public static int NormalizeEmoteId(int rawId)
        {
            if (rawId >= 1 && rawId <= 5) return 5000 + rawId;
            return rawId >= 5001 && rawId <= 5005 ? rawId : 0;
        }

        public static string GetLabel(int emoteId) => NormalizeEmoteId(emoteId) switch
        {
            5001 => "嘲讽大笑",
            5002 => "哭唧唧",
            5003 => "大问号 ?",
            5004 => "红温冒烟",
            5005 => "弱赞",
            _ => ""
        };

        public static Color GetAccentColor(int emoteId) => NormalizeEmoteId(emoteId) switch
        {
            5001 => new Color(1f, .86f, .24f),
            5002 => new Color(.45f, .82f, 1f),
            5003 => new Color(1f, .92f, .22f),
            5004 => new Color(1f, .30f, .24f),
            5005 => new Color(.55f, .96f, .62f),
            _ => Color.white
        };

        public static Sprite GetSprite(int emoteId)
        {
            int id = NormalizeEmoteId(emoteId);
            if (id == 0) return null;
            if (Sprites.TryGetValue(id, out var existing) && existing) return existing;

            var tex = BuildTexture(id);
            Textures.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = "EmoteSprite_" + id;
            Sprites[id] = sprite;
            return sprite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            Sprites.Clear();
            Textures.Clear();
        }

        private static Texture2D BuildTexture(int id)
        {
            const int S = 96;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color bg = GetAccentColor(id);
            Color32 white = new(255, 255, 255, 255);
            Color32 ink = new(22, 26, 36, 255);
            Color32 fill = bg;

            // 外圈粗白边 + 黑描边 + 主色底圆
            FillCircle(px, S, 48, 48, 45, white);
            FillCircle(px, S, 48, 48, 40, ink);
            FillCircle(px, S, 48, 48, 36, fill);

            if (id == 5001) // 嘲讽大笑：眯眼弯月 + 大白牙咧嘴 + 笑泪
            {
                DrawThickArc(px, S, 34, 58, 9, 25, 155, 3.2f, ink);
                DrawThickArc(px, S, 62, 58, 9, 25, 155, 3.2f, ink);
                FillRect(px, S, 27, 29, 42, 16, ink);
                FillRect(px, S, 30, 32, 36, 10, white);
                FillRect(px, S, 30, 36, 36, 2, ink);
                FillCircle(px, S, 20, 48, 5, new Color32(90, 205, 255, 255));
                FillCircle(px, S, 76, 48, 5, new Color32(90, 205, 255, 255));
            }
            else if (id == 5002) // 哭唧唧：瀑布双泪 + 委屈倒弯嘴
            {
                FillRect(px, S, 28, 22, 10, 34, new Color32(120, 225, 255, 255));
                FillRect(px, S, 58, 22, 10, 34, new Color32(120, 225, 255, 255));
                FillCircle(px, S, 33, 58, 6, ink);
                FillCircle(px, S, 63, 58, 6, ink);
                FillCircle(px, S, 31, 60, 2, white);
                FillCircle(px, S, 61, 60, 2, white);
                DrawThickArc(px, S, 48, 28, 11, 25, 155, 3.4f, ink);
            }
            else if (id == 5003) // 大问号 ?
            {
                DrawThickArc(px, S, 48, 60, 14, -20, 200, 6.2f, ink);
                FillRect(px, S, 45, 36, 8, 16, ink);
                FillCircle(px, S, 49, 25, 5.5f, ink);
                DrawThickArc(px, S, 48, 60, 14, -15, 195, 3.0f, white);
                FillRect(px, S, 47, 38, 4, 12, white);
                FillCircle(px, S, 49, 25, 2.5f, white);
            }
            else if (id == 5004) // 红温冒烟：倒八字怒眉 + 咬牙 + 蒸汽白云
            {
                DrawThickLine(px, S, 24, 65, 42, 56, 4f, ink);
                DrawThickLine(px, S, 72, 65, 54, 56, 4f, ink);
                FillCircle(px, S, 34, 53, 5, ink);
                FillCircle(px, S, 62, 53, 5, ink);
                FillRect(px, S, 30, 30, 36, 12, ink);
                FillRect(px, S, 33, 33, 30, 6, white);
                FillCircle(px, S, 24, 78, 6, white);
                FillCircle(px, S, 72, 78, 6, white);
            }
            else // 5005 弱赞：竖大拇指简笔剪影
            {
                FillRect(px, S, 30, 28, 13, 24, ink);
                FillRect(px, S, 44, 28, 22, 24, white);
                FillRect(px, S, 45, 50, 10, 20, white);
                DrawThickLine(px, S, 44, 28, 66, 28, 2.5f, ink);
                DrawThickLine(px, S, 66, 28, 66, 52, 2.5f, ink);
                DrawThickLine(px, S, 44, 52, 66, 52, 2.5f, ink);
                DrawThickLine(px, S, 45, 70, 55, 70, 2.5f, ink);
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static void FillCircle(Color32[] px, int s, float cx, float cy, float r, Color32 c)
        {
            float r2 = r * r;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r)), maxX = Mathf.Min(s - 1, Mathf.CeilToInt(cx + r));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r)), maxY = Mathf.Min(s - 1, Mathf.CeilToInt(cy + r));
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2) px[y * s + x] = c;
        }

        private static void FillRect(Color32[] px, int s, int x0, int y0, int w, int h, Color32 c)
        {
            int maxX = Mathf.Min(s, x0 + w), maxY = Mathf.Min(s, y0 + h);
            for (int y = Mathf.Max(0, y0); y < maxY; y++)
                for (int x = Mathf.Max(0, x0); x < maxX; x++) px[y * s + x] = c;
        }

        private static void DrawThickArc(Color32[] px, int s, float cx, float cy, float r, float startDeg, float endDeg, float thickness, Color32 c)
        {
            for (float a = startDeg; a <= endDeg; a += 3f)
            {
                float rad = a * Mathf.Deg2Rad;
                FillCircle(px, s, cx + Mathf.Cos(rad) * r, cy + Mathf.Sin(rad) * r, thickness, c);
            }
        }

        private static void DrawThickLine(Color32[] px, int s, float x0, float y0, float x1, float y1, float thickness, Color32 c)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps > 0 ? i / (float)steps : 0;
                FillCircle(px, s, Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), thickness * .5f, c);
            }
        }
    }
}
