using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanGio
{
    /// <summary>Gia viên, Tụ Linh Trận, lò đan. Chỉ dùng linh thạch và linh thảo,
    /// không bao giờ cộng giờ tu luyện hay đổi cảnh giới. Xem ThietKe_GiaVien.md.</summary>
    public partial class TuLuyenApp
    {
        TMP_Text tStones;
        int runTier = -1;
        int gardenTab;
        string lastDateKey = "";

        class Reward
        {
            public long stones, goalBonus, streakBonus;
            public float mult = 1;
            public int tier, grownMin;
            public bool tuLinh;
            public long Total => stones + goalBonus + streakBonus;
        }

        // ---------------------------------------------------------------- Tụ Linh Trận
        long CurrentRunMs() => Running ? Math.Max(0, SessionMs() - S.timer.accMs) : 0;

        /// <summary>Gọi ngay trước khi tạm dừng: ghi nhận đoạn ngồi liền vừa xong.</summary>
        void NoteRun() => S.timer.bestRunMs = Math.Max(S.timer.bestRunMs, CurrentRunMs());

        string FormationStatus()
        {
            long run = CurrentRunMs();
            int tier = GardenData.Tier(run);
            string m = tier > 0 ? "×" + Num(GardenData.Mult(S.formationLevel, tier), 2) : "";
            if (tier >= GardenData.RunMin.Length) return "Tụ Linh Trận " + m;
            return $"Tụ Linh Trận {m}{(m.Length > 0 ? " · " : "")}{run / 60000}/{GardenData.RunMin[tier]} phút";
        }

        void CheckRunTier()
        {
            int tier = Running ? GardenData.Tier(CurrentRunMs()) : 0;
            if (runTier >= 0 && tier > runTier && previewH < 0)
            {
                Play(false);
                Burst();
                Toast($"Tụ Linh Trận sáng lên · linh thạch ×{Num(GardenData.Mult(S.formationLevel, tier), 2)}");
            }
            runTier = tier;
        }

        // ---------------------------------------------------------------- Phần thưởng
        Reward GrantFocus(long ms, long bestRun, bool manual)
        {
            S.EnsurePlots();
            var r = new Reward();
            long min = Math.Max(0, ms / 60000);
            if (!manual)
            {
                r.tier = GardenData.Tier(Math.Min(bestRun, ms));
                r.mult = GardenData.Mult(S.formationLevel, r.tier);
                if (S.tuLinhArmed) { r.mult += GardenData.TuLinhBonus; r.tuLinh = true; S.tuLinhArmed = false; }
            }
            r.stones = (long)Math.Round(min * r.mult);

            string today = SaveData.DayKey(DateTime.Now);
            if (S.bonusDay != today && S.GetDay(DateTime.Now) >= S.goalMin * 60000L)
            {
                S.bonusDay = today;
                r.goalBonus = GardenData.GoalBonus;
                r.streakBonus = Math.Min(GardenData.StreakBonusMax, GardenData.StreakBonusPerDay * Streak());
            }
            S.stones += r.Total;

            foreach (var pl in S.plots)
            {
                var h = GardenData.HerbById(pl.seed);
                if (h == null || pl.grown >= h.needMin) continue;
                pl.grown = (int)Math.Min(h.needMin, pl.grown + min);
                r.grownMin = (int)min;
            }
            return r;
        }

        void RewardRows(Reward r)
        {
            string extra = r.mult > 1.001f ? $" (Tụ Linh Trận ×{Num(r.mult, 2)}{(r.tuLinh ? ", có Tụ Linh Đan" : "")})" : "";
            CRow("Linh thạch", "+" + Num(r.stones, 0) + extra, Gold);
            if (r.goalBonus > 0)
                CRow("Đạt mục tiêu ngày", "+" + Num(r.goalBonus + r.streakBonus, 0) + " linh thạch", Gold);
            if (r.grownMin > 0) CRow("Gia viên", "Linh thảo lớn thêm " + Dur(r.grownMin * 60000L));
        }

        // ---------------------------------------------------------------- Chuỗi ngày, ngủ đông
        bool Worked(DateTime d) => S.GetDay(d) >= 60000 || S.shieldDays.Contains(SaveData.DayKey(d));

        /// <summary>Lỡ nghỉ 1–3 ngày ngay trước hôm nay mà có đủ Hộ Mạch Đan thì tự dùng để giữ chuỗi.</summary>
        void ProtectStreak()
        {
            lastDateKey = SaveData.DayKey(DateTime.Now);
            var y = DateTime.Now.Date.AddDays(-1);
            int miss = 0;
            var d = y;
            while (miss <= 3 && !Worked(d)) { miss++; d = d.AddDays(-1); }
            if (miss == 0 || miss > 3 || !Worked(d) || S.Count("ho_mach") < miss) return;
            for (int i = 0; i < miss; i++) S.shieldDays.Add(SaveData.DayKey(y.AddDays(-i)));
            if (S.shieldDays.Count > 60) S.shieldDays.RemoveRange(0, S.shieldDays.Count - 60);
            S.AddItem("ho_mach", -miss);
            Save();
            Toast($"Hộ Mạch Đan đã giữ chuỗi ngày cho bạn ({miss} viên)");
        }

        bool Dormant()
        {
            if (S.timer.active) return false;
            DateTime last = DateTime.MinValue;
            foreach (var e in S.days)
                if (e.ms >= 60000 && DateTime.TryParseExact(e.day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd) && dd > last)
                    last = dd;
            return last != DateTime.MinValue && (DateTime.Now.Date - last).TotalDays >= GardenData.DormantDays;
        }

        int RealRealm() => RealmData.LevelOf((S.totalMs + SessionMs()) / (double)HourMs).r;

        // ---------------------------------------------------------------- Giao diện màn hình chính
        void BuildGardenChip(RectTransform root)
        {
            var chip = Panel(root, "StonesChip", 14);
            Place(chip, RefW - 22 - 156, 62, 156, 28);
            tStones = Txt(chip, "Text", "", 12, Muted, TextAlignmentOptions.Center);
            Stretch(tStones.rectTransform);
            Clickable(chip.gameObject, () => OpenGarden());
        }

        void RenderGardenLive()
        {
            Set(tStones, $"<b><color=#D8B25A>{Num(S.stones, 0)}</color></b> linh thạch");
            CheckRunTier();
            if (lastDateKey != SaveData.DayKey(DateTime.Now)) ProtectStreak();
        }

        // ---------------------------------------------------------------- Trang Gia viên
        const float GW = 980, GH = 676, Cell = 176, Gap = 12, GX = 28, GY = 96;

        void OpenGarden(bool anim = true)
        {
            if (mini) SetMini(false);
            S.EnsurePlots();
            CloseCard();
            modalLayer.gameObject.SetActive(true);
            var dim = Img(modalLayer, "Dim", null, new Color(.02f, .03f, .04f, .93f), false, true);
            Stretch(dim.rectTransform);
            var db = dim.gameObject.AddComponent<Button>();
            db.transition = Selectable.Transition.None;
            db.onClick.AddListener(CloseCard);

            var cr = canvasRT.rect;
            var holder = NewRT("GardenHolder", modalLayer);
            Center(holder, GW, GH);
            holder.localScale = Vector3.one * Mathf.Min(1, (cr.width - 24) / GW, (cr.height - 24) / GH);
            var card = Img(holder, "Garden", sRound, CardCol, true, true);
            Round(card, 20);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(GW, GH);
            AddOutline(rt, 20, true);
            cardRT = rt;
            if (anim) StartCoroutine(Pop(rt));

            var title = Txt(rt, "Title", "Gia viên", 26, Ink, TextAlignmentOptions.Left, true, true);
            Place(title.rectTransform, GX, 22, 400, 36);
            var sub = Txt(rt, "Sub", "Cây chỉ lớn khi bạn tu luyện. Không cộng giờ, không đổi cảnh giới.", 13, Muted);
            Place(sub.rectTransform, GX, 60, 560, 22);

            var st = Txt(rt, "Stones", $"<b><color=#D8B25A>{Num(S.stones, 0)}</color></b> linh thạch", 18, Ink, TextAlignmentOptions.Right);
            Place(st.rectTransform, GW - 28 - 380, 24, 380, 28);
            string fm = $"Tụ Linh Trận · {GardenData.FormationNames[S.formationLevel]}";
            if (S.tuLinhArmed) fm += " · Tụ Linh Đan đang chờ buổi tới";
            var ft = Txt(rt, "Formation", fm, 13, Muted, TextAlignmentOptions.Right);
            Place(ft.rectTransform, GW - 28 - 420, 58, 420, 22);

            for (int i = 0; i < GardenData.MaxPlots; i++) BuildPlot(rt, i);

            if (Dormant())
            {
                var fog = Img(rt, "Dormant", sRound, new Color(.05f, .07f, .09f, .78f), true);
                Round(fog, 16);
                Place(fog.rectTransform, GX, GY, Cell * 3 + Gap * 2, Cell * 3 + Gap * 2);
                var ft2 = Txt(fog.rectTransform, "Text", "Gia viên đang ngủ đông\n<size=14><color=#8F8C82>Cây không mất gì. Tu luyện lại để đánh thức vườn.</color></size>", 22, Ink, TextAlignmentOptions.Center, true);
                Stretch(ft2.rectTransform);
                ft2.alignment = TextAlignmentOptions.Center;
            }

            // Cột phải: Kho / Lò đan
            float rx = GX + Cell * 3 + Gap * 2 + 24, rw = GW - rx - 28;
            string[] tabs = { "Kho", "Lò đan" };
            for (int i = 0; i < 2; i++)
            {
                int ti = i;
                var b = Btn(rt, "Tab" + i, tabs[i], gardenTab == i ? 0 : 1, () => { gardenTab = ti; OpenGarden(false); }, 14);
                Place((RectTransform)b.transform, rx + i * (rw / 2 + 4), GY, rw / 2 - 4, 36);
            }
            var list = NewRT("List", rt);
            Place(list, rx, GY + 46, rw, 400);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 8;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            if (gardenTab == 0) BuildStore(list); else BuildFurnace(list);

            int lv = S.formationLevel;
            string up = lv >= 2 ? "Tụ Linh Trận đã ở Cao cấp"
                : $"Nâng Tụ Linh Trận lên {GardenData.FormationNames[lv + 1]} · {Num(GardenData.FormationCost[lv + 1], 0)} linh thạch";
            var ub = Btn(rt, "Upgrade", up, 1, UpgradeFormation, 13);
            Place((RectTransform)ub.transform, rx, GH - 28 - 44 - 10 - 40, rw, 40);
            var close = Btn(rt, "Close", "Đóng", 0, CloseCard, 15);
            Place((RectTransform)close.transform, rx, GH - 28 - 44, rw, 44);
        }

        void BuildPlot(RectTransform card, int i)
        {
            float x = GX + (i % 3) * (Cell + Gap), y = GY + (i / 3) * (Cell + Gap);
            var cell = Panel(card, "Plot" + i, 16);
            Place(cell, x, y, Cell, Cell);

            if (i >= S.plotCount)
            {
                bool next = i == S.plotCount;
                var cg = cell.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = next ? 1 : .35f;
                var lt = Txt(cell, "Lock", next ? $"Mở ô đất\n<size=13><color=#D8B25A>{Num(GardenData.PlotCost(i), 0)} linh thạch</color></size>" : "Ô đất khóa",
                    next ? 15 : 13, next ? Ink : Muted, TextAlignmentOptions.Center);
                Stretch(lt.rectTransform);
                lt.alignment = TextAlignmentOptions.Center;
                if (next) Clickable(cell.gameObject, () => UnlockPlot(i));
                return;
            }

            var pl = S.plots[i];
            var h = GardenData.HerbById(pl.seed);
            if (h == null)
            {
                var et = Txt(cell, "Empty", "+\n<size=14>Gieo hạt</size>", 30, Muted, TextAlignmentOptions.Center);
                Stretch(et.rectTransform);
                et.alignment = TextAlignmentOptions.Center;
                Clickable(cell.gameObject, () => ChooseSeed(i));
                return;
            }

            long live = S.timer.active ? SessionMs() / 60000 : 0;
            int shownMin = (int)Math.Min(h.needMin, pl.grown + live);
            bool ripe = pl.grown >= h.needMin;
            float f = shownMin / (float)h.needMin;
            int stage = f >= 1 ? 3 : f >= .6f ? 2 : f >= .2f ? 1 : 0;
            var im = Img(cell, "Plant", Gfx.Plant(h.kind, stage, h.Color), Color.white);
            Place(im.rectTransform, (Cell - 128) / 2, 2, 128, 128);
            var nt = Txt(cell, "Name", h.name, 13, ripe ? h.Color : Ink, TextAlignmentOptions.Center, false, ripe);
            Place(nt.rectTransform, 6, 126, Cell - 12, 20);
            if (ripe)
            {
                var ht = Txt(cell, "Harvest", "Bấm để thu hoạch", 12, Gold, TextAlignmentOptions.Center);
                Place(ht.rectTransform, 6, 148, Cell - 12, 18);
                var o = cell.Find("Outline").GetComponent<Image>();
                o.color = new Color(h.Color.r, h.Color.g, h.Color.b, .6f);
                Clickable(cell.gameObject, () => Harvest(i));
            }
            else
            {
                var fill = BarH(cell, 16, 150, 16, 4, h.Color);
                SetFill(fill, f);
                var pt = Txt(cell, "Progress", shownMin >= h.needMin ? "Chín khi xuất quan" : $"{shownMin}/{h.needMin} phút", 11, Muted, TextAlignmentOptions.Center);
                Place(pt.rectTransform, 6, 157, Cell - 12, 16);
                int left = h.needMin - shownMin;
                Clickable(cell.gameObject, () => Toast(left > 0 ? $"{h.name}: còn {Dur(left * 60000L)} tu luyện nữa là chín" : $"{h.name} sẽ chín khi bạn lưu buổi tu luyện này"));
            }
        }

        RectTransform Row(RectTransform list, float height)
        {
            var row = Panel(list, "Row", 12);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        void ListNote(RectTransform list, string s, float h = 40)
        {
            var t = Txt(list, "Note", s, 13, Muted);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
        }

        void BuildStore(RectTransform list)
        {
            Sub(list, "Linh thảo");
            bool any = false;
            foreach (var h in GardenData.Herbs)
            {
                int n = S.Count(h.id);
                if (n <= 0) continue;
                any = true;
                var row = Row(list, 34);
                var a = Txt(row, "Name", h.name, 14, h.Color);
                Stretch(a.rectTransform, 14, 0, 14, 0); a.alignment = TextAlignmentOptions.MidlineLeft;
                var b = Txt(row, "Count", $"{n} {h.unit}", 14, Ink, TextAlignmentOptions.MidlineRight);
                Stretch(b.rectTransform, 14, 0, 14, 0);
            }
            if (!any) ListNote(list, "Chưa có linh thảo. Gieo hạt rồi tu luyện để cây lớn.");

            Sub(list, "Đan dược");
            any = false;
            foreach (var p in GardenData.Pills)
            {
                int n = S.Count(p.id);
                if (n <= 0) continue;
                any = true;
                var row = Row(list, 52);
                var a = Txt(row, "Name", $"{p.name} <color=#8F8C82>× {n}</color>", 14, Ink, TextAlignmentOptions.TopLeft, false, true);
                PlaceH(a.rectTransform, 14, 7, 100, 20);
                string note = p.id == "ho_mach" ? "Tự dùng khi bạn lỡ một ngày"
                    : p.id == "boi_nguyen" ? "Dùng khi nâng Tụ Linh Trận lên Cao cấp"
                    : S.tuLinhArmed ? "Đang chờ buổi tu luyện tới" : "Dùng trước buổi tu luyện";
                var d = Txt(row, "Desc", note, 12, Muted, TextAlignmentOptions.TopLeft);
                PlaceH(d.rectTransform, 14, 28, 100, 18);
                if (p.id == "tu_linh" && !S.tuLinhArmed)
                {
                    var ub = Btn(row, "Use", "Dùng", 0, () =>
                    {
                        S.AddItem("tu_linh", -1); S.tuLinhArmed = true; Save();
                        Toast("Buổi tu luyện tới được cộng thêm 0,3 hệ số pháp trận");
                        OpenGarden(false);
                    }, 13);
                    var urt = (RectTransform)ub.transform;
                    urt.anchorMin = urt.anchorMax = urt.pivot = new Vector2(1, .5f);
                    urt.anchoredPosition = new Vector2(-10, 0); urt.sizeDelta = new Vector2(74, 32);
                }
            }
            if (!any) ListNote(list, "Chưa có đan dược. Luyện ở tab Lò đan.");
        }

        void BuildFurnace(RectTransform list)
        {
            ListNote(list, "Đan dược chỉ giữ chuỗi ngày và tăng linh thạch, không tăng giờ tu luyện.", 34);
            foreach (var p in GardenData.Pills)
            {
                var row = Row(list, 110);
                var a = Txt(row, "Name", p.name, 15, Ink, TextAlignmentOptions.TopLeft, true, true);
                PlaceH(a.rectTransform, 14, 8, 100, 22);
                var d = Txt(row, "Desc", p.desc, 12, Muted, TextAlignmentOptions.TopLeft);
                PlaceH(d.rectTransform, 14, 42, 14, 34);
                bool can = true;
                var parts = new List<string>();
                foreach (var (id, n) in p.recipe)
                {
                    int have = S.Count(id);
                    if (have < n) can = false;
                    parts.Add($"<color={(have >= n ? "#9FD4C4" : "#E0705F")}>{have}/{n}</color> {GardenData.NameOf(id)}");
                }
                var rcp = Txt(row, "Recipe", string.Join(" · ", parts), 11, Ink, TextAlignmentOptions.TopLeft);
                PlaceH(rcp.rectTransform, 14, 82, 14, 24);
                bool full = p.max > 0 && S.Count(p.id) >= p.max;
                string label = full ? $"Đủ {p.max}" : "Luyện";
                var b = Btn(row, "Craft", label, can && !full ? 0 : 1, () => Craft(p), 13);
                var brt = (RectTransform)b.transform;
                brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1, 1);
                brt.anchoredPosition = new Vector2(-10, -8); brt.sizeDelta = new Vector2(80, 30);
            }
        }

        void Craft(Pill p)
        {
            if (p.max > 0 && S.Count(p.id) >= p.max) { Toast($"Đã đủ {p.max} viên {p.name}"); return; }
            foreach (var (id, n) in p.recipe)
                if (S.Count(id) < n) { Toast($"Thiếu {GardenData.NameOf(id)}"); return; }
            foreach (var (id, n) in p.recipe) S.AddItem(id, -n);
            S.AddItem(p.id, 1);
            Save();
            Play(false);
            Toast($"Luyện thành 1 viên {p.name}");
            OpenGarden(false);
        }

        void ChooseSeed(int i)
        {
            OpenCard(true, 420);
            CTitle("Gieo hạt");
            CText($"Bạn có <b><color=#D8B25A>{Num(S.stones, 0)}</color></b> linh thạch. Cây lớn theo số phút bạn tu luyện.");
            int realm = RealRealm();
            foreach (var h in GardenData.Herbs)
            {
                var hh = h;
                if (realm < h.realm)
                {
                    CButton($"{h.name} · mở khi đạt {RealmData.Realms[h.realm].name}", 1, () => Toast($"Đạt {RealmData.Realms[hh.realm].name} để mở hạt {hh.name}"));
                    continue;
                }
                CButton($"{h.name} · {h.seedCost} linh thạch · {Dur(h.needMin * 60000L)}", 1, () =>
                {
                    if (S.stones < hh.seedCost) { Toast($"Cần {hh.seedCost} linh thạch"); return; }
                    S.stones -= hh.seedCost;
                    S.plots[i] = new PlotState { seed = hh.id, grown = 0 };
                    Save();
                    OpenGarden(false);
                    Toast($"Đã gieo {hh.name}");
                });
            }
            CButton("Quay lại", 0, () => OpenGarden(false));
        }

        void Harvest(int i)
        {
            var pl = S.plots[i];
            var h = GardenData.HerbById(pl.seed);
            if (h == null) return;
            S.AddItem(h.id, h.yield);
            S.plots[i] = new PlotState();
            Save();
            Play(false);
            Burst();
            OpenGarden(false);
            Toast($"Thu hoạch {h.yield} {h.unit} {h.name}");
        }

        void UnlockPlot(int i)
        {
            int cost = GardenData.PlotCost(i);
            if (S.stones < cost) { Toast($"Cần {Num(cost, 0)} linh thạch để mở ô đất"); return; }
            S.stones -= cost;
            S.plotCount++;
            S.EnsurePlots();
            Save();
            OpenGarden(false);
            Toast("Đã mở thêm một ô đất");
        }

        void UpgradeFormation()
        {
            int lv = S.formationLevel;
            if (lv >= 2) { Toast("Tụ Linh Trận đã ở Cao cấp"); return; }
            int cost = GardenData.FormationCost[lv + 1];
            OpenCard(true, 420);
            CTitle("Nâng Tụ Linh Trận");
            CText("Ngồi liền không tạm dừng đủ 25 / 50 / 90 phút thì linh thạch được nhân:");
            string Row3(int l) => string.Join(" / ", GardenData.FormationMult[l].Select(m => "×" + Num(m, 2)));
            CRow(GardenData.FormationNames[lv], Row3(lv), Muted);
            CRow(GardenData.FormationNames[lv + 1], Row3(lv + 1), Gold);
            CButton($"Nâng cấp · {Num(cost, 0)} linh thạch", S.stones >= cost ? 0 : 1, () =>
            {
                if (S.stones < cost) { Toast($"Cần {Num(cost, 0)} linh thạch"); return; }
                S.stones -= cost; S.formationLevel++; Save(); Play(true);
                OpenGarden(false); Toast($"Tụ Linh Trận lên {GardenData.FormationNames[S.formationLevel]}");
            });
            if (lv == 1)
            {
                int half = cost / 2;
                bool can = S.Count("boi_nguyen") > 0 && S.stones >= half;
                CButton($"Dùng Bồi Nguyên Đan · {Num(half, 0)} linh thạch", can ? 0 : 1, () =>
                {
                    if (S.Count("boi_nguyen") <= 0) { Toast("Cần 1 viên Bồi Nguyên Đan"); return; }
                    if (S.stones < half) { Toast($"Cần {Num(half, 0)} linh thạch"); return; }
                    S.AddItem("boi_nguyen", -1); S.stones -= half; S.formationLevel++; Save(); Play(true);
                    OpenGarden(false); Toast("Tụ Linh Trận lên Cao cấp");
                });
            }
            CButton("Quay lại", 1, () => OpenGarden(false));
        }

        // ---------------------------------------------------------------- Admin (ghi thật)
        void GardenAdmin(Action<string, int, Action> wide)
        {
            wide("+500 linh thạch", 1, () => { S.stones += 500; Save(); RenderLive(); Toast("+500 linh thạch"); });
            wide("Cây trong vườn chín ngay", 1, () =>
            {
                S.EnsurePlots();
                foreach (var pl in S.plots) { var h = GardenData.HerbById(pl.seed); if (h != null) pl.grown = h.needMin; }
                Save(); OpenGarden();
            });
            wide("+5 mỗi loại linh thảo", 1, () => { foreach (var h in GardenData.Herbs) S.AddItem(h.id, 5); Save(); OpenGarden(); });
            wide("Xóa gia viên (về lúc đầu)", 2, () =>
            {
                S.stones = 0; S.formationLevel = 0; S.plotCount = GardenData.StartPlots;
                S.plots.Clear(); S.items.Clear(); S.tuLinhArmed = false; S.EnsurePlots();
                Save(); RenderLive(); CloseCard(); Toast("Đã xóa gia viên");
            });
        }
    }
}
