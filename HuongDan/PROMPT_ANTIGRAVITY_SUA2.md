# Prompt sửa lỗi lần 2 cho Antigravity (sau khi kiểm tra hoạt ảnh yêu ma)

Dán toàn bộ khung dưới đây vào Antigravity:

````text
Tôi đã kiểm tra commit 3d681d6 (gắn chuỗi khung hoạt ảnh yêu ma). Code biên dịch sạch, hoạt ảnh chạy đúng: U hồn bắn đúng khung ra đòn, Hồ ly lấy đà và vồ đúng pha. Cần sửa 3 việc sau. Quy tắc như cũ: git status trước, một commit cho cả 3 việc, không đụng NhanVat.cs, Resources/NhanVat, NguonAnh, ProjectSettings.

--- S1 (quan trọng). Yêu ma mất hình từ lần bấm Play thứ hai trong Editor ---
Dự án tắt Domain Reload (Enter Play Mode Options). Vì vậy các biến static anhYeuMa, clipYeuMa, daNapClip trong TranDau.cs giữ lại giá trị từ lần Play trước. Khi thoát Play, Unity hủy các Sprite tạo bằng Sprite.Create, nên lần Play sau cả 256 yêu ma có body.sprite == null và tàng hình. Bản build không bị, vì mỗi lần mở game là một tiến trình mới.
Sửa:
a) Thêm vào TranDau một hàm:
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   static void DatLaiBienTinh() { anhYeuMa.Clear(); clipYeuMa.Clear(); daNapClip = false; I = null; vaoNgay = false; }
b) Phòng thêm: trong TaiAnhYeuMa và LayClip, nếu sprite lấy từ cache đã bị hủy (kiểm tra kiểu Unity: s == null, hoặc khung[0] == null) thì xóa mục đó và nạp lại.
Kiểm tra: bấm Play, vào trận, dừng; bấm Play lần hai, vào trận. Yêu ma phải hiện hình cả hai lần.

--- S2. Hồ ly bị cắt mất các khung tiếp đất ---
Cú lao (holyThoiGianLao = 0,5 giây) kết thúc trước khi clip holy_vo chạy hết (từ khung ra=5 tới khung 14, ở 12 fps mất khoảng 0,8 giây). Khi vào pha 3, code chuyển ngay về holy_chay nên mất 3–4 khung tiếp đất.
Sửa: khi chuyển sang pha 3, nếu clip vồ chưa chạy xong thì cứ để nó chạy hết rồi mới về holy_chay. Pha 3 vẫn di chuyển chậm như cũ.

--- S3. U hồn bắn thưa hơn thiết kế ---
Trong lúc diễn uhon_ban (khoảng 1,2 giây), e.dem không bị trừ, nên khoảng cách giữa hai lần bắn thành khoảng 3,7 giây thay vì uhonChuKyBan = 2,5 giây.
Sửa: vẫn trừ e.dem trong lúc đang diễn clip bắn, để khoảng cách giữa hai lần bắt đầu bắn đúng bằng uhonChuKyBan.

Báo lại bằng tiếng Việt: đã sửa gì, commit nào, đã thử những gì (nhất là thử Play hai lần cho S1).
````
