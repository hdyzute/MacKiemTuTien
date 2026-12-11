# Prompt giao việc: hoạt ảnh yêu ma

Có 2 phần. Giao **Phần A** trước. Khi Antigravity báo xong và bạn đã xem ảnh, giao tiếp **Phần B**.
Skill nằm sẵn trong dự án ở `.agents/skills/cat-khung-yeuma/`, Antigravity tự nạp khi mở thư mục `MacKiemTuTien`.

---

## Phần A — Cắt khung 8 video

````text
Dùng skill cat-khung-yeuma (.agents/skills/cat-khung-yeuma/SKILL.md) để đưa 8 video yêu ma vào game. Đọc kỹ SKILL.md trước khi làm.

Quy tắc như mọi lần: chạy git status trước; nếu có thay đổi chưa commit thì dừng lại hỏi tôi. Không sửa code C# trong phần này. Không xóa ảnh tĩnh có sẵn trong Assets/Resources/YeuMa.

Video nằm trong C:\Users\ADMIN\Downloads. Người quản lý dự án đã xem và xác định từng video như sau:
| File trong Downloads | Chép vào NguonAnh/ thành | Tên clip |
|---|---|---|
| gemini_generated_video_9d343831.mp4 | video_mucyeu_bay.mp4 | mucyeu_bay |
| gemini_generated_video_2d6fec06.mp4 | video_holy_chay.mp4 | holy_chay |
| gemini_generated_video_cc835394.mp4 | video_holy_vo.mp4 | holy_vo |
| gemini_generated_video_1a1ff4ad.mp4 | video_cuongthi_nhay.mp4 | cuongthi_nhay |
| gemini_generated_video_fd9b60cf.mp4 | video_uhon_bay.mp4 | uhon_bay |
| gemini_generated_video_ddb00eb6.mp4 | video_uhon_ban.mp4 | uhon_ban |
| gemini_generated_video_41602fda.mp4 | video_docoa_nhay.mp4 | docoa_nhay |
| gemini_generated_video_c2b2a64c.mp4 | video_matuong_di.mp4 | matuong_di |
Chưa có video matuong_chem: bỏ qua clip đó.

Thông số đã thử và cho kết quả tốt (dùng được luôn; vẫn phải mở ảnh xem trước để kiểm tra):
- mucyeu_bay: --tu 148 --den 177 --buoc 3
- holy_chay: --tu 198 --den 217 --buoc 2
- cuongthi_nhay: --tu 135 --den 157 --buoc 2
- uhon_ban: --tu 74 --den 100 --buoc 2 --ra 8
- matuong_di: --tu 132 --den 184 --buoc 4 --cao 320
Ba clip còn lại (holy_vo, uhon_bay, docoa_nhay): tự tìm thông số theo SKILL.md.

Khi xong: commit một lần "Thêm chuỗi khung hoạt ảnh yêu ma" (ảnh, .meta, hoat_anh_yeuma.json). Báo lại bằng tiếng Việt theo bảng ở mục 7 của SKILL.md, kèm đường dẫn các ảnh xem trước trong Temp/xem_truoc/.
````

---

## Phần B — Gắn hoạt ảnh vào yêu ma (code)

````text
Gắn các chuỗi khung trong Assets/Resources/YeuMa/hoat_anh_yeuma.json vào yêu ma trong TranDau.cs. Đọc mục 6 của .agents/skills/cat-khung-yeuma/SKILL.md để hiểu định dạng json.

Quy tắc: git status trước; một commit cho phần này; không đụng NhanVat.cs, Resources/NhanVat, NguonAnh, ProjectSettings. Thông số mới là biến public có Tooltip tiếng Việt.

1. Nạp json một lần (giống cách TaiAnhYeuMa đang cache). Với mỗi clip, tạo Sprite[] bằng Sprite.Create với pivot (px, py) và pixelsPerUnit = cao. Con vật sẽ cao 1 đơn vị, giống ảnh tĩnh hiện tại, nên giữ nguyên công thức scale s = e.r * 2.8. Cache theo tên clip. Clip hoặc ảnh nào thiếu thì dùng ảnh tĩnh như bây giờ, game không được lỗi.
2. Mỗi Quai có thêm: clip đang chạy, thời gian trong clip, và độ lệch pha ngẫu nhiên lúc sinh ra, để cả bầy không cử động giống hệt nhau. Mỗi khung trong Draw: chỉ số khung = (int)(thời gian * fps * tocDoHoatAnh) (biến public tocDoHoatAnh = 1). Clip lặp thì quay vòng (% n). Clip đánh thì chạy một lượt rồi quay về clip lặp.
3. Chọn clip theo loại và trạng thái:
   - mucyeu → mucyeu_bay; cuongthi → cuongthi_nhay; docoa → docoa_nhay; uhon → uhon_bay; holy → holy_chay; Ma tướng → matuong_di.
   - Hồ ly: khi vào pha 1 (rung báo) thì chạy holy_vo từ khung 0 và giữ ở khung ra-1 cho tới hết pha 1. Pha 2 (lao) chạy tiếp từ khung ra tới hết clip. Pha 3 và pha 0 dùng holy_chay. Khi đang dùng clip vồ thì bỏ hiệu ứng rung lắc vị trí, chỉ giữ ánh đỏ.
   - U hồn: tới lượt bắn thì chạy uhon_ban từ khung 0. Quả quỷ hỏa chỉ được sinh ra khi clip chạy tới khung ra (giống cách phi kiếm của người chơi chờ ReleaseDelay); vị trí sinh là phía trước mặt U hồn. Bắn xong quay về uhon_bay.
   - Ma tướng: chưa có matuong_chem thì chỉ dùng matuong_di. Nếu sau này json có matuong_chem thì cứ 3 giây, khi cách người chơi dưới 2,5 đơn vị, chạy clip chém một lượt (chỉ là hình ảnh, sát thương giữ như cũ).
4. Khi một yêu ma dùng chuỗi khung, giảm độ nhún bằng code (biến nhun trong Draw) xuống 1/3, vì video đã có chuyển động. Giữ flipX theo e.face, giữ màu ửng đỏ khi trúng đòn, thanh máu và hào quang của Ma tướng.
5. Hiệu năng: không tạo Sprite trong Update; không cấp phát bộ nhớ mỗi khung cho cả bầy 380 con.
6. Kiểm tra: không lỗi Console; chơi thử khoảng 3 phút với T (tự di chuyển). Chú ý Hồ ly vồ, U hồn bắn (quả cầu phải ra đúng lúc vung tay), và Ma tướng xuất hiện ở giây 75.

Báo lại bằng tiếng Việt: đã làm gì, commit nào, biến mới trong Inspector, đã thử gì, còn gì chưa thử.
````
