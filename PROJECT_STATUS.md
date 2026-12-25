# Trạng thái · 25/12/2026

Mốc hiện tại: P0 trên Unity 6.3 LTS (6000.3.31f1). Đặc tả: v3. Bản tạm bằng WinForms đã bỏ, chỉ còn một game.

| Việc | Test logic | Bản Windows tự chạy kịch bản | Người thật chơi |
|---|---|---|---|
| P0.1 trận đấu, thua, thắng, chơi lại | Đạt | Đạt | Chờ Kolf |
| P0.2 hai áo, hai tóc, Kiếm Hồi Phong hai diện mạo, máu có giới hạn | Đạt | Đạt, đổi đồ liên tục cho cùng nhật ký đòn | Chờ Kolf |
| P0.3 Lục Nghi, ký ức, lưu có dự phòng, số đo khung hình | Đạt | Đạt, kể cả thoát rồi mở tiến trình mới để nạp | Chờ Kolf |
| P0.4 cảnh sạch và cảnh nhiều hiệu ứng ở 900p | | Cùng nhật ký đòn, có ảnh cả hai | Chờ Kolf |

- Test logic: 44/44. Kịch bản tự chạy trên bản Windows: 21/21, và 4/4 khi mở lại game để nạp.
- Đã xem ảnh vòng chạy đầu. Chưa xem lại ảnh sau khi sửa tủ đồ, chân dung Lục Nghi, màu nền và đèn.
- Kolf đã chơi bản tạm cùng bộ luật và nói ổn. Chưa ai chơi tay bản Unity.
- Khung hình: **chưa đo theo cách của đặc tả** (làm nóng 30 giây, ba lượt 60 giây). Lệnh đo có sẵn: `Tools\unity.ps1 -Bench`.
- Toàn bộ hình và tiếng là đồ tạm do code sinh ra (`placeholder`). Chưa có tranh thật.

## Cách làm việc

Kolf tự chơi thử game thật. Claude chạy test logic, build, rồi đưa danh sách cần thử.

## Quyết định

- Lõi chạy tick 10 ms để mọi mốc trong đặc tả (30, 130, 180, 250, 650 ms) khớp chính xác.
- Cột chặn đòn chém, đòn địch và kiếm bay ra. Kiếm bay về không bị cột chặn.
- Vùng báo đòn được cắt theo cột, nên chỗ khuyết trên hình đúng là chỗ an toàn.
- Linh lực và hồi chiêu chỉ trừ khi kiếm rời tay, nên bị ngắt lúc vận chiêu chỉ mất thời gian.
- Chỉ lưu khi không giao tranh. Bấm F5 giữa trận thì game chờ rồi tự lưu.
- Khi đòn trúng, cả hình lẫn luật cùng dừng vài chục ms, nên không bên nào được lợi thời gian.
- Trỏ chuột vào thân địch được tính là ngắm vào chân địch.
- Chân dung và tủ đồ dùng chung bộ xương với nhân vật trong trận, không vẽ riêng.
- Cảnh, cài đặt và sprite dựng từ code (`ProjectSetup.cs`) để dựng lại được từ đầu.

## Tự sáng tác

- **Ngọn đèn buộc dải trắng.** Dập đèn thì kẻ chặn bến bỏ đánh để đi thắp. Người chơi có thể chém lúc gã quay lưng, tự thắp lại trước mặt gã, hoặc bỏ qua. Lục Nghi nhớ điều cô thấy và đổi giá đò. Chờ Kolf đánh giá.

## Giả thuyết đang thử

- Kẻ chặn bến có thể dễ quá: bấm bừa nhưng luôn ngắm đúng vẫn thắng 165/200 trận mô phỏng.

## Việc kế

1. Sửa theo nhận xét của Kolf sau khi chơi bản Unity.
2. Một cảnh mẫu có tranh thật để duyệt phong cách.
3. P1: bộ sinh tên NPC (7.1a), thế lực (9.3), ba con đường (9.4).
