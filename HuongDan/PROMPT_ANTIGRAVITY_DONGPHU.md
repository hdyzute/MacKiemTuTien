# Prompt giao việc: Linh thạch và Động phủ (tiến trình ngoài trận)

**Mục tiêu:** mỗi trận, kể cả khi thua, đều để lại Linh thạch. Người chơi dùng Linh thạch trong Động phủ để mạnh lên vĩnh viễn, có lý do để chơi tiếp.

Dán toàn bộ khung dưới đây vào Antigravity. Nếu nó làm rối, giao từng mục: "chỉ làm mục A và B trước".

````text
Làm tính năng Linh thạch và Động phủ cho game Mặc Kiếm Tu Tiên. Đọc hết yêu cầu trước khi sửa.

=== QUY TẮC ===
- Chạy git status trước. Nếu có thay đổi chưa commit (ngoài ProjectSettings/McpUnitySettings.json) thì dừng lại hỏi tôi.
- Commit riêng từng mục A, B, C, D, message tiếng Việt.
- Không đụng NhanVat.cs, Resources/NhanVat, Resources/YeuMa, NguonAnh, ProjectSettings, Packages, các thư mục LiveOps/PlayerSave/PlayerAuthentication.
- Giữ phong cách hiện có: UI dựng bằng code trong GiaoDien.cs (dùng lại Group, Panel, Txt, Btn, Place, Img), màu lấy từ Palette (chữ trên nền giấy dùng Muc, MucNhat, Son, VangDam; KHÔNG dùng Vang nhạt làm màu chữ), chữ hiển thị tiếng Việt có dấu.
- Mọi con số cân bằng là biến public có [Tooltip] tiếng Việt.

=== HIỆN TRẠNG CẦN BIẾT ===
- TranDau.cs: class KyLuc { lv, t, kills, thang } được lưu bằng PlayerPrefs key "kyLuc" (JSON) trong LuuKyLuc(), và lên Cloud Save (PlayerSave.SaveAsync/LoadAsync, một ô duy nhất) khi LiveOps.IsEnabledAsync() bật. DocKyLuc() gộp bản trên máy với bản trên mây.
- Màn chính (BuildTitle trong GiaoDien) đang dùng "nhấn phím bất kỳ" và "bấm chuột trái bất kỳ đâu" để vào trận (TranDau.Update khi State == Cho). Thêm nút bấm vào màn chính sẽ xung đột với cơ chế này, xem mục C.
- Màn kết thúc: FillEnd(won) trong GiaoDien.

--- A. Dữ liệu và lưu trữ ---
A1. Thêm vào class KyLuc (giữ tên class để không mất kỷ lục cũ):
    public int linhThach;       // số dư hiện có
    public int tongLinhThach;   // tổng đã kiếm được từ trước tới nay (không bao giờ giảm)
    public int[] dongPhu = new int[7];  // cấp của 7 mục Động phủ ở mục B
    Khi đọc bản lưu cũ: dongPhu null hoặc thiếu phần tử thì tạo mảng đủ 7 phần tử, giữ các cấp đã có.
A2. Gộp với Cloud Save trong DocKyLuc: bên nào có tongLinhThach lớn hơn thì lấy linhThach, tongLinhThach và dongPhu của bên đó (lấy cả bộ, không trộn từng phần tử). Kỷ lục lv/t/kills/thang vẫn gộp như cũ.
A3. Sau khi kết thúc trận và sau mỗi lần nâng cấp Động phủ đều gọi LuuKyLuc().
A4. Thêm [ContextMenu("Test: thêm 1000 Linh thạch")] trong TranDau để tôi thử trong Editor (cộng cả linhThach và tongLinhThach, rồi lưu, rồi cập nhật giao diện).

--- B. Bảy mục Động phủ ---
Định nghĩa thành một bảng dữ liệu (mảng class MucDongPhu: ten, moTa, capToiDa, giaGoc, giaTriMoiCap), dễ chỉnh trong Inspector.
Giá nâng từ cấp k lên k+1 = round(giaGoc * (k + 1)^1.5), ví dụ giaGoc 40 thì giá là 40, 113, 208, 320...

| # | Tên | Hiệu ứng mỗi cấp | Cấp tối đa | giaGoc |
|---|---|---|---|---|
| 0 | Căn cốt | +8% khí huyết tối đa | 10 | 40 |
| 1 | Kiếm ý | +5% sát thương mọi công pháp | 10 | 60 |
| 2 | Ngộ tính | +6% linh khí nhận được | 10 | 50 |
| 3 | Thân pháp gốc | +3% tốc độ di chuyển | 5 | 60 |
| 4 | Tụ khí | +10% bán kính hút linh khí | 5 | 40 |
| 5 | Hồi nguyên | +0,15 khí huyết hồi mỗi giây | 5 | 60 |
| 6 | Niết bàn | Mỗi trận được hồi sinh 1 lần với 50% khí huyết | 1 | 500 |

Áp dụng khi bắt đầu mỗi trận (trong ResetRun hoặc StartRun) và trong các công thức tương ứng:
- Căn cốt: Max = khiHuyetToiDa * (1 + .08 * cap); Hp = Max.
- Kiếm ý: nhân sát thương trong Hurt(), NHƯNG không nhân sát thương của sét Lôi Kiếp lên yêu ma (thêm tham số hoặc hàm riêng để phân biệt).
- Ngộ tính: khi nhặt linh khí, Xp += o.v * (1 + .06 * cap).
- Thân pháp gốc: nhân vào tốc độ di chuyển, cộng dồn với công pháp Thân pháp.
- Tụ khí: nhân vào bán kính hút mag.
- Hồi nguyên: cộng vào tốc độ hồi máu mỗi giây.
- Niết bàn: lần đầu Hp <= 0 trong trận thì không thua. Thay vào đó: Hp = 50% Max, bất tử 2 giây (nhân vật nhấp nháy), Shock lớn đẩy lùi rồi gây 200 sát thương cho yêu ma trong bán kính 5, Toast "Niết bàn trùng sinh!", Flash vàng. Lần thứ hai thì thua như bình thường. Trong Lôi Kiếp cũng áp dụng.

--- C. Màn chính và giao diện Động phủ ---
C1. Thêm trạng thái mới TrangThai.DongPhu. Ở trạng thái này không vào trận khi nhấn phím hay bấm chuột, và trận chưa bắt đầu.
C2. Màn chính:
    - Đổi dòng nhắc thành "NHẤN PHÍM CÁCH ĐỂ NHẬP ĐẠO". Chỉ phím Space, Enter, hoặc nút bấm mới vào trận; bỏ "phím bất kỳ" và "bấm chuột bất kỳ đâu".
    - Thêm hai nút: "Nhập đạo" (vào trận) và "Động phủ  (D)". Phím D cũng mở Động phủ.
    - Hiện số dư: "Linh thạch: 1.234" (dấu chấm ngăn cách hàng nghìn), màu VangDam, gần dòng kỷ lục.
C3. Bảng Động phủ (Group mới, nền giấy GiaySang giống bảng chọn công pháp):
    - Tiêu đề "Động phủ", dòng phụ "Linh thạch: X".
    - 7 thẻ xếp lưới (GridLayoutGroup 4 cột hoặc 3 cột cho vừa màn 1920x1080). Mỗi thẻ có: tên (đậm), "Cấp k/max", hiệu ứng hiện tại → cấp sau (ví dụ "Khí huyết +16% → +24%"), và nút "Nâng cấp · 113 Linh thạch".
    - Không đủ tiền thì nút mờ và không bấm được. Đã tối đa thì ghi "Đã viên mãn".
    - Bấm nâng: trừ tiền, tăng cấp, lưu, phát âm thanh am.bam, chớp nhẹ thẻ; số dư cập nhật ngay.
    - Nút "Trở về  (Esc)". Phím Esc cũng đóng, về State Cho.
C4. Phím tắt cũ vẫn chạy: T bật/tắt tự di chuyển ở màn chính, Esc tạm dừng trong trận.

--- D. Linh thạch kiếm được sau mỗi trận ---
D1. Khi EndRun (thắng hoặc thua), tính:
    linhThachTran = Kills / 20 + Lv * 3 + 15 * canhGioi + 10 * DaoLoiDaQua + (thắng ? 100 : 0)
    với canhGioi = (Lv - 1) / 5 (số đại cảnh giới đã qua). Tất cả các hệ số là biến public.
    Cộng vào kyLuc.linhThach và kyLuc.tongLinhThach, rồi lưu.
D2. Màn kết thúc: thêm một dòng "+X Linh thạch" màu VangDam, số đếm tăng dần từ 0 tới X trong khoảng 0,8 giây. Dưới đó một dòng nhỏ màu MucNhat ghi chi tiết, ví dụ "Diệt yêu 60 · Tu vi 45 · Cảnh giới 30 · Lôi kiếp 90 · Độ kiếp 100" (chỉ ghi các phần > 0). Nới chiều cao khung kết thúc cho vừa.
D3. Thêm nút "Động phủ" vào màn kết thúc (cạnh "Tu luyện lại" và "Về màn chính"): về màn chính rồi mở thẳng Động phủ.

=== KIỂM TRA TRƯỚC KHI BÁO ===
1. Console không có lỗi đỏ.
2. Dùng ContextMenu thêm 1000 Linh thạch, mở Động phủ, nâng thử Căn cốt 2 cấp. Vào trận thì khí huyết tối đa phải là 116.
3. Chơi một trận ngắn để thua, kiểm tra Linh thạch được cộng và màn kết thúc hiện đúng.
4. Thoát Play rồi Play lại: Linh thạch và cấp Động phủ còn nguyên (đọc lại từ PlayerPrefs).
5. Ở màn chính, bấm chuột vào nút Động phủ KHÔNG được vào trận.

Báo lại bằng tiếng Việt: đã làm gì ở từng mục, các commit, biến mới trong Inspector, đã kiểm tra gì và chưa kiểm tra gì.
````

---

**Ghi chú của người quản lý (không cần dán):**
- Ước tính thu nhập: thua ở phút thứ 3 (tầng 15, khoảng 1.200 yêu ma) được khoảng 135 Linh thạch. Thắng trọn (tầng 30, khoảng 4.000 yêu ma, qua 9 đạo lôi) được khoảng 555.
- Ván đầu tiên đã đủ nâng 1–2 mục. Niết bàn (500) là mục tiêu sau khoảng 3–4 trận.
- Nâng tối đa tất cả cần khoảng 26.000 Linh thạch, tức hơn 100 trận. Đây là mục tiêu dài hạn, các cấp đầu vẫn rẻ để người chơi thấy mình mạnh lên nhanh.
- Sau khi bạn chơi thử, nếu thấy tiến trình quá nhanh hay quá chậm, chỉ cần chỉnh hệ số trong Inspector, không phải sửa code.
