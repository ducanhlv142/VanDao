# Trạng thái · 25/12/2026

Mốc hiện tại: P0. Đặc tả: v3. Unity 6.3 LTS (6000.3.31f1) đã cài trên máy, chưa có dự án Unity.

| Việc | Logic | Bản thử hình tạm | Unity |
|---|---|---|---|
| P0.1 trận đấu, thua, thắng, chơi lại | Đạt test | Chạy được | Chưa |
| P0.2 hai áo, hai tóc, Kiếm Hồi Phong hai diện mạo, máu có giới hạn | Đạt test | Chạy được, đã xem ảnh bốn hướng | Chưa |
| P0.3 Lục Nghi, ký ức, lưu có dự phòng, số đo khung hình | Đạt test | Chạy được | Chưa |
| P0.4 cảnh sạch và cảnh nhiều hiệu ứng ở 900p | | Đã xem ảnh cả hai | Chưa |

Kết quả gần nhất: 39/39 test logic, 15/15 kiểm tra tự động của bản thử. Toàn bộ hình là hình tạm vẽ bằng code, chưa có tranh thật, chưa có âm thanh.

Bản thử đo được khoảng 50 FPS ở cảnh nhiều hiệu ứng, 1600×900, trong 15 giây trên laptop của Kolf. Nó vẽ bằng CPU nên không nói gì về hiệu năng của bản Unity.

## Quyết định

- Lõi chạy tick 10 ms để mọi mốc trong đặc tả (30, 130, 180, 250, 650 ms) khớp chính xác.
- Cột chặn đòn chém, đòn địch và kiếm bay ra. Kiếm bay về không bị cột chặn.
- Linh lực và hồi chiêu chỉ trừ khi kiếm rời tay, nên bị ngắt lúc vận chiêu chỉ mất thời gian.
- Chỉ lưu khi không giao tranh. Bấm F5 giữa trận thì game chờ rồi tự lưu.

## Tự sáng tác

- **Ngọn đèn buộc dải trắng.** Dập đèn thì kẻ chặn bến bỏ đánh để đi thắp. Người chơi có thể chém lúc gã quay lưng, tự thắp lại trước mặt gã, hoặc bỏ qua. Lục Nghi nhớ điều cô thấy và đổi giá đò. Đã kiểm logic, chờ Kolf đánh giá cảm giác.

## Giả thuyết đang thử

- Kẻ chặn bến có thể dễ quá: bấm bừa nhưng luôn ngắm đúng vẫn thắng 165/200 trận mô phỏng.

## Việc kế

1. Dự án Unity 2D (URP 2D, Input System) dùng chung lõi, dựng lại P0.1 đến P0.3.
2. Đo khung hình bằng Windows Player ở 900p.
3. Một cảnh mẫu có tranh thật để duyệt phong cách.
