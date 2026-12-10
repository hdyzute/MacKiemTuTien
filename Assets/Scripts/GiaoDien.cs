using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MacKiem
{
    /// <summary>
    /// Giao diện uGUI dựng bằng code: chỉ số trong trận, màn chính, chọn công pháp, tạm dừng, kết thúc.
    /// Nghe sự kiện StateChanged của TranDau, không tự giữ trạng thái ván chơi.
    /// </summary>
    public class GiaoDien : MonoBehaviour
    {
        TranDau G; TMP_FontAsset fSerif, fSans;
        RectTransform root; CanvasGroup hud, title, pick, pause, end;
        TMP_Text realm, hpTxt, xpTxt, timer, goal, kills, skills, hint, toast, prompt, record, pickHead, endHead, endStats, endRecord;
        Image hpFill, xpFill, flash, fade, loiKiepToi; RectTransform pickRow; readonly List<int> pickIds = new();
        float hpShow = 1, xpShow, toiShow;
        Coroutine toastCo, flashCo;

        // ---------- phông chữ hệ thống có dấu tiếng Việt ----------
        public static TMP_FontAsset OsFont(params (string fam, string style)[] cands)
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

        void Awake()
        {
            G = GetComponent<TranDau>();
            fSerif = OsFont(("Cambria", "Regular"), ("Times New Roman", "Regular"), ("Georgia", "Regular"));
            fSans = OsFont(("Segoe UI", "Regular"), ("Arial", "Regular"), ("Tahoma", "Regular"));
            if (fSerif != null && fSans != null && fSerif != fSans) { fSerif.fallbackFontAssetTable ??= new List<TMP_FontAsset>(); fSerif.fallbackFontAssetTable.Add(fSans); }

            if (FindAnyObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
            var cv = new GameObject("GiaoDien").AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = Camera.main; cv.planeDistance = 1; cv.sortingOrder = 32767; // trên mọi sprite trong trận
            var cs = cv.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = .5f;
            cv.gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cv.transform;

            loiKiepToi = Img(root, "ToiLoiKiep", Color.clear); Stretch(loiKiepToi.rectTransform); loiKiepToi.raycastTarget = false;
            BuildHud(); BuildTitle(); BuildPick(); BuildPause(); BuildEnd();
            flash = Img(root, "ChopSang", Color.clear); Stretch(flash.rectTransform); flash.raycastTarget = false;
            fade = Img(root, "ChuyenCanh", Palette.Muc); Stretch(fade.rectTransform); fade.raycastTarget = false;
            StartCoroutine(Tween(.45f, k => fade.color = Palette.A(Palette.Muc, 1 - k)));
            G.StateChanged += OnState;
        }

        void OnDestroy() { if (G) G.StateChanged -= OnState; }

        void OnState(TrangThai s)
        {
            Show(hud, s != TrangThai.Cho);
            Show(title, s == TrangThai.Cho);
            Show(pick, s == TrangThai.ChonCongPhap);
            Show(pause, s == TrangThai.TamDung);
            Show(end, s == TrangThai.Thang || s == TrangThai.Thua);
            if (s == TrangThai.Thang || s == TrangThai.Thua) FillEnd(s == TrangThai.Thang);
            if (s == TrangThai.Choi && EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Show(CanvasGroup g, bool on)
        {
            bool was = g.gameObject.activeSelf;
            if (on && !was) { g.gameObject.SetActive(true); g.alpha = 0; StartCoroutine(Tween(.3f, k => g.alpha = k)); }
            else if (!on && was) g.gameObject.SetActive(false);
            g.interactable = g.blocksRaycasts = on;
        }

        void Update()
        {
            if (G == null) return;
            float dt = Time.unscaledDeltaTime, k = 1 - Mathf.Exp(-dt * 10);
            hpShow = Mathf.Lerp(hpShow, G.Max > 0 ? G.Hp / G.Max : 0, k);
            xpShow = Mathf.Lerp(xpShow, G.Need > 0 ? Mathf.Clamp01(G.Xp / G.Need) : 0, k);
            float toiMuc = G.DangLoiKiep && G.State != TrangThai.Cho ? Mathf.Lerp(.18f, .44f, G.DaoLoiHienTai / (float)Mathf.Max(1, G.soDaoLoi)) : 0f;
            toiShow = Mathf.Lerp(toiShow, toiMuc, 1 - Mathf.Exp(-dt * 2.5f));
            if (loiKiepToi) loiKiepToi.color = Palette.A(Palette.Muc, toiShow);
            if (hud.gameObject.activeSelf)
            {
                hpFill.fillAmount = hpShow; xpFill.fillAmount = xpShow;
                realm.text = G.RealmName;
                hpTxt.text = "Khí huyết " + Mathf.CeilToInt(G.Hp) + "/" + Mathf.RoundToInt(G.Max);
                xpTxt.text = "Linh khí " + Mathf.FloorToInt(G.Xp) + "/" + Mathf.RoundToInt(G.Need);
                if (G.DangLoiKiep)
                {
                    goal.text = "Cửu Cửu Lôi Kiếp"; goal.color = Palette.VangDam;
                    timer.text = "Lôi kiếp " + Mathf.Max(1, G.DaoLoiHienTai) + "/" + G.soDaoLoi; timer.color = Palette.Son;
                }
                else
                {
                    goal.text = "Độ kiếp sau"; goal.color = Palette.MucNhat;
                    timer.text = Clock(Mathf.Max(0, G.MocLoiKiep - G.T)); timer.color = Palette.Muc;
                }
                kills.text = "Diệt <b>" + G.Kills + "</b> yêu ma";
                var sb = new System.Text.StringBuilder();
                string hexVangDam = ColorUtility.ToHtmlStringRGB(Palette.VangDam);
                for (int i = 0; i < 5; i++)
                {
                    if (i == TranDau.KIEM && G.DaVanKiem) sb.Append("<color=#").Append(hexVangDam).Append("><b>").Append(TranDau.SK[TranDau.TH_KIEM].n).Append("</b></color>\n");
                    else if (i == TranDau.LOI && G.DaLoiNguc) sb.Append("<color=#").Append(hexVangDam).Append("><b>").Append(TranDau.SK[TranDau.TH_LOI].n).Append("</b></color>\n");
                    else if (G.sk[i] > 0) sb.Append(TranDau.SK[i].n).Append(" <color=#3F8F7A>").Append(G.sk[i]).Append("</color>\n");
                }
                skills.text = sb.ToString();
                hint.text = "WASD di chuyển · Esc tạm dừng · T tự di chuyển: " + (G.tuDong ? "<color=#3F8F7A>bật</color>" : "tắt");
            }
            if (title.gameObject.activeSelf) prompt.alpha = .75f + .25f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / 1.6f);
        }

        public static string Clock(float t) => ((int)t / 60) + ":" + ((int)t % 60).ToString("00");

        public void CapNhatKyLuc()
        {
            var r = G.kyLuc;
            record.text = r.t > 0 ? "Kỷ lục: " + TranDau.REALMS[Mathf.Min(9, (r.lv - 1) / 5)] + " tầng " + ((r.lv - 1) % 5 + 1) + " · trụ " + Clock(r.t) + " · " + r.kills + " yêu ma" + (r.thang > 0 ? " · độ kiếp " + r.thang + " lần" : "") : "Chưa có kỷ lục. Ván đầu tiên đang chờ.";
        }

        // ======================================================================
        // Hiệu ứng
        // ======================================================================
        public void Flash(Color c, float a)
        {
            if (flashCo != null) StopCoroutine(flashCo);
            flashCo = StartCoroutine(Tween(.35f, k => flash.color = Palette.A(c, a * (1 - k) * (1 - k))));
        }
        public void Toast(string s)
        {
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastCo(s));
        }
        IEnumerator ToastCo(string s)
        {
            toast.text = s; toast.gameObject.SetActive(true); var tf = toast.rectTransform;
            yield return Tween(.35f, k => { tf.localScale = Vector3.one * OutBack(k); toast.alpha = Mathf.Clamp01(k * 3); });
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) yield return null;
            yield return Tween(.25f, k => { tf.localScale = Vector3.one * (1 - k * .3f); toast.alpha = 1 - k; });
            toast.gameObject.SetActive(false);
        }
        static float OutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        static float OutCubic(float x) => 1 - Mathf.Pow(1 - x, 3);
        /// Hiệu ứng chạy theo giờ thật nên vẫn chạy khi trò chơi tạm dừng.
        static IEnumerator Tween(float dur, Action<float> apply)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / dur) { apply(OutCubic(t)); yield return null; }
            apply(1);
        }

        // ======================================================================
        // Chọn công pháp
        // ======================================================================
        public void ShowPick(List<int> ids, string tieuDe = null)
        {
            pickIds.Clear(); pickIds.AddRange(ids);
            pickHead.text = string.IsNullOrEmpty(tieuDe) ? "Lên " + G.RealmName : tieuDe;
            for (int i = pickRow.childCount - 1; i >= 0; i--) Destroy(pickRow.GetChild(i).gameObject);
            string hexVangDam = ColorUtility.ToHtmlStringRGB(Palette.VangDam);
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i], idx = i;
                bool th = TranDau.LaTienHoa(id);
                string nhan = th
                    ? "<color=#" + hexVangDam + ">" + (i + 1) + "  <b>" + TranDau.SK[id].n + "</b></color>\n<size=64%><color=#" + hexVangDam + ">Tiến hóa</color>   <color=#5A5048>" + TranDau.SK[id].d + "</color></size>"
                    : "<color=#B8342A>" + (i + 1) + "</color>  <b>" + TranDau.SK[id].n + "</b>\n<size=64%><color=#3F8F7A>Tầng " + (G.sk[id] + 1) + "</color>   <color=#5A5048>" + TranDau.SK[id].d + "</color></size>";
                var b = Btn(pickRow, nhan, () => Pick(idx), 30);
                if (th)
                {
                    var ol = b.gameObject.AddComponent<Outline>(); ol.effectColor = Palette.Vang; ol.effectDistance = new Vector2(4, -4);
                    var cb = b.colors; cb.normalColor = Color.Lerp(Palette.GiaySang, Palette.Vang, .14f); cb.highlightedColor = Color.Lerp(Palette.GiaySang, Palette.Vang, .26f); cb.selectedColor = cb.highlightedColor; b.colors = cb;
                }
                var le = b.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 396; le.preferredHeight = 170;
                b.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.TopLeft;
            }
            StartCoroutine(Tween(.35f, k => pickRow.localScale = Vector3.one * (.85f + .15f * OutBack(k))));
        }
        public void Pick(int i) { if (i >= 0 && i < pickIds.Count && G.State == TrangThai.ChonCongPhap) G.Choose(pickIds[i]); }

        void FillEnd(bool won)
        {
            endHead.text = won ? "Độ kiếp thành công" : "Tẩu hỏa nhập ma";
            endHead.color = won ? Palette.VangDam : Palette.Son;
            string loi = G.DangLoiKiep || G.DaoLoiDaQua > 0 || won ? " Đã qua " + G.DaoLoiDaQua + "/" + G.soDaoLoi + " đạo lôi." : "";
            endStats.text = "Đạt " + G.RealmName + ", diệt " + G.Kills + " yêu ma trong " + Clock(G.T) + "." + loi;
            bool rec = Mathf.Approximately(G.kyLuc.t, G.T) && G.kyLuc.lv == G.Lv;
            endRecord.text = rec ? "<color=#B8342A>Kỷ lục mới!</color>" : "";
            var tf = endHead.rectTransform; StartCoroutine(Tween(.45f, k => tf.localScale = Vector3.one * OutBack(k)));
        }

        // ======================================================================
        // Dựng
        // ======================================================================
        void BuildHud()
        {
            hud = Group("ChiSo"); var r = (RectTransform)hud.transform;
            var box = Panel(r, "KhungTrai", new Vector2(0, 1), new Vector2(32, -28), new Vector2(470, 176), Palette.A(Palette.GiaySang, .88f));
            realm = Txt(box, "CanhGioi", "", fSerif, 40, Palette.Muc, new Vector2(24, -14), new Vector2(430, 52));
            hpFill = Bar(box, new Vector2(24, -76), Palette.Son, out hpTxt);
            xpFill = Bar(box, new Vector2(24, -124), Palette.Ngoc, out xpTxt);

            goal = Txt(r, "MucTieu", "Độ kiếp sau", fSans, 24, Palette.MucNhat, new Vector2(0, -24), new Vector2(400, 34), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            timer = Txt(r, "DongHo", "5:00", fSerif, 64, Palette.Muc, new Vector2(0, -54), new Vector2(400, 80), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            kills = Txt(r, "Diet", "", fSans, 28, Palette.Muc, new Vector2(-32, -30), new Vector2(420, 40), new Vector2(1, 1), TextAlignmentOptions.Right);
            skills = Txt(r, "CongPhap", "", fSans, 22, Palette.MucNhat, new Vector2(-32, -76), new Vector2(420, 200), new Vector2(1, 1), TextAlignmentOptions.TopRight);
            hint = Txt(r, "Phim", "", fSans, 20, Palette.MucNhat, new Vector2(0, 22), new Vector2(900, 30), new Vector2(.5f, 0), TextAlignmentOptions.Center);
            toast = Txt(r, "DotPha", "", fSerif, 76, Palette.VangDam, new Vector2(0, 160), new Vector2(1400, 110), new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            Shadow(toast); toast.gameObject.SetActive(false);
            hud.gameObject.SetActive(false);
        }

        void BuildTitle()
        {
            title = Group("ManChinh"); var r = (RectTransform)title.transform;
            var scrim = Img(r, "Man", Palette.A(Palette.Giay, .45f)); Stretch(scrim.rectTransform);
            var name = Txt(r, "TenGame", "Mặc Kiếm Tu Tiên", fSerif, 132, Palette.Son, new Vector2(0, 300), new Vector2(1600, 170), new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            Shadow(name);
            Txt(r, "MoTa", "Trụ vững 5 phút giữa bầy yêu ma để độ kiếp. Kiếm tự bay, bạn chỉ cần né.", fSerif, 34, Palette.Muc, new Vector2(0, 200), new Vector2(1600, 50), new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            prompt = Txt(r, "Nhan", "NHẤN PHÍM BẤT KỲ ĐỂ NHẬP ĐẠO", fSans, 30, Palette.Muc, new Vector2(0, -300), new Vector2(1200, 50), new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            prompt.characterSpacing = 18;
            record = Txt(r, "KyLuc", "", fSans, 24, Palette.MucNhat, new Vector2(0, -360), new Vector2(1400, 40), new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            Txt(r, "Phim", "WASD hoặc phím mũi tên để di chuyển · T để nhân vật tự di chuyển", fSans, 22, Palette.MucNhat, new Vector2(0, 24), new Vector2(1400, 34), new Vector2(.5f, 0), TextAlignmentOptions.Center);
            title.gameObject.SetActive(false);
        }

        void BuildPick()
        {
            pick = Group("ChonCongPhap"); var r = (RectTransform)pick.transform;
            var scrim = Img(r, "Man", Palette.A(Palette.Muc, .45f)); Stretch(scrim.rectTransform);
            var box = Panel(r, "Khung", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1320, 420), Palette.GiaySang);
            pickHead = Txt(box, "Tieu", "", fSerif, 54, Palette.Muc, new Vector2(0, -24), new Vector2(1200, 70), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            Txt(box, "Phu", "Chọn một công pháp để lĩnh ngộ (bấm, hoặc phím 1, 2, 3)", fSans, 24, Palette.MucNhat, new Vector2(0, -96), new Vector2(1200, 36), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            pickRow = new GameObject("Hang", typeof(RectTransform)).GetComponent<RectTransform>(); pickRow.SetParent(box, false);
            pickRow.anchorMin = pickRow.anchorMax = new Vector2(.5f, 0); pickRow.pivot = new Vector2(.5f, 0); pickRow.anchoredPosition = new Vector2(0, 40); pickRow.sizeDelta = new Vector2(1240, 180);
            var hl = pickRow.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 26; hl.childAlignment = TextAnchor.MiddleCenter; hl.childForceExpandWidth = hl.childForceExpandHeight = false; hl.childControlWidth = hl.childControlHeight = true;
            pick.gameObject.SetActive(false);
        }

        void BuildPause()
        {
            pause = Group("TamDung"); var r = (RectTransform)pause.transform;
            var scrim = Img(r, "Man", Palette.A(Palette.Muc, .55f)); Stretch(scrim.rectTransform);
            var box = Panel(r, "Khung", new Vector2(.5f, .5f), Vector2.zero, new Vector2(620, 560), Palette.GiaySang);
            Txt(box, "Tieu", "Tạm dừng", fSerif, 56, Palette.Muc, new Vector2(0, -26), new Vector2(560, 72), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            Place(Btn(box, "Tiếp tục", () => G.TamDung(false), 32), new Vector2(0, -122));
            Place(Btn(box, "Tu luyện lại", () => G.TuLuyenLai(), 32), new Vector2(0, -200));
            Place(Btn(box, "Về màn chính", () => G.VeManChinh(), 32), new Vector2(0, -278));
            SliderRow(box, "Nhạc nền", new Vector2(0, -376), AmThanh.Nhac, v => AmThanh.Nhac = v);
            SliderRow(box, "Hiệu ứng", new Vector2(0, -446), AmThanh.HieuUng, v => AmThanh.HieuUng = v);
            pause.gameObject.SetActive(false);
        }

        void BuildEnd()
        {
            end = Group("KetThuc"); var r = (RectTransform)end.transform;
            var scrim = Img(r, "Man", Palette.A(Palette.Muc, .5f)); Stretch(scrim.rectTransform);
            var box = Panel(r, "Khung", new Vector2(.5f, .5f), Vector2.zero, new Vector2(980, 400), Palette.GiaySang);
            endHead = Txt(box, "Tieu", "", fSerif, 76, Palette.Son, new Vector2(0, -30), new Vector2(920, 100), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            Shadow(endHead);
            endStats = Txt(box, "SoLieu", "", fSerif, 34, Palette.Muc, new Vector2(0, -146), new Vector2(900, 50), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            endRecord = Txt(box, "KyLuc", "", fSans, 28, Palette.Muc, new Vector2(0, -200), new Vector2(900, 40), new Vector2(.5f, 1), TextAlignmentOptions.Center);
            Place(Btn(box, "Tu luyện lại  (R)", () => G.TuLuyenLai(), 32), new Vector2(-180, -286));
            Place(Btn(box, "Về màn chính", () => G.VeManChinh(), 32), new Vector2(180, -286));
            end.gameObject.SetActive(false);
        }

        // ---------- mảnh ghép giao diện ----------
        CanvasGroup Group(string n)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(CanvasGroup)); var r = (RectTransform)g.transform; r.SetParent(root, false); Stretch(r);
            return g.GetComponent<CanvasGroup>();
        }
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static Image Img(Transform p, string n, Color c, Sprite s = null)
        {
            var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false);
            var i = g.AddComponent<Image>(); i.sprite = s ?? VeMuc.White(); i.color = c; return i;
        }
        static RectTransform Panel(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var i = Img(p, n, c, VeMuc.Panel()); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1;
            var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        TMP_Text Txt(Transform p, string n, string s, TMP_FontAsset f, float size, Color c, Vector2 pos, Vector2 box, Vector2? anchor = null, TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
        {
            var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false);
            var t = g.AddComponent<TextMeshProUGUI>(); if (f) t.font = f; t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            var r = t.rectTransform; var a = anchor ?? new Vector2(0, 1); r.anchorMin = r.anchorMax = r.pivot = a; r.anchoredPosition = pos; r.sizeDelta = box; return t;
        }
        static void Shadow(TMP_Text t)
        {
            var sh = t.gameObject.AddComponent<UnityEngine.UI.Shadow>(); sh.effectColor = Palette.A(Palette.Muc, .55f); sh.effectDistance = new Vector2(3, -4);
        }
        Image Bar(RectTransform p, Vector2 pos, Color c, out TMP_Text label)
        {
            var bg = Img(p, "Thanh", Palette.A(Palette.Muc, .32f)); var r = bg.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = new Vector2(422, 34);
            var fill = Img(r, "Day", c); Stretch(fill.rectTransform); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 1;
            label = Txt(r, "Chu", "", fSans, 20, Palette.GiaySang, new Vector2(12, 0), new Vector2(400, 34), new Vector2(0, .5f), TextAlignmentOptions.Left);
            return fill;
        }
        Button Btn(Transform p, string label, Action onClick, float size)
        {
            var i = Img(p, "Nut", Color.white, VeMuc.Panel()); i.type = Image.Type.Sliced;
            var r = i.rectTransform; r.sizeDelta = new Vector2(320, 64);
            var b = i.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Palette.GiaySang; cb.highlightedColor = new Color(1, .98f, .9f); cb.selectedColor = new Color(1, .98f, .9f); cb.pressedColor = Palette.GiayToi; cb.fadeDuration = .08f; b.colors = cb;
            b.onClick.AddListener(() => { if (AmThanh.I) AmThanh.I.Phat(AmThanh.I.bam); onClick(); });
            var t = Txt(r, "Chu", label, fSerif, size, Palette.Muc, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(22, 12); tr.offsetMax = new Vector2(-22, -12);
            return b;
        }
        static void Place(Button b, Vector2 pos) { var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1); r.anchoredPosition = pos; }
        void SliderRow(RectTransform p, string label, Vector2 pos, float val, Action<float> set)
        {
            Txt(p, label, label, fSans, 26, Palette.Muc, pos + new Vector2(-250, 0), new Vector2(170, 40), new Vector2(.5f, 1), TextAlignmentOptions.Left);
            var go = new GameObject("Truot", typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1); r.anchoredPosition = pos + new Vector2(80, -8); r.sizeDelta = new Vector2(300, 24);
            var bg = Img(r, "Nen", Palette.GiayToi); Stretch(bg.rectTransform);
            var fa = new GameObject("Vung", typeof(RectTransform)).GetComponent<RectTransform>(); fa.SetParent(r, false); Stretch(fa);
            var fill = Img(fa, "Day", Palette.Ngoc); Stretch(fill.rectTransform);
            var ha = new GameObject("Tay", typeof(RectTransform)).GetComponent<RectTransform>(); ha.SetParent(r, false); Stretch(ha); ha.offsetMin = new Vector2(12, 0); ha.offsetMax = new Vector2(-12, 0);
            var h = Img(ha, "Num", Palette.Muc, VeMuc.Dot()); h.rectTransform.sizeDelta = new Vector2(30, 30);
            var s = go.AddComponent<Slider>(); s.fillRect = fill.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.minValue = 0; s.maxValue = 1; s.value = val;
            s.onValueChanged.AddListener(v => set(v));
        }
    }
}
