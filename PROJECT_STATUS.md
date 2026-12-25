# Trạng thái · 25/12/2026

Mốc hiện tại: P0 xong trên Unity 6.3 LTS (6000.3.31f1), đang ở bước đầu của P1. Đặc tả: v3. Bản tạm bằng WinForms đã bỏ, chỉ còn một game.

| Việc | Test logic | Bản Windows tự chạy kịch bản | Người thật chơi |
|---|---|---|---|
| P0.1 trận đấu, thua, thắng, chơi lại | Đạt | Đạt | Kolf đã chơi, tìm ra lỗi biển thắng kẹt lại |
| P0.2 hai áo, hai tóc, Kiếm Hồi Phong hai diện mạo, máu có giới hạn | Đạt | Đạt, đổi đồ liên tục cho cùng nhật ký đòn | Chờ Kolf |
| P0.3 Lục Nghi, ký ức, lưu có dự phòng, số đo khung hình | Đạt | Đạt, kể cả thoát rồi mở tiến trình mới để nạp | Chờ Kolf |
| P1 bước đầu: ba người dân ba nghề, bộ sinh tên, nói chuyện mới biết tên | Đạt | Chưa chạy | Chờ Kolf |
| Nhân vật vẽ lại theo kiểu mới | | Chưa chạy | Kolf chê gỗ, tay như hai khúc ghép lại |
| Cả nhóm dựng từ tranh Lãng khách | Đạt | Đã build, chưa chạy | Chờ Kolf |
| Tay chân liền một hình uốn cong, tóc áo đung đưa, dáng và vóc riêng, chớp mắt, zoom bằng con lăn | Đạt (thân hình, đòn vung) | Đã build, chưa chạy | Chờ Kolf |
| P0.4 cảnh sạch và cảnh nhiều hiệu ứng ở 900p | | Cùng nhật ký đòn, có ảnh cả hai | Chờ Kolf |

- Test logic: 68/68. Kịch bản tự chạy trên bản Windows trước khi sửa lỗi hòa ước: 21/21, và 4/4 khi mở lại game để nạp. Chưa chạy lại từ đó đến nay, theo lời Kolf dặn để Kolf tự chơi.
- Hình nhân vật mới đã xem trên bảng ghép (`Tools\art.ps1 -Sheet`), chưa xem trong cảnh game.
- Kolf đã chơi tay bản Unity ngày 25/12/2026 và nói "ok r". Chưa có nhận xét riêng cho tủ đồ, chân dung Lục Nghi, lưu và nạp.
- Khung hình trên máy của Kolf, đọc từ màn F3 khi chơi thật, 1600×900, cảnh nhiều hiệu ứng: trung bình 143,9 FPS, 1% low 132,8, p95 7,0 ms, p99 7,0 ms, chậm nhất 13,9 ms trên 3600 khung. Đây là một lần chụp, **chưa đo theo cách của đặc tả** (làm nóng 30 giây, ba lượt 60 giây). Lệnh đo có sẵn: `Tools\unity.ps1 -Bench`.
- Nhân vật dựng từ tranh Kolf nhờ ChatGPT vẽ. Cảnh, phụ kiện và tiếng vẫn là đồ tạm do code sinh ra (`placeholder`).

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

- Tên của mỗi người được chọn một lần khi thế giới bắt đầu rồi lưu lại, không sinh lại. Mã người là danh tính, tên có thể trùng ở làng khác.
- Dân ở bến không va chạm, không làm trận đánh khác đi một tick nào. Có test giữ.

## Kiểu nhân vật (Kolf dặn ngày 25/12/2026)

- Đầu theo tỉ lệ người bình thường, không đầu to thân nhỏ. Mặt đủ mắt mũi miệng, cằm ngắn. Tóc nhiều lọn, áo nhiều lớp, mỗi người một dáng riêng, đúng khí chất của họ.
- Mọi cử động nằm trong `Runtime/Puppet.cs`, không dùng UnityEngine, nên bảng hình của `art.ps1 -Sheet` tạo dáng đúng như trong game. Tay và chân là một hình liền được uốn, không cắt ở khuỷu và gối.
- Kolf muốn vóc dáng đa dạng (vòng 1, 2, 3 và chiều cao). ChatGPT của Kolf nhanh hết lượt, nên cả nhóm nhân vật được pha từ một bộ tranh Lãng khách: `Tools/ArtGen/Source` là tranh gốc (góc ngang và chính diện đã tách mảnh, lưng áo cắt từ hình ba góc), `Painted.cs` cắt mảnh và vá chỗ bị che, `Dyed.cs` đổi màu, nắn dáng, cắt tóc, sửa mặt. Màu và phụ kiện của từng người vẫn khai báo trong `People.cs`.
- Còn yếu: mặt mọi người giống nhau, nón, gùi và áo tơi phẳng hơn tranh.
- Ảnh Kolf gửi chỉ để mượn phong cách. Tranh nhân vật là của Kolf (ChatGPT vẽ), phần còn lại tự vẽ bằng `Tools/ArtGen`.

## Tự sáng tác

- **Ngọn đèn buộc dải trắng.** Dập đèn thì kẻ chặn bến bỏ đánh để đi thắp. Người chơi có thể chém lúc gã quay lưng, tự thắp lại trước mặt gã, hoặc bỏ qua. Lục Nghi nhớ điều cô thấy và đổi giá đò. Kolf đã tự tìm ra cách thắp đèn.
- **Một lần lỡ tay.** Hòa xong gã ra đứng canh đèn và đỡ nhát đầu tiên nhắm vào gã hoặc vào đèn. Nhát thứ hai mới là phản. Lý do: Kolf thắp đèn, theo đà chém thêm một nhát, đèn tắt và trận mở lại mà không hiểu vì sao. Chờ Kolf thử lại.

- **Ba người dân ở Bến Tro.** Người vá lưới, người hái thuốc và phu khuân vác. Nhận ra nghề qua đồ và chỗ làm, còn tên thì phải hỏi. Đánh nhau thì họ tránh đi rồi quay lại. Mỗi người chỉ nói theo điều mình thấy hoặc nghe từ chỗ mình đứng. Chém sau lưng trước mặt họ thì họ không cho biết tên.
- **Kẻ chặn bến có tên và có em.** Hòa rồi hỏi chuyện thì gã nói tên mình và tên người em chưa về, hai anh em chung chữ lót. Giết gã thì chỉ còn Lục Nghi nói cho biết tên. Dải vải trắng trên tóc gã giống dải trên đèn.

## Giả thuyết đang thử

- Kẻ chặn bến có thể dễ quá: bấm bừa nhưng luôn ngắm đúng vẫn thắng 165/200 trận mô phỏng.

## Lỗi đã sửa

- Biển "Bến đã thông" kẹt lại khi trận đánh mở lại sau hòa ước, và biển thắng thật có thể không hiện. Kolf báo ngày 25/12/2026. Có test giữ.

## Việc kế

1. P1: thế lực (9.3) và ba con đường (9.4), bắt đầu từ người em của kẻ chặn bến.
2. Vẽ lại cảnh nền cho hợp với nhân vật mới.
3. Sửa tiếp theo nhận xét của Kolf.
