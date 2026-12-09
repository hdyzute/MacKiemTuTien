using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VanGio
{
    [Serializable] public class DayEntry { public string day; public long ms; }
    [Serializable] public class TaskEntry { public string name; public long ms; }
    [Serializable] public class LogEntry { public long t; public long ms; public string task; public bool manual; }
    [Serializable] public class PlotState { public string seed = ""; public int grown; }
    [Serializable] public class ItemStack { public string id; public int n; }

    [Serializable]
    public class TimerState
    {
        public bool active;
        public long sinceTicks;   // DateTime.UtcNow.Ticks lúc bắt đầu chạy; 0 = đang tạm dừng
        public long accMs;        // thời gian đã tích lũy trước lần chạy hiện tại
        public string task = "";
        public long startTicks;
        public long bestRunMs;    // đoạn ngồi liền dài nhất của buổi (không tính đoạn đang chạy)
    }

    [Serializable]
    public class SaveData
    {
        public string name = "Vô Danh";
        public long createdTicks;
        public long totalMs;
        public int goalMin = 120;
        public int lastLevel;
        public bool pinned;
        public int screenMode = -1;   // -1 chưa chọn, 0 cửa sổ, 1 toàn màn hình
        public List<DayEntry> days = new List<DayEntry>();
        public List<TaskEntry> tasks = new List<TaskEntry>();
        public List<LogEntry> log = new List<LogEntry>();
        public TimerState timer = new TimerState();

        // Gia viên (không ảnh hưởng giờ tu luyện và cảnh giới)
        public long stones;
        public int formationLevel;
        public int plotCount = GardenData.StartPlots;
        public List<PlotState> plots = new List<PlotState>();
        public List<ItemStack> items = new List<ItemStack>();
        public string bonusDay = "";
        public List<string> shieldDays = new List<string>();
        public bool tuLinhArmed;

        public int Count(string id)
        {
            foreach (var e in items) if (e.id == id) return e.n;
            return 0;
        }

        public void AddItem(string id, int n)
        {
            var e = items.Find(x => x.id == id);
            if (e == null) items.Add(e = new ItemStack { id = id });
            e.n = Math.Max(0, e.n + n);
            if (e.n == 0) items.Remove(e);
        }

        public void EnsurePlots()
        {
            plotCount = Mathf.Clamp(plotCount, GardenData.StartPlots, GardenData.MaxPlots);
            while (plots.Count < plotCount) plots.Add(new PlotState());
            foreach (var pl in plots) if (pl.seed == null) pl.seed = "";
        }

        public static string DayKey(DateTime d) => d.ToString("yyyy-MM-dd");

        public long GetDay(DateTime d)
        {
            string k = DayKey(d);
            foreach (var e in days) if (e.day == k) return e.ms;
            return 0;
        }

        public void Record(long ms, string task, DateTime when, bool manual)
        {
            totalMs += ms;
            string k = DayKey(DateTime.Now);
            var day = days.Find(e => e.day == k);
            if (day == null) days.Add(day = new DayEntry { day = k });
            day.ms += ms;

            string tn = string.IsNullOrWhiteSpace(task) ? "Khác" : task.Trim();
            var te = tasks.Find(e => e.name == tn);
            if (te == null) tasks.Add(te = new TaskEntry { name = tn });
            te.ms += ms;

            log.Insert(0, new LogEntry { t = when.Ticks, ms = ms, task = task ?? "", manual = manual });
            if (log.Count > 300) log.RemoveRange(300, log.Count - 300);
        }
    }

    public static class SaveStore
    {
#if UNITY_EDITOR
        // Chạy thử trong Unity dùng file riêng để không đụng dữ liệu thật của bản build.
        const string FileName = "vangio_editor.json";
#else
        const string FileName = "vangio.json";
#endif
        static string PathFile => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(PathFile))
                {
                    var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFile));
                    if (d != null) return d;
                }
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được dữ liệu: " + e.Message); }
            return new SaveData { createdTicks = DateTime.Now.Ticks };
        }

        public static string Where => PathFile;

        /// <summary>Lưu dữ liệu. Trả về null nếu thành công, hoặc lời báo lỗi.</summary>
        public static string Save(SaveData d)
        {
            string json = JsonUtility.ToJson(d);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathFile));
                string tmp = PathFile + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(PathFile)) File.Replace(tmp, PathFile, null);
                else File.Move(tmp, PathFile);
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Không lưu được dữ liệu: " + e.Message);
                try { File.WriteAllText(PathFile, json); return null; }
                catch (Exception e2) { return e2.Message; }
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(PathFile)) File.Delete(PathFile); } catch { }
        }
    }
}
