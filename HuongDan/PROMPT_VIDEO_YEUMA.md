# Prompt video animation cho yêu ma (Gemini, tạo video từ ảnh)

**Cách làm:**
- Mỗi video: đính kèm **ảnh gốc nền xanh** của con đó, tức ảnh Gemini tạo ra lúc đầu (chắc còn trong thư mục Downloads). Không dùng ảnh đã tách nền trong `Assets/Resources/YeuMa`. Sau đó dán **câu chung**, rồi dán **câu chuyển động** của con đó.
- Lưu video vào `MacKiemTuTien/NguonAnh/` đúng tên ghi ở mỗi mục. Chép luôn ảnh gốc nền xanh vào `NguonAnh/` (ví dụ `yeuma_holy.png`) để sau này làm lại được.
- Lượt tạo video mỗi ngày có hạn, nên làm theo thứ tự ưu tiên bên dưới. Con xuất hiện nhiều nhất làm trước.
- Xem lại video trước khi gửi mình, tạo lại nếu:
  - Màu bị đổi (tối hơn, "thật" hơn ảnh gốc). Lỗi này từng gặp với video niệm chú cũ.
  - Con vật đi ra khỏi giữa khung hình.
  - Camera bị zoom hoặc lia.
  - Nền không còn xanh đều.

**Câu chung** (dán đầu mọi prompt):

> Animate the attached image. Keep the creature EXACTLY as in the image: same design, same colors, same clean line art, same flat cel shading, same size. No lighting change, no color shift, no new details, no realism. The camera is completely static: no zoom, no pan, no shake. The creature stays in the center of the frame and moves IN PLACE (it does not travel across the frame), keeping the same facing direction as in the image the whole time. The background stays solid flat pure green #00FF00 for the entire video: no shadow, no ground, no dust, no text. The motion cycle repeats continuously for the whole video so it can loop seamlessly.

---

## Thứ tự ưu tiên

**1. Mực yêu, `video_mucyeu_bay.mp4`** (con thường gặp nhất)
> Motion: it floats and bobs up and down slowly like a blob of ink, its round body gently squashes and stretches, the ink tendrils at its edges wave softly as if underwater, its red eyes blink once in a while.

**2. Hồ ly yêu, `video_holy_chay.mp4`**
> Motion: it runs in place with a quick trotting gait, the four legs moving in a clear repeating run cycle, its three fluffy tails swaying behind it, ears bouncing slightly.

**3. Hồ ly yêu, `video_holy_vo.mp4`** (lấy đà rồi vồ)
> Motion: it crouches low and wiggles its hips for about one second, then pounces with a short quick leap forward and up, lands, and returns to its starting spot. Repeat this crouch-and-pounce cycle.

**4. Cương thi, `video_cuongthi_nhay.mp4`**
> Motion: it hops in place with both feet together in small stiff jumps like a Chinese hopping vampire, arms staying stretched straight forward, the paper talisman on its forehead flapping with each hop, the bronze shield staying in its hand.

**5. U hồn, `video_uhon_bay.mp4`**
> Motion: it floats up and down gently, its wispy ghost tail and wide sleeves flowing softly, the small purple flames in its hands flickering.

**6. U hồn, `video_uhon_ban.mp4`** (bắn quỷ hỏa)
> Motion: it pulls its hands back, the purple ghost flames in its hands grow bigger and brighter, then it thrusts both hands forward as if throwing, the flames flare once and shrink back to small, then it floats calmly again. Repeat this cycle. The flames stay attached to its hands and never leave the frame.

**7. Độc oa, `video_docoa_nhay.mp4`**
> Motion: it hops in place like a toad: squat down, small heavy jump, land with a soft wobble of its fat belly. Its throat sac slowly inflates and deflates, and a few small poison bubbles rise from its back and pop.

**8. Ma tướng, `video_matuong_di.mp4`**
> Motion: it marches in place with slow heavy steps, its dark red cape flowing behind it, its armor plates moving slightly, the guan dao held upright at its side.

**9. Ma tướng, `video_matuong_chem.mp4`**
> Motion: it raises the guan dao high, then swings it down in one heavy diagonal slash, then returns to its ready stance. Repeat this cycle with a short pause between slashes. The weapon stays fully inside the frame.

---

## Sau khi có video

Gửi mình tên các video đã tải xong. Mình sẽ:
1. Cắt khung, tách nền, tìm đoạn lặp liền.
2. Xuất vào `Assets/Resources/YeuMa/`, kèm file mô tả tốc độ khung.
3. Viết prompt cho Antigravity gắn chuỗi khung vào yêu ma: di chuyển dùng vòng lặp, Hồ ly lấy đà và vồ dùng clip vồ, U hồn bắn và Ma tướng chém dùng clip đánh.
