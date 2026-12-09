using System;
using UnityEngine;

namespace MacKiem
{
    /// <summary>
    /// Âm thanh tạm, tổng hợp bằng code (chưa có file âm thanh).
    /// Âm lượng đi qua hai hệ số Nhac và HieuUng (lưu trong PlayerPrefs) thay cho Audio Mixer.
    /// </summary>
    public class AmThanh : MonoBehaviour
    {
        public static AmThanh I;
        public static float Nhac { get => PlayerPrefs.GetFloat("amNhac", .6f); set { PlayerPrefs.SetFloat("amNhac", value); if (I) I.nen.volume = value * .55f; } }
        public static float HieuUng { get => PlayerPrefs.GetFloat("amHieuUng", .8f); set => PlayerPrefs.SetFloat("amHieuUng", value); }

        public AudioClip trung, tan, linhKhi, dotPha, set, chem, bam, bi, thang, thua, nenClip;
        AudioSource nen; AudioSource[] kenh; int ke; float[] cho = new float[16];

        const int SR = 44100;
        static System.Random rng = new(11);
        static float N() => (float)rng.NextDouble() * 2 - 1;

        void Awake()
        {
            I = this;
            trung = Clip("trung", .07f, t => (N() * .5f + Mathf.Sin(t * 2 * Mathf.PI * 180) * .6f) * Mathf.Exp(-t * 55));
            tan = Clip("tan", .16f, Brush(.16f, 900, 200));
            linhKhi = Clip("linhKhi", .11f, t => Mathf.Sin(2 * Mathf.PI * (880 * t + 2200 * t * t)) * Mathf.Exp(-t * 30) * .7f);
            dotPha = Clip("dotPha", 1.4f, t => Pluck(t, 523.25f, 0) + Pluck(t, 659.25f, .12f) + Pluck(t, 783.99f, .24f) + Pluck(t, 1046.5f, .36f) * .8f);
            set = Clip("set", .7f, Thunder());
            chem = Clip("chem", .18f, Whoosh());
            bam = Clip("bam", .03f, t => N() * Mathf.Exp(-t * 160) * .6f);
            bi = Clip("bi", .22f, t => (Mathf.Sin(2 * Mathf.PI * (120 * t - 120 * t * t)) * .8f + N() * .15f) * Mathf.Exp(-t * 14));
            thang = Clip("thang", 2.2f, t => Pluck(t, 392, 0) + Pluck(t, 523.25f, .18f) + Pluck(t, 659.25f, .36f) + Pluck(t, 783.99f, .54f) + Pluck(t, 1046.5f, .8f));
            thua = Clip("thua", 1.8f, t => Pluck(t, 392, 0) + Pluck(t, 311.13f, .25f) + Pluck(t, 261.63f, .5f) + Pluck(t, 196, .8f));
            nenClip = Ambient();

            nen = gameObject.AddComponent<AudioSource>();
            nen.clip = nenClip; nen.loop = true; nen.volume = Nhac * .55f; nen.playOnAwake = false; nen.Play();
            kenh = new AudioSource[10];
            for (int i = 0; i < kenh.Length; i++) { kenh[i] = gameObject.AddComponent<AudioSource>(); kenh[i].playOnAwake = false; }
        }

        /// <summary>Phát một tiếng. Cùng một tiếng không phát lại quá dày (giãn cách tối thiểu), cao độ lệch ±8%.</summary>
        public void Phat(AudioClip c, float vol = 1, float gian = .03f, float lech = .08f)
        {
            if (c == null) return;
            int id = (c.GetHashCode() & 0x7fffffff) % cho.Length;
            if (Time.unscaledTime < cho[id]) return; cho[id] = Time.unscaledTime + gian;
            var s = kenh[ke = (ke + 1) % kenh.Length];
            s.pitch = 1 + UnityEngine.Random.Range(-lech, lech); s.PlayOneShot(c, vol * HieuUng);
        }

        // ---------- tổng hợp ----------
        static AudioClip Clip(string name, float len, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(len * SR); var d = new float[n]; float fade = .005f * SR;
            for (int i = 0; i < n; i++)
            {
                float env = Mathf.Min(1, i / fade) * Mathf.Min(1, (n - 1 - i) / fade);
                d[i] = Mathf.Clamp(f(i / (float)SR) * env, -1, 1) * .8f;
            }
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }
        /// Tiếng gảy dây đàn tranh: sóng sin có họa âm, tắt dần.
        static float Pluck(float t, float hz, float at)
        {
            t -= at; if (t < 0) return 0;
            float w = 2 * Mathf.PI * hz * t;
            return (Mathf.Sin(w) + .35f * Mathf.Sin(2 * w) + .12f * Mathf.Sin(3 * w)) * Mathf.Exp(-t * 3.2f) * Mathf.Min(1, t * 400) * .25f;
        }
        /// Tiếng nét bút quét: nhiễu qua bộ lọc thấp, tần số cắt hạ dần.
        static Func<float, float> Brush(float len, float f0, float f1)
        {
            float y = 0; return t => { float fc = Mathf.Lerp(f0, f1, t / len), a = 1 - Mathf.Exp(-2 * Mathf.PI * fc / SR); y += (N() - y) * a; return y * 3f * Mathf.Exp(-t * 18); };
        }
        static Func<float, float> Whoosh()
        {
            float lo = 0, hi = 0; return t => { float k = t / .18f, fc = Mathf.Lerp(600, 3000, Mathf.Sin(k * Mathf.PI)), a = 1 - Mathf.Exp(-2 * Mathf.PI * fc / SR); lo += (N() - lo) * a; hi += (lo - hi) * a * .5f; return (lo - hi) * 4f * Mathf.Sin(k * Mathf.PI); };
        }
        static Func<float, float> Thunder()
        {
            float y = 0; return t => { float a = 1 - Mathf.Exp(-2 * Mathf.PI * Mathf.Lerp(4000, 300, Mathf.Min(1, t * 4)) / SR); y += (N() - y) * a; return y * (t < .015f ? 3f : 2.2f) * Mathf.Exp(-t * 6); };
        }
        /// Nền: gió nhẹ (nhiễu nâu) và tiếng trầm ngân chậm, lặp liền 8 giây.
        static AudioClip Ambient()
        {
            const float L = 8; int n = (int)(L * SR); var d = new float[n]; float b = 0;
            for (int i = 0; i < n; i++)
            {
                b = Mathf.Clamp(b + N() * .02f, -1, 1); b *= .998f;
                float t = i / (float)SR, sw = .5f + .5f * Mathf.Sin(2 * Mathf.PI * t / L);
                d[i] = b * .35f + (Mathf.Sin(2 * Mathf.PI * 110 * t) * .05f + Mathf.Sin(2 * Mathf.PI * 165 * t) * .03f) * (.4f + .6f * sw);
            }
            int x = SR / 2; // nối đuôi vào đầu cho khỏi tiếng tách khi lặp
            for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1 - k); }
            var c = AudioClip.Create("nen", n - x, 1, SR, false); var e = new float[n - x]; Array.Copy(d, e, n - x); c.SetData(e, 0); return c;
        }
    }
}
