# Thiết kế: Gia viên, Pháp trận, Luyện đan

Bản nháp 1 · 09/12/2026 · chưa code

## 1. Nguyên tắc

1. **Cảnh giới chỉ tính bằng giờ thật.** Gia viên, pháp trận, đan dược không bao giờ cộng giờ hay đẩy cảnh giới.
2. **Mọi phần thưởng đến từ phút tập trung thật.** Không có cách nào khác để kiếm linh thạch (trừ admin F9 khi thử).
3. **Không phạt.** Bỏ việc vài ngày thì vườn "ngủ đông", cây không chết, không mất gì.
4. **Không xao nhãng.** Gia viên là một trang riêng. Màn hình chính chỉ thêm một chip số linh thạch và một dòng trạng thái pháp trận khi đang tu luyện.

## 2. Linh thạch

Linh thạch được cộng khi bấm **Lưu và xuất quan**, tính theo số phút cuối cùng được ghi (nếu bạn sửa số phút xuống thì linh thạch cũng giảm theo).

| Nguồn | Linh thạch |
|---|---|
| Mỗi phút tu luyện | 1 |
| Thưởng pháp trận | nhân theo đoạn ngồi liền dài nhất của buổi (mục 3) |
| Đạt mục tiêu ngày lần đầu trong ngày | +30 |
| Chuỗi ngày (khi đạt mục tiêu ngày) | +5 × số ngày liền, tối đa +50 |

Ví dụ: buổi 90 phút ngồi liền, pháp trận Sơ cấp, đạt mục tiêu 2 giờ, chuỗi 3 ngày: 90 × 1,3 + 30 + 15 = 162 linh thạch.

## 3. Pháp trận: Tụ Linh Trận

Pháp trận thưởng cho **tập trung sâu**: đoạn ngồi liền không bấm Tạm dừng. Tạm dừng thì đếm đoạn liền lại từ 0, nhưng đoạn dài nhất của buổi vẫn được giữ.

| Đoạn liền dài nhất | Hệ số |
|---|---|
| dưới 25 phút | × 1,0 |
| 25 phút | × 1,15 |
| 50 phút | × 1,3 |
| 90 phút | × 1,5 |

Nâng cấp pháp trận bằng linh thạch làm tăng hệ số tối đa:

| Cấp | Giá | Hệ số ở mốc 25 / 50 / 90 phút |
|---|---|---|
| Sơ cấp (có sẵn) | — | 1,15 / 1,3 / 1,5 |
| Trung cấp | 600 | 1,2 / 1,4 / 1,7 |
| Cao cấp | 2.000 | 1,25 / 1,5 / 2,0 |

Hiển thị khi đang tu luyện: dòng trạng thái thành "Đang tu luyện · Lập trình · Tụ Linh Trận 18/25 phút". Khi đạt mốc thì có tiếng chuông nhỏ và hạt linh khí bay mạnh hơn.

Buổi quá 6 giờ (quên bấm dừng) vẫn được nhân, nhưng tính theo số phút đã sửa và đoạn liền không vượt quá số phút đó.

## 4. Gia viên

- Lúc đầu có **3 ô đất**. Mở thêm bằng linh thạch, tối đa 9 ô: ô 4–6 giá 200, ô 7–9 giá 800.
- Gieo hạt tốn linh thạch. **Cây chỉ lớn theo phút tu luyện thật**: mọi cây đang trồng cùng lớn thêm đúng số phút của mỗi buổi.
- Cây qua 4 giai đoạn: hạt → mầm → cây non → chín. Chín thì bấm để thu hoạch.
- **Ngủ đông**: 3 ngày liền không tu luyện thì vườn phủ sương và hiện chữ "Gia viên đang ngủ đông". Không mất gì, tu luyện lại thì vườn tỉnh.

| Linh thảo | Mở khi đạt | Giá hạt | Cần (phút tu luyện) | Thu được |
|---|---|---|---|---|
| Ngưng Khí Thảo | Luyện Khí | 10 | 60 | 2 cây |
| Thanh Tâm Liên | Trúc Cơ | 30 | 180 | 2 cây |
| Kim Tủy Chi | Kết Đan | 60 | 360 | 2 cây |
| Hỏa Vân Quả | Nguyên Anh | 120 | 600 | 2 quả |
| Mộng Đào Hoa | Hóa Thần | 200 | 900 | 2 bông |

Linh thảo mở theo cảnh giới để có thêm cái mong chờ khi lên cảnh giới, nhưng chiều ngược lại không có: linh thảo không giúp lên cảnh giới.

## 5. Lò đan

Dùng linh thảo luyện đan. Bản đầu chỉ có đan có ích thật, không làm đan "tăng tu vi".

| Đan dược | Công thức | Tác dụng |
|---|---|---|
| Hộ Mạch Đan | 3 Ngưng Khí Thảo + 1 Thanh Tâm Liên | Tự dùng khi lỡ 1 ngày, giữ chuỗi ngày. Giữ tối đa 3 viên. |
| Tụ Linh Đan | 2 Kim Tủy Chi + 2 Thanh Tâm Liên | Buổi tiếp theo: hệ số pháp trận +0,3 (chỉ tăng linh thạch). |
| Bồi Nguyên Đan | 2 Hỏa Vân Quả + 1 Mộng Đào Hoa + 1 Kim Tủy Chi | Dùng để nâng pháp trận lên Cao cấp (thay cho một nửa giá linh thạch). |

Bản sau: đan mở trang trí gia viên (đèn lồng, suối nhỏ, hạc, đình nghỉ).

## 6. Giao diện

**Màn hình chính**
- Thanh dưới thêm nút thứ 6: **Gia viên**.
- Cạnh chip "giờ tu luyện" thêm chip nhỏ "◆ 162 linh thạch".
- Thẻ "Xuất quan!" thêm dòng: "+162 linh thạch (Tụ Linh Trận × 1,3)" và "Linh thảo lớn thêm 90 phút".

**Trang Gia viên** (toàn màn hình, nền tranh mờ phía sau)
- Đầu trang: số linh thạch, cấp pháp trận, số đan Hộ Mạch.
- Giữa: lưới ô đất 3×3. Mỗi ô: hình cây, tên, thanh "34/60 phút". Ô trống → bấm để chọn hạt. Cây chín → bấm để thu hoạch (có hiệu ứng hạt sáng).
- Dưới: hai tab **Kho** (linh thảo, đan dược) và **Lò đan** (công thức, nút Luyện).
- Nút **Nâng pháp trận**.

## 7. Hình ảnh

- **Bản đầu:** vẽ linh thảo bằng code (mỗi loại một dáng và một màu theo cảnh giới, 4 giai đoạn), để làm xong mà không cần Gemini.
- **Bản sau:** 5 tranh thủy mặc cho 5 linh thảo lúc chín và 1 tranh nền gia viên, dùng Gemini khi có lượt. Các giai đoạn hạt, mầm, cây non vẫn vẽ bằng code, chỉ giai đoạn chín dùng tranh.

## 8. Dữ liệu lưu

Thêm vào `SaveData`, file cũ vẫn mở được (giá trị mặc định):

- `stones` (linh thạch), `formationLevel`, `plotCount` (mặc định 3)
- `plots`: danh sách {loại hạt, số phút đã lớn}
- `items`: danh sách {tên, số lượng} cho linh thảo và đan dược
- `bonusDay`: ngày đã nhận thưởng mục tiêu ngày, để không nhận hai lần
- `timer.runStartTicks`, `timer.bestRunMs`: theo dõi đoạn ngồi liền của buổi đang chạy

## 9. Admin F9

Thêm vào bảng admin, chỉ để thử, có ghi chú "ghi vào dữ liệu thật":

- +500 linh thạch
- Cây lớn ngay (đủ phút)
- Xóa gia viên (về 3 ô trống, 0 linh thạch)

Riêng phần gia viên thì admin ghi thật vào file lưu (vì phải lưu mới thử được thu hoạch, luyện đan), nên mình sẽ sao lưu trước khi bạn thử.

## 10. Thứ tự làm

1. Linh thạch + pháp trận + chip trên màn hình chính + dòng trong thẻ Xuất quan.
2. Trang Gia viên: ô đất, gieo, lớn, thu hoạch, ngủ đông. Cây vẽ bằng code.
3. Lò đan + Hộ Mạch Đan giữ chuỗi.
4. Admin F9 cho gia viên.
5. Tranh Gemini cho linh thảo (khi có lượt).
