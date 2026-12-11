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
    public enum TrangThai { Cho, DongPhu, Choi, ChonCongPhap, TamDung, Thang, Thua }
    public enum HanhViQuai { DuoiThang, LaoNhanh, KhienTruoc, BanXa, VungDoc }

    [Serializable]
    public class LoaiQuai
    {
        public string id;
        public string ten;
        [Tooltip("Máu gốc đầu trận")] public float hpGoc = 8;
        [Tooltip("Máu cộng thêm mỗi giây trôi qua")] public float hpTheoGiay = .22f;
        [Tooltip("Tốc độ di chuyển gốc")] public float tocDo = 2.45f;
        [Tooltip("Sát thương chạm mỗi giây")] public float satThuong = 9;
        [Tooltip("Bán kính va chạm và kích thước")] public float banKinh = .42f;
        [Tooltip("Bắt đầu xuất hiện từ giây thứ mấy")] public float tuGiay;
        public HanhViQuai hanhVi = HanhViQuai.DuoiThang;
    }

    [Serializable]
    public class KyLuc
    {
        public int lv = 1;
        public float t;
        public int kills;
        public int thang;
        public int linhThach;
        public int tongLinhThach;
        public int[] dongPhu = new int[7];
    }

    [Serializable]
    public class MucDongPhu
    {
        public string ten;
        public string moTa;
        [Tooltip("Cấp tối đa có thể nâng")] public int capToiDa = 10;
        [Tooltip("Giá Linh thạch nâng lên cấp 1")] public int giaGoc = 40;
        [Tooltip("Giá trị cộng thêm mỗi cấp")] public float giaTriMoiCap;
    }

    /// <summary>
    /// Trận đấu: chủ duy nhất của trạng thái ván chơi. Di chuyển, yêu ma kéo tới, công pháp tự đánh,
    /// nhặt linh khí để lên tầng, chọn công pháp, trụ đủ thời gian để độ kiếp.
    /// Đơn vị thế giới giống bản web: người cao khoảng 1,85, yêu ma bán kính 0,42.
    /// </summary>
    public class TranDau : MonoBehaviour
    {
        public static TranDau I;
        static bool vaoNgay, moDongPhuNgay;  // "Tu luyện lại" vào thẳng trận; "Động phủ" từ màn kết thúc mở thẳng Động phủ
        static readonly Dictionary<string, Sprite> anhYeuMa = new();
        static readonly Dictionary<string, ClipQuai> clipYeuMa = new();
        static bool daNapClip;

        public const int KIEM = 0, LOI = 1, TRAN = 2, HUT = 3, THAN = 4, TH_KIEM = 5, TH_LOI = 6;
        public const int DP_CANCOT = 0, DP_KIEMY = 1, DP_NGOTINH = 2, DP_THANPHAP = 3, DP_TUKHI = 4, DP_HOINGUYEN = 5, DP_NIETBAN = 6;
        public static bool LaTienHoa(int id) => id >= 5;
        public static readonly string[] REALMS = { "Luyện Khí", "Trúc Cơ", "Kết Đan", "Nguyên Anh", "Hóa Thần", "Luyện Hư", "Hợp Thể", "Đại Thừa", "Độ Kiếp", "Chân Tiên" };
        public static readonly (string n, string d)[] SK =
        {
            ("Phi kiếm", "Thêm kiếm, bắn nhanh hơn, xuyên qua nhiều quái"),
            ("Ngũ Lôi Chính Pháp", "Gọi sét đánh xuống bầy quái, nổ diện rộng"),
            ("Kiếm trận", "Vòng kiếm xoay quanh thân, chém quái lại gần"),
            ("Tụ Linh Quyết", "Hút linh khí từ xa hơn, hồi khí huyết nhanh hơn"),
            ("Thân pháp", "Di chuyển nhanh hơn"),
            ("Vạn Kiếm Quy Tông", "Mưa kiếm từ trời cắm xuống bầy yêu ma trong tầm nhìn"),
            ("Cửu Thiên Lôi Ngục", "Sét nảy dây chuyền sang 5 yêu ma gần nhau"),
        };

        [Header("Mục tiêu và áp lực")]
        [Tooltip("Trụ được bấy nhiêu giây thì độ kiếp thành công")] public float thoiGianDoKiep = 300;
        [Tooltip("Khí huyết tối đa của người chơi")] public float khiHuyetToiDa = 100;
        [Tooltip("Tốc độ di chuyển gốc của người chơi")] public float tocDo = 5;
        [Tooltip("Hệ số độ khó: nhân số yêu ma và tốc độ kéo tới")] public float doKho = 1;

        [Header("Bảng loại yêu ma")]
        [Tooltip("Danh sách 5 loại yêu ma thường và thông số xuất hiện theo thời gian")]
        public LoaiQuai[] bangQuai =
        {
            new LoaiQuai { id = "mucyeu", ten = "Mực yêu", hpGoc = 8, hpTheoGiay = .22f, tocDo = 2.45f, satThuong = 9, banKinh = .42f, tuGiay = 0, hanhVi = HanhViQuai.DuoiThang },
            new LoaiQuai { id = "holy", ten = "Hồ ly yêu", hpGoc = 10, hpTheoGiay = .24f, tocDo = 2.6f, satThuong = 12, banKinh = .44f, tuGiay = 30, hanhVi = HanhViQuai.LaoNhanh },
            new LoaiQuai { id = "cuongthi", ten = "Cương thi", hpGoc = 32, hpTheoGiay = .88f, tocDo = 1.45f, satThuong = 14, banKinh = .48f, tuGiay = 60, hanhVi = HanhViQuai.KhienTruoc },
            new LoaiQuai { id = "uhon", ten = "U hồn", hpGoc = 12, hpTheoGiay = .25f, tocDo = 2.2f, satThuong = 8, banKinh = .42f, tuGiay = 90, hanhVi = HanhViQuai.BanXa },
            new LoaiQuai { id = "docoa", ten = "Độc oa", hpGoc = 16, hpTheoGiay = .30f, tocDo = 1.9f, satThuong = 10, banKinh = .46f, tuGiay = 120, hanhVi = HanhViQuai.VungDoc },
        };

        [Header("Hành vi yêu ma")]
        [Tooltip("Hồ ly: khoảng cách bắt đầu dừng lại lấy đà lao")] public float holyTamLao = 5f;
        [Tooltip("Hồ ly: thời gian đứng rung báo trước khi lao (giây)")] public float holyThoiGianBao = .6f;
        [Tooltip("Hồ ly: hệ số nhân tốc độ khi lao")] public float holyHeSoLao = 3f;
        [Tooltip("Hồ ly: thời gian lao thẳng (giây)")] public float holyThoiGianLao = .5f;
        [Tooltip("Hồ ly: thời gian nghỉ sau mỗi cú lao (giây)")] public float holyThoiGianNghi = 2f;

        [Tooltip("Cương thi: tỉ lệ giảm sát thương phi kiếm từ phía trước (0,5 = giảm 50%)")] public float cuongThiGiamKhien = .5f;

        [Tooltip("U hồn: khoảng cách tối thiểu muốn giữ với người chơi")] public float uhonTamMin = 6f;
        [Tooltip("U hồn: khoảng cách tối đa muốn giữ với người chơi")] public float uhonTamMax = 7f;
        [Tooltip("U hồn: chu kỳ bắn quỷ hỏa (giây)")] public float uhonChuKyBan = 2.5f;
        [Tooltip("U hồn: tốc độ bay của quả quỷ hỏa")] public float uhonTocDoDan = 4f;
        [Tooltip("U hồn: thời gian tồn tại của quả quỷ hỏa (giây)")] public float uhonTuoiThoDan = 4f;
        [Tooltip("U hồn: sát thương khi trúng quả quỷ hỏa")] public float uhonSatThuongDan = 12f;

        [Tooltip("Độc oa: bán kính vũng độc để lại khi chết")] public float docOaBanKinh = 1.4f;
        [Tooltip("Độc oa: thời gian tồn tại của vũng độc (giây)")] public float docOaThoiGian = 3f;
        [Tooltip("Độc oa: sát thương mỗi giây khi đứng trong vũng độc")] public float docOaDps = 14f;

        [Header("Yêu ma tinh anh - Ma tướng")]
        [Tooltip("Giây bắt đầu xuất hiện Ma tướng đầu tiên")] public float maTuongBatDau = 75f;
        [Tooltip("Chu kỳ xuất hiện Ma tướng tiếp theo (giây)")] public float maTuongChuKy = 60f;
        [Tooltip("Máu Ma tướng gấp bao nhiêu lần Mực yêu cùng thời điểm")] public float maTuongHeSoMau = 15f;
        [Tooltip("Kích thước Ma tướng gấp bao nhiêu lần Mực yêu")] public float maTuongHeSoCo = 2f;
        [Tooltip("Tốc độ di chuyển gốc của Ma tướng")] public float maTuongTocDo = 1.75f;
        [Tooltip("Sát thương chạm mỗi giây của Ma tướng")] public float maTuongSatThuong = 24f;
        [Tooltip("Bán kính nhặt bảo rương Ma tướng")] public float banKinhNhatRuong = 1.1f;

        [Header("Cửu Cửu Lôi Kiếp")]
        [Tooltip("Tổng số đạo lôi phải vượt qua để độ kiếp")] public int soDaoLoi = 9;
        [Tooltip("Khoảng cách giữa các đạo lôi (giây)")] public float loiKiepGianCach = 5f;
        [Tooltip("Thời gian vòng cảnh báo hiện trước khi sét đánh xuống (giây)")] public float loiKiepThoiGianCanhBao = 1.2f;
        [Tooltip("Bán kính mỗi vòng sét Lôi Kiếp")] public float loiKiepBanKinh = 1.9f;
        [Tooltip("Sát thương người chơi nhận khi trúng một tia Lôi Kiếp")] public float loiKiepSatThuong = 32f;
        [Tooltip("Số vòng cảnh báo ở đạo lôi đầu tiên")] public int loiKiepVongGoc = 5;
        [Tooltip("Số vòng cảnh báo tăng thêm sau mỗi đạo lôi")] public int loiKiepVongTang = 3;
        [Tooltip("Tỉ lệ tốc độ sinh yêu ma trong Lôi Kiếp so với bình thường")] public float loiKiepTiLeSinh = .35f;
        [Tooltip("Số yêu ma tối đa trên sân trong Lôi Kiếp")] public int loiKiepToiDaQuai = 120;
        [Tooltip("Sát thương sét Lôi Kiếp gây lên yêu ma")] public float loiKiepSatThuongQuai = 48f;
        [Tooltip("Bật để test nhanh: Lôi Kiếp bắt đầu sau 10 giây")] public bool batDauLoiKiepNgay;

        [Header("Công pháp tiến hóa")]
        [Tooltip("Vạn Kiếm Quy Tông: chu kỳ gọi mưa kiếm (giây)")] public float vanKiemChuKy = 1.2f;
        [Tooltip("Vạn Kiếm Quy Tông: số kiếm rơi tối thiểu mỗi đợt")] public int vanKiemSoMin = 8;
        [Tooltip("Vạn Kiếm Quy Tông: số kiếm rơi tối đa mỗi đợt")] public int vanKiemSoMax = 12;
        [Tooltip("Vạn Kiếm Quy Tông: sát thương mỗi thanh kiếm cắm xuống")] public float vanKiemSatThuong = 30f;
        [Tooltip("Vạn Kiếm Quy Tông: bán kính sát thương khi kiếm cắm xuống đất")] public float vanKiemBanKinh = 1.2f;
        [Tooltip("Vạn Kiếm Quy Tông: tốc độ kiếm lao từ trên trời xuống")] public float vanKiemTocDoRoi = 30f;
        [Tooltip("Cửu Thiên Lôi Ngục: số lần sét nảy sang yêu ma gần nhau")] public int loiNgucSoLanNay = 5;
        [Tooltip("Cửu Thiên Lôi Ngục: tỉ lệ giảm sát thương mỗi lần nảy (0,15 = giảm 15%)")] public float loiNgucGiamSatThuong = .15f;
        [Tooltip("Cửu Thiên Lôi Ngục: tầm tìm yêu ma kế tiếp để sét nảy sang")] public float loiNgucTamNay = 6f;
        [Tooltip("Tỉ lệ hồi khí huyết khi lên tầng mà mọi công pháp đã tối đa (0,3 = hồi 30%)")] public float hoiMauKhiMax = .3f;

        [Header("Động phủ")]
        [Tooltip("Danh sách 7 mục tu luyện vĩnh viễn trong Động phủ")]
        public MucDongPhu[] bangDongPhu =
        {
            new MucDongPhu { ten = "Căn cốt", moTa = "+8% khí huyết tối đa", capToiDa = 10, giaGoc = 40, giaTriMoiCap = .08f },
            new MucDongPhu { ten = "Kiếm ý", moTa = "+5% sát thương mọi công pháp", capToiDa = 10, giaGoc = 60, giaTriMoiCap = .05f },
            new MucDongPhu { ten = "Ngộ tính", moTa = "+6% linh khí nhận được", capToiDa = 10, giaGoc = 50, giaTriMoiCap = .06f },
            new MucDongPhu { ten = "Thân pháp gốc", moTa = "+3% tốc độ di chuyển", capToiDa = 5, giaGoc = 60, giaTriMoiCap = .03f },
            new MucDongPhu { ten = "Tụ khí", moTa = "+10% bán kính hút linh khí", capToiDa = 5, giaGoc = 40, giaTriMoiCap = .10f },
            new MucDongPhu { ten = "Hồi nguyên", moTa = "+0,15 khí huyết hồi mỗi giây", capToiDa = 5, giaGoc = 60, giaTriMoiCap = .15f },
            new MucDongPhu { ten = "Niết bàn", moTa = "Mỗi trận hồi sinh 1 lần với 50% khí huyết", capToiDa = 1, giaGoc = 500, giaTriMoiCap = .50f },
        };
        [Tooltip("Niết bàn: thời gian bất tử sau khi hồi sinh (giây)")] public float nietBanBatTu = 2f;
        [Tooltip("Niết bàn: bán kính đẩy lùi và gây sát thương khi hồi sinh")] public float nietBanBanKinh = 5f;
        [Tooltip("Niết bàn: sát thương gây lên yêu ma khi hồi sinh")] public float nietBanSatThuong = 200f;
        [Tooltip("Niết bàn: lực đẩy lùi yêu ma khi hồi sinh")] public float nietBanDayLui = 4.5f;

        [Header("Linh thạch thưởng sau trận")]
        [Tooltip("Số yêu ma cần diệt để nhận 1 Linh thạch")] public int ltQuaiMoiVien = 20;
        [Tooltip("Linh thạch thưởng cho mỗi tầng tu vi (Lv)")] public int ltMoiTang = 3;
        [Tooltip("Linh thạch thưởng cho mỗi đại cảnh giới đã qua")] public int ltMoiCanhGioi = 15;
        [Tooltip("Linh thạch thưởng cho mỗi đạo lôi đã qua")] public int ltMoiDaoLoi = 10;
        [Tooltip("Linh thạch thưởng thêm khi độ kiếp thành công")] public int ltThuongDoKiep = 100;

        [Header("Hoạt ảnh yêu ma")]
        [Tooltip("Hệ số tốc độ chạy chuỗi khung hoạt ảnh yêu ma")] public float tocDoHoatAnh = 1f;
        [Tooltip("Ma tướng: chu kỳ diễn hoạt ảnh chém khi áp sát (giây)")] public float maTuongChuKyChem = 3f;
        [Tooltip("Ma tướng: khoảng cách bắt đầu diễn hoạt ảnh chém")] public float maTuongTamChem = 2.5f;

        [Header("Cảm giác")]
        [Tooltip("Độ mạnh rung màn hình")] public float lucRung = .35f;
        [Tooltip("Cỡ chữ số sát thương bật lên")] public float coChuSo = 4.2f;

        public TrangThai State { get; private set; } = TrangThai.Cho;
        public event Action<TrangThai> StateChanged;

        // ---- số liệu ván chơi (đọc được từ giao diện và khi chỉnh thử) ----
        [NonSerialized] public float T, Hp, Max, Xp, Need = 6;
        [NonSerialized] public int Lv = 1, Kills;
        [NonSerialized] public bool tuDong;
        public bool DangLoiKiep { get; private set; }
        public int DaoLoiHienTai { get; private set; }
        public int DaoLoiDaQua { get; private set; }
        public float MocLoiKiep => batDauLoiKiepNgay ? 10f : thoiGianDoKiep;
        public bool DaVanKiem { get; private set; }
        public bool DaLoiNguc { get; private set; }
        public int LtTran { get; private set; }
        public int LtDietYeu { get; private set; }
        public int LtTuVi { get; private set; }
        public int LtCanhGioi { get; private set; }
        public int LtLoiKiep { get; private set; }
        public int LtDoKiep { get; private set; }
        public readonly int[] sk = new int[5];
        public KyLuc kyLuc = new();
        public string RealmName => REALMS[Mathf.Min(9, (Lv - 1) / 5)] + " tầng " + ((Lv - 1) % 5 + 1);
        public Vector2 Pos => p;
        public int SoQuai => en.Count;

        // ---- hoạt ảnh yêu ma ----
        [Serializable] class DuLieuClip { public string ten; public int n; public float fps, px, py, cao; public int ra = -1; }
        [Serializable] class BangClip { public DuLieuClip[] clips; }
        class ClipQuai { public string ten; public Sprite[] khung; public float fps; public int ra; }

        // ---- mô phỏng ----
        class Quai
        {
            public Vector2 p, huongLao;
            public LoaiQuai loai;
            public float r, hp, maxHp, spd, dps, hit, tc, ph, face = 1, dem;
            public int pha; // Hồ ly: 0=đuổi, 1=rung báo, 2=lao, 3=nghỉ
            public bool big, dungAnh;
            public ClipQuai clipLap, clipDanh, clip;
            public float tClip, lechPha, cdChem;
            public bool dangDanh, daBanTrongClip;
            public GameObject go;
            public SpriteRenderer body, eyeL, eyeR, horn, haoQuang, thanhNen, thanhMau;
        }
        class Kiem { public Vector2 p, v; public float life, dmg, wait; public int pierce; public readonly HashSet<Quai> hit = new(); public GameObject go; public TrailRenderer tr; }
        class DanQuai { public Vector2 p, v; public float t, dmg; public SpriteRenderer sr, loi; }
        class VungDoc { public Vector2 p; public float r, t, dur, dps; public SpriteRenderer sr, vien; }
        class Ruong { public Vector2 p; public float t; public SpriteRenderer sr, glow; }
        class CanhBaoLoi { public Vector2 p; public float r, t, dur; public int dao; public bool amThanh; public SpriteRenderer nen; public LineRenderer vien, loi; }
        class MuaKiem { public Vector2 p, mucTieu, huong; public float dmg, r, tre, luu; public bool daCam; public GameObject go; public SpriteRenderer sr; public TrailRenderer tr; }
        class TiaNay { public float t; public LineRenderer nen, loi; }
        class Linh { public Vector2 p; public float v, t; public SpriteRenderer sr; }
        class Set { public Vector2 p; public float t; public LineRenderer a, b, ring; }
        class Song { public Vector2 p; public float t; public LineRenderer a, b; }
        class So { public Vector2 p; public float t; public TextMeshPro tm; }
        class Vet { public SpriteRenderer sr; public float t, s; }

        readonly List<Quai> en = new(); readonly List<Kiem> shots = new(); readonly List<Linh> orbs = new();
        readonly List<DanQuai> danQuai = new(); readonly List<VungDoc> vungDoc = new(); readonly List<Ruong> ruongs = new();
        readonly List<CanhBaoLoi> canhBaoLoi = new(); readonly List<MuaKiem> muaKiem = new(); readonly List<TiaNay> tiaNay = new();
        readonly List<Set> bolts = new(); readonly List<Song> shock = new(); readonly List<So> nums = new(); readonly List<Vet> decals = new();
        ObjectPool<Quai> poolQ; ObjectPool<Kiem> poolK; ObjectPool<Linh> poolL; ObjectPool<DanQuai> poolDan; ObjectPool<VungDoc> poolDoc; ObjectPool<Ruong> poolRuong;
        ObjectPool<CanhBaoLoi> poolCanhBao; ObjectPool<MuaKiem> poolMuaKiem; ObjectPool<TiaNay> poolTiaNay;
        ObjectPool<Set> poolS; ObjectPool<Song> poolSo; ObjectPool<So> poolN; ObjectPool<Vet> poolV;

        Vector2 p; bool moving, daNietBan; float acc, cdKiem, cdLoi = 1, dmgAcc, henMaTuong, demDaoLoi, choKetLoiKiep, batTuConLai;
        NhanVat rig; UnityEngine.Rendering.SortingGroup rigOrder; Transform player, shadow; SpriteRenderer grain; LineRenderer tranRing; readonly List<SpriteRenderer> tranSwords = new();
        readonly List<SpriteRenderer> tufts = new(); ParticleSystem ps;
        Material lineMat; TMP_FontAsset numFont; CinemachineImpulseSource impulse; GiaoDien ui; AmThanh am;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DatLaiBienTinh() { anhYeuMa.Clear(); clipYeuMa.Clear(); daNapClip = false; I = null; vaoNgay = false; moDongPhuNgay = false; }

        static Sprite TaiAnhYeuMa(string id, Vector2? pivot = null)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (anhYeuMa.TryGetValue(id, out var s))
            {
                if (s != null) return s;
                anhYeuMa.Remove(id);
            }
            var tex = Resources.Load<Texture2D>("YeuMa/" + id);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot ?? new Vector2(.5f, .15f), tex.height, 0, SpriteMeshType.FullRect);
            s.name = id;
            return anhYeuMa[id] = s;
        }

        static void NapClipYeuMa()
        {
            if (daNapClip) return;
            daNapClip = true;
            var ta = Resources.Load<TextAsset>("YeuMa/hoat_anh_yeuma");
            if (ta == null || string.IsNullOrEmpty(ta.text)) return;
            var bang = JsonUtility.FromJson<BangClip>(ta.text);
            if (bang?.clips == null) return;
            for (int i = 0; i < bang.clips.Length; i++)
            {
                var c = bang.clips[i];
                if (c == null || string.IsNullOrEmpty(c.ten) || c.n <= 0 || c.fps <= 0 || c.cao <= 0) continue;
                var sprs = new Sprite[c.n];
                bool du = true;
                var pivot = new Vector2(c.px, c.py);
                for (int k = 0; k < c.n; k++)
                {
                    var tex = Resources.Load<Texture2D>("YeuMa/" + c.ten + "_" + k.ToString("00"));
                    if (tex == null) { du = false; break; }
                    var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, c.cao, 0, SpriteMeshType.FullRect);
                    sp.name = c.ten + "_" + k.ToString("00");
                    sprs[k] = sp;
                }
                if (du) clipYeuMa[c.ten] = new ClipQuai { ten = c.ten, khung = sprs, fps = c.fps, ra = c.ra };
            }
        }

        static ClipQuai LayClip(string ten)
        {
            if (string.IsNullOrEmpty(ten)) return null;
            NapClipYeuMa();
            if (clipYeuMa.TryGetValue(ten, out var c))
            {
                if (c != null && c.khung != null && c.khung.Length > 0 && c.khung[0] != null) return c;
                clipYeuMa.Clear(); daNapClip = false;
                NapClipYeuMa();
                if (clipYeuMa.TryGetValue(ten, out c) && c != null && c.khung != null && c.khung.Length > 0 && c.khung[0] != null) return c;
            }
            return null;
        }

        static string ClipLapCua(string id) => id switch
        {
            "mucyeu" => "mucyeu_bay",
            "cuongthi" => "cuongthi_nhay",
            "docoa" => "docoa_nhay",
            "uhon" => "uhon_bay",
            "holy" => "holy_chay",
            "matuong" => "matuong_di",
            _ => null
        };

        static string ClipDanhCua(string id) => id switch
        {
            "holy" => "holy_vo",
            "uhon" => "uhon_ban",
            "matuong" => "matuong_chem",
            _ => null
        };

        // ======================================================================
        void Awake()
        {
            I = this; Time.timeScale = 1;
            NapClipYeuMa();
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
            if (vaoNgay) { vaoNgay = false; StartRun(); }
            else if (moDongPhuNgay) { moDongPhuNgay = false; SetState(TrangThai.DongPhu); }
            else SetState(TrangThai.Cho);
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
        public void StartRun() { if (State == TrangThai.Cho) { ResetRun(); am.Phat(am.bam); SetState(TrangThai.Choi); } }
        public void MoDongPhu() { if (State == TrangThai.Cho) { am.Phat(am.bam); SetState(TrangThai.DongPhu); } }
        public void DongDongPhu() { if (State == TrangThai.DongPhu) { am.Phat(am.bam); SetState(TrangThai.Cho); } }
        public void TamDung(bool on)
        {
            if (on && State == TrangThai.Choi) SetState(TrangThai.TamDung);
            else if (!on && State == TrangThai.TamDung) SetState(TrangThai.Choi);
        }
        /// Tải lại cảnh để ván mới sạch hẳn; vào thẳng trận, không qua màn chính.
        public void TuLuyenLai() { vaoNgay = true; moDongPhuNgay = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void VeManChinh() { vaoNgay = false; moDongPhuNgay = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void VeDongPhu() { vaoNgay = false; moDongPhuNgay = true; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void Win() { if (State == TrangThai.Choi) EndRun(true); }
        public void Lose() { if (State == TrangThai.Choi) { Hp = 0; EndRun(false); } }

        public int CapDongPhu(int idx)
        {
            ChuanHoaDongPhu(kyLuc);
            return idx >= 0 && idx < kyLuc.dongPhu.Length ? kyLuc.dongPhu[idx] : 0;
        }
        public float GiaTriDongPhu(int idx)
        {
            if (bangDongPhu == null || idx < 0 || idx >= bangDongPhu.Length) return 0f;
            return CapDongPhu(idx) * bangDongPhu[idx].giaTriMoiCap;
        }
        public int GiaNangDongPhu(int idx)
        {
            if (bangDongPhu == null || idx < 0 || idx >= bangDongPhu.Length) return 0;
            var m = bangDongPhu[idx];
            int cap = CapDongPhu(idx);
            return Mathf.RoundToInt(m.giaGoc * Mathf.Pow(cap + 1, 1.5f));
        }
        public bool NangCapDongPhu(int idx)
        {
            if (bangDongPhu == null || idx < 0 || idx >= bangDongPhu.Length) return false;
            ChuanHoaDongPhu(kyLuc);
            var m = bangDongPhu[idx];
            int cap = kyLuc.dongPhu[idx];
            if (cap >= m.capToiDa) return false;
            int gia = GiaNangDongPhu(idx);
            if (kyLuc.linhThach < gia) return false;
            kyLuc.linhThach -= gia;
            kyLuc.dongPhu[idx] = cap + 1;
            LuuKyLuc();
            am.Phat(am.bam);
            if (ui != null) ui.CapNhatKyLuc();
            return true;
        }

        void ResetRun()
        {
            T = 0; Kills = 0; Lv = 1; Xp = 0; Need = 6;
            Max = Hp = khiHuyetToiDa * (1f + GiaTriDongPhu(DP_CANCOT));
            p = Vector2.zero; acc = 0; cdKiem = 0; cdLoi = 1; henMaTuong = maTuongBatDau;
            DangLoiKiep = false; DaoLoiHienTai = 0; DaoLoiDaQua = 0; demDaoLoi = 0; choKetLoiKiep = 0;
            daNietBan = false; batTuConLai = 0;
            DaVanKiem = false; DaLoiNguc = false;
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

            int canhGioi = Mathf.Max(0, (Lv - 1) / 5);
            LtDietYeu = ltQuaiMoiVien > 0 ? Kills / ltQuaiMoiVien : 0;
            LtTuVi = Lv * ltMoiTang;
            LtCanhGioi = canhGioi * ltMoiCanhGioi;
            LtLoiKiep = DaoLoiDaQua * ltMoiDaoLoi;
            LtDoKiep = won ? ltThuongDoKiep : 0;
            LtTran = LtDietYeu + LtTuVi + LtCanhGioi + LtLoiKiep + LtDoKiep;
            kyLuc.linhThach += LtTran;
            kyLuc.tongLinhThach += LtTran;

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
                if (State == TrangThai.Cho)
                {
                    if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) StartRun();
                    else if (kb.dKey.wasPressedThisFrame) MoDongPhu();
                }
                else if (State == TrangThai.DongPhu)
                {
                    if (kb.escapeKey.wasPressedThisFrame) DongDongPhu();
                }
                else if (kb.escapeKey.wasPressedThisFrame) TamDung(State == TrangThai.Choi);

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
            if (batTuConLai > 0) batTuConLai = Mathf.Max(0, batTuConLai - dt);
            // di chuyển
            Vector2 m = Vector2.zero; var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) m.x--; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) m.x++;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) m.y++; if (kb.sKey.isPressed || kb.downArrowKey.isPressed) m.y--;
            }
            if (tuDong && m == Vector2.zero) m = AutoDir();
            moving = m.sqrMagnitude > 0; if (moving) { m.Normalize(); if (Mathf.Abs(m.x) > .2f) rig.face = m.x > 0 ? 1 : -1; }
            p += m * (tocDo * (1 + .12f * sk[THAN] + GiaTriDongPhu(DP_THANPHAP)) * dt);

            // yêu ma kéo tới & Ma tướng định kỳ (trong Lôi Kiếp vẫn sinh chậm hơn và không sinh Ma tướng)
            if (!DangLoiKiep)
            {
                float want = Mathf.Min(380, (30 + T * 3.4f) * doKho); acc += dt * (6 + T * .35f) * doKho;
                while (acc > 1 && en.Count < want) { acc--; Spawn(); }
                if (acc > 3) acc = 3;
                if (T >= henMaTuong) { henMaTuong += maTuongChuKy; SpawnMaTuong(); }
            }
            else
            {
                float want = Mathf.Min(loiKiepToiDaQuai, (30 + T * 3.4f) * doKho); acc += dt * (6 + T * .35f) * doKho * loiKiepTiLeSinh;
                while (acc > 1 && en.Count < want) { acc--; Spawn(); }
                if (acc > 3) acc = 3;
            }

            foreach (var e in en)
            {
                CapNhatQuai(e, dt);
                e.hit -= dt; e.tc -= dt;
                float l = (p - e.p).magnitude;
                if (l < e.r + .4f && batTuConLai <= 0) { float hurt = e.dps * dt; Hp -= hurt; dmgAcc += hurt; }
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

            // Quỷ hỏa của U hồn
            for (int i = danQuai.Count - 1; i >= 0; i--)
            {
                var dq = danQuai[i]; dq.p += dq.v * dt; dq.t += dt;
                bool trung = (dq.p - (p + new Vector2(0, .5f))).magnitude < .55f;
                if (trung)
                {
                    if (batTuConLai <= 0) { Hp -= dq.dmg; dmgAcc += dq.dmg; }
                    Burst(dq.p, 6, Palette.TimSang, 2.5f);
                }
                if (trung || dq.t >= uhonTuoiThoDan) { danQuai.RemoveAt(i); poolDan.Release(dq); }
            }

            // Vũng độc của Độc oa
            for (int i = vungDoc.Count - 1; i >= 0; i--)
            {
                var vd = vungDoc[i]; vd.t += dt;
                if ((p - vd.p).magnitude < vd.r && batTuConLai <= 0) { float hurt = vd.dps * dt; Hp -= hurt; dmgAcc += hurt; }
                if (vd.t >= vd.dur) { vungDoc.RemoveAt(i); poolDoc.Release(vd); }
            }

            if (dmgAcc > 12) { dmgAcc = 0; if (rig.Act == null) rig.Play("hurt", .45f); am.Phat(am.bi, .8f, .25f); ui.Flash(Palette.Son, .18f); Rung(.4f); }

            // Phi kiếm hoặc Vạn Kiếm Quy Tông (mưa kiếm tiến hóa)
            cdKiem -= dt;
            if (DaVanKiem)
            {
                if (cdKiem <= 0 && en.Count > 0)
                {
                    var cam = Camera.main;
                    Vector2 tam = cam ? (Vector2)cam.transform.position : p;
                    float hh = cam ? cam.orthographicSize + .8f : 7f;
                    float hw = cam ? hh * cam.aspect + .8f : 12f;
                    var trongTam = en.FindAll(e => e.hp > 0 && Mathf.Abs(e.p.x - tam.x) <= hw && Mathf.Abs(e.p.y - tam.y) <= hh);
                    if (trongTam.Count > 0)
                    {
                        cdKiem = vanKiemChuKy;
                        int so = Random.Range(Mathf.Min(vanKiemSoMin, vanKiemSoMax), Mathf.Max(vanKiemSoMin, vanKiemSoMax) + 1);
                        for (int i = 0; i < so; i++)
                        {
                            var q = trongTam[Random.Range(0, trongTam.Count)];
                            var mk = poolMuaKiem.Get();
                            mk.mucTieu = q.p + Random.insideUnitCircle * .35f;
                            mk.p = mk.mucTieu + new Vector2(Random.Range(-1.1f, 1.1f), 11f + Random.Range(0f, 3f));
                            mk.huong = (mk.mucTieu - mk.p).normalized;
                            mk.dmg = vanKiemSatThuong; mk.r = vanKiemBanKinh;
                            mk.tre = i * .035f; mk.daCam = false; mk.luu = 0;
                            mk.go.transform.position = mk.p; mk.tr.Clear();
                            mk.go.SetActive(mk.tre <= 0);
                            muaKiem.Add(mk);
                        }
                        rig.Play("cast", .42f); am.Phat(am.chem, .65f, .1f);
                    }
                }
            }
            else if (cdKiem <= 0 && en.Count > 0)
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
            for (int i = muaKiem.Count - 1; i >= 0; i--)
            {
                var mk = muaKiem[i];
                if (mk.tre > 0) { mk.tre -= dt; if (mk.tre > 0) continue; mk.go.transform.position = mk.p; mk.tr.Clear(); mk.go.SetActive(true); }
                if (!mk.daCam)
                {
                    Vector2 d = mk.mucTieu - mk.p; float buoc = vanKiemTocDoRoi * dt;
                    if (d.magnitude <= buoc)
                    {
                        mk.p = mk.mucTieu; mk.daCam = true; mk.luu = .22f;
                        foreach (var e in en) if (e.hp > 0 && (e.p - mk.mucTieu).magnitude < mk.r + e.r) Hurt(e, mk.dmg);
                        Burst(mk.mucTieu, 5, Palette.Vang, 2.8f);
                        am.Phat(am.chem, .22f, .05f);
                    }
                    else mk.p += mk.huong * buoc;
                }
                else
                {
                    mk.luu -= dt;
                    if (mk.luu <= 0) { muaKiem.RemoveAt(i); poolMuaKiem.Release(mk); }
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
                    if (Mathf.Abs(e.p.x - s.p.x) < e.r + .3f && Mathf.Abs(e.p.y - s.p.y) < e.r + .3f)
                    {
                        s.hit.Add(e);
                        float dmg = s.dmg;
                        // Cương thi dùng khiên đồng chặn sát thương phi kiếm từ phía trước mặt nó
                        if (e.loai != null && e.loai.hanhVi == HanhViQuai.KhienTruoc && (s.p.x - e.p.x) * e.face > 0)
                            dmg *= Mathf.Clamp01(1f - cuongThiGiamKhien);
                        Hurt(e, dmg);
                        if (--s.pierce < 0) { s.life = 0; break; }
                    }
                }
                if (s.life <= 0) { shots.RemoveAt(i); poolK.Release(s); }
            }

            // Ngũ Lôi hoặc Cửu Thiên Lôi Ngục (sét nảy dây chuyền)
            if (sk[LOI] > 0)
            {
                cdLoi -= dt;
                if (cdLoi <= 0)
                {
                    cdLoi = Mathf.Max(.9f, 2.6f - .35f * sk[LOI]);
                    var near = en.FindAll(e => e.hp > 0 && (e.p - p).sqrMagnitude < 100);
                    float dmgLoi = 16 + 7 * sk[LOI];
                    for (int i = 0; i < sk[LOI] && near.Count > 0; i++)
                    {
                        int k = Random.Range(0, near.Count);
                        var mucTieu = near[k]; near.RemoveAt(k);
                        Bolt(mucTieu.p, 1.5f + .25f * sk[LOI], dmgLoi, i == 0 || !DaLoiNguc);
                        if (DaLoiNguc) NaySetDayChuyen(mucTieu, dmgLoi);
                    }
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
            float mag = (3.2f + 1.2f * sk[HUT]) * (1f + GiaTriDongPhu(DP_TUKHI));
            float heSoXp = 1f + GiaTriDongPhu(DP_NGOTINH);
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i]; o.t += dt; Vector2 d = p - o.p; float l = d.magnitude;
                if (o.t > 18) o.v = 0;
                else
                {
                    if (l < mag && l > .001f) o.p += d / l * (11 * dt);
                    if (l < .5f) { Xp += o.v * heSoXp; o.v = 0; Burst(o.p, 6, Palette.Ngoc, 2); am.Phat(am.linhKhi, .35f, .04f); }
                }
                if (o.v <= 0) { orbs.RemoveAt(i); poolL.Release(o); }
            }
            while (orbs.Count > 500) { poolL.Release(orbs[0]); orbs.RemoveAt(0); }

            // Nhặt bảo rương Ma tướng (mở chọn công pháp miễn phí, không tăng tầng)
            for (int i = ruongs.Count - 1; i >= 0; i--)
            {
                var r = ruongs[i]; r.t += dt;
                if ((p - r.p).magnitude < banKinhNhatRuong)
                {
                    ruongs.RemoveAt(i); poolRuong.Release(r);
                    am.Phat(am.dotPha, .85f, 0, 0); ui.Flash(Palette.Vang, .4f); Burst(p + Vector2.up * .6f, 18, Palette.Vang, 4);
                    if (DangLoiKiep || !MoChonCongPhap("Bảo rương Ma tướng")) HoiMauKhiMax();
                    break;
                }
            }

            // Giai đoạn Cửu Cửu Lôi Kiếp
            if (!DangLoiKiep && T >= MocLoiKiep) BatDauLoiKiep();
            if (DangLoiKiep) CapNhatLoiKiep(dt);

            for (int i = en.Count - 1; i >= 0; i--) if (en[i].hp <= 0) { poolQ.Release(en[i]); en.RemoveAt(i); }
            Hp = Mathf.Min(Max, Hp + (.8f + .6f * sk[HUT] + GiaTriDongPhu(DP_HOINGUYEN)) * dt);
            if (State == TrangThai.Choi && Xp >= Need) LevelUp();
            if (Hp <= 0)
            {
                if (!daNietBan && CapDongPhu(DP_NIETBAN) > 0)
                {
                    daNietBan = true;
                    float tiLe = bangDongPhu != null && DP_NIETBAN < bangDongPhu.Length ? bangDongPhu[DP_NIETBAN].giaTriMoiCap : .5f;
                    Hp = Max * Mathf.Clamp01(tiLe);
                    batTuConLai = nietBanBatTu;
                    Shock(p, 2.2f);
                    foreach (var e in en)
                    {
                        Vector2 v = e.p - p; float dist = v.magnitude;
                        if (dist < nietBanBanKinh)
                        {
                            Vector2 dir = dist > .01f ? v / dist : Vector2.right;
                            e.p += dir * nietBanDayLui;
                            Hurt(e, nietBanSatThuong);
                        }
                    }
                    ui.Toast("Niết bàn trùng sinh!"); ui.Flash(Palette.Vang, .65f); am.Phat(am.dotPha, 1, 0, 0); Rung(1.2f);
                    for (int i = 0; i < 3; i++) Burst(p + Vector2.up, 16, i == 0 ? Palette.Vang : Palette.Son, 5.5f);
                }
                else { Hp = 0; EndRun(false); }
            }
            else if (State == TrangThai.Choi && DangLoiKiep && DaoLoiHienTai >= soDaoLoi && canhBaoLoi.Count == 0 && choKetLoiKiep >= .8f)
            {
                // Qua hết đạo thứ 9 mà còn sống: hiệu ứng đột phá lớn và độ kiếp thành công
                Shock(p, 2.4f);
                for (int i = 0; i < 3; i++) Burst(p + Vector2.up, 22, i == 0 ? Palette.Vang : i == 1 ? Palette.Ngoc : Palette.Son, 6f);
                EndRun(true);
            }
        }

        void BatDauLoiKiep()
        {
            DangLoiKiep = true; DaoLoiHienTai = 0; DaoLoiDaQua = 0; demDaoLoi = 1.2f; choKetLoiKiep = 0;
            ui.Toast("Cửu Cửu Lôi Kiếp giáng lâm!"); ui.Flash(Palette.Vang, .45f);
            am.Phat(am.set, .7f, 0, 0); Rung(.8f);
        }

        void CapNhatLoiKiep(float dt)
        {
            if (DaoLoiHienTai < soDaoLoi)
            {
                demDaoLoi -= dt;
                if (demDaoLoi <= 0)
                {
                    DaoLoiHienTai++;
                    demDaoLoi = loiKiepGianCach;
                    TaoDaoLoi(DaoLoiHienTai);
                }
            }
            else if (canhBaoLoi.Count == 0)
            {
                choKetLoiKiep += dt;
            }

            bool trungDaoNay = false;
            for (int i = canhBaoLoi.Count - 1; i >= 0; i--)
            {
                var cb = canhBaoLoi[i]; cb.t += dt;
                if (cb.t >= cb.dur)
                {
                    Bolt(cb.p, cb.r, loiKiepSatThuongQuai, cb.amThanh, false);
                    if (!trungDaoNay && batTuConLai <= 0 && (p - cb.p).magnitude < cb.r + .2f)
                    {
                        trungDaoNay = true;
                        Hp -= loiKiepSatThuong;
                        rig.Play("hurt", .45f); am.Phat(am.bi, .9f, .1f); ui.Flash(Palette.Son, .32f); Rung(.85f);
                    }
                    DaoLoiDaQua = Mathf.Max(DaoLoiDaQua, cb.dao);
                    canhBaoLoi.RemoveAt(i); poolCanhBao.Release(cb);
                }
            }
        }

        void TaoDaoLoi(int dao)
        {
            var cam = Camera.main;
            Vector2 tam = cam ? (Vector2)cam.transform.position : p;
            float hh = cam ? cam.orthographicSize - .6f : 6f;
            float hw = cam ? hh * cam.aspect - .6f : 10.5f;
            var viTri = new List<Vector2>();

            if (dao >= soDaoLoi)
            {
                // Đạo thứ 9: phủ gần kín màn hình, chỉ chừa 3 khe an toàn để né
                ui.Toast("Đạo lôi cuối cùng!");
                var khe = new Vector2[3];
                for (int k = 0; k < khe.Length; k++)
                {
                    float a = (k / (float)khe.Length + Random.Range(-.12f, .12f)) * Mathf.PI * 2f;
                    float dist = Random.Range(2.4f, 4.6f);
                    khe[k] = new Vector2(
                        Mathf.Clamp(p.x + Mathf.Cos(a) * dist, tam.x - hw + 1.5f, tam.x + hw - 1.5f),
                        Mathf.Clamp(p.y + Mathf.Sin(a) * dist, tam.y - hh + 1.5f, tam.y + hh - 1.5f));
                }
                float buoc = loiKiepBanKinh * 1.48f;
                int hang = 0;
                for (float y = tam.y - hh; y <= tam.y + hh; y += buoc * .88f)
                {
                    float lech = (hang++ % 2) * buoc * .5f;
                    for (float x = tam.x - hw + lech; x <= tam.x + hw; x += buoc)
                    {
                        var pos = new Vector2(x + Random.Range(-.2f, .2f), y + Random.Range(-.2f, .2f));
                        bool anToan = false;
                        for (int k = 0; k < khe.Length; k++)
                            if ((pos - khe[k]).magnitude < loiKiepBanKinh * 1.32f) { anToan = true; break; }
                        if (!anToan) viTri.Add(pos);
                    }
                }
            }
            else
            {
                int soVong = loiKiepVongGoc + (dao - 1) * loiKiepVongTang;
                // Vòng đầu ép người chơi phải di chuyển
                viTri.Add(p + Random.insideUnitCircle * 1.1f);
                int thu = 0;
                while (viTri.Count < soVong && thu++ < soVong * 8)
                {
                    var pos = new Vector2(tam.x + Random.Range(-hw, hw), tam.y + Random.Range(-hh, hh));
                    bool trungLap = false;
                    for (int j = 0; j < viTri.Count; j++)
                        if ((viTri[j] - pos).magnitude < loiKiepBanKinh * 1.05f) { trungLap = true; break; }
                    if (!trungLap) viTri.Add(pos);
                }
            }

            for (int i = 0; i < viTri.Count; i++)
            {
                var cb = poolCanhBao.Get();
                cb.p = viTri[i]; cb.r = loiKiepBanKinh; cb.t = 0; cb.dur = loiKiepThoiGianCanhBao;
                cb.dao = dao; cb.amThanh = i == 0;
                canhBaoLoi.Add(cb);
            }
        }

        void BanQuyHoa(Quai e)
        {
            var dq = poolDan.Get();
            dq.p = e.p + new Vector2(e.face * e.r * 1.15f, .5f);
            dq.v = ((p + new Vector2(0, .5f)) - dq.p).normalized * uhonTocDoDan;
            dq.t = 0; dq.dmg = uhonSatThuongDan;
            danQuai.Add(dq);
        }

        void CapNhatQuai(Quai e, float dt)
        {
            Vector2 d = p - e.p; float l = d.magnitude; if (l < .001f) l = .001f;
            Vector2 dir = d / l;
            var hv = e.loai != null ? e.loai.hanhVi : HanhViQuai.DuoiThang;
            float toc = Mathf.Max(.01f, tocDoHoatAnh);

            if (hv == HanhViQuai.LaoNhanh)
            {
                // Hồ ly: 0=đuổi, 1=rung báo trước, 2=lao gấp 3 tốc độ, 3=nghỉ
                if (e.pha == 0)
                {
                    e.p += dir * (e.spd * dt);
                    e.tClip += dt;
                    if (Mathf.Abs(dir.x) > .05f) e.face = dir.x > 0 ? 1 : -1;
                    if (l < holyTamLao)
                    {
                        e.pha = 1; e.dem = holyThoiGianBao; e.huongLao = dir;
                        if (e.clipDanh != null) { e.clip = e.clipDanh; e.tClip = 0; e.dangDanh = true; }
                    }
                }
                else if (e.pha == 1)
                {
                    e.dem -= dt;
                    if (Mathf.Abs(dir.x) > .05f) e.face = dir.x > 0 ? 1 : -1;
                    e.huongLao = dir;
                    if (e.clip == e.clipDanh && e.clipDanh != null)
                    {
                        e.tClip += dt;
                        // Chạy holy_vo từ khung 0 và giữ ở khung ra-1 cho tới hết pha báo trước
                        if (e.clipDanh.ra > 0)
                        {
                            float maxT = (e.clipDanh.ra - .01f) / (e.clipDanh.fps * toc);
                            if (e.tClip > maxT) e.tClip = maxT;
                        }
                    }
                    else e.tClip += dt;
                    if (e.dem <= 0)
                    {
                        e.pha = 2; e.dem = holyThoiGianLao;
                        if (e.clipDanh != null && e.clipDanh.ra >= 0)
                        {
                            e.clip = e.clipDanh; e.dangDanh = true;
                            e.tClip = e.clipDanh.ra / (e.clipDanh.fps * toc);
                        }
                    }
                }
                else if (e.pha == 2)
                {
                    e.p += e.huongLao * (e.spd * holyHeSoLao * dt);
                    e.dem -= dt;
                    e.tClip += dt;
                    if (e.dangDanh && e.clip != null && (int)(e.tClip * e.clip.fps * toc) >= e.clip.khung.Length)
                    {
                        e.dangDanh = false; e.clip = e.clipLap; e.tClip = e.lechPha;
                    }
                    if (e.dem <= 0)
                    {
                        // Chuyển sang pha nghỉ nhưng để clip vồ chạy nốt các khung tiếp đất nếu chưa xong
                        e.pha = 3; e.dem = holyThoiGianNghi;
                    }
                }
                else
                {
                    e.p += dir * (e.spd * .45f * dt);
                    e.tClip += dt;
                    if (e.dangDanh && e.clip != null && (int)(e.tClip * e.clip.fps * toc) >= e.clip.khung.Length)
                    {
                        e.dangDanh = false; e.clip = e.clipLap; e.tClip = e.lechPha;
                    }
                    if (Mathf.Abs(dir.x) > .05f) e.face = dir.x > 0 ? 1 : -1;
                    e.dem -= dt;
                    if (e.dem <= 0)
                    {
                        e.pha = 0;
                        if (e.dangDanh) { e.dangDanh = false; e.clip = e.clipLap; e.tClip = e.lechPha; }
                    }
                }
                return;
            }

            if (hv == HanhViQuai.BanXa)
            {
                // U hồn: giữ khoảng cách 6-7 đơn vị và bắn quỷ hỏa chậm đúng khung ra đòn
                if (l > uhonTamMax) e.p += dir * (e.spd * dt);
                else if (l < uhonTamMin) e.p -= dir * (e.spd * .85f * dt);
                else e.p += new Vector2(-dir.y, dir.x) * (Mathf.Sin(T + e.ph) * e.spd * .4f * dt);
                if (Mathf.Abs(dir.x) > .05f) e.face = dir.x > 0 ? 1 : -1;
                e.tClip += dt;
                e.dem -= dt;
                if (e.dangDanh && e.clip != null)
                {
                    int idx = (int)(e.tClip * e.clip.fps * toc);
                    int khungRa = e.clip.ra >= 0 ? e.clip.ra : 0;
                    if (!e.daBanTrongClip && idx >= khungRa)
                    {
                        e.daBanTrongClip = true;
                        BanQuyHoa(e);
                    }
                    if (idx >= e.clip.khung.Length)
                    {
                        e.dangDanh = false; e.clip = e.clipLap; e.tClip = e.lechPha;
                    }
                }
                else if (e.dem <= 0 && l < 14f)
                {
                    e.dem = uhonChuKyBan;
                    if (e.clipDanh != null)
                    {
                        e.clip = e.clipDanh; e.tClip = 0; e.dangDanh = true; e.daBanTrongClip = false;
                    }
                    else BanQuyHoa(e);
                }
                return;
            }

            // DuoiThang, KhienTruoc, VungDoc, Ma tướng: đuổi thẳng người chơi
            e.p += dir * (e.spd * dt);
            if (Mathf.Abs(dir.x) > .05f) e.face = dir.x > 0 ? 1 : -1;
            e.tClip += dt;
            if (e.big && e.clipDanh != null)
            {
                if (e.dangDanh)
                {
                    if ((int)(e.tClip * e.clip.fps * toc) >= e.clip.khung.Length)
                    {
                        e.dangDanh = false; e.clip = e.clipLap; e.tClip = e.lechPha;
                    }
                }
                else
                {
                    e.cdChem -= dt;
                    if (e.cdChem <= 0 && l < maTuongTamChem)
                    {
                        e.cdChem = maTuongChuKyChem; e.clip = e.clipDanh; e.tClip = 0; e.dangDanh = true;
                    }
                }
            }
        }

        Vector2 AutoDir()
        {
            Vector2 a = Vector2.zero;
            foreach (var e in en) { Vector2 d = e.p - p; float l = d.magnitude; if (l < 6 && l > .001f) a -= d / l * ((e.big ? 3 : 1) / (l * l + .2f)); }
            foreach (var dq in danQuai) { Vector2 d = dq.p - p; float l = d.magnitude; if (l < 4 && l > .001f) a -= d / l * (2.5f / (l * l + .2f)); }
            foreach (var vd in vungDoc) { Vector2 d = vd.p - p; float l = d.magnitude; if (l < vd.r + 1.5f && l > .001f) a -= d / l * 2.5f; }
            foreach (var cb in canhBaoLoi) { Vector2 d = cb.p - p; float l = d.magnitude; if (l < cb.r + 1.2f) a -= (l > .01f ? d / l : Vector2.right) * 4.5f; }
            Linh best = null; float bd = 9; foreach (var o in orbs) { float l = (o.p - p).magnitude; if (l < bd) { bd = l; best = o; } }
            if (best != null && bd > .001f) a += (best.p - p) / bd * .6f;
            return a + new Vector2(Mathf.Cos(T * .35f), Mathf.Sin(T * .27f)) * .12f;
        }

        LoaiQuai ChonLoaiQuai()
        {
            if (bangQuai == null || bangQuai.Length == 0) return null;
            if (DangLoiKiep)
            {
                // Trong Lôi Kiếp chỉ sinh Mực yêu và Hồ ly yêu để giữ nhịp chiến đấu
                LoaiQuai muc = null, ho = null;
                for (int i = 0; i < bangQuai.Length; i++)
                {
                    if (bangQuai[i].id == "mucyeu") muc = bangQuai[i];
                    else if (bangQuai[i].id == "holy") ho = bangQuai[i];
                }
                if (muc != null && ho != null) return Random.value < .65f ? muc : ho;
                return muc ?? ho ?? bangQuai[0];
            }
            // Mực yêu giữ trọng số 1,0; mỗi loại đặc biệt đã mở tăng dần từ 0,18 lên 0,375 sau 120s
            // => tới phút 4 (240s), Mực yêu chiếm 1 / (1 + 4*0,375) = 40%.
            float tong = 0;
            for (int i = 0; i < bangQuai.Length; i++)
            {
                var lq = bangQuai[i]; if (T < lq.tuGiay) continue;
                tong += i == 0 ? 1f : Mathf.Lerp(.18f, .375f, Mathf.Clamp01((T - lq.tuGiay) / 120f));
            }
            float r = Random.value * tong;
            for (int i = 0; i < bangQuai.Length; i++)
            {
                var lq = bangQuai[i]; if (T < lq.tuGiay) continue;
                float w = i == 0 ? 1f : Mathf.Lerp(.18f, .375f, Mathf.Clamp01((T - lq.tuGiay) / 120f));
                if ((r -= w) <= 0) return lq;
            }
            return bangQuai[0];
        }

        void SetupQuaiVisual(Quai e, string id)
        {
            e.clipLap = LayClip(ClipLapCua(id));
            e.clipDanh = LayClip(ClipDanhCua(id));
            e.clip = e.clipLap;
            e.lechPha = Random.value * 4f;
            e.tClip = e.lechPha;
            e.dangDanh = false; e.daBanTrongClip = false; e.cdChem = 0;

            var spr = e.clipLap != null ? e.clipLap.khung[0] : TaiAnhYeuMa(id);
            e.dungAnh = spr != null;
            if (e.dungAnh)
            {
                e.body.sprite = spr;
                e.eyeL.enabled = e.eyeR.enabled = e.horn.enabled = false;
            }
            else
            {
                e.body.sprite = VeMuc.Blob(Random.Range(0, 4));
                e.eyeL.enabled = e.eyeR.enabled = true;
                e.horn.enabled = e.big;
                float es = .12f * (e.big ? 1.6f : 1) / (e.r * 2.7f);
                e.eyeL.transform.localScale = e.eyeR.transform.localScale = new Vector3(es, es, 1);
            }
            e.haoQuang.enabled = e.big;
            e.thanhNen.enabled = e.thanhMau.enabled = e.big;
        }

        void Spawn()
        {
            var lq = ChonLoaiQuai();
            float a = Random.value * Mathf.PI * 2, d = Random.Range(17f, 20f);
            var e = poolQ.Get();
            e.p = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            e.loai = lq; e.big = false;
            e.r = lq != null ? lq.banKinh : .42f;
            e.hp = e.maxHp = lq != null ? lq.hpGoc + T * lq.hpTheoGiay : 8 + T * .22f;
            float baseSpd = lq != null ? lq.tocDo : 2.45f;
            e.spd = baseSpd * Random.Range(.9f, 1.1f) * (1 + T / 400);
            e.dps = lq != null ? lq.satThuong : 9;
            e.hit = 0; e.tc = 0; e.ph = Random.value * 6.28f; e.face = 1; e.pha = 0;
            e.dem = lq != null && lq.hanhVi == HanhViQuai.BanXa ? Random.Range(.8f, uhonChuKyBan) : 0;
            SetupQuaiVisual(e, lq != null ? lq.id : "mucyeu");
            en.Add(e);
        }

        void SpawnMaTuong()
        {
            var muc = bangQuai != null && bangQuai.Length > 0 ? bangQuai[0] : null;
            float hpMuc = muc != null ? muc.hpGoc + T * muc.hpTheoGiay : 8 + T * .22f;
            float rMuc = muc != null ? muc.banKinh : .42f;
            float a = Random.value * Mathf.PI * 2, d = 17f;
            var e = poolQ.Get();
            e.p = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            e.loai = null; e.big = true;
            e.r = rMuc * maTuongHeSoCo;
            e.hp = e.maxHp = hpMuc * maTuongHeSoMau;
            e.spd = maTuongTocDo * (1 + T / 500);
            e.dps = maTuongSatThuong;
            e.hit = 0; e.tc = 0; e.ph = Random.value * 6.28f; e.face = 1; e.pha = 0; e.dem = 0;
            SetupQuaiVisual(e, "matuong");
            en.Add(e);
            ui.Toast("Ma tướng xuất hiện!"); Rung(.7f);
        }

        void Hurt(Quai e, float d, bool nhanKiemY = true)
        {
            if (e.hp <= 0) return;
            if (nhanKiemY) d *= 1f + GiaTriDongPhu(DP_KIEMY);
            e.hp -= d; e.hit = .1f;
            var n = poolN.Get(); n.p = e.p + new Vector2(Random.Range(-.2f, .2f), e.r); n.t = 0; n.tm.text = Mathf.RoundToInt(d).ToString(); nums.Add(n);
            while (nums.Count > 90) { poolN.Release(nums[0]); nums.RemoveAt(0); }
            am.Phat(am.trung, .25f, .045f);
            if (e.hp <= 0)
            {
                Kills++;
                var o = poolL.Get(); o.p = e.p; o.v = e.big ? 8 : 1; o.t = 0; o.sr.transform.localScale = Vector3.one * (e.big ? .75f : .45f); orbs.Add(o);
                var v = poolV.Get(); v.t = 0; v.s = e.big ? 3.2f : 1.6f; v.sr.sprite = VeMuc.Splat(Random.Range(0, 5));
                v.sr.transform.SetPositionAndRotation(e.p, Quaternion.Euler(0, 0, Random.value * 360)); v.sr.transform.localScale = Vector3.one * v.s; decals.Add(v);
                while (decals.Count > 180) { poolV.Release(decals[0]); decals.RemoveAt(0); }
                Burst(e.p, e.big ? 16 : 6, Palette.Muc, e.big ? 4.2f : 2.5f);
                am.Phat(am.tan, e.big ? .9f : .45f, .05f);
                if (e.big)
                {
                    Rung(.6f);
                    // Ma tướng chết rơi bảo rương
                    var rg = poolRuong.Get(); rg.p = e.p; rg.t = 0; ruongs.Add(rg);
                }
                if (e.loai != null && e.loai.hanhVi == HanhViQuai.VungDoc)
                {
                    // Độc oa chết để lại vũng độc màu tím
                    var vd = poolDoc.Get(); vd.p = e.p; vd.r = docOaBanKinh; vd.t = 0; vd.dur = docOaThoiGian; vd.dps = docOaDps;
                    vungDoc.Add(vd);
                    Burst(e.p, 10, Palette.Tim, 2.6f);
                }
            }
        }

        void Bolt(Vector2 at, float R, float dmg, bool sound, bool nhanKiemY = true)
        {
            var b = poolS.Get(); b.p = at; b.t = 0;
            var pts = new Vector3[10];
            for (int i = 0; i <= 9; i++) { float h = 1 - i / 9f; pts[i] = new Vector3(at.x + (i > 0 && i < 9 ? Random.Range(-.5f, .5f) : 0), at.y + h * 12 + (i > 0 && i < 9 ? Random.Range(-.15f, .15f) : 0), 0); }
            b.a.SetPositions(pts); b.b.SetPositions(pts); bolts.Add(b);
            if (sound) { am.Phat(am.set, .55f, .06f); Rung(.3f); }
            foreach (var e in en) if ((e.p - at).magnitude < R + e.r) Hurt(e, dmg, nhanKiemY);
        }

        void NaySetDayChuyen(Quai batDau, float dmgGoc)
        {
            var daTrung = new HashSet<Quai> { batDau };
            Quai cur = batDau;
            float dmg = dmgGoc;
            for (int buoc = 0; buoc < loiNgucSoLanNay; buoc++)
            {
                Quai ke = null; float best = loiNgucTamNay * loiNgucTamNay;
                foreach (var e in en)
                {
                    if (e.hp <= 0 || daTrung.Contains(e)) continue;
                    float d2 = (e.p - cur.p).sqrMagnitude;
                    if (d2 < best) { best = d2; ke = e; }
                }
                if (ke == null) break;
                dmg *= Mathf.Clamp01(1f - loiNgucGiamSatThuong);
                Hurt(ke, dmg);
                TaoTiaNay(cur.p + new Vector2(0, .5f), ke.p + new Vector2(0, .5f));
                Burst(ke.p, 4, Palette.Set, 2.5f);
                daTrung.Add(ke);
                cur = ke;
            }
        }

        void TaoTiaNay(Vector2 a, Vector2 b)
        {
            var tn = poolTiaNay.Get(); tn.t = 0;
            Vector2 d = b - a, perp = d.sqrMagnitude > .0001f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
            var pts = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float u = i / 5f;
                Vector2 pt = Vector2.Lerp(a, b, u);
                if (i > 0 && i < 5) pt += perp * Random.Range(-.35f, .35f);
                pts[i] = pt;
            }
            tn.nen.SetPositions(pts); tn.loi.SetPositions(pts);
            tiaNay.Add(tn);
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

        bool MoChonCongPhap(string tieuDe = null)
        {
            var tienHoa = new List<int>();
            if (!DaVanKiem && sk[KIEM] >= 5 && sk[TRAN] >= 1) tienHoa.Add(TH_KIEM);
            if (!DaLoiNguc && sk[LOI] >= 5 && sk[HUT] >= 1) tienHoa.Add(TH_LOI);

            var thuong = new List<int>();
            for (int i = 0; i < 5; i++) if (sk[i] < 5) thuong.Add(i);
            for (int i = thuong.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (thuong[i], thuong[j]) = (thuong[j], thuong[i]); }

            var opts = new List<int>();
            opts.AddRange(tienHoa);
            for (int i = 0; i < thuong.Count && opts.Count < 3; i++) opts.Add(thuong[i]);
            if (opts.Count == 0) return false;
            SetState(TrangThai.ChonCongPhap); ui.ShowPick(opts, tieuDe);
            return true;
        }

        void HoiMauKhiMax(bool hienToast = true)
        {
            Hp = Mathf.Min(Max, Hp + Max * hoiMauKhiMax);
            if (hienToast) ui.Toast("Khí huyết sung mãn! +" + Mathf.RoundToInt(hoiMauKhiMax * 100) + "% máu");
            ui.Flash(Palette.Ngoc, .35f);
            Burst(p + Vector2.up * .6f, 14, Palette.Ngoc, 3.5f);
        }

        void LevelUp()
        {
            Lv++; Xp -= Need; Need = Mathf.Round(Need * 1.28f + 3);
            bool dotPha = (Lv - 1) % 5 == 0;
            if (dotPha)
            {
                string r = REALMS[Mathf.Min(9, (Lv - 1) / 5)];
                ui.Toast("Đột phá " + r + "!"); ui.Flash(Palette.Vang, .6f); am.Phat(am.dotPha, 1, 0, 0); Rung(1.2f);
                Shock(p);
                foreach (var e in en) if ((e.p - p).magnitude < 6.5f) Hurt(e, 150);
                for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2; Bolt(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4, 1.6f, 60, i == 0); }
                for (int i = 0; i < 3; i++) Burst(p + Vector2.up, 14, i == 0 ? Palette.Vang : i == 1 ? Palette.Ngoc : Palette.Son, 5);
            }
            else { ui.Flash(Palette.Ngoc, .35f); am.Phat(am.linhKhi, .8f, 0, 0); Burst(p + Vector2.up, 18, Palette.Ngoc, 4); }
            if (DangLoiKiep || !MoChonCongPhap()) HoiMauKhiMax(!dotPha);
        }

        /// <summary>Lĩnh ngộ công pháp đã chọn rồi đánh tiếp.</summary>
        public void Choose(int id)
        {
            if (State != TrangThai.ChonCongPhap) return;
            if (id == TH_KIEM || id == TH_LOI)
            {
                if (id == TH_KIEM) DaVanKiem = true; else DaLoiNguc = true;
                ui.Toast("Tiến hóa: " + SK[id].n + "!");
                ui.Flash(Palette.Vang, .6f);
                Rung(1.1f);
                am.Phat(am.dotPha, 1, 0, 0);
                Shock(p);
            }
            else
            {
                sk[id] = Mathf.Min(5, sk[id] + 1); am.Phat(am.bam);
            }
            SetState(TrangThai.Choi);
        }

        // ======================================================================
        // Vẽ
        // ======================================================================
        void Draw(float dt)
        {
            float t = Time.time;
            rig.moving = moving;
            player.position = p;
            bool hienNguoi = batTuConLai <= 0 || Mathf.FloorToInt(t * 16f) % 2 == 0;
            rig.transform.localScale = hienNguoi ? Vector3.one : Vector3.zero;
            rigOrder.sortingOrder = Order(p.y);

            var cam = Camera.main;
            if (cam)
            {
                Vector3 c = cam.transform.position; const float g = 4;
                grain.transform.position = new Vector3(Mathf.Floor(c.x / g) * g, Mathf.Floor(c.y / g) * g, 0);
                DrawTufts(c);
            }
            float toc = Mathf.Max(.01f, tocDoHoatAnh);
            foreach (var e in en)
            {
                bool dungClip = e.clip != null && e.clip.khung != null && e.clip.khung.Length > 0;
                if (dungClip)
                {
                    int n = e.clip.khung.Length;
                    int idx = (int)(e.tClip * e.clip.fps * toc);
                    idx = e.dangDanh ? Mathf.Clamp(idx, 0, n - 1) : ((idx % n) + n) % n;
                    e.body.sprite = e.clip.khung[idx];
                }

                float bienDoNhun = dungClip ? .02f : .06f;
                float nhun = 1 + bienDoNhun * Mathf.Sin(t * 7 + e.ph);
                float s = e.r * (e.dungAnh ? 2.8f : 2.7f);
                Vector2 rung = Vector2.zero;
                if (e.loai != null && e.loai.hanhVi == HanhViQuai.LaoNhanh && e.pha == 1 && !e.dangDanh)
                    rung = new Vector2(Mathf.Sin(t * 75 + e.ph) * .09f, Mathf.Cos(t * 60 + e.ph) * .05f);
                var tf = e.go.transform;
                tf.position = e.p + rung;
                tf.localScale = new Vector3(s / Mathf.Sqrt(nhun), s * nhun, 1);

                int o = Order(e.p.y - e.r * .5f);
                e.body.sortingOrder = o;
                e.body.flipX = e.dungAnh && e.face < 0;
                Color mau = e.hit > 0 ? new Color(1, .65f, .65f, .6f) : Color.white;
                if (e.loai != null && e.loai.hanhVi == HanhViQuai.LaoNhanh && e.pha == 1)
                    mau = Color.Lerp(Color.white, Palette.Son, .35f + .25f * Mathf.Sin(t * 35));
                e.body.color = mau;

                if (!e.dungAnh)
                {
                    e.horn.sortingOrder = o + 1; e.eyeL.sortingOrder = e.eyeR.sortingOrder = o + 2;
                    Vector2 d = (p + new Vector2(0, .8f)) - e.p; d = d.sqrMagnitude > .0001f ? d.normalized : Vector2.down;
                    Vector2 pp = new Vector2(-d.y, d.x) * .28f, eye = d * .35f + new Vector2(0, .2f);
                    e.eyeL.transform.localPosition = (eye + pp) / 2.7f; e.eyeR.transform.localPosition = (eye - pp) / 2.7f;
                }
                if (e.big)
                {
                    float pulse = 1f + .08f * Mathf.Sin(t * 6 + e.ph);
                    e.haoQuang.sortingOrder = o - 2;
                    e.haoQuang.transform.localPosition = new Vector3(0, .02f, 0);
                    e.haoQuang.transform.localScale = new Vector3(1.1f * pulse, .38f * pulse, 1);
                    e.haoQuang.color = Palette.A(Palette.Son, .75f);

                    float tyLe = e.maxHp > 0 ? Mathf.Clamp01(e.hp / e.maxHp) : 0;
                    float barY = e.dungAnh ? 1.02f : .68f;
                    e.thanhNen.sortingOrder = o + 4;
                    e.thanhNen.transform.localPosition = new Vector3(0, barY, 0);
                    e.thanhNen.transform.localScale = new Vector3(.72f, .07f, 1);
                    e.thanhMau.sortingOrder = o + 5;
                    e.thanhMau.transform.localPosition = new Vector3(-.36f * (1 - tyLe), barY, 0);
                    e.thanhMau.transform.localScale = new Vector3(.70f * tyLe, .048f, 1);
                }
            }
            foreach (var dq in danQuai)
            {
                float pScale = .55f + .08f * Mathf.Sin(t * 14 + dq.t * 5);
                dq.sr.transform.position = dq.p; dq.sr.transform.localScale = Vector3.one * pScale;
                dq.sr.sortingOrder = Order(dq.p.y) + 3;
                dq.loi.sortingOrder = dq.sr.sortingOrder + 1;
            }
            foreach (var vd in vungDoc)
            {
                float al = Mathf.Clamp01((vd.dur - vd.t) / .7f);
                vd.sr.transform.position = vd.p;
                vd.sr.transform.localScale = new Vector3(vd.r * 2f, vd.r * 1.45f, 1);
                vd.sr.color = Palette.A(Palette.Tim, .45f * al);
                vd.vien.color = Palette.A(Palette.TimSang, (.55f + .2f * Mathf.Sin(t * 8)) * al);
            }
            foreach (var rg in ruongs)
            {
                float bob = .07f * Mathf.Sin(t * 4.5f + rg.t);
                rg.sr.transform.position = rg.p + new Vector2(0, bob);
                rg.sr.sortingOrder = Order(rg.p.y);
                rg.glow.sortingOrder = rg.sr.sortingOrder - 1;
                rg.glow.transform.localScale = Vector3.one * (1.35f + .18f * Mathf.Sin(t * 5f));
                rg.glow.color = Palette.A(Palette.Vang, .55f + .2f * Mathf.Sin(t * 5f));
            }
            foreach (var cb in canhBaoLoi)
            {
                float u = Mathf.Clamp01(cb.t / cb.dur);
                float nhay = .55f + .45f * Mathf.Sin(t * 28f);
                cb.nen.transform.position = cb.p;
                cb.nen.transform.localScale = Vector3.one * (cb.r * 2f);
                cb.nen.color = Palette.A(Palette.Vang, (.14f + .24f * u) * (.75f + .25f * nhay));
                Circle(cb.vien, cb.p, cb.r);
                cb.vien.widthMultiplier = .09f + .06f * nhay;
                cb.vien.startColor = cb.vien.endColor = Palette.A(Palette.Hdr(Palette.Vang, 1.5f), .5f + .5f * nhay);
                Circle(cb.loi, cb.p, cb.r * u);
                cb.loi.widthMultiplier = .06f;
                cb.loi.startColor = cb.loi.endColor = Palette.A(Palette.Son, .45f + .45f * u);
            }

            foreach (var s in shots) { s.go.transform.SetPositionAndRotation(s.p, Quaternion.Euler(0, 0, Mathf.Atan2(s.v.y, s.v.x) * Mathf.Rad2Deg + 90)); }
            foreach (var mk in muaKiem)
            {
                if (mk.tre > 0) continue;
                mk.go.transform.SetPositionAndRotation(mk.p, Quaternion.Euler(0, 0, Mathf.Atan2(mk.huong.y, mk.huong.x) * Mathf.Rad2Deg + 90));
                mk.sr.color = mk.daCam ? Palette.A(Palette.Vang, Mathf.Clamp01(mk.luu / .22f)) : Palette.Hdr(Palette.Vang, 1.25f);
            }
            for (int i = tiaNay.Count - 1; i >= 0; i--)
            {
                var tn = tiaNay[i]; tn.t += dt; float al = 1f - tn.t / .32f;
                if (al <= 0) { tiaNay.RemoveAt(i); poolTiaNay.Release(tn); continue; }
                tn.nen.startColor = tn.nen.endColor = Palette.A(Palette.Muc, al);
                tn.loi.startColor = tn.loi.endColor = Palette.A(Palette.Hdr(Palette.Vang, 2.2f), al);
            }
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
                q.haoQuang = Sr(q.go.transform, "HaoQuang", VeMuc.Ring()); q.haoQuang.enabled = false;
                q.thanhNen = Sr(q.go.transform, "ThanhNen", VeMuc.White()); q.thanhNen.color = Palette.A(Palette.Muc, .75f); q.thanhNen.enabled = false;
                q.thanhMau = Sr(q.go.transform, "ThanhMau", VeMuc.White()); q.thanhMau.color = Palette.Son; q.thanhMau.enabled = false;
                return q;
            }, q => q.go.SetActive(true), q => q.go.SetActive(false));

            poolDan = Pool(() =>
            {
                var g = Go("QuyHoa");
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = VeMuc.Soft(); sr.color = Palette.Hdr(Palette.Tim, 1.3f);
                var loi = Sr(g.transform, "Loi", VeMuc.Dot()); loi.color = Palette.Hdr(Palette.TimSang, 1.8f); loi.transform.localScale = Vector3.one * .48f;
                return new DanQuai { sr = sr, loi = loi };
            }, d => d.sr.gameObject.SetActive(true), d => d.sr.gameObject.SetActive(false));

            poolDoc = Pool(() =>
            {
                var g = Go("VungDoc");
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = VeMuc.Soft(); sr.sortingOrder = -32100;
                var vien = Sr(g.transform, "Vien", VeMuc.Ring()); vien.sortingOrder = -32099;
                return new VungDoc { sr = sr, vien = vien };
            }, v => v.sr.gameObject.SetActive(true), v => v.sr.gameObject.SetActive(false));

            poolRuong = Pool(() =>
            {
                var g = Go("BaoRuong");
                var sr = g.AddComponent<SpriteRenderer>();
                var spr = TaiAnhYeuMa("ruong", new Vector2(.5f, .2f));
                sr.sprite = spr != null ? spr : VeMuc.Panel();
                sr.color = spr != null ? Color.white : Palette.Vang;
                g.transform.localScale = Vector3.one * .95f;
                var glow = Sr(g.transform, "HaoQuang", VeMuc.Soft()); glow.color = Palette.A(Palette.Vang, .6f);
                return new Ruong { sr = sr, glow = glow };
            }, r => r.sr.gameObject.SetActive(true), r => r.sr.gameObject.SetActive(false));

            poolCanhBao = Pool(() =>
            {
                var nen = Go("CanhBaoLoi").AddComponent<SpriteRenderer>(); nen.sprite = VeMuc.Soft(); nen.sortingOrder = -31900;
                var vien = Line("VienCanhBao", 40, true); vien.sortingOrder = -31890; vien.transform.SetParent(root, false);
                var loi = Line("LoiCanhBao", 40, true); loi.sortingOrder = -31889; loi.transform.SetParent(root, false);
                return new CanhBaoLoi { nen = nen, vien = vien, loi = loi };
            }, c => { c.nen.gameObject.SetActive(true); c.vien.enabled = c.loi.enabled = true; },
               c => { c.nen.gameObject.SetActive(false); c.vien.enabled = c.loi.enabled = false; });

            poolMuaKiem = Pool(() =>
            {
                var mk = new MuaKiem { go = Go("MuaKiem") };
                mk.sr = mk.go.AddComponent<SpriteRenderer>(); mk.sr.sprite = NhanVat.SpriteOf("sword"); mk.sr.sortingOrder = 31300;
                mk.go.transform.localScale = Vector3.one * 1.35f;
                var tg = new GameObject("VetVang"); tg.transform.SetParent(mk.go.transform, false); tg.transform.localPosition = new Vector3(0, -.3f, 0);
                mk.tr = tg.AddComponent<TrailRenderer>(); mk.tr.sharedMaterial = lineMat; mk.tr.time = .16f; mk.tr.minVertexDistance = .05f; mk.tr.sortingOrder = 31250;
                mk.tr.widthCurve = new AnimationCurve(new Keyframe(0, .14f), new Keyframe(1, 0));
                mk.tr.colorGradient = NhanVat.Grad(Palette.A(Palette.Vang, .55f), Palette.A(Palette.Vang, 0));
                return mk;
            }, mk => mk.go.SetActive(true), mk => { mk.tr.Clear(); mk.go.SetActive(false); });

            poolTiaNay = Pool(() =>
            {
                var tn = new TiaNay { nen = Line("TiaNayNen", 6, false), loi = Line("TiaNayLoi", 6, false) };
                tn.nen.widthMultiplier = .18f; tn.loi.widthMultiplier = .07f; tn.loi.sortingOrder = 31502;
                tn.nen.transform.SetParent(root, false); tn.loi.transform.SetParent(root, false);
                return tn;
            }, tn => { tn.nen.enabled = tn.loi.enabled = true; }, tn => { tn.nen.enabled = tn.loi.enabled = false; });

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
        // Kỷ lục, Linh thạch & Động phủ: lưu trên máy và lên Cloud Save khi liveops_enabled bật
        // ======================================================================
        public const int SO_MUC_DONG_PHU = 7;

        static void ChuanHoaDongPhu(KyLuc kl)
        {
            if (kl == null) return;
            if (kl.dongPhu == null) { kl.dongPhu = new int[SO_MUC_DONG_PHU]; return; }
            if (kl.dongPhu.Length == SO_MUC_DONG_PHU) return;
            var moi = new int[SO_MUC_DONG_PHU];
            Array.Copy(kl.dongPhu, moi, Mathf.Min(kl.dongPhu.Length, SO_MUC_DONG_PHU));
            kl.dongPhu = moi;
        }

        [ContextMenu("Test: thêm 1000 Linh thạch")]
        public void TestThem1000LinhThach()
        {
            ChuanHoaDongPhu(kyLuc);
            kyLuc.linhThach += 1000;
            kyLuc.tongLinhThach += 1000;
            LuuKyLuc();
            if (ui != null) ui.CapNhatKyLuc();
        }

        async void DocKyLuc()
        {
            var j = PlayerPrefs.GetString("kyLuc", ""); if (j.Length > 0) { try { JsonUtility.FromJsonOverwrite(j, kyLuc); } catch { } }
            ChuanHoaDongPhu(kyLuc);
            ui.CapNhatKyLuc();
            try
            {
                if (!await LiveOps.IsEnabledAsync()) return;
                var c = await PlayerSave.LoadAsync<KyLuc>(null);
                if (this == null || c == null) return;
                ChuanHoaDongPhu(c);
                if (c.lv > kyLuc.lv || (c.lv == kyLuc.lv && c.t > kyLuc.t)) { kyLuc.lv = c.lv; kyLuc.t = c.t; kyLuc.kills = c.kills; }
                kyLuc.thang = Mathf.Max(kyLuc.thang, c.thang);
                if (c.tongLinhThach > kyLuc.tongLinhThach)
                {
                    kyLuc.linhThach = c.linhThach;
                    kyLuc.tongLinhThach = c.tongLinhThach;
                    kyLuc.dongPhu = (int[])c.dongPhu.Clone();
                }
                ui.CapNhatKyLuc();
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được kỷ lục trên mây: " + e.Message); }
        }
        async void LuuKyLuc()
        {
            ChuanHoaDongPhu(kyLuc);
            PlayerPrefs.SetString("kyLuc", JsonUtility.ToJson(kyLuc)); PlayerPrefs.Save();
            try { if (await LiveOps.IsEnabledAsync()) await PlayerSave.SaveAsync(kyLuc); }
            catch (Exception e) { Debug.LogWarning("Không lưu được kỷ lục lên mây: " + e.Message); }
        }
    }
}
