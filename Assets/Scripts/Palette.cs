using UnityEngine;

namespace MacKiem
{
    /// <summary>
    /// Bảng màu duy nhất của game. Mọi màu đều lấy từ đây.
    /// Phong cách: tranh thủy mặc trên giấy dó, mực đen loang, một chấm son đỏ, ngọc bích cho linh khí.
    /// Ánh sáng: ánh ngày tản qua giấy, không có nguồn sáng rõ; chỉ sét và linh khí được phát sáng.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Giay = Hex("E9E0CB");     // nền giấy dó
        public static readonly Color GiaySang = Hex("F4EEDF");  // bảng chọn, nút
        public static readonly Color GiayToi = Hex("CFC2A3");   // viền giấy, thanh rỗng
        public static readonly Color Muc = Hex("17151A");       // mực, chữ chính
        public static readonly Color MucNhat = Hex("5A5048");   // chữ phụ
        public static readonly Color Son = Hex("B8342A");       // điểm nhấn: máu, số sát thương, tên game
        public static readonly Color Ngoc = Hex("3F8F7A");      // linh khí, công pháp
        public static readonly Color NgocSang = Hex("9FE3CC");
        public static readonly Color Vang = Hex("E7C768");      // đột phá cảnh giới: chớp sáng, sóng khí
        public static readonly Color VangDam = Hex("9C7416");   // chữ vàng trên nền giấy
        public static readonly Color Set = Hex("D8ECFF");       // lõi tia sét
        public static readonly Color Nau = Hex("50371A");       // viền tối của giấy
        public static readonly Color Tim = Hex("7A3E9D");       // độc oa, quỷ hỏa u hồn
        public static readonly Color TimSang = Hex("C58AF9");   // lõi quỷ hỏa

        public static Color A(Color c, float a) { c.a = a; return c; }
        public static Color Hdr(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
