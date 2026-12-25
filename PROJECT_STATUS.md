# Trạng thái · 25/12/2026

Mốc hiện tại: P0 trên Unity 6.3 LTS (6000.3.31f1). Đặc tả: v3. Bản tạm bằng WinForms đã bỏ, chỉ còn một game.

| Việc | Test logic | Bản Windows tự chạy kịch bản | Người thật chơi |
|---|---|---|---|
| P0.1 trận đấu, thua, thắng, chơi lại | Đạt | Đạt | Kolf đã chơi, tìm ra lỗi biển thắng kẹt lại |
| P0.2 hai áo, hai tóc, Kiếm Hồi Phong hai diện mạo, máu có giới hạn | Đạt | Đạt, đổi đồ liên tục cho cùng nhật ký đòn | Chờ Kolf |
| P0.3 Lục Nghi, ký ức, lưu có dự phòng, số đo khung hình | Đạt | Đạt, kể cả thoát rồi mở tiến trình mới để nạp | Chờ Kolf |
| P0.4 cảnh sạch và cảnh nhiều hiệu ứng ở 900p | | Cùng nhật ký đòn, có ảnh cả hai | Chờ Kolf |

- Test logic: 49/49. Kịch bản tự chạy trên bản Windows trước khi sửa lỗi hòa ước: 21/21, và 4/4 khi mở lại game để nạp. Chưa chạy lại sau khi sửa.
- Đã xem ảnh vòng chạy đầu. Chưa xem lại ảnh sau khi sửa tủ đồ, chân dung Lục Nghi, màu nền và đèn.
- Kolf đã chơi tay bản Unity ngày 25/12/2026 và nói "ok r". Chưa có nhận xét riêng cho tủ đồ, chân dung Lục Nghi, lưu và nạp.
- Khung hình trên máy của Kolf, đọc từ màn F3 khi chơi thật, 1600×900, cảnh nhiều hiệu ứng: trung bình 143,9 FPS, 1% low 132,8, p95 7,0 ms, p99 7,0 ms, chậm nhất 13,9 ms trên 3600 khung. Đây là một lần chụp, **chưa đo theo cách của đặc tả** (làm nóng 30 giây, ba lượt 60 giây). Lệnh đo có sẵn: `Tools\unity.ps1 -Bench`.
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

- **Ngọn đèn buộc dải trắng.** Dập đèn thì kẻ chặn bến bỏ đánh để đi thắp. Người chơi có thể chém lúc gã quay lưng, tự thắp lại trước mặt gã, hoặc bỏ qua. Lục Nghi nhớ điều cô thấy và đổi giá đò. Kolf đã tự tìm ra cách thắp đèn.
- **Một lần lỡ tay.** Hòa xong gã ra đứng canh đèn và đỡ nhát đầu tiên nhắm vào gã hoặc vào đèn. Nhát thứ hai mới là phản. Lý do: Kolf thắp đèn, theo đà chém thêm một nhát, đèn tắt và trận mở lại mà không hiểu vì sao. Chờ Kolf thử lại.

## Giả thuyết đang thử

- Kẻ chặn bến có thể dễ quá: bấm bừa nhưng luôn ngắm đúng vẫn thắng 165/200 trận mô phỏng.

## Lỗi đã sửa

- Biển "Bến đã thông" kẹt lại khi trận đánh mở lại sau hòa ước, và biển thắng thật có thể không hiện. Kolf báo ngày 25/12/2026. Có test giữ.

## Việc kế

1. P1: bộ sinh tên NPC (7.1a), rồi làng ven sông có người làm ba nghề, rồi thế lực (9.3) và ba con đường (9.4).
2. Một cảnh mẫu có tranh thật để duyệt phong cách.
3. Sửa tiếp theo nhận xét của Kolf.
