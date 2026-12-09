using UnityEngine;

namespace VanGio
{
    /// <summary>Vẽ hình bằng code: khung bo góc, vòng tròn, hào quang, người ngồi thiền, núi xa.</summary>
    public static partial class Gfx
    {
        static Texture2D Tex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            return t;
        }

        static Sprite Make(Texture2D t, Vector4 border = default)
        {
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, border);
        }

        static float Sat(float x) => x < 0 ? 0 : x > 1 ? 1 : x;

        /// <summary>Dải mờ dần: trong suốt ở đầu, đặc dần tới hết đoạn k rồi giữ nguyên.
        /// Ngang: tăng từ trái sang phải. Dọc: tăng từ trên xuống dưới.</summary>
        public static Sprite Ramp(bool horizontal, float k)
        {
            const int n = 256;
            var t = horizontal ? Tex(n, 1) : Tex(1, n);
            var px = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                float x = horizontal ? i / (n - 1f) : 1 - i / (n - 1f);
                float a = Mathf.SmoothStep(0, 1, Sat(x / k));
                px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
            }
            t.SetPixels32(px);
            return Make(t);
        }

        /// <summary>Khung bo góc trắng, dùng 9-slice.</summary>
        public static Sprite RoundRect(int radius = 18)
        {
            int size = radius * 2 + 4;
            var t = Tex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f, half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x + .5f - c) - (half - radius);
                float qy = Mathf.Abs(y + .5f - c) - (half - radius);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                px[y * size + x] = new Color(1, 1, 1, Sat(.5f - d));
            }
            t.SetPixels32(px);
            float b = radius + 1;
            return Make(t, new Vector4(b, b, b, b));
        }

        /// <summary>Viền bo góc (không tô ruột), dùng 9-slice.</summary>
        public static Sprite RoundRectOutline(int radius = 18, float width = 1.5f)
        {
            int size = radius * 2 + 4;
            var t = Tex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f, half = size / 2f - .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x + .5f - c) - (half - radius);
                float qy = Mathf.Abs(y + .5f - c) - (half - radius);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                float a = Sat(.5f - (Mathf.Abs(d + width / 2f) - width / 2f));
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels32(px);
            float b = radius + 1;
            return Make(t, new Vector4(b, b, b, b));
        }

        /// <summary>Đốm sáng mềm (hào quang, hạt linh khí).</summary>
        public static Sprite SoftCircle(int size = 256)
        {
            var t = Tex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + .5f - c, y + .5f - c).magnitude / c;
                float a = Sat(1 - d);
                a = a * a * (3 - 2 * a);
                px[y * size + x] = new Color(1, 1, 1, a * a);
            }
            t.SetPixels32(px);
            return Make(t);
        }

        /// <summary>Vòng tròn mảnh, khử răng cưa.</summary>
        public static Sprite Ring(int size = 512, float thickness = 7f)
        {
            var t = Tex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f, r = c - thickness - 2;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(new Vector2(x + .5f - c, y + .5f - c).magnitude - r) - thickness / 2f;
                px[y * size + x] = new Color(1, 1, 1, Sat(.5f - d));
            }
            t.SetPixels32(px);
            return Make(t);
        }

        /// <summary>Chấm tròn đặc.</summary>
        public static Sprite Dot(int size = 48)
        {
            var t = Tex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f, r = c - 1;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + .5f - c, y + .5f - c).magnitude - r;
                px[y * size + x] = new Color(1, 1, 1, Sat(.5f - d));
            }
            t.SetPixels32(px);
            return Make(t);
        }

        // ---------- Người ngồi thiền (vẽ bằng hàm khoảng cách) ----------
        // Toạ độ gốc: khung 300x300, y hướng xuống. Vùng vẽ: x 88..212, y 80..204.
        const float X0 = 88, Y0 = 80, Span = 124;

        static float SdCircle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float SdEllipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return (q.magnitude - 1) * Mathf.Min(rx, ry);
        }

        static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s *= -1;
            }
            return s * Mathf.Sqrt(d);
        }

        static readonly Vector2[] Robe =
        {
            new Vector2(126, 132), new Vector2(138, 126.5f), new Vector2(150, 124.5f), new Vector2(162, 126.5f),
            new Vector2(174, 132), new Vector2(187, 174), new Vector2(170, 178), new Vector2(150, 179.5f),
            new Vector2(130, 178), new Vector2(113, 174)
        };

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1 - src.a);
            if (a <= 0) return new Color(0, 0, 0, 0);
            Color c = (src * src.a + dst * dst.a * (1 - src.a)) / a;
            c.a = a;
            return c;
        }

        /// <summary>Người ngồi thiền: ruột tối, viền trắng (tô màu cảnh giới bằng Image.color).</summary>
        public static Sprite Figure(int size = 512)
        {
            var t = Tex(size, size);
            var px = new Color[size * size];
            float ppu = size / Span;          // điểm ảnh mỗi đơn vị
            float hw = 0.95f * ppu;           // nửa bề dày nét viền
            var dark = new Color(.08f, .10f, .13f, 1);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(X0 + (x + .5f) / ppu, Y0 + (size - y - .5f) / ppu);
                Color col = new Color(0, 0, 0, 0);

                // Bồ đoàn mờ
                float dc = SdEllipse(p, new Vector2(150, 194), 58, 8) * ppu;
                col = Over(col, new Color(1, 1, 1, .14f * Sat(.5f - dc)));

                void Shape(float d)
                {
                    float dp = d * ppu;
                    float cover = Sat(.5f - (dp - hw));
                    if (cover <= 0) return;
                    float inner = Sat(.5f - (dp + hw));
                    var c = Color.Lerp(Color.white, dark, inner);
                    c.a = cover;
                    col = Over(col, c);
                }
                void Stroke(float d, float alpha)
                {
                    float a = Sat(.5f - (d * ppu - hw * .8f)) * alpha;
                    if (a > 0) col = Over(col, new Color(1, 1, 1, a));
                }

                Shape(SdEllipse(p, new Vector2(150, 181), 46, 12));   // chân xếp bằng
                Shape(SdPolygon(p, Robe));                             // thân áo
                Stroke(Mathf.Min(SdSegment(p, new Vector2(141, 129), new Vector2(150, 147)),
                                 SdSegment(p, new Vector2(150, 147), new Vector2(159, 129))), .7f); // cổ áo
                Shape(SdEllipse(p, new Vector2(150, 166), 13, 6));    // hai tay kết ấn
                Shape(SdCircle(p, new Vector2(150, 111), 13));        // đầu
                Shape(SdCircle(p, new Vector2(150, 94), 6));          // búi tóc
                Stroke(SdSegment(p, new Vector2(139, 94), new Vector2(161, 94)), .7f); // trâm cài

                px[y * size + x] = col;
            }
            t.SetPixels(px);
            return Make(t);
        }

        /// <summary>Hai lớp núi xa mờ ở đáy màn hình.</summary>
        public static Sprite Mountains(int w = 1200, int h = 300)
        {
            Vector2[] back =
            {
                new Vector2(0, 190), new Vector2(120, 120), new Vector2(210, 170), new Vector2(330, 70),
                new Vector2(450, 160), new Vector2(560, 110), new Vector2(680, 180), new Vector2(790, 90),
                new Vector2(900, 150), new Vector2(1010, 100), new Vector2(1120, 160), new Vector2(1200, 130)
            };
            Vector2[] front =
            {
                new Vector2(0, 240), new Vector2(150, 180), new Vector2(260, 230), new Vector2(400, 160),
                new Vector2(520, 220), new Vector2(640, 175), new Vector2(760, 235), new Vector2(880, 185),
                new Vector2(1000, 230), new Vector2(1100, 200), new Vector2(1200, 225)
            };
            float Height(Vector2[] pts, float x)
            {
                for (int i = 1; i < pts.Length; i++)
                    if (x <= pts[i].x)
                        return Mathf.Lerp(pts[i - 1].y, pts[i].y, (x - pts[i - 1].x) / (pts[i].x - pts[i - 1].x));
                return pts[pts.Length - 1].y;
            }
            var t = Tex(w, h);
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float hb = Height(back, x * 1200f / w) * h / 300f;
                float hf = Height(front, x * 1200f / w) * h / 300f;
                for (int y = 0; y < h; y++)
                {
                    float yd = h - y - .5f; // y tính từ trên xuống
                    float a = Sat(yd - hb + .5f) * .006f + Sat(yd - hf + .5f) * .008f;
                    px[y * w + x] = new Color(1, 1, 1, a);
                }
            }
            t.SetPixels32(px);
            return Make(t);
        }

        /// <summary>Tiếng chuông: vài nốt sine tắt dần.</summary>
        public static AudioClip Chime(bool grand)
        {
            const int rate = 44100;
            float[] notes = grand ? new[] { 196f, 293.66f, 392f, 587.33f, 783.99f } : new[] { 220f, 329.63f, 440f };
            float len = 3.4f;
            int n = (int)(rate * len);
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                float delay = grand ? k * .12f : k * .02f;
                float amp = .22f / (k + 1);
                for (int i = (int)(delay * rate); i < n; i++)
                {
                    float tt = i / (float)rate - delay;
                    float env = Mathf.Min(1, tt / .02f) * Mathf.Exp(-tt * 1.6f);
                    data[i] += Mathf.Sin(2 * Mathf.PI * notes[k] * tt) * amp * env;
                }
            }
            var clip = AudioClip.Create(grand ? "ChimeGrand" : "Chime", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
