using System.Collections.Generic;
using UnityEngine;

namespace VanGio
{
    /// <summary>Linh thảo vẽ bằng code, nét mực trắng trên nền trong suốt, điểm màu theo cảnh giới.
    /// stage: 0 hạt, 1 mầm, 2 cây non, 3 chín.</summary>
    public static partial class Gfx
    {
        static readonly Dictionary<int, Sprite> plantCache = new Dictionary<int, Sprite>();

        public static Sprite Plant(int kind, int stage, Color accent)
        {
            int key = kind * 10 + stage;
            if (plantCache.TryGetValue(key, out var s) && s != null) return s;
            s = DrawPlant(kind, Mathf.Clamp(stage, 0, 3), accent);
            plantCache[key] = s;
            return s;
        }

        static float SdLeaf(Vector2 p, Vector2 a, Vector2 b, float w)
        {
            Vector2 ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ba) / Vector2.Dot(ba, ba));
            return (p - (a + ba * t)).magnitude - w * Mathf.Sin(Mathf.PI * Mathf.Lerp(.08f, .92f, t));
        }

        static Vector2 Polar(Vector2 c, float deg, float len)
        {
            float r = deg * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Sin(r), -Mathf.Cos(r)) * len; // 0° = thẳng lên (y hướng xuống)
        }

        static Sprite DrawPlant(int kind, int stage, Color accent)
        {
            const int size = 160;
            float k = size / 100f;
            var t = Tex(size, size);
            var px = new Color[size * size];
            var ink = new Color(.92f, .9f, .84f, 1);
            var leaf = new Color(.5f, .62f, .57f, .92f);
            var soil = new Color(.42f, .4f, .37f, .55f);
            var acc = accent; acc.a = 1;
            var accDark = Color.Lerp(acc, new Color(.1f, .1f, .12f, 1), .35f);
            bool ripe = stage == 3;

            // Danh sách điểm phát sáng (chỉ khi chín)
            var glow = new List<(Vector2 c, float r)>();
            void Glow(Vector2 c, float r) { if (ripe) glow.Add((c, r)); }

            // Các điểm cố định theo loại cây, dùng cho phát sáng
            if (ripe)
            {
                switch (kind)
                {
                    case 0: for (int i = -3; i <= 3; i++) Glow(Polar(new Vector2(50 + i * 2, 88), i * 13, 40 - Mathf.Abs(i) * 3), 7); break;
                    case 1: Glow(new Vector2(50, 54), 20); break;
                    case 2: Glow(new Vector2(46, 64), 18); break;
                    case 3: foreach (var f in new[] { new Vector2(35, 50), new Vector2(65, 45), new Vector2(51, 51), new Vector2(42, 61), new Vector2(60, 58) }) Glow(f, 8); break;
                    case 4: foreach (var f in new[] { new Vector2(36, 54), new Vector2(68, 44), new Vector2(52, 33), new Vector2(57, 53), new Vector2(43, 44) }) Glow(f, 8); break;
                }
            }

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + .5f) / k, (size - y - .5f) / k);
                Color col = new Color(0, 0, 0, 0);

                void Fill(float d, Color c)
                {
                    float a = Sat(.5f - d * k) * c.a;
                    if (a > 0) { var cc = c; cc.a = a; col = Over(col, cc); }
                }
                void Shape(float d, Color c) { Fill(d - .7f, ink); Fill(d + .45f, c); }
                void Stroke(float d, float w, Color c) => Fill(d - w, c);

                foreach (var (c, r) in glow)
                {
                    float d = (p - c).magnitude;
                    float a = .38f * Mathf.Exp(-d * d / (r * r));
                    if (a > .003f) { var g = acc; g.a = a; col = Over(col, g); }
                }

                // Đất
                Fill(SdEllipse(p, new Vector2(50, 90), 32, 5.5f), soil);

                if (stage == 0)
                {
                    Shape(SdEllipse(p, new Vector2(50, 86), 4.5f, 3.2f), accDark);
                    Stroke(SdSegment(p, new Vector2(50, 84), new Vector2(51.5f, 80)), .5f, ink);
                }
                else if (stage == 1)
                {
                    Stroke(SdSegment(p, new Vector2(50, 89), new Vector2(50, 73)), .9f, ink);
                    Shape(SdLeaf(p, new Vector2(50, 75), new Vector2(39, 66), 4f), leaf);
                    Shape(SdLeaf(p, new Vector2(50, 74), new Vector2(61, 64), 4f), leaf);
                }
                else switch (kind)
                {
                    case 0: // Ngưng Khí Thảo: bụi cỏ, đầu lá có giọt linh khí
                    {
                        int n = ripe ? 3 : 2;
                        for (int i = -n; i <= n; i++)
                        {
                            var b = new Vector2(50 + i * 2, 88);
                            float len = (ripe ? 40 : 28) - Mathf.Abs(i) * 3;
                            Shape(SdLeaf(p, b, Polar(b, i * 13, len), 2.6f), leaf);
                        }
                        if (ripe)
                            for (int i = -3; i <= 3; i++)
                                Shape(SdCircle(p, Polar(new Vector2(50 + i * 2, 88), i * 13, 40 - Mathf.Abs(i) * 3), 2.2f), acc);
                        break;
                    }
                    case 1: // Thanh Tâm Liên: lá sen và hoa sen
                    {
                        Shape(SdEllipse(p, new Vector2(34, 86), 15, 3.8f), leaf);
                        Shape(SdEllipse(p, new Vector2(67, 87), 12, 3.2f), leaf);
                        Stroke(SdSegment(p, new Vector2(50, 89), new Vector2(50, ripe ? 62 : 60)), .9f, ink);
                        if (!ripe) Shape(SdLeaf(p, new Vector2(50, 62), new Vector2(50, 45), 5.5f), Color.Lerp(leaf, acc, .5f));
                        else
                        {
                            var c = new Vector2(50, 62);
                            foreach (float a in new[] { -72f, 72f, -40f, 40f, 0f })
                                Shape(SdLeaf(p, c, Polar(c, a, a == 0 ? 22 : 19), 6.2f), acc);
                            Shape(SdCircle(p, new Vector2(50, 60), 3f), new Color(.95f, .85f, .5f, 1));
                        }
                        break;
                    }
                    case 2: // Kim Tủy Chi: nấm linh chi
                    {
                        float Cap(Vector2 c, float rx, float ry) => Mathf.Max(SdEllipse(p, c, rx, ry), p.y - c.y - 1.2f);
                        if (!ripe)
                        {
                            Stroke(SdSegment(p, new Vector2(50, 89), new Vector2(48, 70)), 1.2f, ink);
                            Shape(Cap(new Vector2(48, 70), 12, 7), Color.Lerp(leaf, acc, .55f));
                        }
                        else
                        {
                            Stroke(SdSegment(p, new Vector2(50, 89), new Vector2(44, 63)), 1.3f, ink);
                            Stroke(SdSegment(p, new Vector2(52, 89), new Vector2(62, 73)), 1.1f, ink);
                            Stroke(SdSegment(p, new Vector2(49, 89), new Vector2(38, 79)), 1f, ink);
                            Shape(Cap(new Vector2(38, 79), 8, 4.5f), acc);
                            Shape(Cap(new Vector2(62, 73), 11, 6), acc);
                            Shape(Cap(new Vector2(44, 63), 16, 9), acc);
                            Stroke(Mathf.Abs(SdEllipse(p, new Vector2(44, 63.5f), 11, 5.5f)) + Mathf.Max(0, p.y - 63), .35f, accDark);
                            Stroke(Mathf.Abs(SdEllipse(p, new Vector2(62, 73.5f), 7, 3.6f)) + Mathf.Max(0, p.y - 73), .3f, accDark);
                        }
                        break;
                    }
                    case 3: // Hỏa Vân Quả: cây nhỏ có quả
                    {
                        Stroke(SdSegment(p, new Vector2(50, 89), new Vector2(50, 57)), 1.6f, ink);
                        Stroke(SdSegment(p, new Vector2(50, 67), new Vector2(36, 52)), 1f, ink);
                        Stroke(SdSegment(p, new Vector2(50, 62), new Vector2(64, 47)), 1f, ink);
                        foreach (var (a, b) in new[] {
                            (new Vector2(36, 52), new Vector2(27, 45)), (new Vector2(36, 52), new Vector2(34, 41)),
                            (new Vector2(64, 47), new Vector2(73, 41)), (new Vector2(64, 47), new Vector2(62, 36)),
                            (new Vector2(50, 57), new Vector2(46, 45)), (new Vector2(50, 57), new Vector2(56, 45)) })
                            Shape(SdLeaf(p, a, b, 3.4f), leaf);
                        if (ripe)
                            foreach (var f in new[] { new Vector2(35, 50), new Vector2(65, 45), new Vector2(51, 51), new Vector2(42, 61), new Vector2(60, 58) })
                            {
                                Shape(SdCircle(p, f, 4.3f), acc);
                                Fill(SdCircle(p, f + new Vector2(-1.3f, -1.4f), 1.1f), new Color(1, 1, 1, .55f));
                            }
                        break;
                    }
                    default: // Mộng Đào Hoa: cành đào nở hoa
                    {
                        Stroke(Mathf.Min(SdSegment(p, new Vector2(50, 89), new Vector2(48, 64)),
                               Mathf.Min(SdSegment(p, new Vector2(48, 64), new Vector2(56, 48)), SdSegment(p, new Vector2(56, 48), new Vector2(52, 33)))), 1.4f, ink);
                        Stroke(Mathf.Min(SdSegment(p, new Vector2(48, 64), new Vector2(36, 54)), SdSegment(p, new Vector2(56, 48), new Vector2(68, 44))), .9f, ink);
                        Stroke(SdSegment(p, new Vector2(52, 50), new Vector2(43, 44)), .7f, ink);
                        var spots = new[] { new Vector2(36, 54), new Vector2(68, 44), new Vector2(52, 33), new Vector2(57, 53), new Vector2(43, 44) };
                        foreach (var c in spots)
                        {
                            if (!ripe) { Shape(SdCircle(p, c, 1.9f), Color.Lerp(leaf, acc, .6f)); continue; }
                            for (int i = 0; i < 5; i++) Shape(SdCircle(p, Polar(c, i * 72, 2.9f), 2.5f), acc);
                            Fill(SdCircle(p, c, 1.2f), new Color(.98f, .88f, .55f, 1));
                        }
                        break;
                    }
                }

                px[y * size + x] = col;
            }
            t.SetPixels(px);
            return Make(t);
        }
    }
}
