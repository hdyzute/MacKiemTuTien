using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace MacKiem
{
    public enum TrangThai { Cho, Choi, ChonCongPhap, TamDung, Thang, Thua }

    [Serializable]
    public class KyLuc { public int lv = 1; public float t; public int kills; public int thang; }

    /// <summary>
    /// Trận đấu: chủ duy nhất của trạng thái ván chơi. Di chuyển, yêu ma kéo tới, công pháp tự đánh,
    /// nhặt linh khí để lên tầng, chọn công pháp, trụ đủ thời gian để độ kiếp.
    /// Đơn vị thế giới giống bản web: người cao khoảng 1,85, yêu ma bán kính 0,42.
    /// </summary>
    public class TranDau : MonoBehaviour
    {
        public static TranDau I;
        static bool vaoNgay;  // "Tu luyện lại" thì bỏ qua màn chính

        public const int KIEM = 0, LOI = 1, TRAN = 2, HUT = 3, THAN = 4;
        public static readonly string[] REALMS = { "Luyện Khí", "Trúc Cơ", "Kết Đan", "Nguyên Anh", "Hóa Thần", "Luyện Hư", "Hợp Thể", "Đại Thừa", "Độ Kiếp", "Chân Tiên" };
        public static readonly (string n, string d)[] SK =
        {
            ("Phi kiếm", "Thêm kiếm, bắn nhanh hơn, xuyên qua nhiều quái"),
            ("Ngũ Lôi Chính Pháp", "Gọi sét đánh xuống bầy quái, nổ diện rộng"),
            ("Kiếm trận", "Vòng kiếm xoay quanh thân, chém quái lại gần"),
            ("Tụ Linh Quyết", "Hút linh khí từ xa hơn, hồi khí huyết nhanh hơn"),
            ("Thân pháp", "Di chuyển nhanh hơn"),
        };

        [Header("Mục tiêu và áp lực")]
        [Tooltip("Trụ được bấy nhiêu giây thì độ kiếp thành công")] public float thoiGianDoKiep = 300;
        public float khiHuyetToiDa = 100;
        public float tocDo = 5;
        [Tooltip("Hệ số độ khó: nhân số yêu ma và tốc độ kéo tới")] public float doKho = 1;
        [Header("Cảm giác")]
        public float lucRung = .35f;
        public float coChuSo = 4.2f;

        public TrangThai State { get; private set; } = TrangThai.Cho;
        public event Action<TrangThai> StateChanged;

        // ---- số liệu ván chơi (đọc được từ giao diện và khi chỉnh thử) ----
        [NonSerialized] public float T, Hp, Max, Xp, Need = 6;
        [NonSerialized] public int Lv = 1, Kills;
        [NonSerialized] public bool tuDong;
        public readonly int[] sk = new int[5];
        public KyLuc kyLuc = new();
        public string RealmName => REALMS[Mathf.Min(9, (Lv - 1) / 5)] + " tầng " + ((Lv - 1) % 5 + 1);
        public Vector2 Pos => p;
        public int SoQuai => en.Count;

        // ---- mô phỏng ----
        class Quai { public Vector2 p; public float r, hp, spd, dps, hit, tc, ph; public bool big; public GameObject go; public SpriteRenderer body, eyeL, eyeR, horn; }
        class Kiem { public Vector2 p, v; public float life, dmg, wait; public int pierce; public readonly HashSet<Quai> hit = new(); public GameObject go; public TrailRenderer tr; }
        class Linh { public Vector2 p; public float v, t; public SpriteRenderer sr; }
        class Set { public Vector2 p; public float t; public LineRenderer a, b, ring; }
        class Song { public Vector2 p; public float t; public LineRenderer a, b; }
        class So { public Vector2 p; public float t; public TextMeshPro tm; }
        class Vet { public SpriteRenderer sr; public float t, s; }

        readonly List<Quai> en = new(); readonly List<Kiem> shots = new(); readonly List<Linh> orbs = new();
        readonly List<Set> bolts = new(); readonly List<Song> shock = new(); readonly List<So> nums = new(); readonly List<Vet> decals = new();
        ObjectPool<Quai> poolQ; ObjectPool<Kiem> poolK; ObjectPool<Linh> poolL; ObjectPool<Set> poolS; ObjectPool<Song> poolSo; ObjectPool<So> poolN; ObjectPool<Vet> poolV;

        Vector2 p; bool moving; float acc, cdKiem, cdLoi = 1, dmgAcc;
        NhanVat rig; UnityEngine.Rendering.SortingGroup rigOrder; Transform player, shadow; SpriteRenderer grain; LineRenderer tranRing; readonly List<SpriteRenderer> tranSwords = new();
        readonly List<SpriteRenderer> tufts = new(); ParticleSystem ps;
        Material lineMat; TMP_FontAsset numFont; CinemachineImpulseSource impulse; GiaoDien ui; AmThanh am;

        // ======================================================================
        void Awake()
        {
            I = this; Time.timeScale = 1;
            lineMat = Resources.Load<Material>("VetMuc");
            am = gameObject.AddComponent<AmThanh>();
            impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseDuration = .25f;
            impulse.DefaultVelocity = new Vector3(0, -1, 0);

            var cam = Camera.main; if (cam) cam.backgroundColor = Palette.Giay;
            grain = new GameObject("ThoGiay").AddComponent<SpriteRenderer>();
            grain.sprite = VeMuc.Grain(); grain.drawMode = SpriteDrawMode.Tiled; grain.size = new Vector2(48, 32); grain.sortingOrder = -32760;

            player = new GameObject("NguoiTuLuyen").transform;
            rig = new GameObject("NhanVat").AddComponent<NhanVat>(); rig.transform.SetParent(player, false); rig.Build(lineMat); rigOrder = rig.GetComponent<UnityEngine.Rendering.SortingGroup>();
            shadow = new GameObject("Bong").transform; shadow.SetParent(player, false); shadow.localPosition = new Vector3(0, .02f, 0); shadow.localScale = new Vector3(1.1f, .36f, 1);
            var ssr = shadow.gameObject.AddComponent<SpriteRenderer>(); ssr.sprite = VeMuc.Soft(); ssr.color = Palette.A(Palette.Nau, .22f); ssr.sortingOrder = -32000;

            tranRing = Line("VongKiemTran", 64, true); tranRing.widthMultiplier = .05f; tranRing.startColor = tranRing.endColor = Palette.A(Palette.Ngoc, .25f); tranRing.enabled = false;

            BuildPools(); BuildParticles();
            numFont = GiaoDien.OsFont(("Cambria", "Bold"), ("Times New Roman", "Bold"), ("Georgia", "Bold"));
            ui = gameObject.AddComponent<GiaoDien>();
            ResetRun();
        }

        void Start()
        {
            var cm = FindAnyObjectByType<CinemachineCamera>();
            if (cm) { cm.Follow = player; cm.ForceCameraPosition(new Vector3(p.x, p.y + .9f, -10), Quaternion.identity); }
            DocKyLuc();
            if (vaoNgay) { vaoNgay = false; StartRun(); } else SetState(TrangThai.Cho);
        }

        void OnDestroy() { if (I == this) I = null; Time.timeScale = 1; }

        // ======================================================================
        // Trạng thái
        // ======================================================================
        void SetState(TrangThai s)
        {
            State = s;
            Time.timeScale = s == TrangThai.ChonCongPhap || s == TrangThai.TamDung ? 0 : 1;
            StateChanged?.Invoke(s);
        }
        public void StartRun() { if (State == TrangThai.Cho) { am.Phat(am.bam); SetState(TrangThai.Choi); } }
        public void TamDung(bool on)
        {
            if (on && State == TrangThai.Choi) SetState(TrangThai.TamDung);
            else if (!on && State == TrangThai.TamDung) SetState(TrangThai.Choi);
        }
        /// Tải lại cảnh để ván mới sạch hẳn; vào thẳng trận, không qua màn chính.
        public void TuLuyenLai() { vaoNgay = true; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void VeManChinh() { vaoNgay = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void Win() { if (State == TrangThai.Choi) EndRun(true); }
        public void Lose() { if (State == TrangThai.Choi) { Hp = 0; EndRun(false); } }

        void ResetRun()
        {
            T = 0; Kills = 0; Lv = 1; Xp = 0; Need = 6; Max = Hp = khiHuyetToiDa; p = Vector2.zero; acc = 0; cdKiem = 0; cdLoi = 1;
            Array.Clear(sk, 0, sk.Length); sk[KIEM] = 1;
        }

        void EndRun(bool won)
        {
            if (won)
            {
                am.Phat(am.thang, 1, 0, 0); Shock(p, 2); ui.Flash(Palette.Vang, .7f); Rung(1.4f);
                foreach (var e in en) if ((e.p - p).sqrMagnitude < 400) Bolt(e.p, .1f, 9999, false); else e.hp = 0;
                for (int i = en.Count - 1; i >= 0; i--) if (en[i].hp <= 0) { poolQ.Release(en[i]); en.RemoveAt(i); }
            }
            else { am.Phat(am.thua, 1, 0, 0); ui.Flash(Palette.Son, .5f); rig.Play("hurt", .8f); }
            bool moi = Lv > kyLuc.lv || (Lv == kyLuc.lv && T > kyLuc.t);
            if (moi) { kyLuc.lv = Lv; kyLuc.t = T; kyLuc.kills = Kills; }
            if (won) kyLuc.thang++;
            LuuKyLuc();
            SetState(won ? TrangThai.Thang : TrangThai.Thua);
        }

        // ======================================================================
        // Vòng lặp
        // ======================================================================
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (State == TrangThai.Cho && (kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame)) StartRun();
                else if (State == TrangThai.Cho && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) StartRun();
                if (kb.escapeKey.wasPressedThisFrame) TamDung(State == TrangThai.Choi);
                if (kb.tKey.wasPressedThisFrame && (State == TrangThai.Choi || State == TrangThai.Cho)) tuDong = !tuDong;
                if ((State == TrangThai.Thang || State == TrangThai.Thua) && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) TuLuyenLai();
                if (State == TrangThai.ChonCongPhap)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ui.Pick(0);
                    if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ui.Pick(1);
                    if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ui.Pick(2);
                }
            }
            if (State == TrangThai.Choi) Step(Mathf.Min(Time.deltaTime, 1 / 20f));
            else moving = false;
            Draw(Time.deltaTime);
        }

        void Step(float dt)
        {
            T += dt;
            // di chuyển
            Vector2 m = Vector2.zero; var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) m.x--; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) m.x++;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) m.y++; if (kb.sKey.isPressed || kb.downArrowKey.isPressed) m.y--;
            }
            if (tuDong && m == Vector2.zero) m = AutoDir();
            moving = m.sqrMagnitude > 0; if (moving) { m.Normalize(); if (Mathf.Abs(m.x) > .2f) rig.face = m.x > 0 ? 1 : -1; }
            p += m * (tocDo * (1 + .12f * sk[THAN]) * dt);

            // yêu ma kéo tới
            float want = Mathf.Min(380, (30 + T * 3.4f) * doKho); acc += dt * (6 + T * .35f) * doKho;
            while (acc > 1 && en.Count < want) { acc--; Spawn(); }
            if (acc > 3) acc = 3;
            foreach (var e in en)
            {
                Vector2 d = p - e.p; float l = d.magnitude; if (l < .001f) l = .001f;
                e.p += d / l * (e.spd * dt); e.hit -= dt; e.tc -= dt;
                if (l < e.r + .4f) { float hurt = e.dps * dt; Hp -= hurt; dmgAcc += hurt; }
                if (l > 28) { float a = Random.value * Mathf.PI * 2; e.p = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 19; }
            }
            for (int i = 0; i < en.Count; i++)
            {
                var a = en[i];
                for (int j = i + 1; j < en.Count; j++)
                {
                    var b = en[j]; float dx = b.p.x - a.p.x; if (dx > 1.8f || dx < -1.8f) continue; float dy = b.p.y - a.p.y; if (dy > 1.8f || dy < -1.8f) continue;
                    float d = Mathf.Sqrt(dx * dx + dy * dy); if (d < .01f) d = .01f; float mm = a.r + b.r;
                    if (d < mm) { float f = (mm - d) / d * .5f; a.p.x -= dx * f; a.p.y -= dy * f; b.p.x += dx * f; b.p.y += dy * f; }
                }
            }
            if (dmgAcc > 12) { dmgAcc = 0; if (rig.Act == null) rig.Play("hurt", .45f); am.Phat(am.bi, .8f, .25f); ui.Flash(Palette.Son, .18f); Rung(.4f); }

            // Phi kiếm
            cdKiem -= dt;
            if (cdKiem <= 0 && en.Count > 0)
            {
                cdKiem = Mathf.Max(.22f, .85f - .12f * sk[KIEM]);
                int n = 1 + (sk[KIEM] >> 1); int fired = 0, first = shots.Count;
                en.Sort((x, y) => (x.p - p).sqrMagnitude.CompareTo((y.p - p).sqrMagnitude));
                for (int i = 0; i < en.Count && fired < n; i++)
                {
                    var e = en[i]; float d = (e.p - p).magnitude; if (d >= 11) break;
                    var s = poolK.Get(); s.p = p + new Vector2(0, .9f); s.v = (e.p - s.p).normalized * 17; s.life = .9f; s.dmg = 6 + 3 * sk[KIEM]; s.pierce = sk[KIEM]; s.hit.Clear(); s.wait = 0;
                    s.go.transform.position = s.p; s.tr.Clear(); shots.Add(s); fired++;
                }
                if (fired > 0)
                {
                    if (!moving && en[0].p.x != p.x) rig.face = en[0].p.x > p.x ? 1 : -1;
                    rig.Play("slash", .42f); am.Phat(am.chem, .5f, .08f);
                    // Kiếm rời tay đúng lúc vung tới khung ra đòn, không bay trước động tác.
                    for (int i = first; i < shots.Count; i++) { shots[i].wait = rig.ReleaseDelay; shots[i].go.SetActive(shots[i].wait <= 0); }
                }
            }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                if (s.wait > 0) { s.wait -= dt; if (s.wait > 0) continue; s.p = p + new Vector2(0, .9f); s.go.transform.position = s.p; s.tr.Clear(); s.go.SetActive(true); }
                s.p += s.v * dt; s.life -= dt;
                foreach (var e in en)
                {
                    if (e.hp <= 0 || s.hit.Contains(e)) continue;
                    if (Mathf.Abs(e.p.x - s.p.x) < e.r + .3f && Mathf.Abs(e.p.y - s.p.y) < e.r + .3f) { s.hit.Add(e); Hurt(e, s.dmg); if (--s.pierce < 0) { s.life = 0; break; } }
                }
                if (s.life <= 0) { shots.RemoveAt(i); poolK.Release(s); }
            }

            // Ngũ Lôi
            if (sk[LOI] > 0)
            {
                cdLoi -= dt;
                if (cdLoi <= 0)
                {
                    cdLoi = Mathf.Max(.9f, 2.6f - .35f * sk[LOI]);
                    var near = en.FindAll(e => (e.p - p).sqrMagnitude < 100);
                    for (int i = 0; i < sk[LOI] && near.Count > 0; i++) { int k = Random.Range(0, near.Count); Bolt(near[k].p, 1.5f + .25f * sk[LOI], 16 + 7 * sk[LOI], true); near.RemoveAt(k); }
                    rig.Play("cast", .5f);
                }
            }
            // Kiếm trận
            if (sk[TRAN] > 0)
            {
                int k = 2 + sk[TRAN];
                for (int i = 0; i < k; i++)
                {
                    float a = T * 3 + i / (float)k * Mathf.PI * 2; Vector2 c = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.3f + new Vector2(0, .7f);
                    foreach (var e in en) if (e.tc <= 0 && Mathf.Abs(e.p.x - c.x) < e.r + .35f && Mathf.Abs(e.p.y - c.y) < e.r + .35f) { e.tc = .35f; Hurt(e, 5 + 3 * sk[TRAN]); }
                }
            }
            // Linh khí
            float mag = 3.2f + 1.2f * sk[HUT];
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i]; o.t += dt; Vector2 d = p - o.p; float l = d.magnitude;
                if (o.t > 18) o.v = 0;
                else
                {
                    if (l < mag && l > .001f) o.p += d / l * (11 * dt);
                    if (l < .5f) { Xp += o.v; o.v = 0; Burst(o.p, 6, Palette.Ngoc, 2); am.Phat(am.linhKhi, .35f, .04f); }
                }
                if (o.v <= 0) { orbs.RemoveAt(i); poolL.Release(o); }
            }
            while (orbs.Count > 500) { poolL.Release(orbs[0]); orbs.RemoveAt(0); }

            for (int i = en.Count - 1; i >= 0; i--) if (en[i].hp <= 0) { poolQ.Release(en[i]); en.RemoveAt(i); }
            Hp = Mathf.Min(Max, Hp + (.8f + .6f * sk[HUT]) * dt);
            if (Xp >= Need) LevelUp();
            if (Hp <= 0) { Hp = 0; EndRun(false); }
            else if (T >= thoiGianDoKiep) EndRun(true);
        }

        Vector2 AutoDir()
        {
            Vector2 a = Vector2.zero;
            foreach (var e in en) { Vector2 d = e.p - p; float l = d.magnitude; if (l < 6 && l > .001f) a -= d / l * ((e.big ? 3 : 1) / (l * l + .2f)); }
            Linh best = null; float bd = 9; foreach (var o in orbs) { float l = (o.p - p).magnitude; if (l < bd) { bd = l; best = o; } }
            if (best != null && bd > .001f) a += (best.p - p) / bd * .6f;
            return a + new Vector2(Mathf.Cos(T * .35f), Mathf.Sin(T * .27f)) * .12f;
        }

        void Spawn()
        {
            float a = Random.value * Mathf.PI * 2, d = Random.Range(17f, 20f); bool big = T > 35 && Random.value < Mathf.Min(.12f, T / 900);
            var e = poolQ.Get();
            e.p = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; e.big = big; e.r = big ? .85f : .42f;
            e.hp = big ? 60 + T * 1.1f : 8 + T * .22f; e.spd = (big ? 1.6f : Random.Range(2f, 2.9f)) * (1 + T / 400); e.dps = big ? 22 : 9; e.hit = 0; e.tc = 0; e.ph = Random.value * 6.28f;
            e.body.sprite = VeMuc.Blob(Random.Range(0, 4)); e.horn.enabled = big;
            float es = .12f * (big ? 1.6f : 1) / (e.r * 2.7f); e.eyeL.transform.localScale = e.eyeR.transform.localScale = new Vector3(es, es, 1);
            en.Add(e);
        }

        void Hurt(Quai e, float d)
        {
            if (e.hp <= 0) return;
            e.hp -= d; e.hit = .1f;
            var n = poolN.Get(); n.p = e.p + new Vector2(Random.Range(-.2f, .2f), e.r); n.t = 0; n.tm.text = Mathf.RoundToInt(d).ToString(); nums.Add(n);
            while (nums.Count > 90) { poolN.Release(nums[0]); nums.RemoveAt(0); }
            am.Phat(am.trung, .25f, .045f);
            if (e.hp <= 0)
            {
                Kills++;
                var o = poolL.Get(); o.p = e.p; o.v = e.big ? 6 : 1; o.t = 0; o.sr.transform.localScale = Vector3.one * (e.big ? .7f : .45f); orbs.Add(o);
                var v = poolV.Get(); v.t = 0; v.s = e.big ? 3.2f : 1.6f; v.sr.sprite = VeMuc.Splat(Random.Range(0, 5));
                v.sr.transform.SetPositionAndRotation(e.p, Quaternion.Euler(0, 0, Random.value * 360)); v.sr.transform.localScale = Vector3.one * v.s; decals.Add(v);
                while (decals.Count > 180) { poolV.Release(decals[0]); decals.RemoveAt(0); }
                Burst(e.p, e.big ? 14 : 6, Palette.Muc, e.big ? 4 : 2.5f);
                am.Phat(am.tan, e.big ? .9f : .45f, .05f);
                if (e.big) Rung(.5f);
            }
        }

        void Bolt(Vector2 at, float R, float dmg, bool sound)
        {
            var b = poolS.Get(); b.p = at; b.t = 0;
            var pts = new Vector3[10];
            for (int i = 0; i <= 9; i++) { float h = 1 - i / 9f; pts[i] = new Vector3(at.x + (i > 0 && i < 9 ? Random.Range(-.5f, .5f) : 0), at.y + h * 12 + (i > 0 && i < 9 ? Random.Range(-.15f, .15f) : 0), 0); }
            b.a.SetPositions(pts); b.b.SetPositions(pts); bolts.Add(b);
            if (sound) { am.Phat(am.set, .55f, .06f); Rung(.3f); }
            foreach (var e in en) if ((e.p - at).magnitude < R + e.r) Hurt(e, dmg);
        }

        void Shock(Vector2 at, float big = 1) { var s = poolSo.Get(); s.p = at; s.t = 0; s.a.widthMultiplier = big; shock.Add(s); }
        void Rung(float k) { if (impulse) impulse.GenerateImpulseWithForce(k * lucRung); }
        void Burst(Vector2 at, int n, Color c, float spd)
        {
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2, v = spd * Random.Range(.5f, 1f);
                ep.position = new Vector3(at.x, at.y + .2f, 0); ep.velocity = new Vector3(Mathf.Cos(a) * v, Mathf.Sin(a) * v + 1, 0);
                ep.startColor = Palette.A(c, Random.Range(.6f, .95f)); ep.startSize = Random.Range(.08f, .2f); ep.startLifetime = Random.Range(.35f, .6f);
                ps.Emit(ep, 1);
            }
        }

        void LevelUp()
        {
            Lv++; Xp -= Need; Need = Mathf.Round(Need * 1.28f + 3);
            if ((Lv - 1) % 5 == 0)
            {
                string r = REALMS[Mathf.Min(9, (Lv - 1) / 5)];
                ui.Toast("Đột phá " + r + "!"); ui.Flash(Palette.Vang, .6f); am.Phat(am.dotPha, 1, 0, 0); Rung(1.2f);
                Shock(p);
                foreach (var e in en) if ((e.p - p).magnitude < 6.5f) Hurt(e, 150);
                for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2; Bolt(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4, 1.6f, 60, i == 0); }
                for (int i = 0; i < 3; i++) Burst(p + Vector2.up, 14, i == 0 ? Palette.Vang : i == 1 ? Palette.Ngoc : Palette.Son, 5);
            }
            else { ui.Flash(Palette.Ngoc, .35f); am.Phat(am.linhKhi, .8f, 0, 0); Burst(p + Vector2.up, 18, Palette.Ngoc, 4); }
            var opts = new List<int>(); for (int i = 0; i < 5; i++) if (sk[i] < 5) opts.Add(i);
            for (int i = opts.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (opts[i], opts[j]) = (opts[j], opts[i]); }
            if (opts.Count > 3) opts.RemoveRange(3, opts.Count - 3);
            if (opts.Count == 0) return;
            SetState(TrangThai.ChonCongPhap); ui.ShowPick(opts);
        }

        /// <summary>Lĩnh ngộ công pháp đã chọn rồi đánh tiếp.</summary>
        public void Choose(int id)
        {
            if (State != TrangThai.ChonCongPhap) return;
            sk[id] = Mathf.Min(5, sk[id] + 1); am.Phat(am.bam); SetState(TrangThai.Choi);
        }

        // ======================================================================
        // Vẽ
        // ======================================================================
        void Draw(float dt)
        {
            float t = Time.time;
            rig.moving = moving;
            player.position = p;
            rigOrder.sortingOrder = Order(p.y);

            var cam = Camera.main;
            if (cam)
            {
                Vector3 c = cam.transform.position; const float g = 4;
                grain.transform.position = new Vector3(Mathf.Floor(c.x / g) * g, Mathf.Floor(c.y / g) * g, 0);
                DrawTufts(c);
            }
            foreach (var e in en)
            {
                float w = 1 + .07f * Mathf.Sin(t * 6 + e.ph), s = e.r * 2.7f;
                var tf = e.go.transform; tf.position = e.p; tf.localScale = new Vector3(s * w, s / w, 1);
                int o = Order(e.p.y - e.r * .5f);
                e.body.sortingOrder = o; e.horn.sortingOrder = o + 1; e.eyeL.sortingOrder = e.eyeR.sortingOrder = o + 2;
                e.body.color = e.hit > 0 ? new Color(1, 1, 1, .45f) : Color.white;
                Vector2 d = (p + new Vector2(0, .8f)) - e.p; d = d.sqrMagnitude > .0001f ? d.normalized : Vector2.down;
                Vector2 pp = new Vector2(-d.y, d.x) * .28f, eye = d * .35f + new Vector2(0, .2f);
                e.eyeL.transform.localPosition = (eye + pp) / 2.7f; e.eyeR.transform.localPosition = (eye - pp) / 2.7f;
            }
            foreach (var s in shots) { s.go.transform.SetPositionAndRotation(s.p, Quaternion.Euler(0, 0, Mathf.Atan2(s.v.y, s.v.x) * Mathf.Rad2Deg + 90)); }
            foreach (var o in orbs) { o.sr.transform.position = o.p + new Vector2(0, Mathf.Sin(t * 4 + o.p.x) * .05f); o.sr.color = Palette.Hdr(Palette.A(Color.white, Mathf.Clamp01((18 - o.t) / 4)), 1.1f); }

            // Kiếm trận
            int k = sk[TRAN] > 0 && State != TrangThai.Cho ? 2 + sk[TRAN] : 0;
            tranRing.enabled = k > 0;
            if (k > 0) Circle(tranRing, p + new Vector2(0, .7f), 2.3f);
            while (tranSwords.Count < k) { var sr = new GameObject("KiemTran").AddComponent<SpriteRenderer>(); sr.sprite = NhanVat.SpriteOf("sword"); sr.sortingOrder = 31000; sr.transform.localScale = Vector3.one * 1.1f; tranSwords.Add(sr); }
            for (int i = 0; i < tranSwords.Count; i++)
            {
                tranSwords[i].enabled = i < k; if (i >= k) continue;
                float a = T * 3 + i / (float)k * Mathf.PI * 2;
                tranSwords[i].transform.SetPositionAndRotation(p + new Vector2(0, .7f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.3f, Quaternion.Euler(0, 0, (a + Mathf.PI / 2) * Mathf.Rad2Deg + 90));
            }

            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i]; b.t += dt; float al = 1 - b.t / .4f;
                if (al <= 0) { bolts.RemoveAt(i); poolS.Release(b); continue; }
                b.a.startColor = b.a.endColor = Palette.A(Palette.Muc, al);
                b.b.startColor = b.b.endColor = Palette.A(Palette.Hdr(Palette.Set, 2.2f), al);
                b.ring.widthMultiplier = .1f * al; b.ring.startColor = b.ring.endColor = Palette.A(Palette.Muc, al); Circle(b.ring, b.p, .4f + b.t * 4);
            }
            for (int i = shock.Count - 1; i >= 0; i--)
            {
                var s = shock[i]; s.t += dt; if (s.t >= 1) { shock.RemoveAt(i); poolSo.Release(s); continue; }
                float r = 1 + s.t * 7, big = s.a.widthMultiplier > 1.5f ? 1.6f : 1;
                Circle(s.a, s.p, r * big); Circle(s.b, s.p, r * big);
                s.a.startWidth = s.a.endWidth = .7f * (1 - s.t); s.b.startWidth = s.b.endWidth = .15f * (1 - s.t);
                s.a.startColor = s.a.endColor = Palette.A(Palette.Muc, 1 - s.t); s.b.startColor = s.b.endColor = Palette.A(Palette.Hdr(Palette.Vang, 1.6f), 1 - s.t);
            }
            for (int i = nums.Count - 1; i >= 0; i--)
            {
                var n = nums[i]; n.t += dt; if (n.t >= .8f) { nums.RemoveAt(i); poolN.Release(n); continue; }
                n.tm.transform.position = n.p + new Vector2(0, .6f + n.t * 1.4f); n.tm.alpha = 1 - n.t / .8f;
            }
            for (int i = decals.Count - 1; i >= 0; i--)
            {
                var d = decals[i]; d.t += dt; float al = Mathf.Max(0, .8f - d.t / 12);
                if (al <= 0) { decals.RemoveAt(i); poolV.Release(d); continue; }
                d.sr.color = Palette.A(Color.white, al);
            }
        }

        static int Order(float y) => Mathf.Clamp(Mathf.RoundToInt(-y * 20) * 4, -30000, 30000);

        void DrawTufts(Vector3 c)
        {
            const int cs = 3; int used = 0; var cam = Camera.main; float hh = cam.orthographicSize + 2, hw = hh * cam.aspect + 2;
            int x0 = Mathf.FloorToInt((c.x - hw) / cs), x1 = Mathf.CeilToInt((c.x + hw) / cs), y0 = Mathf.FloorToInt((c.y - hh) / cs), y1 = Mathf.CeilToInt((c.y + hh) / cs);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                {
                    uint h = (uint)((cx * 73856093) ^ (cy * 19349663)); if (h % 5 != 0) continue;
                    if (used == tufts.Count) { var sr = new GameObject("Co").AddComponent<SpriteRenderer>(); sr.sortingOrder = -32500; tufts.Add(sr); }
                    var t = tufts[used++]; t.enabled = true;
                    float s = 1.1f + (h >> 4) % 3 * .25f; t.sprite = VeMuc.Tuft((int)((h >> 8) % 5));
                    t.transform.position = new Vector3(cx * cs + (h >> 12) % 3, cy * cs + (h >> 14) % 3, 0); t.transform.localScale = Vector3.one * s;
                }
            for (int i = used; i < tufts.Count; i++) tufts[i].enabled = false;
        }

        // ======================================================================
        // Dựng đối tượng dùng lại (không tạo mới mỗi lần bắn)
        // ======================================================================
        LineRenderer Line(string name, int n, bool loop)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat; lr.positionCount = n; lr.loop = loop; lr.useWorldSpace = true; lr.numCapVertices = 2; lr.numCornerVertices = 2;
            lr.sortingOrder = 31500; lr.alignment = LineAlignment.TransformZ; return lr;
        }
        static void Circle(LineRenderer lr, Vector2 c, float r)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; lr.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r, 0)); }
        }
        static ObjectPool<T> Pool<T>(Func<T> make, Action<T> on, Action<T> off) where T : class => new(make, on, off, null, false, 64, 2000);

        void BuildPools()
        {
            var root = new GameObject("DoiTuong").transform;
            GameObject Go(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); return g; }
            SpriteRenderer Sr(Transform par, string n, Sprite s) { var g = new GameObject(n); g.transform.SetParent(par, false); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = s; return sr; }

            poolQ = Pool(() =>
            {
                var q = new Quai { go = Go("YeuMa") };
                q.body = q.go.AddComponent<SpriteRenderer>();
                q.horn = Sr(q.go.transform, "Sung", VeMuc.Horns()); q.horn.transform.localPosition = new Vector3(0, .2f, 0); q.horn.transform.localScale = new Vector3(.42f, .3f, 1);
                q.eyeL = Sr(q.go.transform, "Mat", VeMuc.Dot()); q.eyeR = Sr(q.go.transform, "Mat", VeMuc.Dot()); q.eyeL.color = q.eyeR.color = Palette.Son;
                return q;
            }, q => q.go.SetActive(true), q => q.go.SetActive(false));

            poolK = Pool(() =>
            {
                var k = new Kiem { go = Go("PhiKiem") };
                var sr = k.go.AddComponent<SpriteRenderer>(); sr.sprite = NhanVat.SpriteOf("sword"); sr.sortingOrder = 31200; k.go.transform.localScale = Vector3.one * 1.15f;
                var tg = new GameObject("Vet"); tg.transform.SetParent(k.go.transform, false); tg.transform.localPosition = new Vector3(0, -.3f, 0);
                k.tr = tg.AddComponent<TrailRenderer>(); k.tr.sharedMaterial = lineMat; k.tr.time = .14f; k.tr.minVertexDistance = .05f; k.tr.sortingOrder = 31100;
                k.tr.widthCurve = new AnimationCurve(new Keyframe(0, .12f), new Keyframe(1, 0)); k.tr.colorGradient = NhanVat.Grad(Palette.A(Palette.Muc, .3f), Palette.A(Palette.Muc, 0));
                return k;
            }, k => k.go.SetActive(true), k => { k.tr.Clear(); k.go.SetActive(false); });

            poolL = Pool(() => { var l = new Linh { sr = Go("LinhKhi").AddComponent<SpriteRenderer>() }; l.sr.sprite = VeMuc.Glow(); l.sr.color = Palette.Hdr(Color.white, 1.1f); l.sr.sortingOrder = -31000; return l; },
                l => l.sr.gameObject.SetActive(true), l => l.sr.gameObject.SetActive(false));

            poolS = Pool(() =>
            {
                var s = new Set { a = Line("Set", 10, false), b = Line("SetLoi", 10, false), ring = Line("SetVong", 32, true) };
                s.a.widthMultiplier = .2f; s.b.widthMultiplier = .07f; s.b.sortingOrder = 31501; s.ring.sortingOrder = -31500;
                foreach (var lr in new[] { s.a, s.b, s.ring }) lr.transform.SetParent(root, false);
                return s;
            }, s => { s.a.enabled = s.b.enabled = s.ring.enabled = true; }, s => { s.a.enabled = s.b.enabled = s.ring.enabled = false; });

            poolSo = Pool(() => { var s = new Song { a = Line("SongKhi", 72, true), b = Line("SongKhiVang", 72, true) }; s.b.sortingOrder = 31501; s.a.transform.SetParent(root); s.b.transform.SetParent(root); return s; },
                s => { s.a.enabled = s.b.enabled = true; }, s => { s.a.enabled = s.b.enabled = false; });

            poolN = Pool(() =>
            {
                var n = new So { tm = Go("SoSatThuong").AddComponent<TextMeshPro>() };
                if (numFont) n.tm.font = numFont;
                n.tm.fontSize = coChuSo; n.tm.alignment = TextAlignmentOptions.Center; n.tm.color = Palette.Son; n.tm.textWrappingMode = TextWrappingModes.NoWrap;
                n.tm.outlineWidth = .18f; n.tm.outlineColor = Palette.GiaySang; n.tm.rectTransform.sizeDelta = new Vector2(3, 1);
                n.tm.GetComponent<MeshRenderer>().sortingOrder = 32000;
                return n;
            }, n => n.tm.gameObject.SetActive(true), n => n.tm.gameObject.SetActive(false));

            poolV = Pool(() => { var v = new Vet { sr = Go("VetMuc").AddComponent<SpriteRenderer>() }; v.sr.sortingOrder = -32200; return v; },
                v => v.sr.gameObject.SetActive(true), v => v.sr.gameObject.SetActive(false));
        }

        void BuildParticles()
        {
            ps = new GameObject("GiotMuc").AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.maxParticles = 1500; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 4; drag.limit = 100;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(lineMat) { mainTexture = VeMuc.Dot().texture }; r.sharedMaterial = mat; r.sortingOrder = 31800;
            ps.Play();
        }

        // ======================================================================
        // Kỷ lục: lưu trên máy, và lên Cloud Save khi công tắc liveops_enabled còn bật
        // ======================================================================
        async void DocKyLuc()
        {
            var j = PlayerPrefs.GetString("kyLuc", ""); if (j.Length > 0) { try { JsonUtility.FromJsonOverwrite(j, kyLuc); } catch { } }
            ui.CapNhatKyLuc();
            try
            {
                if (!await LiveOps.IsEnabledAsync()) return;
                var c = await PlayerSave.LoadAsync<KyLuc>(null);
                if (this == null || c == null) return;
                if (c.lv > kyLuc.lv || (c.lv == kyLuc.lv && c.t > kyLuc.t)) { kyLuc.lv = c.lv; kyLuc.t = c.t; kyLuc.kills = c.kills; }
                kyLuc.thang = Mathf.Max(kyLuc.thang, c.thang); ui.CapNhatKyLuc();
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được kỷ lục trên mây: " + e.Message); }
        }
        async void LuuKyLuc()
        {
            PlayerPrefs.SetString("kyLuc", JsonUtility.ToJson(kyLuc)); PlayerPrefs.Save();
            try { if (await LiveOps.IsEnabledAsync()) await PlayerSave.SaveAsync(kyLuc); }
            catch (Exception e) { Debug.LogWarning("Không lưu được kỷ lục lên mây: " + e.Message); }
        }
    }
}
