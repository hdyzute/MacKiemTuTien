---
name: cat-khung-yeuma
description: Cắt video Gemini nền xanh thành chuỗi ảnh động cho yêu ma trong game Mặc Kiếm Tu Tiên. Tách nền, xóa watermark, tìm đoạn lặp liền, xuất PNG vào Assets/Resources/YeuMa và ghi file hoat_anh_yeuma.json (số khung, fps, điểm neo). Dùng khi có video yêu ma mới (bay, chạy, nhảy, vồ, bắn, chém) cần đưa vào game.
---

# Cắt khung video yêu ma

Skill này biến một video Gemini (1280x720, 24 fps, nền xanh lá) thành các ảnh PNG trong suốt `<tên_clip>_00.png`, `_01.png`... và một dòng mô tả trong `Assets/Resources/YeuMa/hoat_anh_yeuma.json`. Mọi việc nặng do script `scripts/cat_khung.py` làm. Bạn chỉ cần chọn đúng đoạn video và kiểm tra ảnh xem trước.

## 0. Chuẩn bị

- Chạy mọi lệnh từ thư mục gốc dự án `MacKiemTuTien`.
- Cần `ffmpeg` trong PATH và Python có `numpy pillow scipy`. Kiểm tra bằng:
  `python .agents/skills/cat-khung-yeuma/scripts/cat_khung.py -h`
  Nếu thiếu thư viện thì `pip install numpy pillow scipy`.
- Thư mục `Temp/` của Unity được git bỏ qua: để ảnh xem trước vào `Temp/xem_truoc/`.
- KHÔNG sửa hay xóa ảnh tĩnh có sẵn (`mucyeu.png`, `holy.png`...). Đó là ảnh dự phòng khi thiếu clip.

## 1. Đặt tên và lưu video gốc

Chép (không di chuyển) từng video vào `NguonAnh/` với tên `video_<id>_<động tác>.mp4`. Tên clip trong game là `<id>_<động tác>`:

| Yêu ma | id | Động tác (tên clip) | Loại |
|---|---|---|---|
| Mực yêu | mucyeu | `mucyeu_bay` | lặp |
| Hồ ly yêu | holy | `holy_chay`, `holy_vo` | lặp, đánh |
| Cương thi | cuongthi | `cuongthi_nhay` | lặp |
| U hồn | uhon | `uhon_bay`, `uhon_ban` | lặp, đánh |
| Độc oa | docoa | `docoa_nhay` | lặp |
| Ma tướng | matuong | `matuong_di`, `matuong_chem` | lặp, đánh |

Không chắc video là con gì thì chạy bước 2 rồi mở ảnh ra xem.

## 2. Xem video

```
python .agents/skills/cat-khung-yeuma/scripts/cat_khung.py xem NguonAnh/video_holy_chay.mp4 Temp/xem_truoc/xem_holy_chay.png --buoc 3
```

Mở ảnh ra xem. Mỗi ô có số khung ở góc trái trên. Tìm và ghi lại:
- Đoạn nào con vật giữ đúng màu và nét như ảnh gốc, chưa bị biến dạng hay đổi màu.
- Với clip đánh: khung bắt đầu (tư thế nghỉ), khung ra đòn, khung kết thúc.

## 3a. Clip lặp (bay, chạy, nhảy, đi): tìm đoạn nối liền

```
python .agents/skills/cat-khung-yeuma/scripts/cat_khung.py vong NguonAnh/video_holy_chay.mp4 --min 12 --max 60
```

- Lấy dòng đầu tiên có nhãn `(liền)`: chu kỳ `P` khung, bắt đầu từ khung `S`.
- Chọn `--buoc` để clip có 8 đến 14 khung: `buoc = round(P / 12)`, tối thiểu 1.
- Xuất với `--tu S --den S+P-buoc`. Không lấy khung `S+P` vì nó trùng khung đầu, vòng lặp sẽ khựng.
- Nếu không có dòng nào `(liền)`:
  - Chạy lại `vong` với `--tu/--den` giới hạn trong đoạn video đẹp nhất ở bước 2.
  - Hoặc đổi `--min/--max` quanh chu kỳ bạn đếm được bằng mắt.
  - Vẫn không được thì lấy ứng viên `(tạm)` và ghi rõ trong báo cáo.

## 3b. Clip đánh (vồ, bắn, chém): chọn bằng mắt

- Lấy một lượt đánh trọn vẹn: tư thế nghỉ, lấy đà, ra đòn, rồi thu về. Dùng `--buoc 2`, được khoảng 10 đến 16 khung.
- `--ra` là số thứ tự của khung ra đòn TRONG CLIP: `ra = (khung_ra_trong_video - tu) / buoc`. Game dùng mốc này để tung đòn đúng lúc.
- U hồn bắn: dừng clip ngay sau khi quả cầu lửa rời tay. Không lấy những khung quả cầu bay đi hoặc tan ra, vì game có code bắn đạn riêng.
- Hồ ly vồ: lấy đoạn từ lúc cúi người lấy đà đến lúc tiếp đất. `--ra` là khung bắt đầu bật lên.

## 4. Xuất

```
python .agents/skills/cat-khung-yeuma/scripts/cat_khung.py xuat NguonAnh/video_holy_chay.mp4 --ten holy_chay --tu 198 --den 217 --buoc 2 --xem-truoc Temp/xem_truoc/holy_chay.png
```

- `--cao`: 256 cho yêu ma thường, 320 cho Ma tướng. Phải khớp với ảnh tĩnh có sẵn.
- `--ra`: chỉ dùng cho clip đánh, mặc định -1.
- Mặc định script ghi vào `Assets/Resources/YeuMa/` và `Assets/Resources/YeuMa/hoat_anh_yeuma.json`. Xuất lại cùng `--ten` thì ghi đè ảnh cũ và dòng json cũ của clip đó.
- Script in ra mức nối vòng lặp: `liền`, `tạm` hoặc `giật`. Với clip lặp mà ra `giật` thì quay lại bước 3a.

## 5. Kiểm tra ảnh xem trước (bắt buộc, mở ảnh ra xem)

Ảnh xem trước đặt các khung trên nền giấy của game. Đường đỏ dọc là điểm neo ngang, đường đỏ ngang là chân. Kiểm tra từng ý:
1. Không còn mảng hay viền xanh lá, không có ngôi sao watermark.
2. Không có góc vuông bị cắt mất: tay, vũ khí, lửa phải liền.
3. Con vật không bị cắt ở mép ảnh.
4. Màu và nét giống ảnh tĩnh trong `Assets/Resources/YeuMa/`. Nếu video bị đổi màu ở một đoạn thì chọn đoạn khác.
5. Đường đỏ ngang nằm ở chân hoặc đáy con vật ở khung 0.

Có lỗi thì chọn lại đoạn khác hoặc báo lại cho người dùng. Không sửa ảnh bằng tay.

**Giới hạn đã biết:** quầng sáng của hiệu ứng năng lượng (lửa U hồn) còn một viền tối mờ, vì video tự vẽ nền tối quanh quầng sáng. Ở cỡ trong game thì chấp nhận được, không cần xử lý.

## 6. File json (cho người viết code)

`hoat_anh_yeuma.json` có dạng `{ "clips": [ {...}, ... ] }` (JsonUtility của Unity đọc được). Mỗi clip gồm:
- `ten`: tên clip; ảnh là `Resources/YeuMa/<ten>_00` ... `<ten>_<n-1>`.
- `n`: số khung. `fps`: tốc độ gốc, đúng nhịp như trong video.
- `px`, `py`: điểm neo (0 đến 1, tính từ góc trái dưới), dùng làm pivot của Sprite.
- `cao`: chiều cao con vật tính bằng pixel ở khung 0. Tạo Sprite với `pixelsPerUnit = cao` thì con vật cao đúng 1 đơn vị, giống ảnh tĩnh hiện tại.
- `ra`: khung ra đòn (-1 nếu clip lặp).
- `nguon`, `khung`: video nguồn và đoạn đã cắt, để làm lại khi cần.

Ảnh trong `Resources/YeuMa/` tự được import dạng Sprite nhờ `Assets/Editor/NhapAnhYeuMa.cs`.

## 7. Kết thúc

- Commit ảnh PNG, file `.meta`, và `hoat_anh_yeuma.json`. Không commit `NguonAnh/` hay `Temp/`.
- Báo lại cho người dùng một bảng: tên clip, video nguồn, đoạn khung, số khung, fps, mức nối, và vấn đề gặp phải.
