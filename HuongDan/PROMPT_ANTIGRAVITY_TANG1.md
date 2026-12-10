# Prompt cho Antigravity — Tầng 1: làm mỗi trận đáng chơi

Có 2 phần:
- **Phần 1:** prompt ảnh, dán vào **Gemini app** (gemini.google.com) để tạo ảnh yêu ma.
- **Phần 2:** prompt việc code, dán vào **Antigravity**.

Làm Phần 1 trước. Có ảnh rồi mới chuyển sang Phần 2 (thiếu ảnh code vẫn chạy được, yêu ma sẽ hiện tạm bằng vết mực).

---

## Phần 1 — Prompt ảnh yêu ma (Gemini app)

**Cách làm:**
- Mỗi lần tạo, **đính kèm ảnh `NguonAnh/chibi_dung.png`** để Gemini vẽ cùng nét với nhân vật chính, rồi dán một prompt bên dưới.
- Tải ảnh về và lưu vào `MacKiemTuTien/NguonAnh/` với đúng tên ghi ở mỗi mục.
- Nếu ảnh có màu xanh lá trên người yêu ma, có bóng đổ hoặc có chữ, tạo lại.

**Câu chung**, dán ở đầu mọi prompt:

> Use the attached character image only as the ART STYLE reference: same chibi proportions, same clean dark line art, same soft flat cel shading and bright colors. Draw ONE new creature described below, full body, facing right, centered, filling about 70% of the image height. Background: solid flat pure green #00FF00, no gradient, no ground, no shadow, no text, no frame, no other objects. The creature must not contain any green color.

**Từng con** (dán sau câu chung):

1. **`yeuma_mucyeu.png`** — Mực yêu, con thường, đuổi theo người chơi:
   > A small round ink spirit made of black ink with soft wispy edges, two glowing red eyes, a tiny angry mouth, little ink droplets floating around it. Cute but menacing.

2. **`yeuma_holy.png`** — Hồ ly yêu, lấy đà rồi lao tới:
   > A chibi fox demon with orange-red fur, three fluffy tails, sharp purple eyes, crouching low ready to pounce, a small dark-red talisman tag on its forehead.

3. **`yeuma_cuongthi.png`** — Cương thi, chậm, máu trâu, có khiên:
   > A chibi jiangshi (Chinese hopping vampire) in a dark blue Qing official robe and round hat, arms stretched straight forward, a yellow paper talisman with red symbols on its forehead, pale blue-grey skin, holding a cracked bronze round shield.

4. **`yeuma_uhon.png`** — U hồn, đứng xa bắn quỷ hỏa:
   > A chibi ghost spirit with a pale white-violet translucent body, a long wispy tail instead of legs, hollow dark eyes, floating purple ghost-fire flames around its hands.

5. **`yeuma_docoa.png`** — Độc oa, chết thì nổ ra độc:
   > A fat chibi poison toad with purple and yellow spotted skin, a bulging throat sac, big round orange eyes, small poison bubbles rising from its back.

6. **`yeuma_matuong.png`** — Ma tướng, yêu ma tinh anh (to, hiếm, rơi rương):
   > A chibi demon general in black and crimson lacquered armor, two curved horns, a flowing dark red cape, glowing red eyes, holding a large guan dao halberd. Larger and more imposing than a normal chibi.

7. **`ruong.png`** — rương báu:
   > A small ornate Chinese treasure chest, dark red lacquer with gold corner trims and a gold lock, slightly open with golden light glowing out.

---

## Phần 2 — Prompt việc code (Antigravity)

Mở thư mục `MacKiemTuTien` trong Antigravity, rồi dán **toàn bộ khung dưới đây** vào ô chat của agent:

````text
Bạn đang làm tiếp game Unity "Mặc Kiếm Tu Tiên" trong thư mục này. Đọc kỹ phần BỐI CẢNH và QUY TẮC trước khi sửa gì.

=== BỐI CẢNH ===
- Unity 6000.6.10f1, URP 2D. Game survivors-like góc nhìn từ trên: nhân vật tự phóng kiếm, người chơi né bằng WASD, lên tầng thì chọn công pháp. Trụ 300 giây là độ kiếp thành công.
- Toàn bộ game dựng bằng code, không dùng prefab. Scene chỉ có một GameObject "TranDau"; menu Editor "Mặc Kiếm/Dựng cảnh trận đấu" (Assets/Editor/DungCanh.cs) dựng lại scene.
- Namespace MacKiem. Tên biến và hàm bằng tiếng Việt không dấu; chữ hiển thị trong game bằng tiếng Việt có dấu.
- Các file chính trong Assets/Scripts:
  - TranDau.cs (~590 dòng): trạng thái trận (enum TrangThai { Cho, Choi, ChonCongPhap, TamDung, Thang, Thua }), yêu ma (class Quai, list `en`, hàm Spawn(), Hurt()), phi kiếm (class Kiem, list `shots`), sét (Bolt), linh khí (class Linh, list `orbs`), LevelUp(), Choose(id), EndRun(won).
    - Công pháp: mảng sk[] với chỉ số KIEM=0, LOI=1, TRAN=2, HUT=3, THAN=4; tên và mô tả trong mảng SK; tầng tối đa là 5.
    - Đối tượng dùng ObjectPool (poolQ, poolK, poolL, poolV, poolN...).
    - Thứ tự vẽ: sortingOrder = Order(y) = -y*80.
    - Hiện tại khi T >= thoiGianDoKiep thì gọi EndRun(true) (thắng ngay).
  - NhanVat.cs: nhân vật chính diễn chuỗi khung cắt từ video (Resources/NhanVat/*.png + hoat_anh.json). Có Play("slash"/"cast"/"hurt"). KHÔNG sửa file này và thư mục Resources/NhanVat.
  - GiaoDien.cs: toàn bộ UI uGUI dựng bằng code: HUD, bảng chọn công pháp ShowPick(List<int> ids), Toast(text), Flash(color, a), màn kết thúc. Font lấy từ font Windows qua OsFont().
  - VeMuc.cs: vẽ sprite bằng code (Blob, Splat, Glow, Ring, Crescent...). Palette.cs: bảng màu (Giay, Muc, Son, Ngoc, Vang...). AmThanh.cs: âm thanh tổng hợp bằng code, phát bằng am.Phat(clip, vol, ...).
- Tools/tach_nen_anh.py: tách nền xanh, xóa watermark Gemini, cắt sát, thu nhỏ.
  Dùng: python Tools/tach_nen_anh.py <nguồn> <đích> <chiều cao px>
- Ảnh gốc nằm trong NguonAnh/ (đã bị git bỏ qua).

=== QUY TẮC ===
1. Trước khi sửa, chạy `git status`. Nếu có thay đổi chưa commit thì dừng lại và hỏi tôi. Làm xong MỖI mục A, B, C thì commit riêng một lần, message tiếng Việt mô tả việc đã làm.
2. Không xóa hay sửa: NguonAnh/, Assets/Resources/NhanVat/, NhanVat.cs, ProjectSettings/ (trừ khi tôi đồng ý), Packages/manifest.json. Không cài package mới khi chưa hỏi tôi.
3. Giữ đúng phong cách code hiện có: dựng bằng code, dùng pool cho thứ sinh ra nhiều, dùng Palette cho màu, giữ chú thích tiếng Việt.
4. Mọi con số cân bằng (máu, tốc độ, sát thương, thời gian) đưa ra thành biến public có [Tooltip] tiếng Việt, để tôi chỉnh trong Inspector.
5. Ảnh yêu ma tải bằng Resources.Load<Texture2D>("YeuMa/<id>"). Nếu chưa có ảnh thì dùng lại vết mực VeMuc.Blob như hiện tại, để game luôn chạy được.
6. Sau mỗi mục, mở Unity xem Console không có lỗi đỏ, rồi bấm Play chơi thử khoảng 1 phút. Nếu không mở được Unity, nói rõ là chưa kiểm tra.
7. Không làm những gì nằm ngoài các mục dưới đây. Có gì chưa rõ thì hỏi tôi trước.

=== VIỆC CẦN LÀM ===

--- A. Ảnh và năm loại yêu ma có hành vi khác nhau ---
A0. Với mỗi file NguonAnh/yeuma_*.png và NguonAnh/ruong.png đang có, chạy tach_nen_anh.py, xuất ra Assets/Resources/YeuMa/<tên bỏ "yeuma_">.png, cao 256 px (ma tướng 320 px, rương 160 px). Đặt import: Sprite (Single), không mipmap, Bilinear, Clamp. Có thể thêm một AssetPostprocessor cho thư mục /Resources/YeuMa/, giống Assets/Editor/NhapManhNhanVat.cs.
A1. Tạo bảng dữ liệu loại yêu ma (class LoaiQuai: id, tên, hp gốc, hp tăng theo thời gian, tốc độ, sát thương, bán kính, hành vi) và chuyển Spawn() sang chọn loại theo thời gian trận:
    - mucyeu "Mực yêu": đuổi thẳng (giống quái hiện tại). Xuất hiện từ đầu.
    - holy "Hồ ly yêu": đuổi; khi cách người chơi dưới 5 đơn vị thì đứng lại rung 0,6 giây (báo trước), rồi lao thẳng gấp 3 tốc độ trong 0,5 giây; nghỉ 2 giây rồi lặp lại. Từ giây 30.
    - cuongthi "Cương thi": chậm, máu gấp 4. Khiên chặn 50% sát thương phi kiếm đánh từ phía trước mặt nó; sét vẫn đánh đủ. Từ giây 60.
    - uhon "U hồn": giữ khoảng cách 6–7 đơn vị, cứ 2,5 giây bắn một quả quỷ hỏa bay chậm (tốc độ 4), người chơi né được. Quả cầu sống 4 giây, trúng thì mất máu, có pool riêng. Từ giây 90.
    - docoa "Độc oa": chết thì để lại vũng độc màu tím, bán kính 1,4, tồn tại 3 giây, đứng trong đó mất máu mỗi giây. Từ giây 120.
    Tỉ lệ xuất hiện tăng dần theo thời gian; đến phút 4, Mực yêu vẫn chiếm khoảng 40%.
A2. Hiển thị: dùng sprite từ Resources/YeuMa. Quay mặt theo hướng di chuyển bằng flipX (ảnh gốc nhìn sang phải). Thêm nhịp nhún nhẹ bằng code (scale y dao động) để không bị cứng. Vẫn giữ hiệu ứng trúng đòn và tan thành vết mực khi chết.
A3. Yêu ma tinh anh "Ma tướng": từ giây 75, cứ khoảng 60 giây xuất hiện một con. Máu gấp 15 Mực yêu cùng thời điểm, to gấp 2, có vòng hào quang đỏ dưới chân, thanh máu nhỏ trên đầu. Chết thì rơi rương (ảnh ruong.png). Nhặt rương thì mở bảng chọn công pháp miễn phí, không tính lên tầng.

--- B. Boss Độ Kiếp: Cửu Cửu Lôi Kiếp ---
B1. Khi T >= thoiGianDoKiep thì KHÔNG thắng ngay nữa. Thay vào đó vào giai đoạn Lôi Kiếp: ngừng sinh yêu ma mới, màn hình tối dần, HUD hiện "Lôi kiếp 1/9".
B2. Chín đạo lôi, mỗi đạo cách nhau khoảng 5 giây. Mỗi đạo gồm nhiều vòng tròn cảnh báo màu vàng trên mặt đất (hiện 1,2 giây, viền nhấp nháy), sau đó sét đánh xuống đúng vòng tròn đó. Trúng thì mất nhiều máu. Đạo sau nhiều vòng hơn, đạo thứ 9 phủ gần kín màn hình, chỉ chừa vài khe để né. Dùng lại hàm Bolt và hiệu ứng sét có sẵn cho phần hình ảnh.
B3. Qua hết đạo thứ 9 mà còn sống thì EndRun(true) kèm hiệu ứng đột phá lớn. Chết giữa chừng thì thua như bình thường. Màn kết thúc ghi đã qua bao nhiêu đạo lôi.
B4. Thêm biến public để test nhanh: batDauLoiKiepNgay (bool) — bật thì Lôi Kiếp bắt đầu sau 10 giây.

--- C. Công pháp tiến hóa ---
C1. Thêm 2 công pháp tiến hóa, chỉ xuất hiện trong bảng chọn khi đủ điều kiện, có viền và tên màu vàng (Palette.Vang) để nổi bật:
    - "Vạn Kiếm Quy Tông": cần Phi kiếm tầng 5 và Kiếm trận từ tầng 1. Thay phi kiếm thường bằng mưa kiếm: cứ 1,2 giây, 8–12 thanh kiếm từ trên trời cắm xuống các yêu ma ngẫu nhiên trong tầm nhìn.
    - "Cửu Thiên Lôi Ngục": cần Ngũ Lôi Chính Pháp tầng 5 và Tụ Linh Quyết từ tầng 1. Sét nảy dây chuyền sang 5 yêu ma gần nhau, mỗi lần nảy giảm 15% sát thương.
C2. Khi chọn tiến hóa: Toast "Tiến hóa: <tên>!", Flash vàng, rung màn hình. Bảng công pháp trên HUD hiện tên mới.
C3. Khi mọi công pháp đã tầng 5 và không còn tiến hóa nào, lên tầng sẽ hồi 30% khí huyết thay vì mở bảng chọn.

=== KHI XONG ===
Báo lại cho tôi bằng tiếng Việt:
- Đã làm gì ở từng mục, và các commit.
- Những biến mới chỉnh được trong Inspector.
- Đã kiểm tra những gì và còn gì chưa kiểm tra.
````

---

## Mẹo khi dùng Antigravity

- **Mỗi lần chỉ giao một mục** (A, rồi B, rồi C) nếu agent làm rối. Dán cả khung, nhưng nói thêm "chỉ làm mục A trước".
- **Nếu nó làm hỏng:** mọi thứ trước khi giao việc đã được đánh dấu bằng tag git `truoc-antigravity`. Quay lại bằng `git reset --hard truoc-antigravity`, nhưng lệnh này xóa mọi thay đổi chưa commit, nên hỏi mình trước khi chạy.
- **Build bản chơi thử:** trong Unity chọn File > Build Profiles > Windows > Build, xuất vào thư mục `Build/`.
