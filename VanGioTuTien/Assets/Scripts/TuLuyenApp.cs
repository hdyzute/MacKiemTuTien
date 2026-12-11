using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace VanGio
{
    /// <summary>
    /// Vạn Giờ Tu Tiên: đồng hồ đếm giờ học tập/làm việc. Đủ mốc giờ thì lên cảnh giới,
    /// 10.000 giờ thành Chân Tiên. Toàn bộ giao diện được dựng bằng code trong Awake.
    /// </summary>
    public partial class TuLuyenApp : MonoBehaviour
    {
        [Tooltip("Tua nhanh để thử. 1 = thời gian thật, 3600 = 1 giây là 1 giờ. Bản build đọc thêm tham số -speed N.")]
        public float speed = 1f;

        [Tooltip("Tranh nhân vật cho từng cảnh giới (0 = Luyện Khí ... 9 = Chân Tiên). Ô trống thì dùng tranh của cảnh giới gần nhất bên dưới.")]
        public Sprite[] realmArt = new Sprite[10];

        [Tooltip("Video vòng lặp cho từng cảnh giới, phát khi đang tu luyện.")]
        public VideoClip[] realmVideo = new VideoClip[10];

        [Tooltip("Không còn dùng: tranh giờ phủ kín màn hình. Giữ lại để cảnh cũ không báo lỗi.")]
        public Material circleMaterial;

        const float RefW = 480, RefH = 960, MiniW = 360, MiniH = 130, WideW = 1600, WideH = 900;
        const long HourMs = 3600000;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color Ink = Hex("#EBE6D8"), Muted = Hex("#8F8C82"), BgCol = Hex("#0A0D12"),
            CardCol = Hex("#13171F"), Gold = Hex("#D8B25A"), Danger = Hex("#E0705F");
        static readonly Color PanelCol = new Color(1, 1, 1, .04f), LineCol = new Color(.92f, .9f, .85f, .10f);

        SaveData S;
        Color shown, target;
        readonly List<(Graphic g, float a)> tinted = new List<(Graphic, float)>();

        Sprite sRound, sOutline, sSoft, sRing, sDot, sFigure, sMount;
        TMP_FontAsset fSans, fSerif;
        AudioSource audioSrc;
        AudioClip clipChime, clipGrand;

        Canvas canvas;
        CanvasScaler scaler;
        RectTransform canvasRT, mainRoot, miniRoot, fxLayer, modalLayer;
        TMP_Text tName, tRealm, tTotal, tTuvi, tTuviHint, tTime, tState, tToday, tGoal, tStreak, tWeek, tRoad, tRoadHint, tPause, tPin;
        RectTransform tuviFill, goalFill, roadFill, setupGroup, runGroup, recentRow;
        Image ring, ringTrack, aura, figure, portrait, bgGlow, flash, mountains;
        Image shadeAll, shadeRight, shadeBottom;
        RectTransform backdrop, artRT, artFocus;
        bool hasArt;
        // Vị trí nhân vật trong tranh (tỉ lệ theo chiều ngang, tính từ trái) và đan điền (tính từ dưới lên)
        const float ArtFocusU = .47f, ArtFocusV = .21f;
        // Giữa thân nhân vật trong từng tranh (0 = Luyện Khí, 1 = Trúc Cơ...), tính theo chiều ngang từ trái
        static readonly float[] ArtCharU = { .461f, .44f, .44f, .45f, .46f, .46f, .45f, .46f, .44f };
        // Độ phóng tranh ở màn ngang; Hợp Thể và Độ Kiếp phóng ít để giữ pháp tướng và mây kiếp sát mép trên
        static readonly float[] ArtZoom = { 1.1f, 1.1f, 1.1f, 1.1f, 1.1f, 1.1f, 1.06f, 1.1f, 1.03f };
        float Zoom() { int i = ArtIndex(curRealm); return i >= 0 && i < ArtZoom.Length ? ArtZoom[i] : 1.1f; }
        // Độ tối của dải che sau cột chữ bên phải; Đại Thừa có nền vàng sáng nên che đậm hơn
        static readonly float[] ArtShadeR = { .86f, .86f, .86f, .86f, .86f, .86f, .86f, .95f, .86f };
        float ShadeR() { int i = ArtIndex(curRealm); return i >= 0 && i < ArtShadeR.Length ? ArtShadeR[i] : .86f; }
        float CharU() { int i = ArtIndex(curRealm); return i >= 0 && i < ArtCharU.Length ? ArtCharU[i] : .45f; }
        TMP_InputField taskInput;
        TMP_Text mRealm, mTime, mState, mMainBtn;
        RectTransform mFill;
        Image mAura, mFigure;
        bool mini;
        int savedW = 1280, savedH = 720;
        bool wasFull, wide;
        int lastScreenW = -1, lastScreenH = -1;
        RectTransform altarG, infoG;
        readonly List<(RectTransform rt, Vector2 pos)> lowerInfo = new List<(RectTransform, Vector2)>();
        VideoPlayer vp;
        RenderTexture vrt;
        RawImage videoImg;
        float videoAlpha;
        int curRealm;
        TMP_Text tFull;
        float liveTimer;
        long lastSec = -1;
        RectTransform cardRT;

        class Mote { public RectTransform rt; public Image img; public Vector2 p, v; public float a; }
        readonly List<Mote> motes = new List<Mote>();

        // ======================================================================
        // Khởi động
        // ======================================================================
        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-speed" && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var sp))
                    speed = sp;
            speed = Mathf.Max(1, speed);

            Application.runInBackground = true;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;

            S = SaveStore.Load();
            S.EnsurePlots();
            if (S.createdTicks == 0) S.createdTicks = DateTime.Now.Ticks;
            S.lastLevel = Mathf.Max(S.lastLevel, RealmData.LevelOf(S.totalMs / (double)HourMs).idx);

            shown = target = RealmData.Realms[RealmData.LevelOf(TotalH()).r].color;

            sRound = Gfx.RoundRect();
            sOutline = Gfx.RoundRectOutline();
            sSoft = Gfx.SoftCircle();
            sRing = Gfx.Ring();
            sDot = Gfx.Dot();
            sFigure = Gfx.Figure();
            sMount = Gfx.Mountains();
            clipChime = Gfx.Chime(false);
            clipGrand = Gfx.Chime(true);
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;

            fSans = OsFont(("Segoe UI", "Regular"), ("Arial", "Regular"), ("Tahoma", "Regular"));
            fSerif = OsFont(("Cambria", "Regular"), ("Times New Roman", "Regular"), ("Georgia", "Regular"));
            if (fSerif != fSans && fSerif != null && fSans != null)
            {
                fSerif.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                fSerif.fallbackFontAssetTable.Add(fSans);
            }

            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = BgCol;

            vrt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32) { name = "RealmVideo" };
            vrt.Create();
            vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = true;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = vrt;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.skipOnDrop = true;

            BuildCanvas(cam);
            BuildMain();
            BuildMini();
            ApplyTint(true);
            RefreshStatic();
            RenderLive();
        }

        void Start()
        {
            WinWindow.Init();
            if (S.pinned) WinWindow.SetTopmost(true);
            if (S.screenMode == -1)
            {
                S.screenMode = 1; Save();
#if !UNITY_EDITOR
                if (Screen.fullScreenMode == FullScreenMode.Windowed) ToggleFull();
#endif
            }
        }

        /// <summary>Đóng app thì tạm dừng buổi tu luyện, để thời gian lúc tắt máy không bị tính vào.</summary>
        void OnApplicationQuit()
        {
            var t = S.timer;
            if (t.active && t.sinceTicks != 0) { NoteRun(); t.accMs = SessionMs(); t.sinceTicks = 0; }
            Save();
        }
        void OnApplicationPause(bool p) { if (p) Save(); }
        float lastSaveWarn = -999;
        void Save()
        {
            string err = SaveStore.Save(S);
            if (err != null && Time.unscaledTime - lastSaveWarn > 20 && canvasRT != null)
            {
                lastSaveWarn = Time.unscaledTime;
                Toast("Không lưu được dữ liệu! " + err);
            }
        }

        static TMP_FontAsset OsFont(params (string fam, string style)[] cands)
        {
            var def = TMP_Settings.defaultFontAsset;
            foreach (var (fam, style) in cands)
            {
                try
                {
                    var f = TMP_FontAsset.CreateFontAsset(fam, style, 72);
                    if (f == null) continue;
                    f.isMultiAtlasTexturesEnabled = true;
                    if (def != null && def.material != null && f.material != null) f.material.shader = def.material.shader;
                    return f;
                }
                catch (Exception) { }
            }
            return def;
        }

        // ======================================================================
        // Thời gian
        // ======================================================================
        long SessionMs()
        {
            var t = S.timer;
            if (!t.active) return 0;
            long ms = t.accMs;
            if (t.sinceTicks != 0) ms += (long)((DateTime.UtcNow.Ticks - t.sinceTicks) / 10000.0 * speed);
            return Math.Max(0, ms);
        }
        double TotalH() => previewH >= 0 ? previewH : (S.totalMs + SessionMs()) / (double)HourMs;
        long TodayMs() => S.GetDay(DateTime.Now) + SessionMs();
        bool Running => S.timer.active && S.timer.sinceTicks != 0;

        void StartTimer(string task)
        {
            S.timer = new TimerState
            {
                active = true, sinceTicks = DateTime.UtcNow.Ticks, accMs = 0,
                task = (task ?? "").Trim(), startTicks = DateTime.Now.Ticks
            };
            Save(); RefreshStatic(); RenderLive();
        }

        void TogglePause()
        {
            var t = S.timer;
            if (!t.active) return;
            if (t.sinceTicks != 0) { NoteRun(); t.accMs = SessionMs(); t.sinceTicks = 0; }
            else t.sinceTicks = DateTime.UtcNow.Ticks;
            Save(); RefreshStatic(); RenderLive();
        }

        void StopTimer()
        {
            var t = S.timer;
            if (!t.active) return;
            if (t.sinceTicks != 0) { NoteRun(); t.accMs = SessionMs(); t.sinceTicks = 0; Save(); }
            RefreshStatic(); RenderLive();
            long ms = t.accMs;
            if (ms < 60000)
            {
                OpenCard();
                CTitle("Chưa đủ 1 phút");
                CText("Buổi này quá ngắn nên chưa được ghi lại.");
                CButton("Tiếp tục tu luyện", 0, Resume);
                CButton("Bỏ buổi này", 2, () => { S.timer = new TimerState(); Save(); CloseCard(); RefreshStatic(); RenderLive(); });
                return;
            }
            OpenCard(false);
            CTitle("Kết thúc buổi tu luyện?");
            if (ms > 6 * HourMs)
                CText($"Buổi này dài {Dur(ms)}. Nếu bạn quên bấm dừng, hãy sửa lại số phút thật.", 14, Gold);
            else
                CText($"Bạn đã tu luyện <b>{Dur(ms)}</b>{(string.IsNullOrEmpty(t.task) ? "" : " · " + Esc(t.task))}.");
            CText("Thời gian ghi lại (phút)", 13, Muted, TextAlignmentOptions.Left);
            var input = CInput("", (ms / 60000).ToString(), true);
            CButton("Lưu và xuất quan", 0, () =>
            {
                if (!int.TryParse(input.text, out int m) || m < 1) { Shake(input.transform as RectTransform); return; }
                Commit(m * 60000L);
            });
            CButton("Tiếp tục tu luyện", 1, Resume);
        }

        void Resume()
        {
            CloseCard();
            if (S.timer.active && S.timer.sinceTicks == 0) TogglePause();
        }

        void Commit(long ms)
        {
            var t = S.timer;
            S.timer = new TimerState();
            var before = RealmData.LevelOf(S.totalMs / (double)HourMs);
            S.Record(ms, t.task, new DateTime(t.startTicks == 0 ? DateTime.Now.Ticks : t.startTicks), false);
            var reward = GrantFocus(ms, t.bestRunMs, false);
            var after = RealmData.LevelOf(S.totalMs / (double)HourMs);
            S.lastLevel = after.idx;
            Save(); RefreshStatic(); RenderLive();
            Play(false);

            OpenCard();
            CTitle("Xuất quan!");
            CText((string.IsNullOrEmpty(t.task) ? "Buổi tu luyện" : Esc(t.task)) + " đã được ghi vào nhật ký.");
            CSpace(4);
            CRow("Buổi này", "+" + Dur(ms));
            CRow("Hôm nay", Dur(S.GetDay(DateTime.Now)));
            CRow("Tổng tu vi", FmtH(S.totalMs / (double)HourMs) + " giờ");
            if (after.idx > before.idx) CRow("Cảnh giới", RealmData.Label(after), Gold);
            RewardRows(reward);
            CSpace(4);
            CText(after.r == RealmData.Last
                ? "Bạn đã đi hết con đường vạn giờ."
                : $"Còn {Dur((long)((after.hi - S.totalMs / (double)HourMs) * HourMs))} để lên {RealmData.NextLabel(after)}.", 13);
            CButton("Đóng", 0, CloseCard);
        }

        // ======================================================================
        // Lên cảnh giới
        // ======================================================================
        void CheckLevel()
        {
            if (previewH >= 0) return; // chế độ thử: không lưu, không tự ăn mừng
            var L = RealmData.LevelOf(TotalH());
            if (L.idx > S.lastLevel) { S.lastLevel = L.idx; Save(); Celebrate(L); }
            else if (L.idx < S.lastLevel) { S.lastLevel = L.idx; Save(); }
        }

        void Celebrate(Level L)
        {
            var R = RealmData.Realms[L.r];
            target = R.color;
            bool newRealm = L.s == 0;
            Play(true);
            StartCoroutine(FlashFx(L.r == RealmData.Last));
            Burst();

            OpenCard();
            if (newRealm)
            {
                CTitle(L.r == RealmData.Last ? "Phi thăng!" : "Đột phá cảnh giới!");
                CText($"Tích lũy đủ {Num(R.from, 0)} giờ, bạn bước vào");
                CBig(R.name, R.color);
                CText(R.note + (L.r == RealmData.Last ? ". Bạn đã đi hết con đường vạn giờ!" : "."));
            }
            else
            {
                CTitle("Tu vi tăng tiến!");
                CText(R.name + " tiến vào");
                CBig(RealmData.Stages[L.s], R.color);
            }
            CButton("Tiếp tục tu luyện", 0, CloseCard);
        }

        IEnumerator FlashFx(bool thunder)
        {
            flash.gameObject.SetActive(true);
            if (thunder)
            {
                float[] seq = { .95f, 0, .7f, 0, 1f, 0 };
                float[] dur = { .08f, .1f, .08f, .2f, .3f, .4f };
                for (int i = 0; i < seq.Length; i++)
                {
                    flash.color = new Color(.93f, .95f, 1f, seq[i]);
                    flash.sprite = null;
                    yield return new WaitForSecondsRealtime(dur[i]);
                }
            }
            flash.sprite = sSoft;
            float t = 0;
            while (t < 1.6f)
            {
                t += Time.unscaledDeltaTime;
                float a = t < .2f ? t / .2f * .8f : .8f * (1 - (t - .2f) / 1.4f);
                var c = target; c.a = Mathf.Max(0, a);
                flash.color = c;
                float s = 1 + t * .6f;
                aura.rectTransform.localScale = Vector3.one * (1 + .4f * Mathf.Max(0, 1 - t));
                flash.rectTransform.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            flash.gameObject.SetActive(false);
            aura.rectTransform.localScale = Vector3.one;
        }

        void Burst()
        {
            var c = RingCenter();
            foreach (var m in motes)
            {
                m.p = c + UnityEngine.Random.insideUnitCircle * 30;
                var dir = (m.p - c).normalized;
                if (dir == Vector2.zero) dir = UnityEngine.Random.insideUnitCircle.normalized;
                m.v = dir * UnityEngine.Random.Range(250f, 700f);
                m.a = UnityEngine.Random.Range(.5f, 1f);
            }
        }

        void Play(bool grand)
        {
            audioSrc.PlayOneShot(grand ? clipGrand : clipChime, .9f);
        }

        // ======================================================================
        // Dựng giao diện
        // ======================================================================
        void BuildCanvas(Camera cam)
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            canvas = go.AddComponent<Canvas>();
            if (cam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;
            }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            canvasRT = (RectTransform)go.transform;

            // Tranh cảnh giới phủ kín màn hình, chữ nằm đè lên trên
            backdrop = NewRT("Backdrop", canvasRT);
            Stretch(backdrop);
            artRT = NewRT("Art", backdrop);
            artRT.anchorMin = artRT.anchorMax = artRT.pivot = Vector2.zero;
            portrait = Img(artRT, "Still", null, Color.white);
            Stretch(portrait.rectTransform);
            videoImg = NewRT("Video", artRT).gameObject.AddComponent<RawImage>();
            Stretch(videoImg.rectTransform);
            videoImg.texture = vrt;
            videoImg.raycastTarget = false;
            videoImg.color = new Color(1, 1, 1, 0);
            videoImg.enabled = false;
            artFocus = NewRT("Focus", artRT);
            artFocus.anchorMin = artFocus.anchorMax = new Vector2(ArtFocusU, ArtFocusV);
            artFocus.sizeDelta = Vector2.zero;
            var shadeCol = new Color(BgCol.r, BgCol.g, BgCol.b, 1);
            shadeAll = Img(backdrop, "ShadeAll", null, new Color(shadeCol.r, shadeCol.g, shadeCol.b, .18f));
            Stretch(shadeAll.rectTransform);
            shadeRight = Img(backdrop, "ShadeRight", Gfx.Ramp(true, .3f), new Color(shadeCol.r, shadeCol.g, shadeCol.b, .86f));
            shadeBottom = Img(backdrop, "ShadeBottom", Gfx.Ramp(false, .7f), new Color(shadeCol.r, shadeCol.g, shadeCol.b, .9f));
            backdrop.gameObject.SetActive(false);

            mountains = Img(canvasRT, "Mountains", sMount, Color.white);
            var mount = mountains;
            var mrt = mount.rectTransform;
            mrt.anchorMin = new Vector2(0, 0); mrt.anchorMax = new Vector2(1, 0); mrt.pivot = new Vector2(.5f, 0);
            mrt.offsetMin = new Vector2(0, 0); mrt.offsetMax = new Vector2(0, 280);

            fxLayer = NewRT("QiParticles", canvasRT);
            Stretch(fxLayer);
            fxLayer.gameObject.AddComponent<Canvas>();
            for (int i = 0; i < 70; i++)
            {
                var im = Img(fxLayer, "Mote", sSoft, Color.white);
                var m = new Mote { rt = im.rectTransform, img = im };
                float s = UnityEngine.Random.Range(5f, 12f);
                m.rt.sizeDelta = new Vector2(s, s);
                Spawn(m, true);
                motes.Add(m);
            }

            mainRoot = NewRT("Main", canvasRT);
            Center(mainRoot, RefW, RefH);
            miniRoot = NewRT("Mini", canvasRT);
            Center(miniRoot, MiniW, MiniH);
            miniRoot.gameObject.SetActive(false);

            flash = Img(canvasRT, "Flash", sSoft, new Color(1, 1, 1, 0));
            Center(flash.rectTransform, 1400, 1400);
            flash.gameObject.SetActive(false);

            modalLayer = NewRT("Modal", canvasRT);
            Stretch(modalLayer);
            modalLayer.gameObject.SetActive(false);
        }

        void BuildMain()
        {
            altarG = NewRT("Altar", mainRoot);
            Center(altarG, RefW, RefH);
            infoG = NewRT("Info", mainRoot);
            Center(infoG, RefW, RefH);
            var root = altarG;
            bgGlow = Img(root, "BgGlow", sSoft, Color.white);
            Place(bgGlow.rectTransform, -260, -40, 1000, 760);
            Tint(bgGlow, .13f);

            // Đầu trang
            root = infoG;
            tName = Txt(root, "Name", S.name, 27, Ink, TextAlignmentOptions.Left, true, true);
            Place(tName.rectTransform, 22, 18, 290, 38);
            tName.textWrappingMode = TextWrappingModes.NoWrap;
            tName.overflowMode = TextOverflowModes.Ellipsis;
            Clickable(tName.gameObject, EditName);
            tRealm = Txt(root, "Realm", "", 17, Ink, TextAlignmentOptions.Left, true);
            Place(tRealm.rectTransform, 22, 56, 300, 26);
            Tint(tRealm, 1);

            var chip = Panel(root, "TotalChip", 17);
            Place(chip, RefW - 22 - 156, 22, 156, 34);
            tTotal = Txt(chip, "Text", "", 13, Muted, TextAlignmentOptions.Center);
            Stretch(tTotal.rectTransform);
            BuildGardenChip(root);

            // Tu vi
            var lab = Txt(root, "TuviLabel", "Tu vi tầng này", 13, Muted);
            Place(lab.rectTransform, 22, 100, 200, 20);
            tTuvi = Txt(root, "TuviValue", "", 13, Ink, TextAlignmentOptions.Right);
            Place(tTuvi.rectTransform, 238, 100, 220, 20);
            tuviFill = Bar(root, 22, 126, 436, 8);
            tTuviHint = Txt(root, "TuviHint", "", 13, Muted);
            Place(tTuviHint.rectTransform, 22, 140, 436, 40);

            // Đài tu luyện
            root = altarG;
            const float rx = 95, ry = 188, rs = 290;
            aura = Img(root, "Aura", sSoft, Color.white);
            Place(aura.rectTransform, rx + rs / 2 - 110, ry + rs / 2 - 110, 220, 220);
            aura.rectTransform.pivot = new Vector2(.5f, .5f);
            aura.rectTransform.anchoredPosition = new Vector2(rx + rs / 2, -(ry + rs / 2));
            Tint(aura, .5f);
            ringTrack = Img(root, "RingTrack", sRing, new Color(1, 1, 1, .07f));
            Place(ringTrack.rectTransform, rx, ry, rs, rs);
            ring = Img(root, "Ring", sRing, Color.white);
            Place(ring.rectTransform, rx, ry, rs, rs);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            Tint(ring, 1);
            figure = Img(root, "Figure", sFigure, Color.white);
            Place(figure.rectTransform, rx + rs / 2 - 82, ry + rs / 2 - 88, 164, 164);
            Tint(figure, 1);

            tTime = Txt(root, "Time", "0:00:00", 54, Ink, TextAlignmentOptions.Center, true);
            Place(tTime.rectTransform, 0, 482, RefW, 66);
            tState = Txt(root, "State", "", 15, Muted, TextAlignmentOptions.Center);
            Place(tState.rectTransform, 20, 548, RefW - 40, 24);
            tState.textWrappingMode = TextWrappingModes.NoWrap;
            tState.overflowMode = TextOverflowModes.Ellipsis;

            // Điều khiển
            root = infoG;
            setupGroup = NewRT("Setup", root);
            Stretch(setupGroup);
            taskInput = Input(setupGroup, "TaskInput", "Tu luyện gì? (vd: Tiếng Anh, Lập trình)", "", false);
            Place((RectTransform)taskInput.transform, 22, 586, 436, 48);
            taskInput.characterLimit = 40;
            taskInput.onSubmit.AddListener(_ => StartTimer(taskInput.text));
            recentRow = NewRT("Recent", setupGroup);
            Place(recentRow, 22, 642, 436, 30);
            var hl = recentRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;
            var startBtn = Btn(setupGroup, "StartButton", "Bắt đầu tu luyện", 0, () => StartTimer(taskInput.text), 17);
            Place((RectTransform)startBtn.transform, 22, 682, 436, 54);

            runGroup = NewRT("Running", root);
            Stretch(runGroup);
            var pause = Btn(runGroup, "PauseButton", "Tạm dừng", 1, TogglePause, 16);
            Place((RectTransform)pause.transform, 22, 612, 213, 54);
            tPause = pause.GetComponentInChildren<TMP_Text>();
            var stop = Btn(runGroup, "StopButton", "Kết thúc", 2, StopTimer, 16);
            Place((RectTransform)stop.transform, 245, 612, 213, 54);

            // Thống kê
            var tile1 = Panel(root, "TodayTile", 14);
            Place(tile1, 22, 752, 140, 82);
            Clickable(tile1.gameObject, EditGoal);
            TileLabel(tile1, "Hôm nay");
            tToday = TileValue(tile1);
            tGoal = TileSub(tile1, "");
            goalFill = Bar(tile1, 12, 70, 116, 4);
            var tile2 = Panel(root, "StreakTile", 14);
            Place(tile2, 170, 752, 140, 82);
            TileLabel(tile2, "Chuỗi ngày");
            tStreak = TileValue(tile2);
            TileSub(tile2, "ngày liền");
            var tile3 = Panel(root, "WeekTile", 14);
            Place(tile3, 318, 752, 140, 82);
            TileLabel(tile3, "Tuần này");
            tWeek = TileValue(tile3);
            TileSub(tile3, "giờ");

            var road = Panel(root, "Road", 14);
            Place(road, 22, 842, 436, 70);
            var rt = Txt(road, "Title", "Con đường vạn giờ", 15, Ink, TextAlignmentOptions.Left, true);
            Place(rt.rectTransform, 14, 9, 220, 22);
            tRoad = Txt(road, "Value", "", 13, Muted, TextAlignmentOptions.Right);
            Place(tRoad.rectTransform, 200, 10, 222, 20);
            roadFill = Bar(road, 14, 36, 408, 6);
            tRoadHint = Txt(road, "Hint", "", 12, Muted);
            Place(tRoadHint.rectTransform, 14, 46, 408, 18);
            tRoadHint.textWrappingMode = TextWrappingModes.NoWrap;
            tRoadHint.overflowMode = TextOverflowModes.Ellipsis;

            // Thanh điều hướng
            string[] labels = { "Cảnh giới", "Nhật ký", "Gia viên", "Ghim", "Thu nhỏ", "Phóng to" };
            Action[] acts = { OpenRealms, OpenLog, () => OpenGarden(), TogglePin, () => SetMini(true), ToggleFull };
            float bw = (436 - 5 * 6) / 6f;
            for (int i = 0; i < labels.Length; i++)
            {
                var b = Btn(root, "Nav" + i, labels[i], 1, acts[i], 12);
                Place((RectTransform)b.transform, 22 + i * (bw + 6), 920, bw, 32);
                if (i == 3) tPin = b.GetComponentInChildren<TMP_Text>();
                if (i == 5) tFull = b.GetComponentInChildren<TMP_Text>();
                lowerInfo.Add(((RectTransform)b.transform, ((RectTransform)b.transform).anchoredPosition));
            }
            foreach (var rtx in new[] { setupGroup, runGroup, tile1, tile2, tile3, road })
                lowerInfo.Add((rtx, rtx.anchoredPosition));
        }

        /// <summary>Cửa sổ dọc: bố cục một cột. Cửa sổ ngang/toàn màn hình: tranh bên trái, thông tin bên phải.</summary>
        void ApplyLayout(bool w)
        {
            wide = w;
            if (mini) return;
            scaler.referenceResolution = w ? new Vector2(WideW, WideH) : new Vector2(RefW, RefH);
            Center(mainRoot, w ? WideW : RefW, w ? WideH : RefH);
            const float sA = 1.9f, sI = 1.25f, lift = 276;
            altarG.localScale = Vector3.one * (w ? sA : 1);
            altarG.anchoredPosition = w ? new Vector2(-330, 30) - sA * new Vector2(0, 147) : Vector2.zero;
            infoG.localScale = Vector3.one * (w ? sI : 1);
            infoG.anchoredPosition = w ? new Vector2(400, 0) - sI * new Vector2(0, 133) : Vector2.zero;
            foreach (var (rt, pos) in lowerInfo) rt.anchoredPosition = pos + (w ? new Vector2(0, lift) : Vector2.zero);

            // Màn ngang: đồng hồ nằm trong cột thông tin, không che nhân vật trong tranh
            tTime.rectTransform.SetParent(w ? infoG : altarG, false);
            tState.rectTransform.SetParent(w ? infoG : altarG, false);
            if (w)
            {
                Place(tTime.rectTransform, 20, 192, 440, 76);
                Place(tState.rectTransform, 22, 268, 436, 24);
            }
            else
            {
                Place(tTime.rectTransform, 0, 482, RefW, 66);
                Place(tState.rectTransform, 20, 548, RefW - 40, 24);
            }
            tTime.fontSize = w ? 64 : 54;
            tTime.alignment = tState.alignment = w ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        }

        void ToggleFull()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                savedW = Screen.width; savedH = Screen.height;
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
                S.screenMode = 1;
            }
            else
            {
                Screen.SetResolution(Mathf.Max(360, savedW), Mathf.Max(600, savedH), FullScreenMode.Windowed);
                S.screenMode = 0;
                if (S.pinned) StartCoroutine(Repin());
            }
            Save();
        }

        void BuildMini()
        {
            var root = miniRoot;
            mAura = Img(root, "Aura", sSoft, Color.white);
            Place(mAura.rectTransform, 222, -30, 160, 160);
            Tint(mAura, .35f);
            mRealm = Txt(root, "Realm", "", 14, Ink, TextAlignmentOptions.Left, true);
            Place(mRealm.rectTransform, 14, 8, 220, 22);
            mRealm.textWrappingMode = TextWrappingModes.NoWrap;
            Tint(mRealm, 1);
            mTime = Txt(root, "Time", "0:00:00", 40, Ink, TextAlignmentOptions.Left, true);
            Place(mTime.rectTransform, 12, 30, 230, 50);
            mState = Txt(root, "State", "", 12, Muted);
            Place(mState.rectTransform, 14, 82, 222, 18);
            mState.textWrappingMode = TextWrappingModes.NoWrap;
            mState.overflowMode = TextOverflowModes.Ellipsis;
            mFill = Bar(root, 14, 110, 332, 6);
            var main = Btn(root, "MainButton", "Bắt đầu", 0, () =>
            {
                if (S.timer.active) TogglePause(); else StartTimer(taskInput.text);
            }, 14);
            Place((RectTransform)main.transform, 244, 14, 102, 36);
            mMainBtn = main.GetComponentInChildren<TMP_Text>();
            var exp = Btn(root, "ExpandButton", "Mở rộng", 1, () => SetMini(false), 13);
            Place((RectTransform)exp.transform, 244, 58, 102, 32);
        }

        void TileLabel(RectTransform tile, string s)
        {
            var t = Txt(tile, "Label", s, 12, Muted);
            Place(t.rectTransform, 12, 9, 120, 16);
        }
        TMP_Text TileValue(RectTransform tile)
        {
            var t = Txt(tile, "Value", "0", 21, Ink, TextAlignmentOptions.Left, false, true);
            Place(t.rectTransform, 12, 26, 120, 26);
            return t;
        }
        TMP_Text TileSub(RectTransform tile, string s)
        {
            var t = Txt(tile, "Sub", s, 12, Muted);
            Place(t.rectTransform, 12, 50, 120, 16);
            return t;
        }

        // ======================================================================
        // Cập nhật giao diện
        // ======================================================================
        void RefreshStatic()
        {
            bool active = S.timer.active;
            setupGroup.gameObject.SetActive(!active);
            runGroup.gameObject.SetActive(active);
            tPause.text = Running ? "Tạm dừng" : "Tiếp tục";
            mMainBtn.text = !active ? "Bắt đầu" : Running ? "Tạm dừng" : "Tiếp tục";
            tName.text = S.name;
            tGoal.text = "/ " + Dur(S.goalMin * 60000L);
            tPin.text = S.pinned ? "Đã ghim" : "Ghim";
            tFull.text = Screen.fullScreenMode == FullScreenMode.Windowed ? "Phóng to" : "Cửa sổ";

            foreach (Transform c in recentRow) Destroy(c.gameObject);
            foreach (var te in S.tasks.Where(e => e.name != "Khác").OrderByDescending(e => e.ms).Take(4))
            {
                string name = te.name;
                var b = Btn(recentRow, "Chip", name, 1, () => taskInput.text = name, 13);
                var le = b.GetComponent<LayoutElement>();
                if (le == null) le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 30;
            }
        }

        void RenderLive()
        {
            double h = TotalH();
            var L = RealmData.LevelOf(h);
            target = RealmData.Realms[L.r].color;
            bool max = L.r == RealmData.Last;
            double frac = max ? 1 : (h - L.lo) / (L.hi - L.lo);

            Set(tRealm, RealmData.Label(L));
            Set(mRealm, RealmData.Label(L));
            Set(tTotal, $"<b><color=#EBE6D8>{FmtH(h)}</color></b> giờ tu luyện");
            if (max)
            {
                Set(tTuvi, Hms((long)(h * HourMs)));
                Set(tTuviHint, "Đã thành Chân Tiên. Mỗi giờ tu luyện tiếp tục là đạo hạnh vô biên.");
            }
            else
            {
                Set(tTuvi, $"{Hms((long)((h - L.lo) * HourMs))} / {Hms((long)Math.Round((L.hi - L.lo) * HourMs))}");
                Set(tTuviHint, $"Còn {Dur((long)((L.hi - h) * HourMs))} để lên {RealmData.NextLabel(L)}.");
            }
            SetFill(tuviFill, (float)frac);
            SetFill(mFill, (float)frac);
            ring.fillAmount = (float)frac;
            aura.rectTransform.sizeDelta = Vector2.one * (210 + L.r * 16);
            curRealm = L.r;
            var art = ArtFor(L.r);
            if (art != null && portrait.sprite != art) portrait.sprite = art;
            SetArtMode(art != null);
            float auraA = max ? 1 : .45f + L.s * .15f;
            SetTintAlpha(aura, .55f * auraA);

            var t = S.timer;
            long ms = SessionMs();
            string time = Hms(ms);
            Set(tTime, time);
            Set(mTime, time);
            string state = !t.active ? "Sẵn sàng tu luyện"
                : (Running ? "Đang tu luyện" : "Tạm dừng") + (string.IsNullOrEmpty(t.task) ? "" : " · " + t.task);
            Set(tState, Running && previewH < 0 ? state + " · " + FormationStatus() : state);
            RenderGardenLive();
            Set(mState, state);
            WinWindow.SetTitle(t.active ? $"{time} · {(string.IsNullOrEmpty(t.task) ? "Tu luyện" : t.task)} — Vạn Giờ Tu Tiên" : Application.productName);

            long tm = TodayMs();
            Set(tToday, Hm(tm));
            SetFill(goalFill, Mathf.Clamp01(tm / (S.goalMin * 60000f)));
            Set(tStreak, Streak().ToString());
            Set(tFull, Screen.fullScreenMode == FullScreenMode.Windowed ? "Phóng to" : "Cửa sổ");
            Set(tWeek, FmtH(WeekMs() / (double)HourMs));
            Set(tRoad, $"{FmtH(h)} / {Num(RealmData.GoalHours, 0)} giờ");
            SetFill(roadFill, (float)Math.Min(1, h / RealmData.GoalHours));
            Set(tRoadHint, PaceText(h));
        }

        /// <summary>Cảnh giới gần nhất (từ r trở xuống) đã có tranh hoặc video.</summary>
        int ArtIndex(int r)
        {
            for (int i = r; i >= 0; i--)
                if ((realmArt != null && i < realmArt.Length && realmArt[i] != null) ||
                    (realmVideo != null && i < realmVideo.Length && realmVideo[i] != null)) return i;
            return -1;
        }
        Sprite ArtFor(int r)
        {
            int i = ArtIndex(r);
            return i >= 0 && realmArt != null && i < realmArt.Length ? realmArt[i] : null;
        }
        VideoClip VideoFor(int r)
        {
            int i = ArtIndex(r);
            return i >= 0 && realmVideo != null && i < realmVideo.Length ? realmVideo[i] : null;
        }

        /// <summary>Tranh sống dậy khi đang tu luyện; tạm dừng thì đứng lại.</summary>
        void UpdateVideo(float dt)
        {
            var clip = VideoFor(curRealm);
            if (clip == null)
            {
                if (vp.isPlaying) vp.Stop();
                videoAlpha = 0;
            }
            else
            {
                if (vp.clip != clip)
                {
                    vp.clip = clip;
                    if (clip.width > 0 && (vrt.width != clip.width || vrt.height != clip.height))
                    {
                        vrt.Release();
                        vrt.width = (int)clip.width; vrt.height = (int)clip.height;
                        vrt.Create();
                    }
                    vp.Prepare();
                }
                bool want = (Running || previewH >= 0) && !mini;
                if (want)
                {
                    if (vp.isPrepared) { if (!vp.isPlaying) vp.Play(); }
                    else if (!vp.isPlaying) vp.Prepare();
                }
                else if (vp.isPlaying) vp.Pause();
                float goal = vp.clip == clip && vp.frame > 0 ? 1 : 0;
                videoAlpha = Mathf.MoveTowards(videoAlpha, goal, dt * 1.5f);
            }
            videoImg.enabled = videoAlpha > 0.001f;
            videoImg.color = new Color(1, 1, 1, videoAlpha);
        }

        /// <summary>Có tranh: tranh phủ kín màn hình, bỏ vòng tròn và hình vẽ đơn giản.</summary>
        void SetArtMode(bool on)
        {
            if (hasArt == on && backdrop.gameObject.activeSelf == (on && !mini)) return;
            hasArt = on;
            backdrop.gameObject.SetActive(on && !mini);
            mountains.gameObject.SetActive(!on && !mini);
            foreach (var g in new Graphic[] { ring, ringTrack, aura, bgGlow })
                g.gameObject.SetActive(!on);
            figure.gameObject.SetActive(!on);
        }

        /// <summary>Phóng tranh vừa kín màn hình (cắt bớt mép). Màn ngang: đẩy nhân vật sang trái
        /// để chừa chỗ cho bảng thông tin bên phải.</summary>
        void LayoutBackdrop()
        {
            if (!hasArt || mini) return;
            var r = canvasRT.rect;
            float W = r.width, H = r.height;
            if (W <= 1 || H <= 1) return;
            float aspect = 16f / 9f;
            if (portrait.sprite != null) aspect = portrait.sprite.rect.width / portrait.sprite.rect.height;
            else if (vp.clip != null && vp.clip.height > 0) aspect = vp.clip.width / (float)vp.clip.height;
            bool w = W > H * 1.05f;
            float bw = Mathf.Max(W, H * aspect) * (w ? Zoom() : 1f), bh = bw / aspect;
            float left = Mathf.Clamp((w ? .35f : .5f) * W - CharU() * bw, W - bw, 0);
            // Màn ngang: đáy tranh sát mép dưới, chỉ cắt phía trên, để giữ tảng đá và trận pháp dưới chân
            float bottom = w ? 0 : (H - bh) / 2;
            artRT.anchoredPosition = new Vector2(left, bottom);
            artRT.sizeDelta = new Vector2(bw, bh);

            shadeRight.gameObject.SetActive(w);
            var sc = shadeRight.color; sc.a = ShadeR(); shadeRight.color = sc;
            var sr = shadeRight.rectTransform;
            sr.anchorMin = new Vector2(.42f, 0); sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            shadeBottom.gameObject.SetActive(!w);
            var sb = shadeBottom.rectTransform;
            sb.anchorMin = Vector2.zero; sb.anchorMax = new Vector2(1, w ? .18f : .62f); sb.offsetMin = sb.offsetMax = Vector2.zero;
        }

        void LateUpdate() => LayoutBackdrop();

        int Streak()
        {
            int n = 0;
            var d = DateTime.Now.Date;
            if (TodayMs() < 60000) d = d.AddDays(-1);
            while (Worked(d)) { n++; d = d.AddDays(-1); }
            return n;
        }

        long WeekMs()
        {
            var d = DateTime.Now.Date;
            int wd = ((int)d.DayOfWeek + 6) % 7;
            long ms = SessionMs();
            for (int i = 0; i <= wd; i++) ms += S.GetDay(d.AddDays(-i));
            return ms;
        }

        string PaceText(double h)
        {
            if (h >= RealmData.GoalHours) return "Đã hoàn thành 10.000 giờ. Bạn là chuyên gia!";
            int days = Mathf.Clamp((int)Math.Ceiling((DateTime.Now - new DateTime(S.createdTicks)).TotalDays), 1, 30);
            long ms = SessionMs();
            for (int i = 0; i < days; i++) ms += S.GetDay(DateTime.Now.Date.AddDays(-i));
            double perDay = ms / (double)HourMs / days;
            string pct = Num(h / RealmData.GoalHours * 100, 2) + "%";
            if (perDay < .05) return pct + " · mỗi ngày 3 giờ thì ~9 năm thành Chân Tiên";
            double left = (RealmData.GoalHours - h) / perDay;
            string when = left >= 365 ? "~" + Num(left / 365, 1) + " năm" : "~" + Math.Ceiling(left) + " ngày";
            return $"{pct} · TB {Num(perDay, 1)} giờ/ngày → còn {when}";
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (shown != target)
            {
                shown = Color.Lerp(shown, target, 1 - Mathf.Exp(-dt * 3));
                if (Mathf.Abs(shown.r - target.r) + Mathf.Abs(shown.g - target.g) + Mathf.Abs(shown.b - target.b) < .004f) shown = target;
                ApplyTint(false);
            }

            liveTimer -= dt;
            if (liveTimer <= 0)
            {
                liveTimer = .25f;
                long sec = SessionMs() / 1000;
                if (sec != lastSec || !S.timer.active)
                {
                    lastSec = sec;
                    RenderLive();
                    CheckLevel();
                }
            }

            if (Running)
            {
                float b = 1 + .07f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / 4f);
                if (!flash.gameObject.activeSelf) aura.rectTransform.localScale = Vector3.one * b;
                mAura.rectTransform.localScale = Vector3.one * b;
            }

            UpdateMotes(dt);
            UpdateVideo(dt);

            if (!mini && (Screen.width != lastScreenW || Screen.height != lastScreenH))
            {
                lastScreenW = Screen.width; lastScreenH = Screen.height;
                ApplyLayout(Screen.width > Screen.height * 1.05f);
            }
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame) ToggleFull();
            if (kb != null && kb.f9Key.wasPressedThisFrame) { if (tourCo != null) StopTour(true); else OpenAdmin(); }
            if (kb != null && kb.escapeKey.wasPressedThisFrame && tourCo != null) StopTour(true);
#endif
        }

        // ======================================================================
        // Admin: thử cảnh giới (F9). Chỉ đổi phần hiển thị, không ghi vào dữ liệu thật.
        // ======================================================================
        double previewH = -1;
        TMP_Text tPreview;
        Coroutine tourCo;

        static double StageHours(int r, int s)
        {
            if (r >= RealmData.Last) return RealmData.GoalHours + 1;
            double a = RealmData.Realms[r].from, span = (RealmData.Realms[r + 1].from - a) / 4.0;
            return a + span * (s + .35);
        }

        void SetPreview(double h)
        {
            previewH = h;
            if (tPreview == null)
            {
                var bg = Img(canvasRT, "PreviewBadge", sRound, new Color(.04f, .05f, .07f, .82f), true);
                Round(bg, 12);
                var rt = bg.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(16, -14);
                rt.sizeDelta = new Vector2(430, 32);
                bg.transform.SetSiblingIndex(modalLayer.GetSiblingIndex());
                tPreview = Txt(rt, "Text", "", 14, Gold, TextAlignmentOptions.MidlineLeft, false, true);
                Stretch(tPreview.rectTransform, 14, 0, 10, 0);
                tPreview.raycastTarget = false;
            }
            tPreview.text = h < 0 ? "" : "CHẾ ĐỘ THỬ · không lưu · F9 để đổi hoặc thoát";
            tPreview.transform.parent.gameObject.SetActive(h >= 0);
            RenderLive();
        }

        void ExitPreview()
        {
            if (tourCo != null) { StopCoroutine(tourCo); tourCo = null; }
            SetPreview(-1);
            CloseCard();
            Toast("Đã về dữ liệu thật");
        }

        void OpenAdmin()
        {
            if (mini) SetMini(false);
            var content = OpenPage("Admin · Thử cảnh giới");
            var note = Txt(content, "Note", "Chỉ đổi phần hiển thị để xem tranh, video và màu của từng cảnh giới. Số giờ thật không thay đổi.", 13, Muted);
            note.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

            void Wide(string label, int style, Action act)
            {
                var b = Btn(content, "Admin", label, style, act, 14);
                b.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
            }
            Wide("Tự chạy qua 10 cảnh giới", 0, () => { CloseCard(); tourCo = StartCoroutine(Tour()); });
            Wide("Thử hiệu ứng đột phá", 1, () =>
            {
                CloseCard();
                if (previewH < 0) SetPreview(StageHours(RealmData.LevelOf(TotalH()).r, 0));
                Celebrate(RealmData.LevelOf(TotalH()));
            });
            if (previewH >= 0) Wide("Về dữ liệu thật", 2, ExitPreview);

            Sub(content, "Gia viên · ghi vào dữ liệu thật");
            GardenAdmin(Wide);

            Sub(content, "Chọn cảnh giới");
            var cur = RealmData.LevelOf(TotalH());
            for (int r = 0; r < RealmData.Realms.Length; r++)
            {
                var R = RealmData.Realms[r];
                var row = NewRT("Realm" + r, content);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
                var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.spacing = 6; hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;
                var n = Txt(row, "Name", R.name, 14, R.color, TextAlignmentOptions.MidlineLeft, true);
                var nle = n.gameObject.AddComponent<LayoutElement>(); nle.preferredWidth = 96; nle.minWidth = 96;
                int stages = r == RealmData.Last ? 1 : 4;
                for (int st = 0; st < stages; st++)
                {
                    int rr = r, ss = st;
                    string label = stages == 1 ? "Phi thăng" : new[] { "Sơ", "Trung", "Hậu", "Viên mãn" }[st];
                    bool isCur = previewH >= 0 && cur.r == r && (stages == 1 || cur.s == st);
                    var b = Btn(row, "Stage", label, isCur ? 0 : 1, () => { CloseCard(); SetPreview(StageHours(rr, ss)); }, 12);
                    var le = b.gameObject.AddComponent<LayoutElement>(); le.flexibleWidth = 1; le.preferredHeight = 32;
                }
            }
        }

        IEnumerator Tour()
        {
            for (int r = 0; r < RealmData.Realms.Length; r++)
            {
                SetPreview(StageHours(r, 0));
                if (tPreview != null) tPreview.text = $"CHẾ ĐỘ THỬ · tự chạy {r + 1}/{RealmData.Realms.Length} · F9 hoặc Esc để dừng";
                target = RealmData.Realms[r].color;
                Play(r == RealmData.Last);
                StartCoroutine(FlashFx(r == RealmData.Last));
                Burst();
                yield return new WaitForSecondsRealtime(6f);
            }
            tourCo = null;
            ExitPreview();
        }

        void StopTour(bool exit)
        {
            if (tourCo != null) { StopCoroutine(tourCo); tourCo = null; }
            if (exit) ExitPreview();
        }

        // ======================================================================
        // Hạt linh khí
        // ======================================================================
        Vector2 RingCenter()
        {
            Vector3 w = hasArt ? artFocus.position : ring.rectTransform.TransformPoint(ring.rectTransform.rect.center);
            if (mini) w = mAura.rectTransform.TransformPoint(mAura.rectTransform.rect.center);
            return fxLayer.InverseTransformPoint(w);
        }

        void Spawn(Mote m, bool anywhere)
        {
            var r = canvasRT != null ? canvasRT.rect : new Rect(-RefW / 2, -RefH / 2, RefW, RefH);
            float x = UnityEngine.Random.Range(r.xMin, r.xMax);
            float y = anywhere ? UnityEngine.Random.Range(r.yMin, r.yMax) : r.yMin - UnityEngine.Random.Range(0, 30f);
            m.p = new Vector2(x, y);
            m.v = new Vector2(UnityEngine.Random.Range(-8f, 8f), UnityEngine.Random.Range(6f, 22f));
            m.a = UnityEngine.Random.Range(.15f, .65f);
        }

        void UpdateMotes(float dt)
        {
            var r = canvasRT.rect;
            Vector2 c = RingCenter();
            bool pull = Running;
            Color col = shown;
            foreach (var m in motes)
            {
                if (pull)
                {
                    Vector2 d = c - m.p;
                    float dist = d.magnitude + .001f;
                    m.v = m.v * Mathf.Exp(-dt * 1.2f) + d / dist * 160f * dt;
                    if (dist < 26) Spawn(m, true);
                }
                else
                {
                    m.v *= Mathf.Exp(-dt * .5f);
                    m.v.y += 9f * dt;
                    if (m.v.magnitude > 400) m.v *= Mathf.Exp(-dt * 3);
                    if (m.p.y > r.yMax + 20 || m.p.x < r.xMin - 20 || m.p.x > r.xMax + 20 || m.p.y < r.yMin - 60) Spawn(m, false);
                }
                m.p += m.v * dt;
                m.rt.anchoredPosition = m.p;
                col.a = m.a * .8f;
                m.img.color = col;
            }
        }

        // ======================================================================
        // Thu nhỏ, ghim
        // ======================================================================
        void SetMini(bool on)
        {
            if (on == mini) return;
            mini = on;
            CloseCard();
            mainRoot.gameObject.SetActive(!on);
            miniRoot.gameObject.SetActive(on);
            fxLayer.gameObject.SetActive(!on);
            mountains.gameObject.SetActive(!on && !hasArt);
            backdrop.gameObject.SetActive(!on && hasArt);
            if (on)
            {
                scaler.referenceResolution = new Vector2(MiniW, MiniH);
                wasFull = Screen.fullScreenMode != FullScreenMode.Windowed;
                if (!wasFull) { savedW = Screen.width; savedH = Screen.height; }
                Screen.SetResolution(Mathf.RoundToInt(MiniW), Mathf.RoundToInt(MiniH), FullScreenMode.Windowed);
            }
            else
            {
                lastScreenW = -1;
                if (wasFull)
                {
                    var r = Screen.currentResolution;
                    Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
                }
                else Screen.SetResolution(Mathf.Max(360, savedW), Mathf.Max(600, savedH), FullScreenMode.Windowed);
            }
            if (S.pinned) StartCoroutine(Repin());
        }

        IEnumerator Repin()
        {
            yield return null;
            WinWindow.SetTopmost(true);
        }

        void TogglePin()
        {
            S.pinned = !S.pinned;
            WinWindow.SetTopmost(S.pinned);
            Save(); RefreshStatic();
            Toast(S.pinned ? "Cửa sổ sẽ luôn nằm trên các ứng dụng khác" : "Đã bỏ ghim cửa sổ");
        }

        // ======================================================================
        // Các trang: Cảnh giới, Nhật ký, chỉnh sửa
        // ======================================================================
        void OpenRealms()
        {
            var content = OpenPage("Cảnh giới");
            double h = TotalH();
            var L = RealmData.LevelOf(h);
            for (int i = 0; i < RealmData.Realms.Length; i++)
            {
                var R = RealmData.Realms[i];
                bool done = i < L.r, cur = i == L.r;
                var row = Panel(content, "Realm" + i, 14);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = cur && i != RealmData.Last ? 78 : 62;
                if (cur) row.Find("Outline").GetComponent<Image>().color = new Color(R.color.r, R.color.g, R.color.b, .5f);
                var cg = row.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = i > L.r ? .45f : 1;

                var dot = Img(row, "Dot", sDot, done || cur ? R.color : new Color(R.color.r, R.color.g, R.color.b, .25f));
                PlaceAnchored(dot.rectTransform, 14, 14, 12, 12);
                var n = Txt(row, "Name", R.name, 16, Ink, TextAlignmentOptions.Left, true);
                PlaceH(n.rectTransform, 38, 8, 90, 22);
                string range = i == RealmData.Last ? Num(RealmData.GoalHours, 0) + " giờ" : $"{Num(R.from, 0)} – {Num(RealmData.Realms[i + 1].from, 0)} giờ";
                var sub = Txt(row, "Sub", range + " · " + R.note, 12, Muted);
                PlaceH(sub.rectTransform, 38, 32, 90, 18);
                var st = Txt(row, "Status", done ? "Đã qua" : cur ? (i == RealmData.Last ? "Viên mãn" : RealmData.Stages[L.s]) : "", 12, cur ? R.color : Muted, TextAlignmentOptions.Right);
                var srt = st.rectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(1, 1); srt.pivot = new Vector2(1, 1);
                srt.anchoredPosition = new Vector2(-14, -10); srt.sizeDelta = new Vector2(90, 20);
                if (cur && i != RealmData.Last)
                {
                    float p = (float)Math.Max(0, Math.Min(1, (h - R.from) / (RealmData.Realms[i + 1].from - R.from)));
                    var fill = BarH(row, 38, 58, 14, 4, R.color);
                    SetFill(fill, p);
                }
            }
        }

        void OpenLog()
        {
            var content = OpenPage("Nhật ký tu luyện");
            Sub(content, "7 ngày qua (giờ)");
            var week = Panel(content, "Week", 14);
            week.gameObject.AddComponent<LayoutElement>().preferredHeight = 130;
            var days = Enumerable.Range(0, 7).Select(i => DateTime.Now.Date.AddDays(i - 6)).ToArray();
            var vals = days.Select((d, i) => S.GetDay(d) + (i == 6 ? SessionMs() : 0)).ToArray();
            long maxv = Math.Max(HourMs, vals.Max());
            string[] wd = { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
            for (int i = 0; i < 7; i++)
            {
                var col = NewRT("Day" + i, week);
                col.anchorMin = new Vector2(i / 7f, 0); col.anchorMax = new Vector2((i + 1) / 7f, 1);
                col.offsetMin = new Vector2(4, 8); col.offsetMax = new Vector2(-4, -8);
                var lab = Txt(col, "Day", wd[(int)days[i].DayOfWeek], 11, Muted, TextAlignmentOptions.Center);
                lab.rectTransform.anchorMin = new Vector2(0, 0); lab.rectTransform.anchorMax = new Vector2(1, 0);
                lab.rectTransform.pivot = new Vector2(.5f, 0); lab.rectTransform.sizeDelta = new Vector2(0, 16); lab.rectTransform.anchoredPosition = Vector2.zero;
                float bh = 74f * vals[i] / maxv;
                var bar = Img(col, "Bar", sRound, Color.white, true);
                Round(bar, 4);
                var br = bar.rectTransform;
                br.anchorMin = new Vector2(.2f, 0); br.anchorMax = new Vector2(.8f, 0); br.pivot = new Vector2(.5f, 0);
                br.sizeDelta = new Vector2(0, Mathf.Max(2, bh)); br.anchoredPosition = new Vector2(0, 20);
                Tint(bar, i == 6 ? 1f : .55f);
                if (vals[i] >= 60000)
                {
                    var v = Txt(col, "Val", FmtH(vals[i] / (double)HourMs), 11, Muted, TextAlignmentOptions.Center);
                    var vr = v.rectTransform;
                    vr.anchorMin = new Vector2(0, 0); vr.anchorMax = new Vector2(1, 0); vr.pivot = new Vector2(.5f, 0);
                    vr.sizeDelta = new Vector2(0, 16); vr.anchoredPosition = new Vector2(0, 22 + Mathf.Max(2, bh));
                }
            }

            var tasks = S.tasks.OrderByDescending(e => e.ms).Take(8).ToList();
            if (tasks.Count > 0)
            {
                Sub(content, "Theo việc");
                long tmax = Math.Max(1, tasks[0].ms);
                foreach (var te in tasks)
                {
                    var row = Panel(content, "Task", 14);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
                    var n = Txt(row, "Name", Esc(te.name), 15, Ink, TextAlignmentOptions.Left, true);
                    PlaceH(n.rectTransform, 14, 8, 100, 22);
                    var v = Txt(row, "Hours", FmtH(te.ms / (double)HourMs) + " giờ", 13, Muted, TextAlignmentOptions.Right);
                    PlaceH(v.rectTransform, 200, 10, 14, 20);
                    SetFill(BarH(row, 14, 38, 14, 4, Color.clear, true), te.ms / (float)tmax);
                }
            }

            Sub(content, "Các buổi gần đây");
            if (S.log.Count == 0)
            {
                var e = Txt(content, "Empty", "Chưa có buổi tu luyện nào. Bắt đầu buổi đầu tiên nhé.", 13, Muted, TextAlignmentOptions.Center);
                e.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
            }
            foreach (var e in S.log.Take(30))
            {
                var d = new DateTime(e.t);
                var row = Panel(content, "Log", 14);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
                var n = Txt(row, "Task", string.IsNullOrEmpty(e.task) ? "Tu luyện" : Esc(e.task), 15, Ink, TextAlignmentOptions.Left, true);
                PlaceH(n.rectTransform, 14, 8, 120, 22);
                var w = Txt(row, "When", $"{d:HH:mm} · {d.Day}/{d.Month}{(e.manual ? " · ghi tay" : "")}", 12, Muted);
                PlaceH(w.rectTransform, 14, 31, 120, 18);
                var v = Txt(row, "Dur", Dur(e.ms), 13, Muted, TextAlignmentOptions.Right);
                PlaceH(v.rectTransform, 160, 18, 14, 20);
            }

            var add = Btn(content, "AddManual", "+ Ghi thêm thời gian đã làm", 1, ManualForm, 14);
            add.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
            var reset = Btn(content, "Reset", "Xóa toàn bộ dữ liệu", 2, ConfirmReset, 13);
            reset.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
        }

        void ManualForm()
        {
            OpenCard();
            CTitle("Ghi thêm thời gian");
            CText("Dành cho lúc bạn học hay làm mà quên bật đồng hồ.");
            CText("Việc đã làm", 13, Muted, TextAlignmentOptions.Left);
            var task = CInput("vd: Tiếng Anh", "", false);
            CText("Số giờ", 13, Muted, TextAlignmentOptions.Left);
            var hh = CInput("0", "0", true);
            CText("Số phút", 13, Muted, TextAlignmentOptions.Left);
            var mm = CInput("30", "30", true);
            CButton("Ghi vào nhật ký", 0, () =>
            {
                int.TryParse(hh.text, out int hv);
                int.TryParse(mm.text, out int mv);
                long ms = (hv * 60L + mv) * 60000L;
                if (ms < 60000 || ms > 24 * HourMs) { Toast("Nhập từ 1 phút đến 24 giờ"); return; }
                var before = RealmData.LevelOf(S.totalMs / (double)HourMs);
                S.Record(ms, task.text, DateTime.Now, true);
                var rw = GrantFocus(ms, 0, true);
                var after = RealmData.LevelOf(S.totalMs / (double)HourMs);
                Save(); CloseCard(); RefreshStatic(); RenderLive();
                Toast($"Đã ghi thêm {Dur(ms)} · +{Num(rw.Total, 0)} linh thạch");
                if (after.idx > before.idx) { S.lastLevel = after.idx; Save(); Celebrate(after); }
            });
            CButton("Hủy", 1, CloseCard);
        }

        void ConfirmReset()
        {
            OpenCard();
            CTitle("Xóa toàn bộ dữ liệu?");
            CText("Toàn bộ giờ tu luyện, cảnh giới và nhật ký sẽ mất. Không thể hoàn tác.");
            CButton("Giữ lại", 0, CloseCard);
            CButton("Xóa hết", 2, () =>
            {
                SaveStore.Delete();
                bool pinned = S.pinned;
                S = new SaveData { createdTicks = DateTime.Now.Ticks, pinned = pinned };
                Save(); CloseCard(); RefreshStatic(); RenderLive();
                Toast("Đã xóa dữ liệu");
            });
        }

        void EditName()
        {
            OpenCard();
            CTitle("Đạo hiệu");
            var input = CInput("Tên của bạn", S.name, false);
            input.characterLimit = 24;
            CButton("Lưu", 0, () =>
            {
                if (!string.IsNullOrWhiteSpace(input.text)) { S.name = input.text.Trim(); Save(); RefreshStatic(); }
                CloseCard();
            });
            CButton("Hủy", 1, CloseCard);
        }

        void EditGoal()
        {
            OpenCard();
            CTitle("Mục tiêu mỗi ngày");
            CText("Số phút bạn muốn tu luyện mỗi ngày.");
            var input = CInput("120", S.goalMin.ToString(), true);
            CButton("Lưu", 0, () =>
            {
                if (int.TryParse(input.text, out int g) && g > 0 && g <= 1440) { S.goalMin = g; Save(); RefreshStatic(); RenderLive(); }
                CloseCard();
            });
            CButton("Hủy", 1, CloseCard);
        }

        // ======================================================================
        // Hộp thoại
        // ======================================================================
        RectTransform OpenCard(bool dismissable = true, float width = 400)
        {
            if (mini) SetMini(false);
            CloseCard();
            modalLayer.gameObject.SetActive(true);
            var dim = Img(modalLayer, "Dim", null, new Color(.02f, .03f, .04f, .93f), false, true);
            Stretch(dim.rectTransform);
            var db = dim.gameObject.AddComponent<Button>();
            db.transition = Selectable.Transition.None;
            if (dismissable) db.onClick.AddListener(CloseCard);

            var card = Img(modalLayer, "Card", sRound, CardCol, true, true);
            Round(card, 20);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(Mathf.Min(width, (mini ? MiniW : RefW) - 32), 100);
            AddOutline(rt, 20, true);
            var vl = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(26, 26, 26, 26);
            vl.spacing = 10;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var csf = card.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            cardRT = rt;
            StartCoroutine(Pop(rt));
            return rt;
        }

        RectTransform OpenPage(string title)
        {
            if (mini) SetMini(false);
            CloseCard();
            modalLayer.gameObject.SetActive(true);
            var dim = Img(modalLayer, "Dim", null, new Color(.02f, .03f, .04f, .93f), false, true);
            Stretch(dim.rectTransform);
            var db = dim.gameObject.AddComponent<Button>();
            db.transition = Selectable.Transition.None;
            db.onClick.AddListener(CloseCard);

            var card = Img(modalLayer, "Page", sRound, CardCol, true, true);
            Round(card, 20);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(436, 880);
            AddOutline(rt, 20, true);
            var vl = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(18, 18, 22, 18);
            vl.spacing = 12;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

            var t = Txt(rt, "Title", title, 22, Ink, TextAlignmentOptions.Center, true, true);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;

            var scroll = NewRT("ScrollView", rt);
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
            var viewport = Img(scroll, "Viewport", sRound, Color.white, true, true);
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var content = NewRT("Content", viewport.rectTransform);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var cl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cl.spacing = 8;
            cl.childControlWidth = true; cl.childControlHeight = true;
            cl.childForceExpandWidth = true; cl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = viewport.rectTransform;
            sr.content = content;

            var close = Btn(rt, "Close", "Đóng", 0, CloseCard, 15);
            close.gameObject.AddComponent<LayoutElement>().preferredHeight = 46;
            cardRT = rt;
            StartCoroutine(Pop(rt));
            return content;
        }

        void CloseCard()
        {
            foreach (Transform c in modalLayer) Destroy(c.gameObject);
            modalLayer.gameObject.SetActive(false);
            cardRT = null;
        }

        IEnumerator Pop(RectTransform rt)
        {
            float t = 0;
            while (t < .2f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / .2f);
                rt.localScale = Vector3.one * Mathf.Lerp(.94f, 1, 1 - (1 - k) * (1 - k));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        void CTitle(string s)
        {
            var t = Txt(cardRT, "Title", s, 23, Ink, TextAlignmentOptions.Center, true, true);
        }
        void CText(string s, float size = 14, Color? c = null, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            Txt(cardRT, "Text", s, size, c ?? Muted, al);
        }
        void CBig(string s, Color c)
        {
            var t = Txt(cardRT, "Big", s, 42, c, TextAlignmentOptions.Center, true);
        }
        void CSpace(float h) => NewRT("Space", cardRT).gameObject.AddComponent<LayoutElement>().minHeight = h;
        void CRow(string label, string value, Color? vc = null)
        {
            var row = Img(cardRT, "Row", sRound, PanelCol, true);
            Round(row, 10);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
            var l = Txt(row.rectTransform, "Label", label, 14, Ink);
            Stretch(l.rectTransform, 14, 0, 14, 0);
            l.alignment = TextAlignmentOptions.MidlineLeft;
            var v = Txt(row.rectTransform, "Value", value, 14, vc ?? shown, TextAlignmentOptions.MidlineRight, false, true);
            Stretch(v.rectTransform, 14, 0, 14, 0);
        }
        void CButton(string label, int style, Action act)
        {
            var b = Btn(cardRT, "Button", label, style, act, 15);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;
        }
        TMP_InputField CInput(string placeholder, string value, bool numeric)
        {
            var f = Input(cardRT, "Input", placeholder, value, numeric);
            f.gameObject.AddComponent<LayoutElement>().preferredHeight = 46;
            return f;
        }
        void Sub(RectTransform content, string s)
        {
            var t = Txt(content, "Sub", s.ToUpper(), 11, Muted);
            t.characterSpacing = 6;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
            t.alignment = TextAlignmentOptions.BottomLeft;
        }

        // ---------- Thông báo nhỏ ----------
        Coroutine toastCo;
        void Toast(string msg)
        {
            if (toastCo != null) StopCoroutine(toastCo);
            var old = canvasRT.Find("Toast");
            if (old) Destroy(old.gameObject);
            toastCo = StartCoroutine(ToastCo(msg));
        }
        IEnumerator ToastCo(string msg)
        {
            var bg = Img(canvasRT, "Toast", sRound, Hex("#1B2029"), true);
            Round(bg, 12);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, 0);
            rt.anchoredPosition = new Vector2(0, mini ? 8 : 70);
            var t = Txt(rt, "Text", msg, 14, Ink, TextAlignmentOptions.Center);
            Stretch(t.rectTransform, 14, 0, 14, 0);
            t.alignment = TextAlignmentOptions.Midline;
            rt.sizeDelta = new Vector2(Mathf.Min(t.GetPreferredValues(msg).x + 32, (mini ? MiniW : RefW) - 24), 40);
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            for (float a = 0; a < 1; a += Time.unscaledDeltaTime * 5) { cg.alpha = a; yield return null; }
            cg.alpha = 1;
            yield return new WaitForSecondsRealtime(2.2f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 4) { cg.alpha = a; yield return null; }
            Destroy(bg.gameObject);
        }

        void Shake(RectTransform rt) => StartCoroutine(ShakeCo(rt));
        IEnumerator ShakeCo(RectTransform rt)
        {
            var p = rt.anchoredPosition;
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = p + new Vector2(Mathf.Sin(t * 60) * 6 * (1 - t / .3f), 0);
                yield return null;
            }
            rt.anchoredPosition = p;
        }

        // ======================================================================
        // Tiện ích giao diện
        // ======================================================================
        static RectTransform NewRT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }
        static void PlaceAnchored(RectTransform rt, float x, float y, float w, float h) => Place(rt, x, y, w, h);
        /// <summary>Kéo giãn ngang theo cha: lề trái, đỉnh, lề phải, cao.</summary>
        static void PlaceH(RectTransform rt, float left, float top, float right, float h)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0, 1);
            rt.offsetMin = new Vector2(left, -top - h);
            rt.offsetMax = new Vector2(-right, -top);
        }
        static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }
        static void Center(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
        }
        static void Round(Image im, float radius) => im.pixelsPerUnitMultiplier = 19f / Mathf.Max(1, radius);

        Image Img(Transform parent, string name, Sprite sp, Color c, bool sliced = false, bool raycast = false)
        {
            var rt = NewRT(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = sp;
            im.color = c;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            im.raycastTarget = raycast;
            return im;
        }

        TMP_Text Txt(Transform parent, string name, string s, float size, Color c,
            TextAlignmentOptions al = TextAlignmentOptions.Left, bool serif = false, bool bold = false)
        {
            var rt = NewRT(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if ((serif ? fSerif : fSans) != null) t.font = serif ? fSerif : fSans;
            t.fontSize = size;
            t.color = c;
            t.alignment = al;
            t.richText = true;
            t.text = s;
            t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        RectTransform Panel(Transform parent, string name, float radius)
        {
            var im = Img(parent, name, sRound, PanelCol, true, true);
            Round(im, radius);
            AddOutline(im.rectTransform, radius, false);
            return im.rectTransform;
        }

        void AddOutline(RectTransform rt, float radius, bool ignoreLayout)
        {
            var o = Img(rt, "Outline", sOutline, LineCol, true);
            Round(o, radius);
            Stretch(o.rectTransform);
            if (ignoreLayout) o.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>style: 0 chính (màu cảnh giới), 1 viền, 2 cảnh báo.</summary>
        Button Btn(Transform parent, string name, string label, int style, Action onClick, float fontSize = 16)
        {
            var bg = Img(parent, name, sRound, style == 0 ? Color.white : new Color(1, 1, 1, .05f), true, true);
            Round(bg, 14);
            if (style == 0) Tint(bg, 1);
            else
            {
                var o = Img(bg.rectTransform, "Outline", sOutline, style == 2 ? new Color(Danger.r, Danger.g, Danger.b, .4f) : LineCol, true);
                Round(o, 14);
                Stretch(o.rectTransform);
                o.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(.86f, .86f, .86f);
            cb.pressedColor = new Color(.7f, .7f, .7f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = .08f;
            b.colors = cb;
            b.onClick.AddListener(() => onClick());
            var t = Txt(bg.rectTransform, "Label", label, fontSize, style == 0 ? BgCol : style == 2 ? Danger : Ink, TextAlignmentOptions.Center, false, style == 0);
            Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (parent.GetComponent<HorizontalLayoutGroup>() != null)
            {
                var le = bg.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = t.GetPreferredValues(label).x + 26;
            }
            return b;
        }

        void Clickable(GameObject go, Action act)
        {
            var g = go.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;
            var b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => act());
        }

        TMP_InputField Input(Transform parent, string name, string placeholder, string value, bool numeric)
        {
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = name;
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sRound; img.type = Image.Type.Sliced; img.color = new Color(1, 1, 1, .05f);
            Round(img, 12);
            var o = Img(go.transform, "Outline", sOutline, LineCol, true);
            Round(o, 12); Stretch(o.rectTransform);
            o.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var f = go.GetComponent<TMP_InputField>();
            var area = go.transform.Find("Text Area") as RectTransform;
            if (area != null) { area.offsetMin = new Vector2(14, 4); area.offsetMax = new Vector2(-14, -4); }
            foreach (var t in new[] { f.textComponent, f.placeholder as TMP_Text })
            {
                if (t == null) continue;
                if (fSans != null) t.font = fSans;
                t.fontSize = 16;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
            f.textComponent.color = Ink;
            if (f.placeholder is TMP_Text ph) { ph.text = placeholder; ph.color = Muted; ph.fontStyle = FontStyles.Normal; }
            if (fSans != null) f.fontAsset = fSans;
            f.pointSize = 16;
            f.customCaretColor = true; f.caretColor = Ink; f.caretWidth = 2;
            f.selectionColor = new Color(shown.r, shown.g, shown.b, .35f);
            if (numeric) f.contentType = TMP_InputField.ContentType.IntegerNumber;
            f.text = value;
            return f;
        }

        RectTransform Bar(Transform parent, float x, float y, float w, float h)
        {
            var bg = Img(parent, "Bar", sRound, new Color(1, 1, 1, .07f), true);
            Round(bg, h / 2);
            Place(bg.rectTransform, x, y, w, h);
            var fill = Img(bg.rectTransform, "Fill", sRound, Color.white, true);
            Round(fill, h / 2);
            Tint(fill, 1);
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        RectTransform BarH(RectTransform parent, float left, float top, float right, float h, Color c, bool tint = false)
        {
            var bg = Img(parent, "Bar", sRound, new Color(1, 1, 1, .07f), true);
            Round(bg, h / 2);
            PlaceH(bg.rectTransform, left, top, right, h);
            var fill = Img(bg.rectTransform, "Fill", sRound, c, true);
            Round(fill, h / 2);
            if (tint || c == Color.clear) Tint(fill, 1);
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void SetFill(RectTransform fill, float f)
        {
            f = Mathf.Clamp01(f);
            if (Mathf.Abs(fill.anchorMax.x - f) > .0005f) fill.anchorMax = new Vector2(f, 1);
            var im = fill.GetComponent<Image>();
            if (im != null) im.enabled = f > .002f;
        }

        void Tint(Graphic g, float alpha)
        {
            tinted.RemoveAll(e => e.g == null);
            tinted.Add((g, alpha));
            var c = shown; c.a = alpha; g.color = c;
        }

        void SetTintAlpha(Graphic g, float alpha)
        {
            for (int i = 0; i < tinted.Count; i++)
                if (tinted[i].g == g)
                {
                    if (Mathf.Abs(tinted[i].a - alpha) < .001f) return;
                    tinted[i] = (g, alpha);
                    var c = shown; c.a = alpha; g.color = c;
                    return;
                }
        }

        void ApplyTint(bool force)
        {
            for (int i = tinted.Count - 1; i >= 0; i--)
            {
                var (g, a) = tinted[i];
                if (g == null) { tinted.RemoveAt(i); continue; }
                var c = shown; c.a = a;
                g.color = c;
            }
        }

        static void Set(TMP_Text t, string s) { if (t != null && t.text != s) t.text = s; }

        // ======================================================================
        // Định dạng số kiểu Việt Nam
        // ======================================================================
        static string Num(double v, int dec)
        {
            string fmt = dec == 0 ? "#,0" : "#,0." + new string('#', dec);
            string s = v.ToString(fmt, CultureInfo.InvariantCulture);
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s) sb.Append(ch == ',' ? '.' : ch == '.' ? ',' : ch);
            return sb.ToString();
        }
        static string FmtH(double h) => Num(h, h < 100 ? 1 : 0);
        static string Hms(long ms) { long s = ms / 1000; return $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}"; }
        static string Hm(long ms) { long m = ms / 60000; return $"{m / 60}:{m % 60:00}"; }
        static string Dur(long ms)
        {
            long m = Math.Max(0, ms / 60000), h = m / 60, r = m % 60;
            if (h == 0) return $"{r} phút";
            return r > 0 ? $"{Num(h, 0)} giờ {r} phút" : $"{Num(h, 0)} giờ";
        }
        static string Esc(string s) => "<noparse>" + (s ?? "") + "</noparse>";
    }
}
