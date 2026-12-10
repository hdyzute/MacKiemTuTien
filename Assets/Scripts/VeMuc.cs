using System.Collections.Generic;
using UnityEngine;

namespace MacKiem
{
    /// <summary>Vẽ bằng code các hình mực: vết loang, giọt mực, cỏ, đá, linh khí, vòng, khung giấy.</summary>
    public static class VeMuc
    {
        static readonly Dictionary<string, Sprite> cache = new();
        static System.Random rng = new(7);
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ---------- Bộ đệm độ đậm: một màu, chỉ thay độ trong suốt ----------
        sealed class Buf
        {
            public readonly int w, h; public readonly float[] a;
            public Buf(int w, int h) { this.w = w; this.h = h; a = new float[w * h]; }
            void Over(int x, int y, float s) { if (x < 0 || y < 0 || x >= w || y >= h || s <= 0) return; int i = y * w + x; a[i] += s * (1 - a[i]); }

            /// Vòng tròn mềm: tâm đậm c0, ra rìa nhạt dần (giống createRadialGradient của canvas).
            public void Radial(float cx, float cy, float r, float c0, float c65)
            {
                int x0 = Mathf.FloorToInt(cx - r), x1 = Mathf.CeilToInt(cx + r), y0 = Mathf.FloorToInt(cy - r), y1 = Mathf.CeilToInt(cy + r);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy)) / r;
                        if (d >= 1) continue;
                        Over(x, y, d < .65f ? Mathf.Lerp(c0, c65, d / .65f) : Mathf.Lerp(c65, 0, (d - .65f) / .35f));
                    }
            }
            /// Chấm tròn đặc, mép mịn 1 điểm ảnh.
            public void Disc(float cx, float cy, float r, float s)
            {
                int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1), y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy));
                        Over(x, y, s * Mathf.Clamp01(r + .5f - d));
                    }
            }
            /// Nét bút cong (Bézier bậc hai), dày từ w0 đến w1.
            public void Stroke(Vector2 p0, Vector2 c, Vector2 p1, float w0, float w1, float s)
            {
                int n = Mathf.CeilToInt((Vector2.Distance(p0, c) + Vector2.Distance(c, p1)) * 1.5f) + 2;
                var m = new float[a.Length];
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, u = 1 - t;
                    var p = u * u * p0 + 2 * u * t * c + t * t * p1; float r = Mathf.Lerp(w0, w1, t) * .5f;
                    int x0 = Mathf.FloorToInt(p.x - r - 1), x1 = Mathf.CeilToInt(p.x + r + 1), y0 = Mathf.FloorToInt(p.y - r - 1), y1 = Mathf.CeilToInt(p.y + r + 1);
                    for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                        {
                            float d = Mathf.Sqrt((x + .5f - p.x) * (x + .5f - p.x) + (y + .5f - p.y) * (y + .5f - p.y));
                            int k = y * w + x; m[k] = Mathf.Max(m[k], Mathf.Clamp01(r + .5f - d));
                        }
                }
                for (int i = 0; i < a.Length; i++) if (m[i] > 0) a[i] += m[i] * s * (1 - a[i]);
            }
            public Texture2D Tex(Color col, TextureWrapMode wrap = TextureWrapMode.Clamp)
            {
                var px = new Color32[w * h]; Color32 c = col;
                for (int i = 0; i < px.Length; i++) { c.a = (byte)(Mathf.Clamp01(a[i]) * col.a * 255); px[i] = c; }
                var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
                t.SetPixels32(px); t.Apply(true, true); return t;
            }
        }

        static Sprite Spr(Texture2D t, float ppu, Vector2? pivot = null, Vector4 border = default, SpriteMeshType mesh = SpriteMeshType.FullRect)
        {
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot ?? new Vector2(.5f, .5f), ppu, 0, mesh, border);
            s.hideFlags = HideFlags.DontUnloadUnusedAsset; return s;
        }
        static Sprite Get(string key, System.Func<Sprite> make) { if (!cache.TryGetValue(key, out var s) || s == null) cache[key] = s = make(); return s; }

        /// <summary>Thân yêu ma: vết mực loang tròn. Rộng 1 đơn vị.</summary>
        public static Sprite Blob(int v) => Get("blob" + v, () =>
        {
            rng = new System.Random(100 + v); var b = new Buf(128, 128);
            for (int i = 0; i < 24; i++) { float a = R(0, Mathf.PI * 2), d = R(0, 24), r = R(12, 30); b.Radial(64 + Mathf.Cos(a) * d, 64 + Mathf.Sin(a) * d, r, .85f, .5f); }
            for (int i = 0; i < 8; i++) { float a = R(0, Mathf.PI * 2), d = R(30, 58); b.Disc(64 + Mathf.Cos(a) * d, 64 + Mathf.Sin(a) * d, R(1.2f, 4.5f), .55f); }
            return Spr(b.Tex(Palette.Muc), 128);
        });

        /// <summary>Vết mực văng khi yêu ma tan. Rộng 1 đơn vị.</summary>
        public static Sprite Splat(int v) => Get("splat" + v, () =>
        {
            rng = new System.Random(200 + v); var b = new Buf(128, 128);
            for (int i = 0; i < 18; i++) { float a = R(0, Mathf.PI * 2), d = R(0, 34), r = R(9, 22); b.Radial(64 + Mathf.Cos(a) * d, 64 + Mathf.Sin(a) * d, r, .85f, .5f); }
            for (int i = 0; i < 26; i++) { float a = R(0, Mathf.PI * 2), d = R(30, 58); b.Disc(64 + Mathf.Cos(a) * d, 64 + Mathf.Sin(a) * d, R(1.2f, 4.5f), .55f); }
            return Spr(b.Tex(Palette.Muc), 128);
        });

        /// <summary>Thớ giấy dó: lốm đốm và sợi xơ, lát kín được. 4 đơn vị mỗi ô.</summary>
        public static Sprite Grain() => Get("grain", () =>
        {
            rng = new System.Random(3); var b = new Buf(256, 256);
            for (int i = 0; i < 900; i++) b.Disc(R(0, 256), R(0, 256), R(.3f, .8f), R(.25f, .9f));
            for (int i = 0; i < 70; i++)
            {
                float x = R(20, 236), y = R(20, 236), a = R(0, Mathf.PI * 2), l = R(6, 22);
                b.Stroke(new Vector2(x, y), new Vector2(x + Mathf.Cos(a + .5f) * l * .5f, y + Mathf.Sin(a + .5f) * l * .5f), new Vector2(x + Mathf.Cos(a) * l, y + Mathf.Sin(a) * l), .7f, .5f, R(.5f, 1f));
            }
            return Spr(b.Tex(Palette.A(Palette.Nau, .11f), TextureWrapMode.Repeat), 64);
        });

        /// <summary>Khóm cỏ (0-2) hoặc hòn đá (3-4) vẽ mực. Rộng 1 đơn vị.</summary>
        public static Sprite Tuft(int v) => Get("tuft" + v, () =>
        {
            rng = new System.Random(300 + v); var b = new Buf(96, 96);
            if (v < 3)
                for (int i = 0; i < 7; i++)
                {
                    float x = 48 + R(-14, 14);
                    b.Stroke(new Vector2(x, 16), new Vector2(x + R(-8, 8), 41), new Vector2(x + R(-18, 18), 96 - R(28, 50)), R(1.6f, 3f), .6f, R(.35f, .7f));
                }
            else
            {
                b.Radial(48, 38, 34, .35f, .2f);
                b.Stroke(new Vector2(18, 30), new Vector2(30, 66), new Vector2(52, 60), 2.6f, 2.2f, .75f);
                b.Stroke(new Vector2(52, 60), new Vector2(74, 56), new Vector2(80, 32), 2.2f, 1.4f, .75f);
            }
            return Spr(b.Tex(Palette.Muc), 96);
        });

        /// <summary>Hạt linh khí phát sáng. Rộng 1 đơn vị.</summary>
        public static Sprite Glow() => Get("glow", () =>
        {
            const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color[N * N]; Color c0 = new(.94f, 1f, .98f, 1), c1 = Palette.A(Palette.Ngoc, .95f), c2 = Palette.A(Palette.Ngoc, 0);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - N / 2f) * (x + .5f - N / 2f) + (y + .5f - N / 2f) * (y + .5f - N / 2f)) / (N / 2f);
                    px[y * N + x] = d < .25f ? Color.Lerp(c0, c1, d / .25f) : d < 1 ? Color.Lerp(c1, c2, (d - .25f) / .75f) : c2;
                }
            t.SetPixels(px); t.Apply(true, true); return Spr(t, N);
        });

        /// <summary>Chấm tròn đặc (mắt yêu ma). Rộng 1 đơn vị, tô màu bằng SpriteRenderer.color.</summary>
        public static Sprite Dot() => Get("dot", () => { var b = new Buf(32, 32); b.Disc(16, 16, 14.5f, 1); return Spr(b.Tex(Color.white), 32); });

        /// <summary>Bóng mờ dưới chân. Rộng 1 đơn vị.</summary>
        public static Sprite Soft() => Get("soft", () => { var b = new Buf(64, 64); b.Radial(32, 32, 31, .9f, .6f); return Spr(b.Tex(Color.white), 64); });

        /// <summary>Vòng tròn mảnh (vòng ngọc khi niệm chú). Rộng 1 đơn vị.</summary>
        public static Sprite Ring() => Get("ring", () =>
        {
            var b = new Buf(128, 128);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - 64) * (x + .5f - 64) + (y + .5f - 64) * (y + .5f - 64));
                    b.a[y * 128 + x] = Mathf.Clamp01(5f - Mathf.Abs(d - 58));
                }
            return Spr(b.Tex(Color.white), 128);
        });

        /// <summary>Vệt chém hình trăng lưỡi liềm, dày ở giữa, nhọn hai đầu, mở về bên phải. Rộng 1 đơn vị, gốc ở tâm cung.</summary>
        public static Sprite Crescent() => Get("crescent", () =>
        {
            const int N = 128; var b = new Buf(N, N);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = x + .5f - N / 2f, dy = y + .5f - N / 2f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (Mathf.Abs(a) > 80) continue;
                    float th = 14 * Mathf.Cos(a / 80 * Mathf.PI / 2), mid = 52 - th * .35f;
                    b.a[y * N + x] = Mathf.Clamp01(th * .5f + .5f - Mathf.Abs(r - mid)) * Mathf.Clamp01(1.2f - Mathf.Abs(a) / 80);
                }
            return Spr(b.Tex(Color.white), N);
        });

        /// <summary>Cặp sừng của yêu ma lớn. Rộng 1 đơn vị, gốc ở giữa đáy.</summary>
        public static Sprite Horns() => Get("horns", () =>
        {
            var b = new Buf(64, 64);
            b.Stroke(new Vector2(22, 6), new Vector2(16, 30), new Vector2(8, 58), 7, 2, 1);
            b.Stroke(new Vector2(42, 6), new Vector2(48, 30), new Vector2(56, 58), 7, 2, 1);
            return Spr(b.Tex(Palette.Muc), 64, new Vector2(.5f, 0));
        });

        /// <summary>Ô trắng cho thanh máu, lớp phủ.</summary>
        public static Sprite White() => Get("white", () =>
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(); return Spr(t, 4);
        });

        /// <summary>Khung giấy bo góc có viền bút lông, cắt 9 ô cho bảng và nút.</summary>
        public static Sprite Panel() => Get("panel", () =>
        {
            const int N = 96, rad = 18; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + .5f - N / 2f) - (N / 2f - rad), 0), qy = Mathf.Max(Mathf.Abs(y + .5f - N / 2f) - (N / 2f - rad), 0);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - rad;      // âm là bên trong
                    float inside = Mathf.Clamp01(.5f - d), edge = Mathf.Clamp01(1 - Mathf.Abs(d + 2.2f) / 1.6f);
                    px[y * N + x] = new Color(Mathf.Lerp(1, .25f, edge), Mathf.Lerp(1, .23f, edge), Mathf.Lerp(1, .22f, edge), inside);
                }
            t.SetPixels(px); t.Apply();
            return Spr(t, 100, null, new Vector4(rad + 4, rad + 4, rad + 4, rad + 4));
        });
    }
}
