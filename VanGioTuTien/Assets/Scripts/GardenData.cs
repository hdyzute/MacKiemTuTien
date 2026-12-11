using UnityEngine;

namespace VanGio
{
    public class Herb
    {
        public string id, name, unit;
        public int kind;       // kiểu vẽ trong Gfx.Plant
        public int realm;      // cảnh giới cần đạt để mở hạt giống
        public int seedCost;   // linh thạch
        public int needMin;    // số phút tu luyện để chín
        public int yield;
        public Color Color => RealmData.Realms[realm].color;
    }

    public class Pill
    {
        public string id, name, desc;
        public (string id, int n)[] recipe;
        public int max;        // 0 = không giới hạn
    }

    /// <summary>Bảng gia viên, pháp trận, lò đan. Sửa số liệu ở đây.</summary>
    public static class GardenData
    {
        public const int StartPlots = 3, MaxPlots = 9;
        public static int PlotCost(int index) => index < 6 ? 200 : 800;

        public static readonly Herb[] Herbs =
        {
            new Herb { id = "ngung_khi", name = "Ngưng Khí Thảo", unit = "cây",  kind = 0, realm = 0, seedCost = 10,  needMin = 60,  yield = 2 },
            new Herb { id = "thanh_tam", name = "Thanh Tâm Liên", unit = "cây",  kind = 1, realm = 1, seedCost = 30,  needMin = 180, yield = 2 },
            new Herb { id = "kim_tuy",   name = "Kim Tủy Chi",    unit = "cây",  kind = 2, realm = 2, seedCost = 60,  needMin = 360, yield = 2 },
            new Herb { id = "hoa_van",   name = "Hỏa Vân Quả",    unit = "quả",  kind = 3, realm = 3, seedCost = 120, needMin = 600, yield = 2 },
            new Herb { id = "mong_dao",  name = "Mộng Đào Hoa",   unit = "bông", kind = 4, realm = 4, seedCost = 200, needMin = 900, yield = 2 },
        };

        public static readonly Pill[] Pills =
        {
            new Pill { id = "ho_mach", name = "Hộ Mạch Đan", max = 3,
                desc = "Tự dùng khi bạn lỡ nghỉ một ngày, giữ chuỗi ngày không bị đứt.",
                recipe = new[] { ("ngung_khi", 3), ("thanh_tam", 1) } },
            new Pill { id = "tu_linh", name = "Tụ Linh Đan",
                desc = "Dùng trước buổi tu luyện: hệ số pháp trận của buổi đó cộng thêm 0,3 (chỉ tăng linh thạch).",
                recipe = new[] { ("kim_tuy", 2), ("thanh_tam", 2) } },
            new Pill { id = "boi_nguyen", name = "Bồi Nguyên Đan",
                desc = "Dùng để nâng Tụ Linh Trận lên Cao cấp, thay cho một nửa số linh thạch.",
                recipe = new[] { ("hoa_van", 2), ("mong_dao", 1), ("kim_tuy", 1) } },
        };

        // Tụ Linh Trận: mốc phút ngồi liền và hệ số theo cấp
        public static readonly int[] RunMin = { 25, 50, 90 };
        public static readonly string[] FormationNames = { "Sơ cấp", "Trung cấp", "Cao cấp" };
        public static readonly int[] FormationCost = { 0, 600, 2000 };
        public static readonly float[][] FormationMult =
        {
            new[] { 1.15f, 1.3f, 1.5f },
            new[] { 1.2f, 1.4f, 1.7f },
            new[] { 1.25f, 1.5f, 2.0f },
        };

        public const int GoalBonus = 30, StreakBonusPerDay = 5, StreakBonusMax = 50;
        public const float TuLinhBonus = .3f;
        public const int DormantDays = 3;

        /// <summary>Số mốc đã đạt (0..3) với đoạn ngồi liền dài ms.</summary>
        public static int Tier(long runMs)
        {
            int t = 0;
            while (t < RunMin.Length && runMs >= RunMin[t] * 60000L) t++;
            return t;
        }

        public static float Mult(int level, int tier) =>
            tier <= 0 ? 1f : FormationMult[Mathf.Clamp(level, 0, 2)][Mathf.Min(tier, 3) - 1];

        public static Herb HerbById(string id)
        {
            foreach (var h in Herbs) if (h.id == id) return h;
            return null;
        }

        public static Pill PillById(string id)
        {
            foreach (var p in Pills) if (p.id == id) return p;
            return null;
        }

        public static string NameOf(string id) => HerbById(id)?.name ?? PillById(id)?.name ?? id;
    }
}
