using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MacKiem
{
    /// <summary>
    /// Nhân vật ghép từ 12 mảnh tranh Gemini (Resources/NhanVat) trên 17 xương.
    /// Tư thế tính bằng code: đứng thở, chạy, vung kiếm, niệm chú, trúng đòn; tóc và dải lụa bay theo lò xo.
    /// Đơn vị gốc trong bảng là đơn vị của bản web (người cao khoảng 205), chia 100 ra đơn vị Unity.
    /// </summary>
    public class NhanVat : MonoBehaviour
    {
        const float AK = .117f, FOOT = 1.13f, D2R = Mathf.Rad2Deg;

        // Mảnh: tâm xoay x, y tính trên tấm gốc (gấp đôi cỡ ảnh trong Resources), hệ số cỡ.
        static readonly Dictionary<string, (float px, float py, float m)> AP = new()
        {
            ["head"] = (170, 300, 1), ["hair"] = (225, 60, 1), ["ribbon"] = (205, 35, 1), ["torso"] = (200, 455, 1),
            ["armU"] = (110, 30, .74f), ["armL"] = (100, 40, .74f), ["sword"] = (118, 120, .9f), ["skirtF"] = (215, 50, 1),
            ["skirtB"] = (240, 50, 1), ["thigh"] = (120, 40, 1), ["shin"] = (100, 40, 1), ["sashT"] = (240, 30, 1),
        };
        // Xương: tên, cha, điểm gắn trên mảnh của cha, thứ tự vẽ, góc nghỉ, mảnh, tô tối (tay chân phía sau).
        static readonly (string n, string par, float ax, float ay, float z, float rest, string pc, bool dk)[] AB =
        {
            ("hip", null, 200, 455, 0, 0, null, false),
            ("torso", "hip", 200, 455, 5, 0, "torso", false), ("head", "torso", 235, 75, 7, 0, "head", false),
            ("hair", "head", 115, 60, 6, 0, "hair", false), ("rib", "head", 100, 70, 5.8f, .3f, "ribbon", false),
            ("armBU", "torso", 75, 140, 0, .15f, "armU", true), ("armBL", "armBU", 100, 320, 0, -.2f, "armL", true),
            ("armFU", "torso", 270, 140, 10, -.1f, "armU", false), ("armFL", "armFU", 100, 320, 11, -.3f, "armL", false),
            ("sword", "armFL", 195, 525, 10.5f, .166f, "sword", false),
            ("thighB", "hip", 170, 450, 1.6f, 0, "thigh", true), ("shinB", "thighB", 115, 365, 1.6f, 0, "shin", true),
            ("thighF", "hip", 230, 452, 3, 0, "thigh", false), ("shinF", "thighF", 115, 365, 3, 0, "shin", false),
            ("skirtB", "hip", 200, 440, 2, 0, "skirtB", false), ("skirtF", "hip", 200, 440, 8, 0, "skirtF", false),
            ("sashT", "hip", 80, 445, 1.5f, .1f, "sashT", false),
        };
        static readonly Dictionary<string, Sprite> sprites = new();

        [Tooltip("Cỡ nhân vật: 1 thì cao khoảng 2 đơn vị")] public float coThan = .9f;
        [HideInInspector] public float face = 1;
        [HideInInspector] public bool moving;

        public string Act { get; private set; }
        public float Au { get; private set; }
        public Transform Tip { get; private set; }
        public Transform Hand { get; private set; }
        public Transform Chest { get; private set; }

        float dur = 1, t, ph, run;
        readonly float[] hair = { .2f, .06f, .06f }, rib = { 1, .25f, .25f };
        readonly Dictionary<string, Transform> bone = new();
        readonly Dictionary<string, float> P = new(), A = new();
        Transform body; TrailRenderer trail; SpriteRenderer castRing, hurtSplat;

        public void Play(string a, float d) { Act = a; Au = 0; dur = d; }

        static string PieceOf(string n) { if (n == "hip") return "torso"; foreach (var b in AB) if (b.n == n) return b.pc; return null; }
        static Vector3 Pt(string pc, float x, float y) { var (px, py, m) = AP[pc]; return new Vector3((x - px) * AK * m / 100f, -(y - py) * AK * m / 100f, 0); }
        public static Sprite SpriteOf(string pc)
        {
            if (sprites.TryGetValue(pc, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("NhanVat/" + pc);
            var (px, py, m) = AP[pc];
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(px / 2f / tex.width, 1 - py / 2f / tex.height), 100f / (2 * AK * m), 0, SpriteMeshType.FullRect);
            s.name = pc; return sprites[pc] = s;
        }

        /// <summary>Dựng 17 xương và gắn mảnh tranh. Gọi một lần sau khi tạo.</summary>
        public void Build(Material lineMat)
        {
            gameObject.AddComponent<SortingGroup>();
            body = new GameObject("Than").transform; body.SetParent(transform, false);
            foreach (var b in AB)
            {
                var tf = new GameObject(b.n).transform;
                tf.SetParent(b.par == null ? body : bone[b.par], false);
                if (b.par != null) { var (px, py, m) = AP[PieceOf(b.par)]; tf.localPosition = new Vector3((b.ax - px) * AK * m / 100f, -(b.ay - py) * AK * m / 100f, 0); }
                if (b.pc != null)
                {
                    var sr = tf.gameObject.AddComponent<SpriteRenderer>();
                    sr.sprite = SpriteOf(b.pc); sr.sortingOrder = Mathf.RoundToInt(b.z * 10);
                    if (b.dk) sr.color = new Color(.72f, .73f, .75f);
                }
                bone[b.n] = tf;
            }
            Tip = Child(bone["sword"], "MuiKiem", Pt("sword", 225, 770));
            Hand = Child(bone["armFL"], "BanTay", Pt("armL", 195, 525));
            Chest = Child(bone["torso"], "Nguc", Pt("torso", 200, 250));

            trail = Tip.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = lineMat; trail.time = .12f; trail.minVertexDistance = .02f; trail.emitting = false;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, .13f), new Keyframe(1, 0));
            trail.colorGradient = Grad(Palette.A(Palette.Muc, .55f), Palette.A(Palette.Muc, 0));
            trail.sortingOrder = 200; trail.numCapVertices = 3;

            castRing = new GameObject("VongNgoc").AddComponent<SpriteRenderer>();
            castRing.transform.SetParent(transform, false); castRing.sprite = VeMuc.Ring(); castRing.color = Palette.Ngoc; castRing.sortingOrder = 210; castRing.enabled = false;
            hurtSplat = new GameObject("VetDau").AddComponent<SpriteRenderer>();
            hurtSplat.transform.SetParent(transform, false); hurtSplat.sprite = VeMuc.Splat(1); hurtSplat.sortingOrder = 205; hurtSplat.enabled = false;
            Apply();
        }

        static Transform Child(Transform p, string n, Vector3 lp) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = lp; return t; }
        public static Gradient Grad(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(b.a, 1) });
            return g;
        }

        static float Sm(float x) => x * x * (3 - 2 * x);
        static float Lerp(float a, float b, float k) => a + (b - a) * k;
        float Get(Dictionary<string, float> d, string k) => d.TryGetValue(k, out var v) ? v : 0;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || body == null) return;
            t += dt; ph += dt * 11; run += ((moving ? 1 : 0) - run) * Mathf.Min(1, dt * 9);
            if (Act != null) { Au += dt / dur; if (Au >= 1) Act = null; }
            float st = run, f = Mathf.Min(1, dt * 7);
            float[] h0 = { .2f, .06f, .06f }, h1 = { .75f, .25f, .2f }, r0 = { 1, .25f, .25f }, r1 = { .35f, .2f, .2f };
            for (int i = 0; i < 3; i++)
            {
                float th = h0[i] + st * h1[i] + Mathf.Sin(t * 4 - i * .9f) * (.05f + .12f * st); hair[i] += (th - hair[i]) * f;
                float tr = r0[i] + st * r1[i] + Mathf.Sin(t * 5.3f - i * 1.1f) * (.12f + .2f * st); rib[i] += (tr - rib[i]) * f;
            }
            Apply();
        }

        void Loco()
        {
            float b = Mathf.Sin(t * 2.2f), s = Mathf.Sin(ph), r = run;
            void L(string k, float idle, float runV) => P[k] = Lerp(idle, runV, r);
            L("x", 0, 0); L("y", b * 1.5f, -Mathf.Abs(Mathf.Cos(ph)) * 5);
            L("torso", .04f + b * .015f, .24f); L("head", -.03f - b * .01f, -.14f);
            L("armBU", .18f, -s * .7f); L("armBL", -.25f, -.75f); L("armFU", -.12f + b * .02f, s * .7f); L("armFL", -.35f, -.75f);
            L("sword", .7f, 1.2f); L("thighF", -.08f, -s * .85f); L("thighB", .1f, s * .85f);
            L("shinF", .05f, Mathf.Max(0, Mathf.Sin(ph + 1.3f)) * 1.25f); L("shinB", .08f, Mathf.Max(0, -Mathf.Sin(ph + 1.3f)) * 1.25f);
        }

        float ActPose()
        {
            A.Clear(); float u = Au;
            if (Act == "slash")
            {
                if (u < .3f) { float k = Sm(u / .3f); A["torso"] = -.12f * k; A["armFU"] = Lerp(-.12f, 2.6f, k); A["armFL"] = Lerp(-.35f, -.5f, k); A["sword"] = Lerp(.7f, .3f, k); A["armBU"] = Lerp(.18f, -.6f, k); return Mathf.Min(1, u / .08f); }
                if (u < .55f) { float k = Sm((u - .3f) / .25f); A["torso"] = Lerp(-.12f, .4f, k); A["head"] = .05f; A["armFU"] = Lerp(2.6f, 4.6f, k); A["armFL"] = Lerp(-.5f, -.05f, k); A["sword"] = Lerp(.3f, -.1f, k); A["armBU"] = Lerp(-.6f, .8f, k); return 1; }
                A["torso"] = .4f; A["head"] = .05f; A["armFU"] = 4.6f - Mathf.PI * 2; A["armFL"] = -.05f; A["sword"] = -.1f; A["armBU"] = .8f; return 1 - Sm((u - .55f) / .45f);
            }
            if (Act == "cast")
            {
                A["torso"] = -.08f; A["head"] = -.08f; A["armFU"] = -1.5f; A["armFL"] = -.08f; A["sword"] = 1.4f; A["armBU"] = -1.15f; A["armBL"] = -1.1f;
                return Sm(Mathf.Min(1, u / .2f)) * (u > .8f ? 1 - Sm((u - .8f) / .2f) : 1);
            }
            if (Act == "hurt") { A["x"] = -8 * (1 - u); A["torso"] = -.4f; A["head"] = -.35f; A["armFU"] = .8f; A["armBU"] = 1.1f; A["armFL"] = -.3f; A["armBL"] = -.3f; return 1 - Sm(u); }
            return 0;
        }

        void Apply()
        {
            Loco(); float w = ActPose();
            foreach (var kv in A) P[kv.Key] = Lerp(Get(P, kv.Key), kv.Value, w);
            P["skirtB"] = Get(P, "thighB") * .45f; P["skirtF"] = Get(P, "thighF") * .45f;

            transform.localScale = new Vector3(face * coThan, coThan, 1);
            body.localPosition = new Vector3(Get(P, "x") / 100f, -Get(P, "y") / 100f + FOOT, 0);
            foreach (var b in AB)
            {
                float rot = b.rest + Get(P, b.n);
                if (b.n == "hair") rot = b.rest + (hair[0] - .2f) * .7f;
                else if (b.n == "rib") rot = b.rest + (rib[0] - 1) * .9f;
                else if (b.n == "sashT") rot = b.rest + (rib[1] - .25f) * 1.2f + run * .5f;
                bone[b.n].localRotation = Quaternion.Euler(0, 0, -rot * D2R);
            }

            trail.emitting = Act == "slash" && Au > .27f && Au < .6f;
            bool cast = Act == "cast" && Au > .18f && Au < .85f;
            castRing.enabled = cast;
            if (cast) { castRing.transform.position = Hand.position; castRing.transform.localScale = Vector3.one * (.22f + .08f * Mathf.Sin(t * 24)); }
            bool hurt = Act == "hurt" && Au < .5f;
            hurtSplat.enabled = hurt;
            if (hurt) { hurtSplat.transform.position = Chest.position; hurtSplat.transform.localScale = Vector3.one * .6f; hurtSplat.color = Palette.A(Color.white, 1 - Au * 2); }
        }
    }
}
