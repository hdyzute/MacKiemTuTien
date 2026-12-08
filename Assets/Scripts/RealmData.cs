using UnityEngine;

namespace VanGio
{
    public struct Realm
    {
        public string name;
        public Color color;
        public double from;   // số giờ tích lũy để bước vào cảnh giới
        public string note;
    }

    public struct Level
    {
        public int r;         // chỉ số cảnh giới
        public int s;         // tầng: 0 Sơ kỳ .. 3 Đại viên mãn
        public double lo, hi; // khoảng giờ của tầng hiện tại
        public int idx;       // thứ hạng tổng (r * 4 + s)
    }

    /// <summary>Bảng cảnh giới trên con đường 10.000 giờ. Sửa số giờ ở đây.</summary>
    public static class RealmData
    {
        public const double GoalHours = 10000;
        public static readonly string[] Stages = { "Sơ kỳ", "Trung kỳ", "Hậu kỳ", "Đại viên mãn" };

        public static readonly Realm[] Realms =
        {
            R("Luyện Khí",  "#9FD4C4", 0,     "Mới nhập môn"),
            R("Trúc Cơ",    "#7CC6EA", 10,    "Đã có nền móng"),
            R("Kết Đan",    "#EFC766", 50,    "Nắm được cơ bản"),
            R("Nguyên Anh", "#F2996A", 150,   "Làm được việc thật"),
            R("Hóa Thần",   "#E67CB2", 400,   "Thành thạo"),
            R("Luyện Hư",   "#B48CF0", 1000,  "Vững tay nghề"),
            R("Hợp Thể",    "#8FA6FF", 2000,  "Giỏi"),
            R("Đại Thừa",   "#FFE3A0", 3500,  "Rất giỏi"),
            R("Độ Kiếp",    "#DFE8FF", 6000,  "Cận chuyên gia"),
            R("Chân Tiên",  "#FFD54A", GoalHours, "Chuyên gia, 10.000 giờ"),
        };

        public static int Last => Realms.Length - 1;

        static Realm R(string name, string hex, double from, string note)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return new Realm { name = name, color = c, from = from, note = note };
        }

        public static Level LevelOf(double hours)
        {
            if (hours >= GoalHours)
                return new Level { r = Last, s = 0, lo = GoalHours, hi = GoalHours, idx = Last * 4 };
            int r = 0;
            while (hours >= Realms[r + 1].from) r++;
            double a = Realms[r].from, span = (Realms[r + 1].from - a) / 4.0;
            int s = Mathf.Min(3, (int)((hours - a) / span));
            return new Level { r = r, s = s, lo = a + s * span, hi = a + (s + 1) * span, idx = r * 4 + s };
        }

        public static string Label(Level l) =>
            l.r == Last ? Realms[Last].name : $"{Realms[l.r].name} · {Stages[l.s]}";

        public static string NextLabel(Level l) =>
            l.s < 3 ? $"{Realms[l.r].name} · {Stages[l.s + 1]}" : Realms[l.r + 1].name;
    }
}
