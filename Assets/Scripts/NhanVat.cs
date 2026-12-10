using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MacKiem
{
    /// <summary>
    /// Nhân vật một hình (Resources/NhanVat/nhanvat.png), không xương.
    /// Cử động bằng cách nảy, nghiêng, co giãn cả hình, kèm vệt chém và vòng niệm chú,
    /// giống các game "survivors" hình chibi. Đổi nhân vật chỉ cần thay đúng một ảnh.
    /// </summary>
    public class NhanVat : MonoBehaviour
    {
        static readonly Dictionary<string, Sprite> sprites = new();

        [Tooltip("Chiều cao nhân vật, đơn vị thế giới")] public float chieuCao = 1.9f;
        [Tooltip("Cỡ chung (1 là giữ nguyên)")] public float coThan = 1f;
        [Header("Cử động")]
        public float doNay = .09f;
        public float tanSoChay = 11f;
        public float gocNghieng = 7f;

        [HideInInspector] public float face = 1;
        [HideInInspector] public bool moving;

        public string Act { get; private set; }
        public float Au { get; private set; }
        public Transform Tip { get; private set; }
        public Transform Hand { get; private set; }
        public Transform Chest { get; private set; }

        [Header("Chuỗi khung cắt từ video (Resources/NhanVat/hoat_anh.json)")]
        [Tooltip("Nhân với tốc độ khung của vòng chạy")] public float tocDoChay = 1.6f;

        [System.Serializable] class Clip { public int n; public float fps, px, py, cao; public int ra; }
        [System.Serializable] class Meta { public Clip dung, chay, chem, niem; }
        Sprite[] fDung, fChay, fChem, fNiem; Meta meta;
        bool HasFrames => fChay != null && fChay.Length > 0;

        [Tooltip("Tốc độ khung của động tác chém khi đứng yên / khi đang chạy")] public float fpsChemDung = 32, fpsChemChay = 28;
        [Tooltip("Niệm chú lúc đang chạy diễn nhanh hơn, để chân bớt khựng")] public float nhanNiemKhiChay = 1.5f;

        float dur = 1, t, ph, run, runT;
        int c0, c1;   // khung đầu, khung cuối của cú chém đang diễn
        /// <summary>Còn bao lâu nữa thì tới khung ra đòn của cú chém vừa bắt đầu (0 nếu không có khung video).</summary>
        public float ReleaseDelay { get; private set; }
        Transform body; SpriteRenderer sr, slash, castRing, hurtSplat;

        /// <summary>
        /// Diễn một động tác. "slash" được gọi mỗi lần phóng kiếm: đứng yên thì vung trọn từ lúc giơ kiếm,
        /// đang chạy thì chỉ diễn nhịp vung ngắn quanh khung ra đòn rồi chạy tiếp.
        /// </summary>
        public void Play(string a, float d)
        {
            if (HasFrames && a == "slash" && fChem != null)
            {
                ReleaseDelay = 0;
                if (Act == "slash" && Au < .45f) return;           // đang vung dở thì để vung xong
                if (Act == "cast" && Au < .7f) return;             // không cắt ngang lúc niệm chú
                int ra = meta.chem.ra > 0 ? meta.chem.ra : fChem.Length / 2;
                c0 = moving ? Mathf.Max(0, ra - 1) : Mathf.Max(0, ra - 3);
                c1 = moving ? Mathf.Min(fChem.Length, ra + 4) : fChem.Length;
                Act = a; Au = 0; dur = (c1 - c0) / (moving ? fpsChemChay : fpsChemDung);
                ReleaseDelay = (ra - c0) * dur / (c1 - c0);
                return;
            }
            if (HasFrames && a == "cast" && fNiem != null)
            {
                Act = a; Au = 0; dur = fNiem.Length / meta.niem.fps / (moving ? nhanNiemKhiChay : 1);
                return;
            }
            Act = a; Au = 0; dur = d;
        }

        Sprite[] LoadClip(string name, Clip c)
        {
            if (c == null || c.n <= 0) return null;
            var arr = new Sprite[c.n];
            for (int i = 0; i < c.n; i++)
            {
                var tex = Resources.Load<Texture2D>("NhanVat/" + name + "_" + i.ToString("00"));
                if (tex == null) return null;
                arr[i] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(c.px, c.py), c.cao / chieuCao, 0, SpriteMeshType.FullRect);
            }
            return arr;
        }

        /// <summary>Hình từ Resources/NhanVat. "nhanvat": gốc ở giữa chân; "sword": gốc ở chuôi, lưỡi chĩa xuống.</summary>
        public static Sprite SpriteOf(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("NhanVat/" + name);
            if (tex == null) return null;
            Vector2 pivot = name == "sword" ? new Vector2(59f / tex.width, 1 - 60f / tex.height) : new Vector2(.5f, 0);
            float ppu = name == "sword" ? 100f / (2 * .117f * .9f) : tex.height / 1.9f;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            s.name = name; return sprites[name] = s;
        }

        /// <summary>Dựng hình và hiệu ứng đi kèm. Gọi một lần sau khi tạo.</summary>
        public void Build(Material lineMat)
        {
            gameObject.AddComponent<SortingGroup>();
            body = new GameObject("Than").transform; body.SetParent(transform, false);
            sr = body.gameObject.AddComponent<SpriteRenderer>(); sr.sprite = SpriteOf("nhanvat"); sr.sortingOrder = 10;
            var json = Resources.Load<TextAsset>("NhanVat/hoat_anh");
            if (json != null)
            {
                meta = JsonUtility.FromJson<Meta>(json.text);
                fDung = LoadClip("dung", meta.dung); fChay = LoadClip("chay", meta.chay); fChem = LoadClip("chem", meta.chem); fNiem = LoadClip("niem", meta.niem);
                if (fDung != null) sr.sprite = fDung[0];
            }
            float k = HasFrames || !sr.sprite ? 1 : chieuCao / sr.sprite.bounds.size.y; // khung video đã đúng cỡ nhờ PPU
            body.localScale = Vector3.one * k;

            Chest = Child(transform, "Nguc", new Vector3(0, chieuCao * .62f, 0));
            Hand = Child(transform, "BanTay", new Vector3(chieuCao * .2f, chieuCao * .45f, 0));
            Tip = Child(transform, "MuiKiem", new Vector3(chieuCao * .45f, chieuCao * .2f, 0));

            slash = Fx("VetChem", VeMuc.Crescent(), 20); slash.color = Palette.A(Palette.Muc, .8f);
            castRing = Fx("VongNgoc", VeMuc.Ring(), 21); castRing.color = Palette.Ngoc;
            hurtSplat = Fx("VetDau", VeMuc.Splat(1), 22);
            Apply();
        }

        SpriteRenderer Fx(string n, Sprite s, int order)
        {
            var r = new GameObject(n).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false); r.sprite = s; r.sortingOrder = order; r.enabled = false; return r;
        }
        static Transform Child(Transform p, string n, Vector3 lp) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = lp; return t; }
        public static Gradient Grad(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(b.a, 1) });
            return g;
        }
        static float Sm(float x) => x * x * (3 - 2 * x);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || body == null) return;
            t += dt; ph += dt * tanSoChay; run += ((moving ? 1 : 0) - run) * Mathf.Min(1, dt * 9);
            if (moving) runT += dt; else runT = 0;
            if (Act != null) { Au += dt / dur; if (Au >= 1) Act = null; }
            Apply();
        }

        void Apply()
        {
            // Đứng: thở nhẹ. Chạy: nảy từng bước, chúi về trước, lắc nhẹ, hơi bẹp khi chạm đất.
            float breathe = Mathf.Sin(t * 2.2f), hop = Mathf.Abs(Mathf.Sin(ph)), land = Mathf.Pow(1 - hop, 6);
            float y = run * hop * doNay, x = 0;
            float rot = -run * gocNghieng * .8f + run * Mathf.Sin(ph) * gocNghieng * .5f;
            float sy = 1 + (1 - run) * .018f * breathe - run * .07f * land + run * .03f * hop, sx = 1 - (sy - 1) * .6f;
            Color tint = Color.white;
            bool frames = HasFrames;
            if (frames)
            {
                // Video đã có bước chân và lắc người: code chỉ thêm nhịp thở khi đứng.
                y = 0; rot = 0; sy = 1 + (1 - run) * .015f * breathe; sx = 1 - (sy - 1) * .6f;
                if (Act == "slash" && fChem != null) sr.sprite = fChem[Mathf.Clamp(c0 + (int)(Au * (c1 - c0)), c0, c1 - 1)];
                else if (Act == "cast" && fNiem != null) sr.sprite = fNiem[Mathf.Clamp((int)(Au * fNiem.Length), 0, fNiem.Length - 1)];
                else if (moving) sr.sprite = fChay[(int)(runT * meta.chay.fps * tocDoChay) % fChay.Length];
                else sr.sprite = fDung != null ? fDung[0] : fChay[0];
            }

            slash.enabled = false; castRing.enabled = false; hurtSplat.enabled = false;
            float u = Au;
            if (Act == "slash" && !frames)
            {
                // Lấy đà ngả ra sau, rồi lao về trước thật nhanh, rồi thu về.
                if (u < .3f) { float q = Sm(u / .3f); rot += 9 * q; sy *= 1 + .05f * q; }
                else if (u < .5f) { float q = Sm((u - .3f) / .2f); rot += Mathf.Lerp(9, -16, q); x += .14f * q; sy *= 1 - .04f * q; sx *= 1 + .06f * q; }
                else { float q = 1 - Sm((u - .5f) / .5f); rot += -16 * q; x += .14f * q; }
                if (u > .28f && u < .75f)
                {
                    float q = (u - .28f) / .47f;
                    slash.enabled = true;
                    slash.transform.localPosition = new Vector3(chieuCao * .32f, chieuCao * .5f, 0);
                    slash.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(70, -70, Sm(Mathf.Min(1, q * 1.6f))));
                    slash.transform.localScale = Vector3.one * chieuCao * (.9f + .25f * q);
                    slash.color = Palette.A(Palette.Muc, .8f * (1 - q * q));
                }
            }
            else if (Act == "cast")
            {
                float w = Sm(Mathf.Min(1, u / .2f)) * (u > .8f ? 1 - Sm((u - .8f) / .2f) : 1);
                if (!frames) { y += .1f * w; rot += 6 * w; sy *= 1 + .04f * w; }
                tint = Color.Lerp(Color.white, new Color(.82f, 1, .93f), w * .6f);
                if (u > .15f && u < .9f)
                {
                    castRing.enabled = true;
                    castRing.transform.localPosition = new Vector3(0, .05f, 0);
                    castRing.transform.localScale = new Vector3(1.6f, .55f, 1) * (.8f + .2f * Mathf.Sin(t * 20));
                    castRing.color = Palette.A(Palette.Ngoc, .8f * w);
                }
            }
            else if (Act == "hurt")
            {
                float w = 1 - Sm(u);
                rot += 12 * w; x -= .12f * w;
                tint = Color.Lerp(Color.white, new Color(1, .55f, .5f), w);
                if (u < .5f) { hurtSplat.enabled = true; hurtSplat.transform.localPosition = Chest.localPosition; hurtSplat.transform.localScale = Vector3.one * .7f; hurtSplat.color = Palette.A(Color.white, 1 - u * 2); }
            }

            transform.localScale = new Vector3(face * coThan, coThan, 1);
            float k = HasFrames || !sr.sprite ? 1 : chieuCao / sr.sprite.bounds.size.y; // khung video đã đúng cỡ nhờ PPU
            body.localPosition = new Vector3(x, y, 0);
            body.localRotation = Quaternion.Euler(0, 0, rot);
            body.localScale = new Vector3(k * sx, k * sy, 1);
            sr.color = tint;
        }
    }
}
