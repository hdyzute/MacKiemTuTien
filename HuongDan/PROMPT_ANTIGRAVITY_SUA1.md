# Prompt sửa lỗi lần 1 cho Antigravity (sau khi kiểm tra Tầng 1)

Dán toàn bộ khung dưới đây vào Antigravity:

````text
Tôi đã kiểm tra phần bạn làm ở 3 commit 7765673, a693e31, ea026e0 (yêu ma, Cửu Cửu Lôi Kiếp, công pháp tiến hóa). Code biên dịch sạch, chạy đúng. Cần sửa 2 việc dưới đây. Giữ nguyên QUY TẮC như lần trước: kiểm tra git status trước, mỗi việc một commit, không đụng NhanVat.cs, Resources/NhanVat, NguonAnh, ProjectSettings.

--- S1. Chữ màu vàng không đọc được trên nền giấy ---
Palette.Vang (E7C768) quá nhạt trên nền giấy sáng. Hiện đang dùng làm màu CHỮ ở:
- GiaoDien.ShowPick: tên công pháp tiến hóa và chữ "Tiến hóa" trên thẻ chọn.
- GiaoDien HUD: tên "Vạn Kiếm Quy Tông" / "Cửu Thiên Lôi Ngục" trong danh sách công pháp góc phải.
- GiaoDien HUD khi DangLoiKiep: goal "Cửu Cửu Lôi Kiếp" và timer "Lôi kiếp x/9".
Sửa: mọi chỗ dùng Vang làm màu CHỮ đổi sang Palette.VangDam (9C7416). Riêng timer "Lôi kiếp x/9" dùng Palette.Son (đỏ son) cho nổi. Giữ Vang cho viền Outline, nền thẻ, ánh sáng, hiệu ứng.

--- S2. Lôi Kiếp bị trống và bị ngắt nhịp ---
Khi chạy thử: sét Lôi Kiếp (Bolt 120 sát thương) giết sạch yêu ma còn lại trong khoảng 10 giây đầu. Sau đó suốt khoảng 35 giây người chơi chỉ né vòng tròn trên một màn hình trống. Ngoài ra, bảng chọn công pháp vẫn bật lên giữa lúc né sét.
Sửa:
a) Trong Lôi Kiếp vẫn sinh yêu ma với tốc độ bằng 35% bình thường, chỉ hai loại "mucyeu" và "holy", tối đa 120 con. Thêm biến public có Tooltip: loiKiepTiLeSinh = .35f, loiKiepToiDaQuai = 120.
b) Sét Lôi Kiếp chỉ gây 40% sát thương lên yêu ma (biến public loiKiepSatThuongQuai = 48). Sét vẫn đánh trúng yêu ma nhưng không quét sạch màn hình.
c) Trong Lôi Kiếp, lên tầng hoặc nhặt rương KHÔNG mở bảng chọn mà gọi HoiMauKhiMax(). Vẫn giữ Toast và hiệu ứng lên tầng.

Sau khi sửa, bật batDauLoiKiepNgay, chơi thử hết 9 đạo, rồi tắt batDauLoiKiepNgay lại trước khi commit.
Báo lại bằng tiếng Việt: đã sửa gì, commit nào, đã thử những gì.
````
