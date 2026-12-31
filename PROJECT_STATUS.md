# Trạng thái · 31/12/2026

Mốc hiện tại: P0 xong trên Unity 6.3 LTS (6000.3.31f1), đang ở bước đầu của P1. Đặc tả: v3. Bản tạm bằng WinForms đã bỏ, chỉ còn một game.

| Việc | Test logic | Bản Windows tự chạy kịch bản | Người thật chơi |
|---|---|---|---|
| P0.1 trận đấu, thua, thắng, chơi lại | Đạt | Đạt | Kolf đã chơi, tìm ra lỗi biển thắng kẹt lại |
| P0.2 hai áo, hai tóc, Kiếm Hồi Phong hai diện mạo, máu có giới hạn | Đạt | Đạt, đổi đồ liên tục cho cùng nhật ký đòn | Chờ Kolf |
| P0.3 Lục Nghi, ký ức, lưu có dự phòng, số đo khung hình | Đạt | Đạt, kể cả thoát rồi mở tiến trình mới để nạp | Chờ Kolf |
| P1 bước đầu: ba người dân ba nghề, bộ sinh tên, nói chuyện mới biết tên | Đạt | Chưa chạy | Chờ Kolf |
| Nhân vật vẽ lại theo kiểu mới | | Chưa chạy | Kolf chê gỗ, tay như hai khúc ghép lại |
| Cả nhóm vẽ bằng code, thêm Diệp Tảo ở bến | Đạt | Đã build, chưa chạy | Chờ Kolf |
| Tay chân liền một hình uốn cong, tóc áo đung đưa, dáng và vóc riêng, chớp mắt, zoom bằng con lăn | Đạt (thân hình, đòn vung) | Đã build, chưa chạy | Chờ Kolf |
| P1 nhiệm vụ tìm người em, vùng thứ hai Bãi Lau, lựa chọn khi nói chuyện | Đạt | Đã build, chưa chạy | Chờ Kolf |
| P1 Thọ Đăng Quán, ba con đường, đêm canh đèn, đặt tên môn phái, tên thế lực | Đạt | Đã build. Lượt khởi động không hình (`-vdstart`) đạt 8/8: mở ba vùng, một đêm canh, lưu và nạp. Hình trong game và bảng đặt tên chưa ai nhìn, gõ tên bằng bộ gõ tiếng Việt chưa thử | Chờ Kolf |
| P1 đoạn mở đầu: đò đêm, ba thân phận, người chờ ở bến | Đạt | Đã build. Lượt `-vdstart` đạt cả đoạn trên đò và các vùng cũ. Hình trong game chưa ai nhìn, chỉ xem riêng tấm nền thuyền | Chờ Kolf |
| P1 tu luyện: Luyện Khí, Trúc Cơ, Kim Đan, hai lần lôi kiếp, đạp kiếm qua sông | Đạt | Đã build. Lượt `-vdstart` đi qua cả hai lần đột phá, so kiếm, bay, lưu và nạp. Hình và tiếng chưa ai xem trong game | Chờ Kolf |
| P1 giao diện chiến đấu: hai quả cầu, 13 ô chiêu xếp lại được, khung nói chuyện vừa chữ | Đạt | Đã build. Lượt `-vdstart` mở bảng chiêu, xếp chiêu, lưu và nạp, khung nói chuyện cao 130 đến 236 trên 900. Hình chỉ xem trên bảng ghép (`Tools\art.ps1`), chưa ai nhìn trong game. Kéo thả bằng chuột và tự chỉnh cỡ cửa sổ chưa ai thử | Chờ Kolf |
| P1 tạo nhân vật: tên, giới tính, gương mặt, màu da, tóc, vóc dáng, y phục | Đạt | Đã build. Lượt `-vdstart` đạt hết: gõ "Nguyễn Vạn Đạo" qua bàn phím giả lập theo cách Unikey gửi, đổi mọi dòng, tên dài nhất vừa khung, vào đò. Hình các lựa chọn chỉ xem trên bảng ghép (`Tools\art.ps1 -Self`), bảng trong game chưa ai nhìn, Unikey thật và chuột chưa thử | Chờ Kolf |
| P1 trang bị và túi đồ: 27 món mặc được, 8 ô, rương, xác, trộm, mua, được cho; thời trang ở trang riêng | Đạt | Đã build. Lượt `-vdstart` mở một rương, mở túi, mặc lần lượt mọi món, bảng vừa cửa sổ hẹp nhất. Hình món đồ chỉ xem trên bảng ghép (`Tools\art.ps1`), bảng và rương trong game chưa ai nhìn, chuột chưa thử | Chờ Kolf |
| P1 mười một chiêu mới, học trong thế giới: kiếm 3, phù 4, thể 4 | Đạt | Đã build. Lượt `-vdstart` không hình đạt: dùng đủ mười một chiêu trong trận so kiếm, bảng chiêu ba cột vừa cửa sổ hẹp nhất, lưu và nạp. Hình chiêu chỉ xem trên bảng ghép (`Tools\art.ps1`), hiệu ứng, tiếng và độ mạnh yếu chưa ai thử trong game | Chờ Kolf |
| P1 rừng, sườn núi, động phủ, bí cảnh; bốn kiểu địch; mỗi đời mới một thế giới riêng | Đạt | Đã build. Lượt `-vdstart` không hình đạt 92/92: đi bộ qua cả bốn nơi, đánh thắng, mở mọi bảng. Hình, tiếng và độ khó chưa ai xem, kể cả bảng ghép | Chờ Kolf |
| P1 boss mẫu ở bến cũ, nhiều lối qua | Đạt | Đã build. Lượt `-vdstart` không hình đạt 104/104: tới nơi, mở bảng, mọi đòn chạy một lần, đánh gục. Hình, tiếng và độ khó chưa ai xem | Chờ Kolf |
| P1 bế quan 1, 10, 100 năm và hệ quả lên thế giới | Đạt | Đã build. Lượt `-vdstart` không hình đạt 106/106: đóng cửa mười năm, mở bảng chuyện đã qua, đi tiếp các nơi sau đó. Bảng và người mới trong cảnh chưa ai nhìn | Chờ Kolf |
| Làm lại toàn bộ đồ hoạ bằng pixel: người, quái, chín nền đất, đồ vật, hiệu ứng, biểu tượng, đồ trong túi, khung bảng | Đạt (149/149, có test vẽ mọi người ở mọi hướng) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự đi qua mọi nơi (`-vdstart`, 162/162, có và không có card hình), log sạch. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 bước đầu: Đồng Ngoài Đê, vùng rộng đi lại tự do, bản đồ, năm người mới, một chuyện dài | Đạt (159/159) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự đi qua mọi nơi (`-vdstart`, 162/162, có và không có card hình), log sạch. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 vùng rộng thứ hai: Bãi Vọng Triều, thuỷ triều thật, bốn người mới, mười ba món đồ, một chuyện dài | Đạt (170/170) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự đi qua mọi nơi (`-vdstart`, 162/162, có và không có card hình), log sạch. **Chưa ai xem hình trong game**. Nhất là mặt nước cắt bằng SpriteMask | Chờ Kolf |
| P2 vùng rộng thứ ba: Trấn Cầm Canh, ngày và đêm, giới nghiêm, lính tuần, năm người mới, mười lăm món đồ, một chuyện dài | Đạt (181/181) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự đi qua mọi nơi kể cả trấn (`-vdstart`, 190/190, có và không có card hình), log sạch. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 16 mở được, lưu lại được (`-vdload`). **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 linh mạch dưới cả ba vùng rộng: vọng khí, linh nhãn, đi theo mạch, đạp kiếm, ba tu sĩ so chiêu, sáu món đồ, một chuyện dài nối ba vùng | Đạt (191/191) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự đi qua mọi nơi, bấm V và G thật, ngồi và đi giữa các linh nhãn, so chiêu ở đồng và bãi (`-vdstart`, 263/263, có và không có card hình), log sạch. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 17 mở được, lưu lại được. So chiêu ở trấn mới có test logic. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 đồ thật hiện lên người: 14 vũ khí, 8 áo, mũ khăn, bao tay, đai, giày, nhẫn, vật đeo; giấu được áo và mũ ở trang thời trang | Đạt (194/194) | Đã build trên máy Kolf ngày 29/12/2026. Bản Windows tự mặc từng món, ném và cưỡi cả 14 vũ khí, trang thời trang cao 557 trên mức 694 (`-vdstart`, 322/322, có và không có card hình), log sạch. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 18 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 nghề luyện đan: năm loại cây thuốc, ba lò, giữ lửa theo thời gian thực, bảy loại đan, bốn người mua, ba món đồ, một chuyện dài nối ba vùng | Đạt (205/205) | Đã build trên máy Kolf đêm 29/12/2026. Bản Windows tự hái từng luống thuốc ở ba vùng, nấu đủ bảy loại đan ở ba lò bằng phím F và E thật, nuốt từng viên (`-vdstart`, 412/412, có và không có card hình), log sạch. Hai viên hỗ trợ tu vi được nuốt sau khi kịch bản tạm hạ cảnh giới. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 19 mở được, lưu lại được. Bán đan và các ngả kết của chuyện mới có test logic. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 chuyến hàng giữa ba vùng: xe bò đi thật trên đường, hộ tống, chặn cướp hay lấy trộm, vác thùng đi bán, giá chợ theo hàng, một chuyện dài ba ngả | Đạt (214/214) | Đã build trên máy Kolf rạng sáng 30/12/2026. Bản Windows tự đi trọn một chuyến từ cổng này tới cổng kia: nhận hộ tống bằng lời, bị chặn xe, nhặt thùng xếp lại, được trả công (`-vdstart`, 423/423, có và không có card hình), log sạch. Mua bán thùng và ba ngả kết mới có test logic. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 20 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| Làm lại đoạn mở đầu: đò đêm trôi thật có đánh nhau, bến dài 28 ô, vạch chặn bến nói chuyện được, trận đầu có đòn lao và gió tắt đèn, nấm mộ sau kho | Đạt (217/217) | Đã build trên máy Kolf rạng sáng 30/12/2026. Bản Windows tự qua đò, lên bến và xong trận đầu (`-vdstart`, 423/423, có và không có card hình), log sạch. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 20 mở được, lưu lại được. **Chưa ai xem hình trong game** | Kolf chê bản cũ tù và không hấp dẫn. Bản mới chờ Kolf |
| P2 quá khứ của nhân vật chính: ba nơi ở ba vùng rộng, một đoạn kết ở nấm mộ sau kho, ba ngả, hệ quả giữ lại | Đạt (225/225) | Đã build trên máy Kolf rạng sáng 30/12/2026. Bản Windows tự chơi ba đời mới, mỗi đời một thân phận và một ngả kết, đi từ đò tới hết mạch rồi lưu và nạp lại (`-vdstory`, 162/162, không có card hình). Bản tự đi qua mọi vùng vẫn 423/423, có và không có card hình. Log sạch. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 20 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 yêu thú lớn, mỗi vùng rộng một con: hỏi người, lần ba dấu vết, đánh ngoài đất trống, chạy được, hạ hay tha | Đạt (235/235) | Đã build trên máy Kolf rạng sáng 30/12/2026. Bản Windows tự lần dấu, đánh cả ba con, cho ra đủ đòn và mẹo, hạ con ở đồng và tha hai con kia (`-vdstart`, 465/465, có và không có card hình), log sạch. Máu người chơi được giữ đầy suốt trận nên chưa nói gì về độ khó. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 21 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 vùng rộng thứ tư: Biển Mây, hai mươi đảo nổi đi lại bằng đạp kiếm, đua với hạc, đuổi diều, mây dông, bốn người mới | 245/246 khi chạy cả bộ trên máy Kolf, xem dòng Test logic | Đã build trên máy Kolf rạng sáng 30/12/2026. Bản Windows tự lên bằng cột gió, đua hạc, bắt diều, đánh thú, xuống bằng cổng và rơi một lần (`-vdstart`, 513/513, có và không có card hình), log sạch. Khung hình lâu nhất lúc lên lần đầu 162 đến 168 ms. Bản lưu cũ của Kolf (schema 10) và bản mẫu schema 22 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 hai phái tranh linh mạch ở ba vùng rộng: trận cờ ngũ hành quanh linh nhãn, phá trận, giữ trận, theo phái hoặc tự cắm cờ, ba người mới, bốn món đồ, một chuyện dài | Đạt (257/257 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự nói chuyện ở trại, phá một trận của mỗi phái và giữ một trận (`-vdstart`, 532/532, có và không có card hình), log sạch. Bản sao bản lưu của Kolf (schema 10) và bản mẫu schema 23 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 cảnh giới thứ tư Nguyên Anh: lôi kiếp thứ ba, xuất hồn bằng phím H, chín người lạc ở ba vùng rộng, xác bỏ trống có kẻ dòm, một chuyện dài, bốn món đồ | Đạt (267/267 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự xuất hồn ở cả ba vùng rộng (`-vdstart`, 554/554, có và không có card hình), log sạch. Lôi kiếp thứ ba chỉ có test logic, bản Windows chưa tự chạy qua. Bản sao bản lưu của Kolf (schema 10) và bản mẫu schema 24 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 pháp thuật ngũ hành: mười pháp học bằng cách ngồi ngộ ở mười nơi trong ba vùng rộng, tương sinh tương khắc, pháp thuần thì mọc hai lối, hai người mới, ba món đồ, một chuyện dài | Đạt (278/278 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự dùng đủ mười pháp, mở trang pháp thuật và ngồi ngộ ở ba vùng rộng (`-vdstart`, 604/604, có và không có card hình), log sạch. Bản sao bản lưu của Kolf (schema 10) và bản mẫu schema 25 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 linh thú đồng hành: ba con thú nhỏ ở ba vùng rộng, mỗi con làm quen một kiểu, cho ăn thì lớn qua ba tuổi, đi cùng và nghe sai, một người mới, ba món đồ, một chuyện dài | Đạt (287/287 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự đi cùng cả ba con ở đủ ba tuổi, mở bảng linh thú và soát ô chiêu Sai Linh Thú vừa hàng (`-vdstart`, 628/628, có và không có card hình), log sạch. Bản sao bản lưu của Kolf (schema 10) và bản mẫu schema 26 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 sơn môn: vùng rộng thứ năm (Núi Cổng Đá), dựng lại cổng, năm người tới xin học, dạy bằng tay, sai việc, sáu viên đá trận, đêm giữ núi, ba người mới, mười ba món đồ, một chuyện dài | Đạt (297/297 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự lên núi, đi hết các nơi, dạy cả năm người, giữ một đêm rồi xuống (`-vdstart`, 691/691, có và không có card hình), log sạch. Khung chậm nhất lúc lên núi chừng 0,02 tới 0,04 giây. Bản sao bản lưu của Kolf (schema 10) và bản mẫu schema 27 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 Minh giới: vùng rộng thứ sáu (Bờ Bên Kia), lạch cạn trên đồng, đèn cầm tay cạn dần, tám trụ đèn, người quên tên, lời nhắn hai bờ, mười ba món đồ, một chuyện dài | Đạt (307/307 trên cả .NET và Mono) | Đã build trên máy Kolf sáng 30/12/2026. Bản Windows tự sang bờ bên kia, đi hết các nơi, thắp tám trụ đèn, gặp ba kiểu người quên tên rồi về (`-vdstart`, 746/746, có và không có card hình), log sạch. Khung chậm nhất lúc sang bờ chừng 0,08 giây. Bản sao bản lưu của Kolf và bản mẫu schema 28 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 thêm bảy loài linh thú, độ thân, thú cũng tu và độ kiếp, cưỡi thú (phím Z) | Đạt (317/317 trên cả .NET và Mono) | Đã build trên máy Kolf trưa 30/12/2026. Bản Windows tự chơi với từng loài, cưỡi cả bốn con và qua một trận lôi kiếp (`-vdstart`, 779/779, có và không có card hình), log sạch. Bản sao bản lưu của Kolf và bản mẫu schema 29 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 thần thú 23 loài và dáng, thú cưng, thú hoang sống trên bản đồ, bốn boss giữ cơ duyên | Đạt (346/346 trên cả .NET và Mono) | Đã build trên máy Kolf chiều 30/12/2026. Bản Windows tự gặp thú hoang ở bốn vùng, gặp con non, đánh cả bốn boss và mở đồ chúng giữ (`-vdstart`, 865/865, có và không có card hình), log sạch. Bản sao bản lưu của Kolf và bản mẫu schema 32 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 thêm bảy dòng thần thú, ba thú cưng, gấu trúc và trâu, nhân sư ra câu đố, bóng thần thú lướt qua mặt đất | Đạt (350/350 trên cả .NET và Mono) | Đã build trên máy Kolf chiều 30/12/2026. Bản Windows tự gặp các loài mới sống ngoài đồng, trả lời đúng ba câu của nhân sư và nhận một điều (`-vdstart`, 882/882, có và không có card hình), log sạch. Bản sao bản lưu của Kolf mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 Nhập Mộng: ngủ trên gối của người khác, sáu phòng mỗi kiểu một việc, sáu luật mộng, mảnh mộng cộng dồn, ba kiểu nút thắt, một người mới, chín món đồ, một chuyện dài | Đạt (362/362 trên cả .NET và Mono) | Đã build trên máy Kolf chiều 30/12/2026. Bản Windows tự ngủ trên bốn chiếc gối, qua đủ các kiểu phòng và nút thắt rồi thức dậy (`-vdstart`, 933/933, có và không có card hình), log sạch sau khi sửa một lỗi: phòng mới trùng số với phòng trước thì cảnh không được dựng lại. Bản sao bản lưu của Kolf và bản mẫu schema 33 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 Nhân Quả dọc đường: người lạ gặp trên đường ở các vùng rộng, giúp hay bỏ đi đều có hệ quả về sau, năm kiểu việc, sổ nợ trần (phím J), bốn lá bùa | Đạt (373/373 trên cả .NET và Mono) | Đã build trên máy Kolf tối 30/12/2026. Bản Windows tự nói chuyện với từng người gặp dọc đường, làm đủ năm kiểu việc và mở sổ nợ trần (`-vdstart`, 1098/1098, có và không có card hình), log sạch. Bản sao bản lưu của Kolf và bản mẫu schema 34 mở được, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 mượn thế đất trời và cảnh giới thứ năm Hóa Thần: mười hai chỗ đất nghe ở sáu vùng rộng, sáu kiểu đạp bộ, sáu thế thả bằng phím T, nợ và trả, sáu kẻ đòi nợ, lôi kiếp thứ tư có đạo lớn và đạo cuối, một người mới, ba món đồ, một chuyện dài | Đạt (401/401 trên cả .NET và Mono) | Đã build trên máy Kolf tối 30/12/2026. Bản Windows tự mượn, thả và trả thế đất ở cả sáu vùng rộng (`-vdstart`, 1200/1200, có và không có card hình), log sạch. Bản Windows tự vượt đủ bốn lôi kiếp, có hồn ra ngoài ở lần thứ ba, đạo lớn, đạo cuối và đất đỡ sét ở lần thứ tư. Bản sao bản lưu của Kolf và bản mẫu cũ mở được, giữ đúng cảnh giới và tu vi, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 cửa cảnh giới, người tu hành theo cảnh giới, đồng đạo: điều kiện và khẩu quyết trước khi đột phá, tám đường tăng tu vi, hai mươi chiêu NPC, mười hai người cùng tu | Đạt (401/401 trên cả .NET và Mono) | Đã build trên máy Kolf tối 30/12/2026. Bản Windows tự trả lời câu hỏi trước lôi kiếp, nói chuyện với đủ mười hai người cùng tu và đấu với năm người, mỗi hệ một người (`-vdstart`, 1200/1200), log sạch. Bản sao bản lưu của Kolf và bản mẫu cũ mở được, giữ đúng cảnh giới và tu vi, lưu lại được. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 Chợ Quỷ dưới hầm Trấn Cầm Canh: ba mặt nạ, phiên đấu giá chạy theo thời gian, xẻ đá, quầy không hỏi, gửi đồ vào phiên, chuyện còn lại trên đường, mười món đồ mới | Đạt (410/410 trên cả .NET và Mono) | Đã build trên máy Kolf tối 30/12/2026. Bản Windows tự xuống chợ sau cả ba mặt nạ, mở từng quầy, xẻ đá, theo hết phiên đấu giá rồi lên lại lúc sáng (`-vdstart`, 1268/1268, có và không có card hình), log sạch. Bản sao bản lưu của Kolf mở được, lưu lại được ở schema 40. Các lượt này chạy không cửa sổ nên chưa kiểm chữ có chồng nhau trên bảng đấu giá và bàn xẻ đá không. **Chưa ai xem hình trong game** | Chờ Kolf |
| Người khắc bia: một tuyến truyện mới đi qua Đồng, Bãi, Trấn và Núi, có cài cắm, nhiều lối kết, một cách chơi mới ở đoạn cao trào | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự gặp người khắc bia ở Đồng, tự đi hết đoạn cao trào trên Núi (`-vdstart`, 1389/1389, có và không có card hình), log sạch. Lượt này không cửa sổ, chưa kiểm bảng đọc trên cửa sổ hẹp và vòng báo quanh bia. **Chưa ai xem hình trong game** | Chờ Kolf |
| Đài đấu trên Đồng Ngoài Đê: hội đấu tám người ba vòng, năm lệ, xem và đặt cược trận người khác, chín đối thủ mới cộng người tu hành quen mặt, bảy món thưởng | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự lên đài đủ năm lệ, mỗi lệ một trận (`-vdstart`, 1389/1389, có và không có card hình), log sạch. **Chưa ai xem hình trong game** | Chờ Kolf |
| Động phủ thành nhà riêng: mười sáu món đồ xin từ mười bốn người, tự bày, ngũ hành nuôi và khắc nhau, vườn thuốc, khách tới uống trà, linh thú về ổ, một chuyện riêng của cái động | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự bày đủ mười sáu món, nhấc, đặt, qua một đêm trong góc (`-vdstart`, 1389/1389, có và không có card hình), log sạch. **Chưa ai xem hình trong game** | Chờ Kolf |
| Tiếng đồn và lệnh truy nã: việc đã làm thành danh xưng ở từng vùng, bảng cáo thị, giá theo tiếng tăm, người tìm tới trên đường, cải trang để khỏi bị nhận ra, một chuyện riêng | Đạt (465/465 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự mở bảng cáo thị ở Đồng, Bãi và Trấn (`-vdstart`, 1401/1401, có và không có card hình), log sạch. Lượt sau đó thử thêm cải trang, một người đi săn tiền thưởng và việc trả nợ để gỡ cáo thị (1416/1416). **Chưa ai xem hình trong game** | Chờ Kolf |
| Vết thương, băng bó, sẹo và lều thuốc: bốn loại vết thương theo loại đòn, tự băng, thành sẹo, né sát rồi chém trúng chỗ hiểm, lều chữa bệnh trên Đồng Ngoài Đê, một chuyện riêng | Đạt (474/474 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự bị thương, tự băng và nói chuyện với người nằm trong lều (`-vdstart`, 1416/1416, có và không có card hình), log sạch. Né sát rồi chém trúng chân tay và ba loại vết thương còn lại mới có test logic. **Chưa ai xem hình trong game** | Chờ Kolf chơi |
| Nghề câu ở cả sáu vùng rộng: mỗi vùng một chỗ nước với một tính riêng, hai mươi bốn loài, bốn kiểu mồi, giằng cá bằng tay, sổ cá, một người mới, sáu món đồ, một chuyện riêng của mặt nước | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự câu ở cả sáu vùng (`-vdstart`, 1389/1389, có và không có card hình), log sạch. Chưa ai nghe tiếng. **Chưa ai xem hình trong game** | Chờ Kolf |
| P2 cân nhịp lên cảnh giới: một đường tu vi có hai lần chậm, bế quan có giới hạn, quà cho sẵn nhẹ dần, đồng đạo lên chậm hơn, sáu đồng đạo mới | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự nói chuyện và tập đấu với cả sáu người mới, mở bảng bế quan và trang cảnh giới (`-vdstart`, 1389/1389, có và không có card hình), log sạch. Bản sao bản lưu của Kolf giữ đúng cảnh giới và tu vi. **Chưa ai xem hình trong game** | Chờ Kolf |
| Sổ tay hành tẩu (phím O): việc đang dở, chuyện nghe kể, người quen, điều đã hiểu; đi theo một việc thì có mũi tên chỉ đường; hỏi thăm người ta quanh đây có gì lạ | Đạt (457/457 trên cả .NET và Mono) | Đã build trên máy Kolf 31/12/2026. Bản Windows tự mở từng dòng của từng trang ở bốn nơi, chữ vừa ô, bấm được thẻ sổ (`-vdmenu`, 75/75) (`-vdstart`, 1389/1389, có và không có card hình), log sạch. **Chưa ai xem hình trong game** | Chờ Kolf |
| Giao diện mới: màn hình đầu, sáu ô lưu và tự lưu, cài đặt, đổi phím, lời thoại trên cảnh, tên trên đầu, menu chuột phải, bảng mua bán, lắp chiêu vào ô | Đạt (330/330 trên cả .NET và Mono) | Đã build trên máy Kolf trưa 30/12/2026. Bản Windows tự bấm qua màn hình đầu, cài đặt, đổi phím, lời thoại, túi đồ, mua bán, lưu và chơi tiếp bằng chuột và phím giả trong game (`-vdmenu`, 70/70), và đi mọi vùng như cũ (`-vdstart`, 779/779, có và không có card hình), log sạch. Trên bản sao bản lưu của Kolf: "Chơi tiếp" mở được, "Chơi mới" không đụng tới bản cũ. Lượt `-vdresume` chưa chạy vì cần `-vdcheck` chạy trước. Các lượt này chạy không cửa sổ nên không chụp ảnh. **Chưa ai xem hình trong game** | Chờ Kolf |
| P0.4 cảnh sạch và cảnh nhiều hiệu ứng ở 900p | | Cùng nhật ký đòn, có ảnh cả hai | Chờ Kolf |

- Test logic: 474/474 trên cả .NET và Mono của Unity (`Tools\test-both.ps1`, sau khi build phần vết thương, 31/12/2026), 600 bản đồ vẽ ra giống nhau. Test "Yêu thú lớn: 60 thế giới" giờ đếm số lần dò đường (nhiều nhất 12, mức chặn 40) thay cho đo mili giây, vì đo giờ thì trượt mỗi khi máy bận. Bản trước đó 235/235 trên cả .NET 8 và Mono của Unity. Chạy một nhóm: `Tools\test.ps1 only "Bến cũ"`. Chia phần để chạy song song: thêm `part 1 3`, `part 2 3`, `part 3 3`. In thời gian của test nào chạy quá một giây. Kịch bản tự chạy trên bản Windows trước khi sửa lỗi hòa ước: 21/21, và 4/4 khi mở lại game để nạp. Chưa chạy lại từ đó đến nay, theo lời Kolf dặn để Kolf tự chơi. 420 bản đồ của 60 thế giới giống hệt nhau trên hai runtime. `Tools\test-both.ps1` chạy cả hai bên rồi so bản đồ. Mono tính số thực khác .NET một chút: so sánh khít số phải chừa sai số, rút vị trí khi vẽ bản đồ thì dùng `StableRandom.Cm` và ép `(float)` ở mỗi bước tính khoảng rút. `Tools\try-build.ps1` cho bản build tự đi qua mọi nơi và mở bản sao của bản lưu cũ, khoảng một phút, không mở cửa sổ.
- Mọi lượt game tự chạy (`-vdstart`, `-vdmenu`…) đều tắt tiếng vì Kolf có thể đang ngồi máy (Kolf nhờ ngày 30/12/2026). Kolf tự mở game thì vẫn có tiếng.
- Hình nhân vật mới đã xem trên bảng ghép (`Tools\art.ps1 -Sheet`), chưa xem trong cảnh game.
- Kolf đã chơi tay bản Unity ngày 25/12/2026 và nói "ok r". Chưa có nhận xét riêng cho tủ đồ, chân dung Lục Nghi, lưu và nạp.
- Khung hình trên máy của Kolf, đọc từ màn F3 khi chơi thật, 1600×900, cảnh nhiều hiệu ứng: trung bình 143,9 FPS, 1% low 132,8, p95 7,0 ms, p99 7,0 ms, chậm nhất 13,9 ms trên 3600 khung. Đây là một lần chụp, **chưa đo theo cách của đặc tả** (làm nóng 30 giây, ba lượt 60 giây). Lệnh đo có sẵn: `Tools\unity.ps1 -Bench`.
- Mọi hình và tiếng do code sinh ra. Hình là pixel từ ngày 29/12/2026, tiếng vẫn là đồ tạm.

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
- **Đồ hoạ pixel** (29/12/2026, thay mọi quyết định cũ về hình): 42 điểm ảnh mỗi đơn vị, bóng ngả xanh, sáng ngả vàng, ánh sáng từ góc trên trái, viền tối.
  - Người: `Runtime/Pixel/Cast.cs` (áo, tóc, mặt của từng người), `FigurePainter.cs` (vẽ theo khớp của `Puppet`), `PixelCanvas.cs` (bút vẽ). Game vẽ lại mỗi người 12 lần một giây lúc đứng, 24 lần lúc đi và đánh. Chân dung dùng cùng nét ở cỡ lớn gấp bốn. Không còn file hình người.
  - Cảnh, đồ, quái, biểu tượng: `Tools/ArtGen` (`Grounds.cs`, `Props.cs`, `Icons.cs`), chạy được trên mọi máy có .NET.
  - `Runtime/PixelScreen.cs`: cảnh vẽ vào một khung nhỏ rồi phóng lên cửa sổ, camera chỉ đứng ở điểm ảnh nguyên. Toạ độ chuột đi qua `StageView.AimAt`, không dùng `view.ScreenToWorldPoint`.
  - Hình trong giao diện được phóng sẵn 3 đến 6 lần, nên hiện ở cỡ nào nét cũng đều. Chữ vẫn là font thường để đọc rõ dấu tiếng Việt.
- Mọi cử động nằm trong `Runtime/Puppet.cs`, không dùng UnityEngine, nên bảng hình của `art.ps1 -Sheet` tạo dáng đúng như trong game. Tay và chân là một hình liền được uốn, không cắt ở khuỷu và gối.
- Tranh ChatGPT của Kolf (Lãng khách, Diệp Tảo) vẫn giữ trong `Tools/ArtGen/Source`, game không dùng. Bộ dựng từ tranh nằm trong lịch sử git ở a279407.
- Ảnh Kolf gửi chỉ để mượn phong cách. Tranh nhân vật là của Kolf (ChatGPT vẽ), phần còn lại tự vẽ bằng `Tools/ArtGen`.

## Tự sáng tác

- **Ngọn đèn buộc dải trắng.** Dập đèn thì kẻ chặn bến bỏ đánh để đi thắp. Người chơi có thể chém lúc gã quay lưng, tự thắp lại trước mặt gã, hoặc bỏ qua. Lục Nghi nhớ điều cô thấy và đổi giá đò. Kolf đã tự tìm ra cách thắp đèn.
- **Một lần lỡ tay.** Hòa xong gã ra đứng canh đèn và đỡ nhát đầu tiên nhắm vào gã hoặc vào đèn. Nhát thứ hai mới là phản. Lý do: Kolf thắp đèn, theo đà chém thêm một nhát, đèn tắt và trận mở lại mà không hiểu vì sao. Chờ Kolf thử lại.

- **Ba người dân ở Bến Tro.** Người vá lưới, người hái thuốc và phu khuân vác. Nhận ra nghề qua đồ và chỗ làm, còn tên thì phải hỏi. Đánh nhau thì họ tránh đi rồi quay lại. Mỗi người chỉ nói theo điều mình thấy hoặc nghe từ chỗ mình đứng. Chém sau lưng trước mặt họ thì họ không cho biết tên.
- **Kẻ chặn bến có tên và có em.** Hòa rồi hỏi chuyện thì gã nói tên mình và tên người em chưa về, hai anh em chung chữ lót. Giết gã thì chỉ còn Lục Nghi nói cho biết tên. Dải vải trắng trên tóc gã giống dải trên đèn.

- **Chuyến đò đêm.** Người em không lạc. Cô bán hai mươi năm thọ cho Thọ Đăng Quán (dân chài gọi là "đám mua tuổi") để xé giấy nợ của anh, tóc bạc trắng ở tuổi mười chín, rồi trốn ở Bãi Lau vì không muốn anh biết. Nhận việc từ gã, hoặc gỡ dải vải trên xác gã. Người vá lưới và Diệp Tảo mỗi người đều biết chỗ, nên không bị kẹt.
- **Giơ đèn thay vì đuổi.** Ở Bãi Lau đi sát hoặc tuốt kiếm thì cô chạy, đứng yên giơ đèn buộc dải trắng thì cô ra. Bụi lau có cô nấp thì run. Đuổi đủ ba lần cũng gặp được, nhưng cô không chịu theo về.
- **Lời nói dối sống đến khi gặp nhân chứng.** Giết anh rồi nói gã "ngã ở bến" thì cô theo về, hỏi quanh, và biết sự thật nếu có người đã thấy. Chỉ nghe tiếng thì không ai chỉ được mặt.

- **Thọ Đăng Quán.** Vùng thứ ba, chỉ đi bằng thuyền từ bến. Quán chủ không nói dối, đọc đủ giá trước khi cho ký, và vẫn đáng sợ. Người giữ bấc trông hai mươi mà đã bảy mươi mốt, bổng lộc trả bằng năm. Tán tu ngồi ngoài cổng vì khí tràn qua tường không mất tiền.
- **Ba con đường, một công thức.** Ngồi đâu và có mấy trang công pháp quyết định tốc độ, danh phận thì không. Trung vị 200 thế giới tới lúc khí đầy: đệ tử 23 ngày, tán tu 32, tán tu bán năm năm thọ 23, khai phái 44. Khí đầy rồi thì ra mạch hoang đột phá.
- **Đêm canh đèn.** 40 giây, sáu ngọn, gió tăng dần về sáng. Đứng yên thì trượt, máy chạy đều qua 20/20 đêm.
- **Đò đêm** (làm lại ngày 29/12/2026, `Core/Opening.cs`, `Runtime/OpeningView.cs`). Người chơi bắt đầu trên thuyền Lục Nghi, cô tự hỏi chuyện. Chuyến đò đi theo nhịp `RiverBeat`: trôi, bị níu, có kẻ trèo lên, yên, thuyền đèn đỏ, gần bến. Mỗi nhịp có việc để làm, không nhịp nào chờ quá 14 giây. Thuyền đứng yên trên màn hình, hai bờ và mặt nước trôi, dừng lại khi thuyền bị níu. Thua trên đò không chết. Không lưu được giữa sông. `GameFlow.BeginStory()` mở đoạn này, không gọi thì phiên bắt đầu ở bến như cũ.
- **Bến dài và cái vạch** (`Core/Dock.cs`, số ở `folk.p1.json` mục `opening.dock`). Bến rộng 28 thay vì 18, người chơi tỉnh dậy dưới mái kho ở đầu xa. Kẻ chặn bến gọi trước, đứng sau vạch, nói chuyện được qua vạch. Nói gì thì đổi cách gã đánh. Bước qua hoặc ra đòn thì đánh. Trận bến cũ (P0, không có thân phận) giữ nguyên luật.
- **Trận đầu.** Gã có đòn lao báo bằng vệt dài, đâm vào cột thì choáng, nửa máu trở xuống thì chém liền hai nhát. Tới nửa máu gió tắt đèn một lần, để ai cũng thấy việc gã làm khi đèn tắt mà không cần đoán.
- **Màn hướng dẫn đầu tiên** chỉ có bốn phím, F1 mới hiện đủ.
- **Tạo nhân vật** (`Core/Maker.cs`, hiển thị ở `Runtime/HudMaker.cs`): mở sau màn hướng dẫn, trước khi lên đò. Chỉ chọn tên và dung mạo, không điểm, không thiên phú, không chọn phái: phái và thiên hướng đến từ lúc chơi (Kolf dặn ngày 25/12/2026, thay mục 5.1 của đặc tả). Thêm lựa chọn: một dòng trong `cosmetics.p0.json`, chữ `part.*`, hình trong `Tools/ArtGen/People.cs`; `art.ps1 -Self <tệp.png>` vẽ bảng xem thử. R trong Tạm dừng mở lại bảng này với người đang chơi.
- **Tên người chơi** nằm trong sổ tên như mọi người khác, nên ai được nghe mới gọi. Hiện chỉ nói được với Lục Nghi. Gõ tên giữ nguyên từng ký tự nhận được, vì Unikey đếm số lần xóa lùi theo ký tự; chỉ so và lưu bằng dạng NFC. Ở bảng đặt tên môn phái, phím 1 đến 3 chỉ chọn gợi ý khi ô trống hoặc đang là gợi ý, vì kiểu VNI cần chữ số.
- **Ba thân phận** (`folk.p1.json`, mục `opening`) chỉ là lý do vào truyện, xuất phát ngang nhau về tiền, thọ, trang sách, mạch và tốc độ tu luyện. Người chờ ở bến: con nhà đò gặp người vá lưới, đệ tử thất thế gặp phu khuân vác (và vẫn bị theo dõi), con của yêu gặp Diệp Tảo.
- **Món nợ chung.** Cả ba đều suýt chết lúc lọt lòng, và có người gửi phần đời mình vào ngọn đèn không bấc. Sợi chỉ se đôi người chơi mang theo là bấc. Tên người gửi khác nhau theo thân phận.
- **Điền tên vào đèn.** Viết tên người gửi thì họ còn ở bên, ngồi ở mạch hoang không bị khí nghịch. Viết tên mình thì thêm 12 năm và họ đi hẳn.
- **Bản lưu cũ** không có thân phận. Hỏi Lục Nghi "nhắc lại chuyện đêm trên đò" để chọn. `Tests/Fixtures/save-v5.json` do phiên bản 1aa1442 ghi ra thật.
- Chết rồi bấm R thì chơi lại đúng buổi chiều đó, cùng thân phận. R trong Tạm dừng thì về lại trên đò.
- **Ba cảnh giới, ba cách dùng khí** (`Core/Cultivation.cs`, số ở `folk.p1.json` mục `cultivation`). Luyện Khí: đứng yên giữ F để nạp, nhanh hơn ở dòng khí. Trúc Cơ: vòng khí chạy mãi, X đổi giữa công (chém ra kiếm khí, tốn linh lực) và thủ (linh lực đỡ thay 60%, đi chậm hơn, che đèn khỏi gió), và đạp kiếm qua sông. Kim Đan: chém trúng hoặc né sát thì tích đan khí, để dành từ ba phần thì đỡ trọn một đòn, bấm C thì xả ra. Chỉ số chỉ tăng 30 mỗi cảnh giới.
- **Lôi kiếp là chính lần đột phá**, điều khiển trực tiếp, không gieo xúc xắc. Vòng cam còn chạy theo người, vòng trắng là đã khóa. Sét để lại khí, đứng yên mà hút thì phẩm chất cao hơn. Cọc gỗ dẫn sét thay một lần. Lần hai có thêm cái bóng. Gục thì mất 30% tu vi, một năm thọ, năm ngày, không chết. Chưa đủ khí mà từ 60% thì cưỡng ép được, mỗi phần mười còn thiếu là thêm một đạo sét.
- **Chuẩn bị**: đan của Diệp Tảo, người hộ pháp (học trò, quán, hoặc tán tu), người gửi đèn. Có người đỡ thì không được hoàn mỹ. Có tì vết thì ngồi chín ngày để vá.
- Đan phẩm mới có hạ, trung, thượng. Giả đan, cực phẩm và tuyệt đỉnh chưa làm. Trận pháp, thời điểm và rút lui giữa chừng cũng chưa.
- Bản lưu trước schema 7 được coi là Luyện Khí. Không lưu được giữa lôi kiếp.
- **Thanh chiêu** (`Core/SkillBar.cs`, hiển thị ở `Runtime/HudBar.cs`): 10 ô số, hai nút chuột, phím lướt. Mỗi chiêu chỉ nằm một ô, chiêu mới học tự vào ô trống một lần, bỏ ra rồi thì không tự quay lại. F, X, C luôn dùng được dù chiêu nằm đâu. Thêm chiêu mới: một dòng trong `SkillBook.All`, chữ `ui.skill.<mã>`, một hình trong `Tools/ArtGen/HudArt.cs`, rồi `art.ps1 -Bar` và `unity.ps1 -Setup`.
- **Trang bị** (`Core/Items.cs`, số ở `items.p1.json`, lời thoại và bảng ở `Core/ItemFlow.cs`, hiển thị ở `Runtime/HudBag.cs`). Kolf dặn ngày 25/12/2026: không nâng cấp, nhặt đồ kiểu Baldur's Gate, tách khỏi thời trang. Món nào đáng nói đều có tên, chuyện riêng và một cách đánh riêng. Mỗi món độc nhất, chỉ thuốc và cơm là dùng rồi hết. Không ô nào cộng dồn: hiệu ứng luôn tính lại từ những gì đang mặc. Đồ ban đầu không đổi một tick nào của trận đánh, có test giữ.
- **Đồ của người ta.** Lấy trước mặt ai thì người đó nhớ, không thấy ai thì cuối ngày chủ mới biết là mất. Nhân chứng khác kể lại cho chủ. Trả đủ đồ hoặc đền tiền thì thôi giận mà không quên. Đeo món đã lấy trước mặt chủ thì lộ. Phu khuân vác vẫn cho khuân thuê, để luôn có đường kiếm tiền đền.
- **NPC nhận ra trang bị thật**, không bao giờ nhận ra thời trang (đặc tả 3.3). Mặc đồ chưa đổi hình nhân vật trong cảnh.
- Thêm món: một mục trong `items.p1.json`, chữ `item.<mã>` và `.story`, hình trong `Tools/ArtGen/Icons.cs`, rồi `art.ps1` và `unity.ps1 -Setup`. Test báo món thiếu chữ, thiếu hình hoặc không có chỗ nhặt.
- Đồ nằm trong bản lưu (schema 10). Bản cũ nhận đồ ban đầu, đệ tử nhận thêm áo quán. `save-v9.json` do bản 4c5438b ghi ra thật.
- Dung mạo nằm trong bản lưu (schema 9). Bản cũ giữ đúng hình cũ, không có tên, đặt tên và sửa dung mạo ở tủ đồ bằng phím 4. `save-v8.json` do bản b18bfe1 ghi ra thật.
- Cách xếp chiêu nằm trong bản lưu (schema 8, bản cũ nhận cách xếp mặc định, `save-v7.json` do bản d5aee6a ghi ra thật). Tắt tên nút là cài đặt của máy, nằm ở `settings.json` cạnh bản lưu.
- Kolf chê khung to mất thẩm mỹ (25/12/2026): khung nào cũng cao vừa chữ, nói chuyện nằm sát đáy, cảnh phía sau chỉ tối nhẹ.
- Cửa sổ lớn hơn màn hình thì tự thu lại lúc mở, F11 là toàn màn hình.
- **Môn phái tự lập** giữ mã và tên khi đổi người đứng đầu. Quỹ chỉ là tổng của sổ. Không trả nổi thì học trò bỏ đi và nhớ.

- **Mười một chiêu** (`Core/Arts.cs`, số và chỗ học ở `abilities.p0.json`, hiển thị ở `Runtime/ArtView.cs`). Ba lối: kiếm giữ chỗ và chờ nhịp, phù sắp đặt mặt đất trước, thể nhận đòn để đổi lấy Kình (tối đa 5, chỉ có khi đang đánh). Nước dẫn sét kể cả sét lôi kiếp, băng chặn cả hai bên, Nghịch Phù đổi tính thứ đã có sẵn trên sân. Thứ gì hại được địch thì cũng hại được mình.
- **Học chiêu bằng việc trong thế giới**, không phát sẵn. Người dạy có lý do riêng và cách nói riêng, hai chiêu chỉ có trong đồ nhặt được, một chiêu có cả hai đường. Học tốn ngày, có khi tốn tiền hoặc công đức. Không khóa theo phái. Thêm chiêu: một mục trong `arts`, một chỗ học, chữ, một hình, một nhánh trong `World.Arts`. Test báo chiêu thiếu chữ, thiếu hình hoặc không học được ở đâu.
- Chiêu đã học nằm trong bản lưu (schema 11). Bản cũ mở ra không có chiêu mới. `save-v10.json` do bản 36ae30e ghi ra thật.
- Đang chơi mà cần build thì dùng `Tools/unity.ps1 -Build -Aside`, ra `Build/Next`, không đụng bản đang mở.

- **Đường lên núi** (`Core/Wilds.cs`, số ở `folk.p1.json` mục `wilds`, hiển thị ở `Runtime/WildView.cs`, hình ở `Tools/ArtGen/Props.cs`). Đi bộ từ mép phải của bến. Bản đồ, thú, đồ nhặt, chuyện nhỏ trong rừng, chủ động phủ, kiểu thử của bí cảnh đều sinh từ seed; bản đồ nào có chỗ không đi tới được thì vẽ lại. Đồ nhặt có mười gói cho bảy chỗ, nên thế giới nào cũng thiếu vài món.
- **Hồi Mạch.** Cả rừng một cây, có hạn ngày. Người bệnh của Diệp Tảo bên kia sông là em trai Lục Nghi. Cứu bằng rễ thì khỏe, bằng thang của người đốt than thì mất trí nhớ, để muộn thì chết. Rễ cũng dùng được cho lần đột phá của mình. Không hái thì người hái thuốc hoặc gã đeo găng lấy.
- **Động phủ** ba lối vào: găng trái, lỗ thông khói, sức Trúc Cơ. Cho gã đeo găng ở cùng thì hắn thành người hộ pháp, đuổi thì hắn đi hẳn.
- **Bí cảnh** năm ngày mở hai. Thua không chết, có người hộ pháp thì mất ít hơn. Thắng thì chọn một trong ba thứ và thấy một cảnh trả mồi cũ.
- Đời mới trong game thật có seed mới (`GameFlow.NextSeed`), chơi lại và nạp thì giữ thế giới cũ. Bản lưu schema 12, `save-v11.json` do bản 0a84490 ghi ra thật.

- **Bến cũ** (`Core/Warden.cs`, số ở `folk.p1.json` mục `wilds.pier`, hiển thị ở `Runtime/PierView.cs`, hình ở `Tools/ArtGen/Props.cs`). Đi bộ từ mép trái của bến. Huyết Đăng đứng vào chỗ của "cái bóng", nên mọi chiêu của người chơi đánh trúng hắn mà không phải sửa chiêu nào. Hắn cảnh báo một lần, qua vạch bậc đá thứ hai mới đánh.
  - Sáu đòn, đòn nào cũng đi bộ tránh được: quét xích (sát người là an toàn), kéo, đấm, đòi mạng (cọc chắn), dìm bến (đánh đèn), đốt thọ (ngực mở). Hai lần quấn cọc hoặc còn nửa máu thì đứt xích. Hắn chỉ học từ đòn đánh hụt mà hắn thấy.
  - Kết cục: giết, trấn bằng ba hòn đá khi hắn dưới nửa máu, đọc đúng tên trong đèn, bỏ đi, hoặc để 30 ngày thì người khác lo. Vỡ đèn thì mất lối đọc tên. Mỗi kết cục đổi lời người ở bến; giết thì đò đi vòng mất một ngày.
  - Thua mất một đêm, không mất đồ. Máy biết né thắng trong 25 đến 42 giây ở Trúc Cơ, người thật sẽ lâu hơn nhiều. Chưa ai đánh tay.
  - Bản lưu schema 13, `save-v12.json` do bản ba9ac2c ghi ra thật.

- **Bế quan** (`Core/Seclusion.cs`, số ở `folk.p1.json` mục `seclusion`, chữ `ui.seclude.*`, `ui.out.*`, `chron.*`, `talk.after.*`, `talk.heir.*`). Ngồi bồ đoàn trong động phủ, chọn 1, 10 hoặc 100 năm. Luyện Khí chỉ ngồi được 1 năm và phải mua lương khô. Trước khi đóng cửa bảng nhắc việc còn bỏ ngỏ, rồi hỏi: có chuyện thì gõ, hay đừng gõ.
  - **Nghề và người là hai thứ.** Mã `npc.*` là chỗ đứng, `Holdings` cho biết ai đang đứng đó (`<mã>.heirN`). Người mới có tên riêng, ký ức trống, chỉ biết điều người trước kể lại (`tale_*`), từ đời thứ hai thành truyền thuyết. Món nợ trộm đồ thì truyền theo nghề, đồ được tặng thì nhớ đúng người.
  - Mỗi chuyện xảy ra được suy từ tình trạng thế giới lúc đó, không có hàng đợi phải lưu. Cùng thế giới, cùng quyết định thì cùng kết quả. Người chỉ già và mất trong lúc người chơi bế quan.
  - Ai cầm chèo thay Lục Nghi (em trai, người mướn, người của quán) tùy việc cứu người và món nợ; giá đò theo đó. Lục Nghi còn thì không lấy tiền. Chiều về luôn không mất tiền.
  - Quán chủ biết chuyện câu bị gạch thì mời tán tu vào, quán về tên Trường Minh Quán, thôi mua năm. Quán chủ không chết, là nhân chứng còn lại.
  - Động có gã đeo găng canh thì không ai phá cửa, không thì có thứ vào: dặn gõ thì tỉnh ra đánh, dặn đừng gõ thì khí bị cắt ngang và không được mài phẩm chất.
  - Môn phái: chưa dạy học trò thì cạn quỹ, dạy rồi thì có người tới đòi chỗ, tám năm vắng mặt thì học trò đứng đầu. Sổ quỹ xem được và cộng đúng từng đồng.
  - Được gì: đầy khí; từ 10 năm yên ổn mài phẩm chất một bậc, 100 năm mài hết; linh lực thêm theo lần ngồi lâu nhất, không cộng dồn.
  - Bản lưu schema 14, `save-v13.json` do bản 1d1088e ghi ra thật.

- **Đồng Ngoài Đê** (`Core/Plain.cs`, số ở `folk.p1.json` mục `wilds.plain`, đồ ở `items.p1.json` mục `plain`, hiển thị ở `Runtime/PlainView.cs` và `HudMap.cs`, hình ở `Tools/ArtGen/Plain.cs`). Kolf dặn ngày 29/12/2026: có pixel rồi thì làm thế giới mở hơn. Rộng 96 × 54 đơn vị, chừng 25 lần sân bến, camera chạy theo. Vào từ mép dưới bến hoặc từ sườn núi.
  - Mỗi đời mới một thửa đất khác: chín mốc, đường nối, bốn ổ thú, chín chỗ giấu đồ, cây cối đều sinh từ seed. Đi bộ qua cả chín mốc mất khoảng 72 giây nếu không dừng.
  - Bản đồ (M) chỉ hiện chỗ đã đi qua, mốc nghe kể thì vẽ vòng rỗng. Tắt tiếng chuyển sang phím N. Nền đất và tờ bản đồ (`Runtime/Pixel/PlainGround.cs`, `PlainPaper.cs`) là C# thuần nên xem được bằng công cụ hình.
  - Thú tự đuổi khi lại gần và bỏ cuộc khi chạy đủ xa. Ổ trống 15 ngày.
  - **Người thứ bốn mươi hai.** Đêm vỡ đê 31 năm trước sổ ghi 41 người mà đếm được 42. Người ấy là một trong ba (hàng phở, thợ lợp, thầy trống), tùy đời. Ba chỗ cho ba dấu, mỗi người trong ba có đúng hai dấu, nên phải đủ dấu và nói chuyện mới loại được. Đoán sai trước mặt thì hỏi hết đường. Kết thúc nào cũng để lại hệ quả lâu dài.
  - Bản lưu schema 15, `save-v14.json` do bản dfdeb62 ghi ra thật. Thế giới cũ giữ nguyên, chỉ thêm một lối ở sườn núi.
  - Thứ tự lớp vẽ: đồ đứng dùng 0 đến khoảng 1200 vì đồng sâu, mọi hiệu ứng từ 1600 trở lên.

- **Bãi Vọng Triều** (`Core/Coast.cs`, số ở `folk.p1.json` mục `wilds.coast`, đồ ở `items.p1.json` mục `coast`, hiển thị ở `Runtime/CoastView.cs`, nền ở `Runtime/Pixel/CoastGround.cs`, hình ở `Tools/ArtGen/Coast.cs`). Rộng 80 × 48, vào từ mép dưới Đồng Ngoài Đê. Mỗi đời một bãi khác: bảy mốc, ba ổ, lạch, gò.
  - Đất có độ cao (`TideGround`), nước có mực (`World.WaterLevel`). Một vòng triều chỉ chạy khi người chơi ở đó. Ngập quá `deep` là không với tới đồ dưới đất, đứng lâu thì bị cuốn. Cứ `springPeriod` ngày có một kỳ nước rút xa hơn, chỉ khi ấy vài chỗ mới lộ ra.
  - Hai vùng rộng dùng chung `LandDef`, `LandState`, `PlainMap`. Thêm vùng thứ ba thì theo cách này. `World.Land` là vùng đang đứng hoặc vùng rộng vừa rời, bản đồ (M) hiện vùng ấy.
  - Nước trong Unity: một ảnh độ thấp của đất, bốn `SpriteMask` cắt ở bốn mức, mỗi mức một dải thứ tự vẽ riêng (`ShoreOrder`, cách nhau 10). Vật liệu của mask gán từ `SpriteBank.mask`. Nếu trong game nước phủ kín hoặc không thấy nước thì xem ở đây trước.
  - **Người trên bậc đá.** Dưới bậc đá chỉ lộ khi nước rút xa là Lục Viễn, cha của Lục Nghi, giơ đèn chặn biển từ đêm vỡ đê và đan dép cho con mỗi năm một chiếc. Ông không tin lời nói suông, chỉ tin câu mà biển không biết: "quai trái vẫn lỏng", lấy từ Lục Nghi khi đưa cô chiếc dép. Tiễn ông về hay thổi tắt đèn thì biển đều lên cao hơn mãi mãi (`TideLoose`), thắp hải đăng thì cứu được ruộng muối.
  - Cứu cá voi con thì lần sau bị cuốn sẽ được đưa vào bờ. Xẻ nó thì có dầu thắp đèn và ông từ không đưa dép, phải lấy trộm.
  - Bản lưu schema 16, `save-v15.json` do bản 4cb422c ghi ra thật. Thế giới cũ giữ nguyên, chỉ thêm một lối ở mép dưới đồng.

- **Trấn Cầm Canh** (`Core/Town.cs`, số ở `folk.p1.json` mục `wilds.town`, đồ ở `items.p1.json` mục `town`, hiển thị ở `Runtime/TownView.cs`, nền ở `Runtime/Pixel/TownGround.cs`, hình ở `Tools/ArtGen/Town.cs`). Rộng 84 × 50, vào từ mép trên Đồng Ngoài Đê. Mỗi đời một trấn khác: tám mốc, chín chỗ giấu đồ, không có ổ thú. Đi hết tám mốc rồi về mất trung bình 48 giây.
  - Một vòng ngày 110 giây, chạng vạng 20, đêm 90, chỉ chạy khi người chơi ở đó. Ngồi quán để chờ tới giờ khác. Chợ, sổ và sân khấu mở theo giờ.
  - Đêm có ba lính tuần. Họ thấy theo hình quạt bị tường che, nghe tiếng chạy và tiếng lướt, đuổi, gọi nhau, mất dấu thì tìm quanh. Vòng tuần cố định theo đời, học được thì hiện trên bản đồ. Bị bắt mất một ngày, ít xu và phải ở lại phòng canh, không mất đồ. Có ba cách đi đêm hợp lệ (đèn đỏ, áo đệ tử, tờ đi đêm), hiên quán và bậc hầm là chỗ trú.
  - `WayFinder` tìm đường trong lưới cho lính tuần. Mô phỏng 24 đêm đi lại không để ý: bị thấy 23, chạy thoát 12.
  - Hình quạt vẽ trên đất đúng bằng luật (`World.SightOf`, `Town.SeeArc`, `Reach`). Đèn đường chỉ thắp 14 ngọn gần nhất. Màu trời theo `World.Darkness`.
  - **Lệnh xẻ đê.** Đêm vỡ đê 31 năm trước đê ngoài bị xẻ để giữ trấn, hải đăng bị tắt để chuyến đò đèn đỏ không ghé vào mà thấy. Tờ lệnh giấu sau kệ sổ, dấu ngón tay có sẹo là của đội trưởng tuần. Ba kết thúc: dán cho cả trấn đọc, trả lại tay ông, hoặc để ông tự ra nói (cần có người sống trên chuyến đò). Hai kết thúc đầu và cuối bỏ giới nghiêm, và người ở bến, ở đồng có câu riêng.
  - Bản lưu schema 17, `save-v16.json` do bản d277361 ghi ra thật. Thế giới cũ giữ nguyên, chỉ thêm một lối ở mép trên đồng.

- **Linh mạch** (`Core/Veins.cs`, số ở `folk.p1.json` mục `wilds.veins`, hiển thị ở `Runtime/VeinView.cs`, hình ở `Tools/ArtGen/Veins.cs`). Không thêm vùng mới mà phủ lên ba vùng rộng, để ra ngoài đó giống tu tiên hơn là đi bộ giữa đồng.
  - Mỗi vùng ba linh nhãn, vẽ sau cùng bằng dòng ngẫu nhiên riêng nên thế giới cũ không xê dịch gì. Nhãn 0 là chỗ mọi sợi chạy qua.
  - V vọng khí: tốn linh lực theo thời gian, thấy sợi khí, linh nhãn, và ánh vàng ở chỗ giấu đồ gần đó. Phải lại gần mới tính là tìm thấy.
  - Mỗi vùng đóng mở linh nhãn một kiểu: ngoài đồng ổ thú gần nhất uống mất, ngoài bãi nước phủ, trên trấn chỉ mở lúc sẩm và đêm. Ngồi hai ngày, sáu ngày sau mới đầy lại. Ngồi rồi thì theo mạch đi giữa các nhãn được, tốn linh lực.
  - G đạp kiếm từ Trúc Cơ, ở đồng và bãi, trấn cấm. Trên kiếm thì qua mọi vật, thú không với tới trừ thứ nổ, chém là xuống, trúng đòn là rơi, xuống chỗ trống gần nhất.
  - Ba tu sĩ (`npc.ngoai_de.swordsman`, `npc.vong_trieu.talismanist`, `npc.cam_canh.tinker`) đổi chỗ ngồi vài ngày một lần. So chiêu dùng chỗ đứng của "cái bóng" (`World.RivalId`), thua không mất gì, thắng lần đầu được một món và được ngồi trọn phần khí.
  - **Ba cây đinh.** Nhãn 0 của mỗi vùng bị đóng đinh từ 31 năm trước. Người đóng là ông thợ vá nồi, chữ và bùa của thầy ông, chủ động phủ. Thấy đủ ba thì chọn: nhổ (khí ×1,5, ổ thú đầy nhanh gấp đôi), đóng sâu (khí ×0,7, ổ thú thưa đi), hoặc ba người ngồi thay (khí ×1,25), lối cuối cần thắng cả ba và hỏi ra người đóng.
  - Người đạp kiếm bay ngang trời thỉnh thoảng đi qua đồng và bãi, chỉ để nhìn, nhiều hay ít theo cách chuyện kết thúc.
  - Bản lưu schema 18, `save-v17.json` do bản 1f5fea2 ghi ra thật. Thế giới cũ giữ nguyên.
- **Luyện đan** (`Core/Alchemy.cs`, số ở `folk.p1.json` mục `wilds.alchemy`, hiển thị ở `Runtime/HerbView.cs` và `HudBrew.cs`, hình ở `Tools/ArtGen/Alchemy.cs`).
  - Cây thuốc và lò vẽ sau linh mạch bằng dòng ngẫu nhiên riêng, thế giới cũ không xê dịch. Mỗi loại cây mở một kiểu: cỏ lúc nào cũng hái được, ngải đợi dọn ổ thú gần nhất, rong đợi nước ngập ngang mắt cá, hoa đèn đợi đêm, nấm chỉ thấy khi vọng khí. Hái rồi vài ngày mọc lại, chỗ hái có dấu lá trên bản đồ.
  - Nấu: bỏ hai vị, giữ F đưa linh lực vào lửa, buông cho nguội. Lửa có quán tính. Giữ kim trong khoảng sáng đang trôi bốn giây là một chuyển, tối đa ba. Sau chuyển đầu thì E mở nắp lấy, hoặc giữ tiếp với khoảng hẹp và trôi nhanh hơn. Ngoài khoảng quá 3,4 giây cộng dồn thì hỏng, quá nóng thì nổ (mất 25 máu, không chết). Phím lướt để bỏ lò. Bị đánh thì giữ phần đã xong. Mỗi mẻ một ngày.
  - Ba lò ba tính: đồng có gió báo trước 0,7 giây, bãi nguội nhanh, trấn bốc nhanh.
  - Độ khó đo bằng tay giả phản ứng chậm 150, 250 và 330 ms, mỗi loại đan 36 mẻ mỗi lò: gần như mẻ nào cũng qua chuyển đầu, 150 ms luôn được ba chuyển, 250 ms được 2 đến 12 trên 12, 330 ms gần như không. Người thật chưa thử.
  - Mười cặp thuốc, bảy cặp ra đan, ba cặp ra xỉ, sổ đan nhớ cặp đã thử. Càng nhiều chuyển càng mạnh (100, 150, 200%) và càng ít độc (4, 2, 1 trên giới hạn 6, hai ngày tan một). Mỗi lúc chỉ một viên giữ sức, qua ngày thì tan.
  - **Ba cái lò là một người.** Thầy của Diệp Tảo vốn là lò đan thành người, hết thuốc giữ hình thì về đất sau khi nhường phần cuối cho một đứa bé (là người chơi nếu mang thân phận dòng máu sông). Diệp Tảo nếm thuốc tới mất vị giác. Đọc đủ ba lò rồi hỏi cô thì chọn: thả viên Giữ Hình vào lửa (ông về giữ lửa, lò hết tính nết), đậy nắp cho ngủ (lò lâu hỏng hơn), hoặc đưa viên ấy cho cô nếm (cô mua đan giá gấp đôi). Người nối nghề cũng kể được, nhưng không nhận viên đan.
  - Bản lưu schema 20, `save-v19.json` do bản 27c3975 ghi ra thật.

- **Chuyến hàng** (`Core/Haul.cs`, số ở `folk.p1.json` mục `wilds.haul`, hiển thị ở `Runtime/HaulView.cs`, hình ở `Tools/ArtGen/Haul.cs`).
  - Ba ngày một chuyến, luân phiên muối (bãi triều về trấn), thuốc (trấn về bến), gạo (bến ra bãi triều), bốn thùng mỗi chuyến. Xe đi theo đường đã vẽ (`PlainMap.ByRoad`). Cổng mở sau khi có đường (bãi triều, trấn) nay có lối mòn nối vào đường gần nhất (`Spurs`), chỉ là hình trên đất, không dời vật gì trong thế giới cũ.
  - Kệ hàng từ 0 đến 10, mức giữa 5, ba ngày vơi một. Thiếu thì đắt 14% mỗi nấc, thừa thì rẻ 6%. Hàng ấy kéo theo giá vài món của người mua. Người chơi vác tối đa hai thùng, mỗi thùng chậm 14%, không đạp kiếm được khi đang vác.
  - Quãng xấu: người chơi ở gần thì có người chặn xe, một người cầm gậy và hai người chạy thùng. Chạm hoặc chém người ôm thùng thì họ thả ra và chạy, không ai chết. Người cầm gậy bỏ đi khi đuối.
  - Đo bằng tay giả, 24 chuyến mỗi kiểu, trung bình trên 4 thùng: đứng nhìn còn 2,0; đuổi thùng 4,0; giữ người cầm gậy 2,5; chỉ đi theo 2,9. Đuổi thùng giữ được nhiều nhất nhưng mất khoảng 23 máu. Người thật chưa thử.
  - **Người chặn xe là những nhà mất tên trong sổ hộ tịch đêm vỡ đê.** Người đánh xe vạch phấn lên thùng họ được lấy. Ba kết: báo đội trưởng (xóm bị dỡ), giữ kín (mất một thùng mỗi chuyến), chia công khai (chuyến nào cũng bớt một thùng trao giữa ban ngày).
  - Lưu ở vùng rộng từng có thể báo "Lưu thất bại": lúc nạp, bản đồ được khám phá lại từ đúng chỗ đứng nên khác bản vừa ghi. Đã sửa, có test giữ.
  - Bản lưu schema 21, `save-v20.json` do bản f0be5bd ghi ra thật.

- **Quá khứ của nhân vật chính** (`Core/Past.cs`, số ở `folk.p1.json` mục `opening.past`, hiển thị ở `Runtime/OpeningView.cs`, hình ở `Tools/ArtGen/Opening.cs`). **Không ghi lời giải ở đây**, xem ghi nhớ dự án (`past-of-the-player.md`), và không kể cho Kolf.
  - Mở sau khi đã xem nấm mộ sau kho. Ba nơi, thứ tự nào cũng được: Nhà Lưu Thư ban ngày, một mắt linh mạch, Bậc Đá lúc triều kiệt nhất. Rồi về nấm mộ. Dòng việc ở góc màn hình chỉ bước kế.
  - Mọi thứ nằm trong `Heard` (`past.*`, `past_end.*`), nên bản lưu vẫn là schema 21. Bản lưu đã qua đoạn mở đầu ghé nấm mộ là vào được. Bản lưu không có thân phận thì không có mạch này, và người kể lại nhắc điều ấy.
  - Cờ của gò mộ đổi tên thành `mound_told`, vì `grave_told` đã thuộc về chuyện người đốt than.
  - Bảng đặt tên nay dùng cho cả tên người (`NamingTitle`). Xem hình riêng: `ArtGen.exe graves <file.png>`.

- **Yêu thú lớn** (`Core/Great.cs`, số ở `folk.p1.json` mục `wilds.greats`, hiển thị ở `Runtime/GreatView.cs`, hình ở `Tools/ArtGen/Great.cs`, xem riêng bằng `ArtGen.exe greats <file.png>`).
  - Hổ ở đồng, thuồng luồng ở bãi, cáo ở trấn (chỉ ra ban đêm). Mỗi con có ba chỗ nằm, vài ngày đổi một lần theo số của thế giới. Mỗi chỗ có ba dấu vết từ làng dẫn tới. Bản đồ vẽ bằng dòng số riêng nên thế giới cũ không dời vật gì. Chỗ nằm cách đường xe bò ít nhất 9 ô để không ai chặn mất chuyến hàng.
  - Nó dùng chung ô "bóng" với mọi địch khác, `Move == "great"`. Lại gần thì nó gầm trước rồi mới đánh. Chạy xa là thoát, vết thương lành dần theo ngày.
  - Mỗi con một mẹo và một chỗ yếu. Hổ nấp cỏ (cỏ động chỉ chỗ), nhảy trúng cây thì choáng. Thuồng luồng lặn nước, lên cạn thì chậm và đau hơn. Cáo hoá ba, đứng cạnh đèn sáng thì khói tan.
  - Gục rồi thì chọn: hạ (được món đồ riêng, thú nhỏ trong vùng về sớm hơn), tha (thú nhỏ không đánh người chơi nữa, ở bãi lội nước nhẹ hơn, ở trấn lính tuần nhìn gần hơn), hoặc để đó tới hết ngày.
  - Đo bằng tay giả, 12 trận mỗi kiểu, thắng khi vụng / đều tay / biết nết: đồng 8, 12, 12; bãi 6, 12, 11; trấn 8, 12, 12. Mỗi trận 16 đến 32 giây. Người thật chưa thử.
  - Bản lưu schema 22, `save-v21.json` do bản 901b16b ghi ra thật.
- **Biển Mây** (`Core/Sky.cs`, số ở `folk.p1.json` mục `wilds.sky`, hiển thị ở `Runtime/SkyView.cs`, đảo do game vẽ lúc chạy ở `Runtime/Pixel/IslePainter.cs`, đồ vật ở `Tools/ArtGen/Sky.cs`). Xem hình không cần Unity: `Tools\art.ps1 -Sky <landmark|entry|all|map> -Out <file.png>`.
  - Lên bằng cột gió giữa đồng, từ Trúc Cơ (cần đạp kiếm). Đi bộ hay lướt không ra khỏi mép đảo. Hết linh lực giữa trời thì rơi, có người vớt, không chết.
  - Bay là chơi: luồng gió đẩy nhanh, cột gió nâng, hạt linh khí ăn giữa trời, bấm lướt lúc đạp kiếm thì vọt. Mây dông báo vòng trước khi đánh, bay thẳng thì trúng, đổi hướng thì né được.
  - Đua với hạc qua các vòng, đuổi diều mang thư (chạy một lúc thì mỏi). Tay giả thắng hạc 6/6 hơn 12% đường, bắt diều trung bình 4,8 giây. Người thật chưa thử.
  - Cột gió trên đồng đặt bằng dòng số riêng nên thế giới cũ không dời vật gì. Không có linh mạch ở trên này, và chuyện của vùng giải thích vì sao.
  - Ma gió nhảy ra sau lưng chỉ trong đảo của nó. Trước khi sửa, có lần nó nhảy sang đảo bên cạnh, đi bộ không tới được.
  - Chuyện dài "Núi Không Chân": ba lá thư, ba người, ba cách kết. Người nào nhận thư nào đổi theo thế giới, đọc thói quen mới biết. Trao nhầm thì họ nhớ nhầm.
  - Bản lưu schema 23, `save-v22.json` do bản trước ghi ra thật.
- **Hai phái tranh linh mạch** (`Core/Feud.cs`, số ở `folk.p1.json` mục `wilds.feud`, hiển thị ở `Runtime/FeudView.cs`, cờ và trại ở `Tools/ArtGen/Feud.cs`). Xem hình không cần Unity: `Tools\art.ps1 -Feud <fight|blade|cup|maker|map> -Out <file.png>`.
  - Bắt đầu vài ngày sau khi người chơi mở linh nhãn đầu tiên ở vùng rộng. Hai phái cứ mấy ngày lại tranh một nhãn, người chơi đứng ngoài thì họ vẫn tranh và tự kết. Tay giả chạy 60 thế giới: hai bên thắng gần ngang nhau, kéo 28 tới 160 ngày.
  - Trận có năm lá: mộc, hoả, thổ, kim, thuỷ, mỗi lá một kiểu đòn. Vòng báo theo người chơi tới 0,42 giây cuối thì khoá. Lá vừa đánh xong thì lá bị nó khắc rũ xuống, chỉ lá rũ chém được, chém lá khác thì bị dội. Mỗi lá cần hai nhát, ba lá đổ thì vỡ trận.
  - Một phái đốt cờ theo vòng tương sinh, phái kia theo vòng tương khắc. Sợi chỉ nối các lá trên đất vẽ đúng thứ tự đó.
  - Tay giả chỉ chém mà không né: thắng 7/8, mất 61% máu ở Luyện Khí và 46% ở Trúc Cơ. Biết né thì không mất máu, một trận chừng 18 giây. Người thật chưa thử. Thua không chết, tỉnh dậy ngoài trận.
  - Nhãn đang có người ngồi thì cờ rũ hết, không chặn ai. Linh nhãn có đinh không ai tranh.
  - Vị trí trại rút bằng dòng số riêng nên thế giới cũ không dời vật gì.
  - Chuyện dài của phần này kể qua lời người trong trại và mép cờ rách. Không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 24, `save-v23.json` do bản trước ghi ra thật.

- **Nguyên Anh và xuất hồn** (`Core/Soul.cs`, số ở `folk.p1.json` mục `wilds.soul`, lôi kiếp thứ ba ở mục `cultivation`, hiển thị ở `Runtime/SoulView.cs`, hình ở `Tools/ArtGen/Soul.cs`).
  - Muốn chịu lôi kiếp thứ ba phải đã ngồi ít nhất một linh nhãn ở cả ba vùng rộng. Giữa trận hồn bị gọi ra khỏi xác, sét đuổi theo hồn, hết sét phải về xác cho kịp.
  - Phím H xuất hồn ở ba vùng rộng, khi không đánh nhau. Hồn bay qua cây và nhà, không quá 34 đơn vị kể từ xác. Hồn lực vơi dần, đi xa vơi nhanh hơn, về xác thì đầy lại.
  - Xác bỏ trống một mình thì có thứ mò tới. Để xác gần người sống, đốt hương, hoặc quay về chém thì giữ được. Mất xác thì mất một ngày và ít tiền, không chết.
  - Mỗi vùng rộng có ba người lạc, ba kiểu tìm: dắt về, lần theo tiếng, và chơi trốn. Tay giả đưa về được 54 trên 55 lần, 6 tới 14 giây mỗi người. Dắt mà không chém quạ thì không bao giờ tới nơi.
  - Có hồn thì mỗi ngày một lần, đòn chí mạng chỉ đánh văng hồn ra: gom ba mảnh rồi về xác trong 6 giây là sống.
  - Chỗ của người lạc rút bằng dòng số riêng nên thế giới cũ không dời vật gì.
  - Sự kiện phát ra ngay lúc bấm phím sẽ mất, vì `Tick` xoá danh sách ở đầu mỗi nhịp. Việc bấm phím mà cần chữ hay tiếng thì để nhịp sau phát, như `leftHow`.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 25, `save-v24.json` do bản trước ghi ra thật.

- **Minh giới, Bờ Bên Kia** (`Core/Nether.cs`, `Core/NetherTalk.cs`, số ở `folk.p1.json` mục `wilds.nether`, hiển thị ở `Runtime/NetherView.cs`, nền ở `Runtime/Pixel/NetherGround.cs`, hình ở `Tools/ArtGen/Nether.cs`).
  - Sang bằng thuyền đỏ đậu trên lạch cạn ở Đồng Ngoài Đê, một đồng tiền đò. Về thì bờ bên này đã qua một ngày. Bên ấy không có ngày, không ngự kiếm, không khai nhãn, không xuất hồn.
  - Cái đèn cầm tay là đồng hồ: 60 giây ngoài chỗ tối, vào chỗ có đèn thì ấm lại. Tắt hẳn thì tỉnh dậy ở bờ bên này, mất hai ngày và ba đồng. Phím V che đèn: khó bị thấy hơn nhưng đèn cạn nhanh hơn.
  - Tám trụ đèn dọc đường, thắp rồi thì sáng mãi, mỗi trụ thêm 5 giây hơi ấm. Thắp đủ tám thì được một món đồ.
  - Người quên tên thấy đèn thì tới bám. Lướt là họ buông, chém thì họ tan rồi lại về, còn đứng yên soi đèn vào mặt họ một lúc thì họ nhớ ra tên mình. Ba kiểu người, lâu mau khác nhau (0,9 tới 2,3 giây). Tháp Tên thưởng ở mốc 5, 12, 20.
  - Ba lời nhắn giữa người bên ấy và người còn sống ở bến, trấn, núi. Người sống đã mất vì thời gian trôi thì có câu khác.
  - Có một đoạn dẫn đường đi chậm qua chỗ tối. Tay giả: chậm 0,25 giây tới nơi 8/8, chậm 0,5 giây 8/8 nhưng có lúc phải quay lại, cắm đầu đi không soi thì 2/8. Một lượt 22 tới 33 giây.
  - Chỗ của vùng này rút bằng dòng số riêng: 540 dòng bản đồ cũ giống hệt.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 29, `save-v28.json` do bản 7281417 ghi ra thật.
- **Sơn môn** (`Core/Mount.cs`, `Core/MountTalk.cs`, số ở `folk.p1.json` mục `wilds.mount`, hiển thị ở `Runtime/MountView.cs`, nền ở `Runtime/Pixel/MountGround.cs`, hình ở `Tools/ArtGen/Mount.cs`).
  - Lên bằng bậc đá ở mép tây Đồng Ngoài Đê. Núi ba tầng, vách đá chỉ hở ở vài chỗ, đi lại tự do. Từ Trúc Cơ trở lên thì dựng lại được cổng.
  - Dựng cổng rồi mỗi ít hôm có một người lên xin học, tất cả năm người. Nhận hay không là tùy người chơi, ai bị từ chối sẽ quay lại sau.
  - Dạy không phải bấm nút chờ. Ra sân tập, học trò đâm thật, vòng sáng khép lại quanh chân họ: khép hết là lúc đâm. Lướt tránh vào phút cuối thì học trò học được, tránh sớm quá hay đứng xa quá thì không. Mỗi người đâm một kiểu.
  - Mỗi ngày mỗi người một việc: làm ruộng, gác cổng, đọc sách, hái thuốc, nghỉ. Hết gạo thì họ đói và bớt tin.
  - Sáu viên đá trận quanh ba lối lên, mỗi viên chọn một mặt: Rễ níu chân, Lôi giật, Kính làm lạc.
  - Có đêm kẻ lạ lên núi theo ba lối. Có mặt thì tự tay giữ, bỏ đi xa thì học trò và đá trận tự lo. Để chúng lọt thì mất ít gạo, ít tiền và lòng tin, không mất học trò.
  - Tay giả: chậm 0,25 giây và mỗi 0,7 giây một nhát thì một mình giữ được 8/8 đêm đầu, 7/8 đêm thứ bảy; không ai làm gì thì 0/8. Một đêm 36 tới 60 giây. Lướt phút cuối học được 5/5 nhát ở mọi người, cứ lao vào thì khoảng một nửa.
  - Chỗ của núi rút bằng dòng số riêng: 480 bản đồ cũ vẽ ra giống hệt.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 28, `save-v27.json` do bản trước ghi ra thật.
- **Linh thú đồng hành** (`Core/Companion.cs`, `Core/CompanionTalk.cs`, số ở `folk.p1.json` mục `wilds.beasts`, hiển thị ở `Runtime/BeastView.cs`, hình ở `Tools/ArtGen/Beasts.cs`).
  - Không bắt, không thuần bằng đánh. Chồn cỏ (Đồng Ngoài Đê): nó cắm cúi thì bước, nó ngẩng lên thì đứng im. Rái cá (Bãi Vọng Triều): đón sỏi nó tung. Mèo đèn (Trấn Cầm Canh, chỉ ban đêm): đi theo, không gần quá mà không để lạc. Làm nó sợ thì mai quay lại.
  - Phím B mở bảng: xem, cho ăn, vuốt ve, đặt tên, gọi hoặc cho về. Mỗi lúc một con đi cùng. Món nó thích thì lớn nhanh gấp đôi lương khô, mỗi ngày một bữa.
  - Một chiêu mới trên thanh, "Sai Linh Thú": mỗi con đánh một kiểu. Không có địch thì nó đi tìm chỗ giấu đồ chưa mở; mèo thì dụ lính tuần đêm đi chỗ khác.
  - Tay giả làm quen: chậm 0,25 giây được 6/6 ở cả ba con (5, 9 và 17 giây), chậm 0,42 giây vẫn 6/6, cứ xông tới thì 0/6. Có thể hơi dễ với người thật.
  - Chỗ ở rút bằng dòng số riêng nên thế giới cũ không dời vật gì.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 27, `save-v26.json` do bản trước ghi ra thật.
- **Thần thú, thú cưng, thú hoang, boss giữ cơ duyên** (`Core/Fauna.cs`, số ở `folk.p1.json` mục `wilds.beasts.fauna` và `wilds.greats.keepers`, hiển thị ở `Runtime/FaunaView.cs` và `Runtime/BeastFrames.cs`, hình ở `Runtime/Pixel/Divine.cs` và `DivineSmall.cs`).
  - Kolf chê bảy loài trước phèn, muốn thần thú tu tiên và thần thoại nơi khác, cấp thấp chỉ cưỡi ngựa và phi kiếm, thần thú thì cấp cao hoặc có duyên nuôi từ bé. Loài cũ vẫn giữ.
  - Mười dòng: cửu vĩ hồ, kỳ lân, bạch hổ, nguyệt lang, phượng, rồng, côn bằng, thiên mã, sư thứu, Sleipnir. Cửu vĩ có 7 dạng, rồng có 8 (ứng long có cánh, hai rồng Bắc Âu bốn chân). Dạng là một loài riêng có `of` trỏ về loài gốc: chữ nào không viết riêng thì `GameFlow.T` lấy của loài gốc. Khi gieo gặp ai thì chọn dòng trước rồi mới chọn dạng, nên nhiều dạng không làm cáo và rồng dễ gặp hơn.
  - Mỗi ngày mỗi vùng: khoảng 4% có con non, 11% có con lớn. Con lớn chỉ chịu người Kim Đan. Con non ai làm thân cũng được, lớn chậm gấp ba, lớn rồi thì cưỡi được ở mọi cảnh giới. Rùa và hươu giờ cần Trúc Cơ, chép mây cần Kim Đan.
  - Thú cưng (thỏ, gấu trúc đỏ, mèo mướp, vịt con): ngồi yên cho nó lại gần rồi đưa đồ ăn, không đánh nhau. Con non của thần thú cũng đi theo như thú cưng.
  - Thú hoang gieo lại mỗi ngày, không lưu. Sói và lôi báo đi săn người yếu, báo trước bằng vệt trên đất, sợ người cảnh giới cao.
  - Bốn boss: Thao Thiết (Đồng), Hydra (Bãi), Fenrir (Núi), Cerberus (bờ bên kia). Hạ rồi mở đàn đá: một vật đeo riêng, khí, tiền, mười ngày dễ gặp con non hơn. Mười hai ngày sau lại có con khác canh.
  - Hình thần thú do game tự vẽ lúc chạy trên một luồng phụ, bốn khung mỗi dáng đi, mỗi khung 5 tới 33 ms trên .NET. Không làm PNG vì đủ tuổi đủ dáng sẽ tốn cỡ 230 MB.
  - Tay giả: làm quen mọi loài hiếm được ít nhất 3/4 lần, 9 tới 17 giây. Boss: tay vụng thắng 2 tới 4 trên 6, tay đều thắng 6/6, 20 tới 42 giây.
  - Bản lưu schema 33, bản cũ vẫn mở. Xem đầu tiên: khung hình đầu của một con mới gặp có hiện trễ không, người ngồi có khớp lưng khi chạy không, thú hoang có đông quá không, vệt vồ của sói có kịp thấy không, đàn đá sau lưng boss có dễ thấy không.
- **Nhập Mộng** (`Core/Dream.cs`, `Core/DreamFight.cs`, `Core/DreamTalk.cs`, số ở `folk.p1.json` mục `wilds.dream`, hiển thị ở `Runtime/DreamView.cs`, hình ở `Tools/ArtGen/Dream.cs`).
  - Vì sao có: các vùng rộng đều là đi và tìm, xong một lần thì hết. Mộng là chỗ vào lại bao nhiêu lần cũng khác, đánh theo nhóm, mỗi lần chừng năm phòng.
  - Chiếu gối nằm trên Đồng Ngoài Đê, cách chợ một quãng. Cô hàng mì mách chỗ. Phím M trong mộng mở bảng luật và mảnh đang giữ.
  - Sáu kiểu phòng: đánh từng đợt, giữ đèn, gom mảnh gương, né sao rơi, phòng lặng, phòng cuối. Hết phòng thì chọn một trong ba mảnh mộng rồi chọn cửa. Năm họ mảnh (Đèn, Bóng, Nước, Gió, Nợ), có mảnh cần mảnh khác trước, có mảnh ghép hai họ.
  - Mỗi người cho gối có một luật riêng cho cả giấc: sàn trôi, bóng đi lại đường cũ, đói, đứng yên thì mọi thứ gần như ngừng, đèn quét, gương. Gối không của ai thì mỗi đêm xong lại sâu thêm, xuống sâu có hai luật cùng lúc.
  - Ngã trong mộng chỉ là tỉnh dậy. Máu, linh lực và hồi chiêu ngoài đời trả lại như lúc nằm xuống. Bụi mộng mua đồ và mở lựa chọn ở chỗ cô bán gối.
  - Số trong mộng đếm theo nhát chém thường của người chơi, nên người mới và người cảnh giới cao đều thấy khó cỡ nhau.
  - Bản lưu schema 34 (`wilds.dream`: `sand`, `runs`, `deep`), `save-v33.json` do bản trước ghi ra thật. Đang trong mộng thì không lưu được, tỉnh dậy mới lưu.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Kolf nhìn trước nhất ở Nhập Mộng: vệt báo đòn có đọc kịp khi đông không, năm phòng có quá dài hay quá khó không, luật mộng có hiểu ngay không, phòng cuối kiểu đám đông có tìm ra đúng người không, dây ở phòng cuối có thấy rõ không, màu có quá tối hay quá chói không.
- **Nhân Quả dọc đường** (`Core/Karma.cs`, `Core/KarmaTalk.cs`, chuyện và số ở `folk.p1.json` mục `wilds.karma`, chữ ở `text.vi.json`, hiển thị ở `Runtime/KarmaView.cs`, hình ở `Tools/ArtGen/Karma.cs`).
  - Vì sao có: đi giữa hai nơi cần tới thì đường trống. Giờ thỉnh thoảng có người ở bên đường, đứng lại hay đi thẳng đều được.
  - Nhịp: chỉ đếm lúc đang đi. Mỗi lần chỉ có một cuộc gặp, và không có khi đang vướng việc khác (đánh nhau, chuyến hàng, trong mộng).
  - Năm kiểu việc: so chiêu, đuổi theo, đỡ hộ, đưa đường, chơi bát úp. Thua việc nào cũng đi tiếp được.
  - Việc để lại ân, oán, nợ hoặc duyên. Người đó quay lại sau vài ngày hoặc sau vài cuộc gặp khác, có khi ở vùng khác. Phím J mở sổ xem còn dây dưa với ai. Oán chưa gỡ thì lôi kiếp nặng thêm, ân thì đỡ được một lần.
  - Người chơi thật mới gặp (`Guided`). Các lượt tự chạy cũ không gặp ai trừ khi bật `RoadsAlive`, để nhật ký đòn không đổi.
  - Thêm một chuyện: thêm vào `wilds.karma.stories` (các hồi, lựa chọn, kết cục, hồi sau) và chữ tương ứng. Trường lạ, kết cục dẫn tới hồi không có, thiếu chữ đều bị từ chối khi nạp hoặc khi test.
  - Bản lưu schema 35, `save-v34.json` do bản trước ghi ra thật. Dây ân oán được lưu, cuộc gặp đang dở thì không.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Kolf nhìn trước nhất: gặp có dày hay thưa quá không, có thấy người từ xa không, bát xáo có theo kịp mắt không, đốm lửa bay vào người ngồi có kịp đỡ không, đường người chạy trốn có đuổi được không, sổ (J) đọc có hiểu không.
- **Mượn thế đất trời, Hóa Thần** (`Core/Terrain.cs`, `Core/TerrainTalk.cs`, số ở `folk.p1.json` mục `wilds.terrain`, chữ ở `text.vi.json`, hiển thị ở `Runtime/TerrainView.cs`, hình ở `Tools/ArtGen/Terrain.cs`).
  - Vì sao có: sáu vùng rộng khác nhau về cảnh mà đánh nhau thì vùng nào cũng như vùng nào. Giờ mỗi vùng cho một thứ sức riêng, và phải đi khắp các vùng mới lên được cảnh thứ năm.
  - Đường vào: bà gánh đất trên Đồng, nói chuyện khi khí đã chạy được một vòng. Sau đó mới thấy chỗ đất nghe, mỗi vùng hai chỗ.
  - Mượn là giẫm đúng năm dấu, trượt được hai lần. Mỗi vùng một luật: Đồng dấu trôi theo gió, Bãi có sóng tỏa ra, Trấn theo nhịp chuông, Núi đá rơi vào chỗ vừa đứng, Biển Mây dấu tắt nhanh, Bờ Bên Kia nhớ thứ tự.
  - Phím T thả thế: cỏ xô, triều gom, ba tiếng chuông, núi rơi, mây nhấc rồi sét, đêm phủ. Mang được 0/1/2/3/4 thế theo cảnh giới. Dưới Hóa Thần thả từng thế một.
  - Thả xong là nợ. Về đúng vùng đạp lại thì trả được và đất tin thêm. Quá sáu ngày thì ở vùng đó có kẻ đòi nợ: đánh lui thì mất lòng tin, thua thì mất một năm thọ chứ không chết.
  - Hóa Thần cần bốn vùng tin, hết nợ, và một lần thở cùng đất (`World.NeedsOfSpirit` trong `Core/Gate.cs`). Danh sách ở linh mạch chỉ hiện chi tiết khi đã có người kể.
  - Lôi kiếp thứ tư 24 đạo: cứ ba đạo có một đạo lớn, đạo cuối phủ cả bãi. Mỗi vùng tin đỡ thay được một đạo lớn bằng phím T, phải chừa một vùng cho đạo cuối.
  - Ở Hóa Thần, T gọi được đất dưới chân ở bất cứ đâu, không nợ. Thế đang mang thì thả cùng lúc và mạnh hơn.
  - Đo bằng tay giả: đạp bộ chậm 0,25 và 0,4 giây đều 8/8 ở cả sáu vùng, đứng yên thì trượt cả. Lôi kiếp thứ tư 6/6 cho người biết né và chừa một vùng, đứng yên thì gục. Có thể dễ với người thật.
  - Chỗ đứng của mọi thứ rút riêng (`terrain`), nên thế giới cũ không đổi. Chúng tránh đường xe bò.
  - Bản lưu schema 38 (`wilds.terrain`). Schema 36 không được dùng. Bản schema 35 và 37 mở được.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Kolf nhìn trước nhất: có hiểu ngay sáu luật đạp bộ không, dấu kế tiếp có nổi bật trên từng nền không, thả thế có thấy đã tay không, vòng báo của đạo sét cuối có hiểu là phải bấm T không, dòng nhắc bên cạnh có dài quá không.
- **Thêm ngoài danh sách** (Kolf: "ko nhất thiết chỉ làm những gì t list ra"). Hình ở `Runtime/Pixel/DivineMore.cs`, nhân sư ở `Core/Sphinx.cs`. Không đổi schema.
  - Bảy dòng: huyền vũ (Bãi), voi chín ngà (Đồng), ngựa chín hồng mao (Núi), nghê (Trấn), chim Lạc (Bãi), lộc cửu sắc (Núi), vũ xà Quetzalcoatl (Biển Mây). Thú cưng: chuột nước đội cam, cú con, nhím con. Sống hoang: gấu trúc (Núi), trâu có cò đậu lưng (Đồng, Bãi).
  - Nhân sư ngồi trên một đảo mây, thay cho boss ở Biển Mây: ba câu đố trong 24 câu, sai thì mai quay lại, đúng cả ba được một điều (linh khí, tiền, hoặc báo trước ngày và vùng có con non thần thú). Lời báo giữ đúng dù sau đó đã nuôi con khác, và nằm trong sổ linh thú. Nghỉ theo từng đợt 12 ngày. Trạng thái nằm trong `Heard`: `sphinx.met`, `sphinx.shut.<ngày>`, `sphinx.solved.<đợt>`, `sphinx.told.<ngày>.<vùng>.<loài>`.
  - Chừng hai tới bốn phút một lần có bóng côn bằng, rồng hoặc phượng lướt qua mặt đất. Chỉ là hình, nằm trong `FaunaView.ShowPassing`.
  - Tay giả làm quen cả bảy dòng được 4/4 lần. Câu đố có câu nào lắt léo quá hay có hai đáp án đúng không thì phải người thật thử.
- **Bảy loài linh thú nữa, độ thân, tu hành, cưỡi** (`Core/Kin.cs`, `Core/KinTalk.cs`, số ở `folk.p1.json` mục `wilds.beasts.kin`, hiển thị ở `Runtime/KinView.cs` và `Runtime/Pixel/Mounts.cs`, hình ở `Tools/ArtGen/Kin.cs`).
  - Kolf muốn kiểu Pokémon: làm thân nhiều loài rồi đi cùng. Mỗi loài một cách làm quen riêng, không loài nào bắt bằng đánh: ngựa lau (Đồng, nghiêng ngược chiều nó hất), cóc mưa (Đồng, thở cùng nhịp bằng F), rùa bia (Bãi, đẩy về vũng nước), gà gáy sai giờ (Trấn, ban ngày, chạm ba lần), hươu rêu (Núi, bước lại các bước của nó), tê tê đồng (Núi, né năm cú lăn), chép mây (Biển Mây, bay theo).
  - Độ thân 0 tới 100, bốn nấc: chịu cho cưỡi, tự ra tay, đỡ thay một đòn chí mạng mỗi ngày, sai không tốn linh lực. Lên bằng vuốt ve, cho ăn, đi cùng, đánh cùng.
  - "Đâu phải mỗi con người có thể tu": con đã khôn thì tự tích đạo hạnh theo ngày và theo trận, đủ thì đón lôi kiếp. Vòng vàng là sét đánh vào nó, đứng vào thì chịu thay; vòng đỏ là đánh vào mình, né. Qua được thì thành yêu đan, dáng thứ tư. Thú hoang cũng già đi theo năm của thế giới (1800 và 18000 ngày).
  - Cưỡi: phím Z. Ngựa nhanh nhất và húc xuyên địch, hươu nhảy qua vật cản, rùa đi trong nước và rút vào mai, chép bay không tốn linh lực. Vung kiếm thì tự xuống, trúng đòn thì ngã (trừ rùa). Không cưỡi trong trấn và bờ bên kia.
  - Tay giả làm quen: chậm 0,2 giây được 5/5 ở cả bảy loài (4 tới 17 giây), chậm 0,38 giây vẫn 5/5, đứng yên 0/5. Có thể dễ với người thật.
  - Gợi ý về một con đã gặp giờ chỉ hiện khi ở gần chỗ nó, để không che các gợi ý khác.
  - Bản lưu schema 31, `save-v29.json` do bản 8cbdea2 ghi ra thật. Schema 30 để cho phần giao diện.
  - Xem đầu tiên: người ngồi trên lưng thú có khớp không lúc phi và lúc nhảy, mũi tên của ngựa (chỉ hướng cần nghiêng) có hiểu ngay không, vòng thở của cóc, vệt lăn của tê tê, hai màu vòng sét.
- **Pháp thuật ngũ hành và ngộ đạo** (`Core/Spells.cs`, `Core/Insight.cs`, số ở `abilities.p0.json` mục `arts` và `elements`, nơi chốn ở `folk.p1.json` mục `wilds.insight`, hiển thị ở `Runtime/SpellView.cs`, hình ở `Tools/ArtGen/Spells.cs`).
  - Làm vì Kolf từng thấy game giống kiếm hiệp hơn tu tiên. Mỗi hành hai pháp, pháp nào cũng để lại một thứ sống riêng trên đất: mọc, cháy, đứng, ngân, chảy. Các thứ ấy gặp nhau thì có chuyện: nước dập lửa ra hơi, lửa đốt dây leo, nước tưới cây.
  - Tương sinh: pháp kế trong vòng Mộc Hỏa Thổ Kim Thủy tung trong 6 giây thì nửa giá và mạnh gấp rưỡi. Đủ năm hành nối nhau thì mọi pháp sẵn sàng ngay và được nuôi trong 6 giây. Ô chiêu được nuôi sáng lên theo màu hành, năm hạt quanh chân cho biết vòng đi tới đâu.
  - Tương khắc: mỗi loại thú có một hành, ghi sau tên khi đã biết ít nhất một pháp. Khắc đúng thì đau gấp rưỡi, nuôi nhầm thì còn bảy phần. Người thì đủ năm hành nên không khắc.
  - Không ai dạy pháp. Tìm ra chỗ, ngồi xuống đúng lúc, rồi chỉ dùng mắt theo một đốm sáng, mỗi hành chạy một kiểu. Sai thì ngồi lại, không mất gì.
  - Dùng pháp thật 12 trận thì thuần. Về chỗ cũ ngồi lại để chọn một trong hai lối, đổi lại lúc nào cũng được.
  - Tay giả: mắt chậm 0,16 giây học được cả mười, 9 tới 13 giây mỗi chỗ; mắt chậm 0,3 giây và tay run thì được 6 trên 10 ở lần ngồi đầu. Có pháp thì heo rừng 4 còn 3 giây, bóng gương 4 còn 2 giây, còn ma trơi và đá sống lâu hơn (5 lên 8 giây) vì tay giả mải tung pháp.
  - Chưa tung pháp nào thì trận đánh cũ giữ nguyên từng nhịp. Nơi ngộ rút bằng dòng số riêng nên thế giới cũ không dời vật gì.
  - Bảng chiêu có trang riêng cho pháp, phím trái phải để lật.
  - Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Bản lưu schema 26, `save-v25.json` do bản trước ghi ra thật.

- **Cửa cảnh giới** (`Core/Gate.cs`, số ở `folk.p1.json` mục `cultivation.gates`, test ở `Tests/GateTests.cs`).
  - Mỗi cửa có điều kiện cứng (tu vi đầy, đủ trang, khẩu quyết của vài người khác nhau, vật dẫn) và điều kiện mềm chỉ làm sấm nhẹ đi. Danh sách hiện ở linh mạch và ở trang cảnh giới (phím U). Người chơi biết trước mọi thứ, không có xúc xắc.
  - Khẩu quyết: mỗi đời chỉ vài người trong danh sách thật sự biết. `LinesNeeded` tự giảm khi người biết đã mất hoặc không còn chịu nói, nên không cửa nào khóa vĩnh viễn.
  - Tu vi tăng theo tám đường, mỗi đường có trần riêng cho từng cảnh, quá trần thì chậm. Quá nửa từ đan thì gốc nổi, sấm dài thêm.
  - Vật dẫn để lại dấu riêng cho cảnh sau. Vấn tâm hỏi chuyện có thật trong đời này. Từ cửa thứ hai có sét đôi.
- **Nhịp lên cảnh giới** (`Core/Gate.cs`, `Core/Fellow.cs`, test ở `Tests/PaceTests.cs`, in bảng đo: `VanDao.Tests.exe <Data> pace`). Đo ngày 30/12/2026, từ cảnh một tới cảnh năm.
  - Trước đó: đóng cửa mười năm một lần là đầy bất cứ cảnh nào, ngồi mãi một bồ đoàn thì 5, 22, 34, 51 lượt là đầy. Đi đủ đường thì 11, 15, 21, 23 việc, nên đi một đường gần như không thiệt gì.
  - Giờ mỗi đường chạy nhanh tới trần, chậm còn một phần tư trong một phần tư trần nữa (`wornPercent`), rồi chỉ còn năm phần trăm (`crawlPercent`). Ngồi một mình cần 8, 74, 129, 204 lượt; đi đủ đường cần 10, 19, 25, 36 việc. Không cửa nào khóa: cảnh đầu vẫn qua được chỉ bằng ngồi, trung vị của tán tu từ 32 lên 45 ngày.
  - Bế quan bao lâu cũng chỉ tới hết đường ngồi: 62, 50, 43 phần trăm ở cảnh hai, ba, bốn. Bảng ở bồ đoàn nói trước con số ấy.
  - Thứ cho sẵn một cục (đan, cát mộng, đá xẻ sạch, chuyện dọc đường, rễ, quà của khe) nhân với `giftPercent` của cảnh: 100, 80, 60, 45. Thêm nguồn mới kiểu này thì gọi `Take`, nguồn kiểu dạy cho ai cũng như nhau thì gọi `Learn`.
  - Tiền không mua được cảnh giới: công việc được 4 đến 6 đồng một ngày ở mọi cảnh, xẻ đá biết tính lời chừng 6 đồng một hòn, phòng tĩnh tọa cũng chịu trần của đường ngồi. Giá cả giữ nguyên.
  - Lôi kiếp giữ nguyên: 9, 14, 16, 24 đạo, cảnh nào cũng chịu được chừng bốn đạo trúng. Giao đấu giữ nguyên.
  - Đồng đạo từng lên quá nhanh: sau một năm không còn ai Luyện Khí, sau mười năm Nguyên Anh đông nhất. Giờ mỗi cảnh lâu gấp bốn cảnh trước, và sáu người có `year` chỉ lên đường khi cảnh của họ vắng hơn lúc đầu. Sau 1, 10, 30 năm: thấp nhiều cao ít. Sau 100 năm vẫn vắng người Luyện Khí.
- **Người tu hành** (`Core/Adept.cs`, số ở `wilds.adepts`, hiển thị ở `Runtime/AdeptView.cs`, hình ở `Tools/ArtGen/Adept.cs`).
  - Hai mươi chiêu: năm hành, mỗi cảnh thêm một chiêu. Trúc Cơ có khí hộ thân, Kim Đan biết lách, Nguyên Anh hóa hai khi còn nửa máu. Thêm chiêu mới chỉ cần thêm dòng dữ liệu với một trong mười dáng có sẵn.
  - Từ Trúc Cơ người chơi thấy cảnh giới trên đầu người khác, trừ người có `veiled`. Thú thường ngại người cảnh cao.
  - Tay giả lập khá thắng 18/18 ở cả bốn cảnh, tay chậm 17 đến 18/18 còn 47 đến 79% máu. Người thật chưa thử, có thể còn dễ.
- **Đồng đạo** (`Core/Fellow.cs`, số ở `wilds.fellows`, test ở `Tests/FellowTests.cs`, schema 39).
  - Mười hai người lúc đầu: 4 Luyện Khí, 4 Trúc Cơ, 3 Kim Đan, 1 Nguyên Anh, và sáu người tới sau theo năm. Số vùng rộng đã đi qua quyết định ai xuất hiện (`lands`), nên cảnh cao chỉ gặp khi đã đi xa. Thêm vùng mới thì thêm người vào danh sách.
  - Họ đổi chỗ mỗi 6 ngày, tự gọi sấm vào ngày của họ: qua, bị thương, hoặc chết và để lại đống đá có thư. Hộ Mạch Đan tặng trước ngày đó thì không chết. Người từng được giúp sẽ canh cho người chơi.
  - Luận đạo là nguồn của đường "talk". Thử 14 thế giới trong 800 ngày: 69 qua, 16 bị thương, 27 chết.
- **Chợ Quỷ** (`Core/Market.cs`, lời và bảng ở `Core/MarketTalk.cs`, số ở `wilds.market`, test ở `Tests/MarketTests.cs`, hiển thị ở `Runtime/MarketView.cs` và `HudMarket.cs`, hình ở `Tools/ArtGen/Market.cs`, schema 40).
  - Tới: Trấn Cầm Canh ban đêm, chỗ căn hầm, nhấc góc chiếu. Mặt cáo nhìn thấu khách giả vờ, mặt quỷ làm khách bỏ sớm nhưng người thua sẽ nhớ, mặt trống không ai nhớ mà mua đắt hơn một phần mười.
  - Mỗi phiên ba món, cộng một món người chơi gửi. Ba tiếng gọi, có người trả thì đếm lại. Trả vọt làm khách nguội bỏ bớt và làm khách nóng hăng thêm. Món rơi vào tay người khác sẽ được gọi lại sau sáu ngày. Thêm món hiếm thì thêm vào `rare`, món đó phải chưa nằm ở đâu khác.
  - Đo bằng tay máy trả tới đúng giá trị món đồ, 40 phiên: được 57 trên 120 món, trả 93 phần trăm giá trị, phiên dài nhất 89 giây.
  - Xẻ đá là lưới 8×5, số trong ô là số ô ngọc quanh nó. Tay máy biết tính lời chừng 65 phần trăm, đoán bừa mất gần hết. Ba hòn mỗi đêm.
  - Ở dưới đó không lưu được, không rút kiếm được. Lên trước khi gọi phiên thì vẫn là đêm ấy; lên sau phiên thì trời sáng.
  - Mặt nạ là `Look.Mask`, vẽ ở `FigureGear.PaperMask`.
- **Vết thương, băng bó, sẹo và lều thuốc** (`Core/Hurts.cs` luật, `Core/HurtTalk.cs` lời và bảng; hiển thị ở `Runtime/HurtView.cs`; hình ở `Tools/ArtGen/Hurts.cs`; số ở `wilds.hurts` trong `folk.p1.json`; test ở `Tests/HurtTests.cs`).
  - Lý do: đặc tả đòi xuất huyết, cầm máu, sẹo và điều trị ngay từ P1, mà trong game trúng đòn chỉ mất máu, ngủ một đêm là hết.
  - Đòn cùng loại cộng dồn trong một trận tới 40% máu thì bị thương (`strainPercent`), một đòn 45% thì nặng ngay. Rách da chảy máu nhưng không bao giờ chết vì chảy máu, đau xương lướt ngắn, rối kinh mạch linh lực về chậm, bỏng giảm máu tối đa. Mỗi loại nhiều nhất một vết.
  - Băng bằng đúng nút dẫn khí, đứng yên mà giữ, không thêm phím. Vết băng rồi trúng đòn nặng thì hở lại. Vết nặng hoặc để qua ngày chưa băng thì thành sẹo; sẹo làm đòn loại ấy nhẹ đi 6%, nhiều nhất ba lần.
  - Né sát nút rồi chém trong 1,2 giây: từ sau lưng trúng chân (chạy chậm), từ trước mặt trúng tay (đòn nhẹ đi). Khiên khí còn thì chưa trúng được.
  - Chỉ người thật chơi mới bị (`Wayfarers`), không tính trong lôi kiếp, giấc mộng, đấu tập, đài đấu và trận ở bến. Có công tắc trong Cài đặt, mục chơi. Đo bằng máy: đứng yên chịu đòn thì vết đầu tiên tới sau 2 tới 5 đòn. Chưa ai chơi thử.
  - Trạng thái là dấu `hurts.*` trong `Heard`, schema vẫn 40. Lều có chuyện riêng, không tóm tắt ở đây để khỏi lộ.
  - Thêm một người bệnh: một dòng trong `wilds.hurts.cases` và năm khoá chữ `ui.case.<id>`. Test sẽ báo thiếu gì.
  - Bước tự chạy `InTheTent` trong `Runtime/DevRun.cs` chưa chạy lần nào.
- Kolf nhìn trước nhất ở vết thương: bị thương có dày quá không, có hiểu là phải đứng yên giữ phím để băng không, dòng chữ trên cầu máu có đọc kịp không, băng trắng trên người có thấy rõ không, chém trúng chân tay địch có đã tay không, tìm thấy lều có dễ không.
- **Tiếng đồn và lệnh truy nã** (`Core/Fame.cs` luật, `Core/FameTalk.cs` lời và bảng; hiển thị ở `Runtime/FameView.cs`; hình ở `Tools/ArtGen/Fame.cs`; số ở `wilds.fame` trong `folk.p1.json`; test ở `Tests/FameTests.cs`).
  - Lý do: đã có hơn hai mươi chuyện để làm mà làm xong thì thế gian im như chưa có gì. Phần này nối các chuyện đó lại: việc ở vùng này, vài ngày sau vùng khác nghe tới.
  - 31 việc (`World.Deeds`) có danh xưng riêng, nặng nhẹ khác nhau. Mỗi chặng đường mất hai ngày. Mỗi vùng gọi người chơi bằng việc nặng nhất vùng ấy đã nghe. Việc nhẹ thì quên sau 25 năm.
  - Tiếng tốt được bớt một phần mười giá, tiếng xấu bị thêm, chỉ với việc nặng từ 3 trở lên (`priceWeight`). Người quanh đó xì xào, chào hỏi, và có người tìm tới trên đường. Những lần gặp này không tính vào sổ nhân quả.
  - Lấy đồ mà chủ biết thì hai ngày sau có lệnh truy nã tả vũ khí, áo và mũ lúc lấy. Còn giống từ hai món là bị nhận ra, nên thay đồ là cải trang được thật. Có nhiều cách để tờ lệnh được gỡ.
  - Trạng thái là dấu `fame.*` trong `Heard`, schema vẫn 40. Việc đã làm trong bản lưu cũ được ghi nhận ngay khi chơi tiếp. Có chuyện riêng, không tóm tắt ở đây để khỏi lộ.
  - Thêm một việc: một dòng trong `World.Deeds` và các khoá chữ theo các việc đang có trong `text.vi.json`. Test sẽ báo thiếu gì.
  - Bước tự chạy `AtTheBoard` trong `Runtime/DevRun.cs` chưa chạy lần nào.
- **Nghề câu** (`Core/Angling.cs` luật, `Core/AnglingTalk.cs` lời và bảng; hiển thị ở `Runtime/AnglingView.cs`, `Runtime/HudAngling.cs`; hình ở `Tools/ArtGen/Angling.cs`; số ở `wilds.angling` trong `folk.p1.json`; test ở `Tests/AnglingTests.cs`).
  - Lý do: đi khắp sáu vùng mà việc gì cũng là đánh, nói hoặc nhặt. Ba vùng xa (bãi triều, biển mây, bờ bên kia) lại càng ít thứ để làm lúc không có việc.
  - Cách chơi: tới chỗ nước, chọn mồi, giữ nút để vung xa rồi thả. Rơi trúng bóng cá thì nó chạy, rơi cạnh thì nó tò mò. Nhấp nhấp là nó thử, chìm hẳn mới giật. Lúc cá vùng thì đừng thu dây, ngả cần ngược hướng nó.
  - Sáu tính nước (`WaterDef.Tricks`): lặng, đổi hướng, tối, chảy, gió, và một chỗ phải ngả xuôi theo cá. Mỗi vùng giữ được bốn con một ngày. Có loài chỉ tới đúng giờ hoặc đúng mồi.
  - Đo bằng tay máy, 12 lần mỗi vùng: tay khá và tay chậm đều kéo được 12, chỉ biết giữ nút thu dây được 0 tới 3, ngả sai hướng 1 tới 9, đứng yên 0. Người thật chưa thử.
  - Trạng thái là dấu `fish.*` trong `Heard`, schema vẫn 40. Có chuyện riêng của mặt nước, không tóm tắt ở đây để khỏi lộ.
  - Chỗ nước chọn bằng `LateGround` và chặn đi qua, không đổi vị trí của thứ đã có trong thế giới cũ.
  - Thêm một loài: một dòng trong `wilds.angling.waters`, món `fish.<id>` ở `items.p1.json`, hình và chữ theo các loài đang có. Test sẽ báo thiếu gì.
- **Động phủ thành nhà** (`Core/Home.cs`, `Core/HomeTalk.cs`; hiển thị ở `Runtime/HomeView.cs`; hình ở `Tools/ArtGen/Home.cs`; số ở `wilds.home` trong `folk.p1.json`; test ở `Tests/HomeTests.cs`).
  - Lý do: động phủ mở ra rồi thì chỉ có bồ đoàn và vách đá, không có gì là của người chơi. Đi khắp nơi mà không có chỗ để về.
  - Đồ xin từ người quen (2 đến 6 đồng), hỏi lúc nói chuyện sau khi đã vào động. Món mới nằm ở góc để đồ. Đặt tự do, trừ chỗ vướng hoặc bít lối: mỗi lần đặt, luật thử xem mọi thứ còn đi tới được không.
  - Hai món cách nhau trong 2,4 bước thì nuôi nhau hoặc khắc nhau. Món gần bồ đoàn nhất là cửa khí; sau nó có mấy món nối nhau thì hơi nhà đậm bấy nhiêu, đủ vòng năm hành là bậc 5. Ra khỏi động thì mang theo ba ngày. Không cho tu vi.
  - Luống thuốc: 6 ngày, gần nước 4 ngày, gần sắt 9 ngày. Có bàn trà thì chừng nửa số ngày có khách; khách nhận xét món của chính họ.
  - Có chuyện riêng của cái động, không tóm tắt ở đây để khỏi lộ. Trạng thái là dấu `home.*` trong `Heard`, schema vẫn 40.
  - Đồ đạc không nằm trong `Map(Place.Cave).Solid` (nơi ấy vẽ thành đá); vật cản lấy từ `HomeSolid`.
  - Thêm một món: một dòng trong `wilds.home.pieces`, hình `home_<id>`, chữ `ui.home.piece.<id>`, `ui.home.text.<id>`, `ui.home.puppet.name.<id>`, và nếu là người mới cho thì `talk.<nghề>.home`, `_well`, `_poor`, `_again`.
- **Đài đấu** (`Core/Arena.cs`, `Core/ArenaBout.cs`, `Core/ArenaTalk.cs`; hiển thị ở `Runtime/ArenaView.cs`, `Runtime/HudArena.cs`; hình ở `Tools/ArtGen/Arena.cs`; số ở `wilds.arena` trong `folk.p1.json`; test ở `Tests/ArenaTests.cs`).
  - Lý do: người tu hành khác đã có cảnh giới và chiêu riêng, nhưng người chơi chỉ gặp lẻ từng người và chưa có chỗ nào để thử tay mà không mất đời. Ở đây người ta đánh nhau cả khi người chơi chỉ đứng xem.
  - Cứ 12 ngày mở một lần, kéo dài 4 ngày. Tám người, ba vòng. Vết thương mang từ trận trước sang trận sau; nghỉ thì hồi nhiều, ngồi xem thì hồi ít nhưng lần sau gặp người ấy ra đòn chậm hơn trong mắt mình.
  - Năm lệ: sàn thường, vòng hẹp, cọc, năm đòn trúng, gió. Ra khỏi vòng phấn hai lần là thua. Vòng nào cũng thu dần nếu đánh lâu.
  - Thua không chết. Bỏ về giữa chừng là thua. Đang trên sàn thì không lưu được.
  - Tiền cược: tỉ lệ tính bằng cách cho hai người đánh thử nhiều lần. Đo với tay máy: đặt bừa thì lỗ khoảng một phần tư, chịu nhìn xem ai đang đau thì lãi chút ít.
  - Đo với tay máy: tay khá thắng cả ba trận trong 6 đến 7 trên 7 lượt mỗi cảnh giới, tay chậm từ 0 đến 7 tuỳ cảnh giới, đứng yên không thắng. Chưa đo với người thật.
  - Có chuyện dài của vài người trên đài, không tóm tắt ở đây để khỏi lộ. Trạng thái là dấu `arena.*` trong `Heard`, schema vẫn 40.
  - Thêm một đối thủ: một dòng trong `wilds.arena.hands`, dáng `road.a_<id>` trong `Wardrobe` và `Pixel/Cast.cs`, chữ `ui.arena.who.<id>` và `ui.arena.one.<id>.*`.
- **Người khắc bia** (`Core/Stele.cs`, `Core/SteleTalk.cs`; hiển thị ở `Runtime/SteleView.cs`, `Runtime/HudStele.cs`; hình ở `Tools/ArtGen/Stele.cs`; số ở `wilds.stele` trong `folk.p1.json`).
  - Lý do: phần lớn chuyện dài là chuyện đã xảy ra từ lâu, người chơi đến sau và chọn cách kết. Chuyện này xảy ra trong lúc chơi, với một người gặp đi gặp lại. Chuyện dài của phần này không tóm tắt ở đây để khỏi lộ.
  - Mọi trạng thái là dấu `stele.*` trong `Heard`, nên schema vẫn 40. Chỗ đứng lấy từ dòng ngẫu nhiên riêng, thế giới cũ không xê dịch.
  - Chỉ diễn tiến theo ngày trong game, khoảng cách ngày nằm ở `days`. Người chơi vắng lâu thì chuyện tự kết theo cách khác.
  - Đoạn cao trào là thử nhịp và tai nghe, không phải đánh nhau. Nhịp nằm ở `reading`; tay máy khá qua 100 phần trăm, tay chậm 98, tay ẩu 78, tay bấm bừa hoặc đứng im gần như không qua. Chưa đo với người thật.
  - Đang giữa đoạn ấy thì không lưu được. Bỏ đi hoặc thua thì hẹn lại, không mất đời.
- **Sổ tay hành tẩu** (`Core/Journal.cs`; hiển thị ở `Runtime/HudBook.cs`).
  - Lý do: góc màn hình chỉ hiện được một việc trong khi hơn hai mươi hệ thống tranh nhau chỗ ấy, và không có nơi nào để xem lại hay tìm đường quay về.
  - Sổ không giữ trạng thái riêng. Mỗi lần mở, `OpenLines`, `ToldLines`, `PeopleLines`, `LearnedLines` đọc lại từ `World`. Thứ phải nhớ là dấu trong `Heard`: `pin:<id>` (việc đang đi theo), `rumour.<id>`, `page.<id>`, `been.<Place>`, `book`. Schema vẫn 40.
  - `World.NextStep(from, to)` tìm đường qua `Ways`, `WayOut(next)` cho chỗ đứng để sang nơi kế. Vùng đất mới phải thêm vào `Ways`, không thì mũi tên câm.
  - Thêm một việc: thêm dòng trong `OpenLines` kèm `Where` và `At`. Thêm một lời đồn: thêm vào `Rumours` và chữ `talk.rumour.<id>`, `ui.news.<id>`, `ui.news.<id>.body`. Thêm một trang hiểu biết: thêm vào `Lessons` và chữ `ui.page.<id>`, `ui.page.<id>.body`. Test "Sổ tay" bắt lỗi thiếu chữ.
  - Mỗi người mỗi ngày kể một chuyện về nơi người chơi chưa tới. Trang hiểu biết chỉ hiện sau khi đã gặp thứ ấy, nên không lộ trước.
  - Lượt tự chạy có thêm bước `LookInTheBook`: lật từng dòng của cả bốn trang và soát chữ có vừa khung. Bước này chưa chạy lần nào.
- **Chỗ đứng cho phần thêm sau**: ai hoặc vật gì đặt thêm vào vùng rộng thì chọn chỗ bằng `LateGround(land)` trong `Core/Terrain.cs`, đừng dùng `TakenGround`. `LateGround` tính cả chỗ kẻ giữ cơ duyên, hang yêu thú lớn, dấu vết, cờ linh mạch và chỗ linh thú nằm. Test "Người và đài tới sau không đứng trong hang thú" giữ điều này. Trại của đồng đạo và chỗ đất nghe có trước nên vẫn ở chỗ cũ, để thế giới đang chơi không xê dịch.
- **Test phải dịch được trên .NET Framework**: máy Kolf dịch test bằng `csc` của .NET Framework 4.8, nên không dùng `Dictionary.GetValueOrDefault` và những hàm chỉ .NET mới có. Ở đám mây chạy Mono được: cài `mono-runtime` bằng apt, dịch đích `net48` với gói `Microsoft.NETFramework.ReferenceAssemblies`.
- **Giao diện và điều khiển** (`Core/Menus.cs`, `Core/Settings.cs`, `Core/TalkPages.cs`, `Core/Trade.cs`; hiển thị ở `Runtime/HudMenu.cs`, `HudTalk.cs`, `HudTrade.cs`, `NameView.cs`; tranh màn hình đầu ở `Runtime/Pixel/TitleArt.cs`).
  - `GameFlow.Guided` là đúng khi người thật chơi: mở ở màn hình đầu, lời thoại chia trang, có câu hỏi trước khi mất gì, có tự lưu. Các lượt tự chạy cũ để sai, nên vẫn chạy như trước.
  - Ô lưu: `slot1.json` (bản lưu cũ) tới `slot6.json`, tự lưu ở `auto.json` và `auto2.json`. Đời mới nhận ô trống đầu tiên, không bao giờ đè ô có sẵn khi chưa hỏi. Schema 32 thêm đồ nằm dưới đất.
  - Phím nằm trong `settings.json`. Thêm một việc có phím: thêm vào `Control`, `Bindings.Reset`, `KeyGroups`, `ActionOf` và dòng `control.*`. Chữ trong game không ghi thẳng tên phím mà ghi `[[Interact]]`, `[[Dash]]`...
  - Chỗ bấm được bằng chuột đăng ký qua `Hud.Answer(...)`. Vùng đất mới cần dòng `place.*` trong bảng chữ.

### Mồi đã gieo và chỗ trả

| Gieo | Trả | Còn mở |
|---|---|---|
| Câu bị gạch rồi viết lại y hệt, có trong cả hai bản chép | Tán tu là người viết, quán chủ là người gạch, hai người từng lập Trường Minh Quán. Nói cho quán chủ thì trang cuối được mở và có chén trà ngoài cổng | Hai người chưa gặp mặt |
| "Ngươi là người thứ hai đến chuộc cho người khác" | Người đầu là Lục Nghi, chuộc cho em trai, mới trả nửa, thuyền đang bị cầm | Tìm người em, trả nốt nửa kia |
| Đèn không thẻ tên tự cháy đúng đêm người chơi tới bến | Người gửi đèn theo từng thân phận, sợi chỉ là bấc, điền tên thì có hậu quả. Người thứ hai trên đò chính là người gửi | Bí cảnh kiểu gương: có người ngồi sau kệ rót dầu mỗi đêm. Là ai thì còn mở |
| Hai vạch nước, khoảng ván khô, Lục Nghi lỡ miệng trên đò | Lục Nghi kể lại, thuyền nặng hay nhẹ sau khi điền tên | |
| Nấm mộ nhỏ sau kho, sợi chỉ trên bia, hai lần lên bến trong sổ. Tháo chỉ hay để yên (`grave_took`, `grave_left`) | Trả ở mạch quá khứ nhân vật chính. Lời giải không ghi ở đây, xem ghi nhớ dự án (`past-of-the-player.md`) | Hai ngọn đèn không tên khác, và cái thùng ở xóm |
| Thứ dưới sông nói bằng giọng người chơi, có người đứng dậy khi người chơi ngã trên đò (`river_saved`), kẻ chặn bến cũng nghe giọng ngoài sông | Trả cùng chỗ với dòng trên | |
| Che đèn hay để sáng khi thuyền đỏ qua | Che: người giữ bấc kể người chèo thấy ai đó đứng che. Để sáng: có giấy mời, quán chủ pha sẵn hai chén | |
| Gã đeo găng tìm nửa quyển kiếm phổ, phu khuân vác có chỉ mặt hay không | | Gã đã có mặt ở sườn núi. Chưa đọc cờ `kin_yes`, `kin_no` |
| Thuốc giữ hình người, có hoặc không có thang mới | Trả ở luyện đan: hết thuốc thì về lại thứ mình vốn là. Thầy Diệp Tảo đã về lại thành lò | Người chơi mang dòng máu sông mà hết thuốc thì ra sao, chưa có cảnh |
| Áo đệ tử khâu hai lần chỉ, tán tu bảo lật cổ tay áo ra xem | Gợi ý: gáy kiếm phổ cũng khâu hai lần, trong đó là bấc đèn | Trả ở Trấn Cầm Canh: của chính người mặc áo |
| Mạch hoang ấm giữa bãi bùn, "đừng mở nắp ở đây, sấm xuống sân thì tắt nhiều đèn" | Quán chủ vỡ đan ở đó vì tán tu bỏ chỗ hộ pháp đi vớt một đứa nhỏ. Mảnh kiếm lộ ra sau lần đột phá đầu | Đứa nhỏ là Lục Nghi, trả ở bến cũ |
| Cái bóng ở lần hai mang mặt ai | Kẻ chặn bến nếu đã giết, người gửi đèn nếu đã viết tên mình, còn lại là chính mình | |
| Bia sổ đò có hai vạch và chỗ chữ "về" bị mài | Người giữ bến chờ đò cha Lục Nghi. Đeo nhẫn hai vạch thì hắn đòi nhẫn | Mấy ngọn sóng quay đầu vào bờ sau khi giết hắn: thứ gì dưới sông |
| Nhẫn khắc hai vạch nước trong xác thuyền ở Bãi Lau, cỡ tay thiếu niên | Lục Nghi nhận ra vạch cô khắc cho em trai | Em trai là người bệnh của Diệp Tảo. Thuyền ai thì còn mở |
| Găng tay trái trong hốc lau, thêu ba nét của một chữ chưa xong | Phu khuân vác nhận ra: gã tìm kiếm phổ chỉ đeo chiếc bên phải | Trả ở động phủ: chữ là họ của gã, thầy gã thêu |
| Mấy tờ kiếm phổ rời ở Bãi Lau, gáy khâu hai lần chỉ, chữ bên lề của người viết tay trái | Nối với chiếc găng trái và nửa quyển kiếm phổ. Trả ở linh mạch: chủ động phủ viết, học trò làm thợ đóng đinh xé, vì thức cuối dạy kiếm biết nghe | Trang ấy trả ở Biển Mây |
| Phiến gỗ sét vẽ, có người lấy than tô thêm nét | Tán tu và quán chủ đều nhớ đêm sấm | Người đốt than tô hồi chín tuổi, chủ động phủ cầm tay |
| Phù kinh chép ngược, trang cuối có một dòng viết xuôi | Quán chủ nói từng muốn đọc ngược cả một đêm | Ai viết dòng ấy, quán chủ đã thử chưa |
| Lục Nghi biết gọi nước lên ván "để vạch cũ không ai đọc được" | Hai vạch nước trên đò | Cô che vạch khỏi mắt ai |
| Bấc đèn khô trong vỏ đao kẻ chặn bến, lưỡi mẻ bên trái | Người em nhận ra đao thì lời nói dối vỡ | Bấc ấy của đèn nào |
| Cổ tay áo đệ tử khâu hai lần chỉ, sờ hơi cộm | Người chơi nay có áo thật trong túi | Rạch ra được với thợ đèn ở Trấn Cầm Canh: là bấc cắt từ đèn của chính người mặc, trả lại thì thêm một năm tuổi thọ |
| Vảy bên cọc, mỗi mùa nước một cái, đúng một chỗ | Diệp Tảo kể có ai tựa vào đó nhìn lên bến | Ai, có thể nối với con của yêu |
| Gỗ sét đánh | Tán tu và quán chủ mỗi người nhớ một phần của đêm sấm | |
| Đèn ngoài bến cúi về phía phòng bế quan | | Nối với ngọn đèn không tên |
| Thanh đao của kẻ chặn bến | Sau khi gã mất, đao có người giữ. Ai giữ và có đưa cho người chơi không là tùy chuyện cũ | |
| Ngọn đèn hai mươi năm của người em | Trả đèn thì cô sống tới già, không trả thì cô mất sớm | |
| Hai người lập Trường Minh Quán | Gặp mặt trong lúc người chơi bế quan | Chưa có cảnh nào người chơi đứng xem |
| Nút dây thuyền trên mái nhà trôi, cùng kiểu với thuyền cha Lục Nghi (Lục Viễn) | Người thứ bốn mươi hai lên bằng con thuyền ấy, nhẫn nút dây là vật còn lại. Lục Viễn đi đâu sau đó: trả ở bậc đá Bãi Vọng Triều | |
| Tờ sổ hải đăng bị xé, "Có thuyền đèn đỏ. Tắt." | Người giữ đèn đêm ấy nghe lệnh tắt. Lệnh từ Trấn Cầm Canh, để đò đèn đỏ không thấy người ta xẻ đê | Đò đèn đỏ đêm ấy chở ai, ai chèo |
| Cái biển mà Lục Viễn chặn biết giả giọng người | Ở linh mạch: cùng một thứ gõ dưới đinh, lên theo mạch, học giọng người mất, và có vẻ chỉ muốn có ai trả lời | Nó là gì trước khi ở dưới |
| Giọng cảm ơn sau khi nhổ đinh là giọng của chính người chơi | | Nó dùng giọng ấy để làm gì |
| La bàn trong xác tàu chỉ xuống chứ không chỉ bắc, hải đồ có vẽ bậc thang | Chỉ đường tới bậc đá | Ai vẽ hải đồ, còn những bậc nào khác |
| Sông đỏ và lính tuần: ai cầm đèn đỏ thì không bị hỏi | Trấn nợ chuyến đò ấy từ đêm xẻ đê | Phất Lại thắp đèn đỏ để đi đâu ban đêm |
| Ba vở rối chạy theo ngày ở sân khấu, con rối chạy thư để lại sau vở thứ ba | | Người dựng vở thứ ba nghe chuyện ấy từ ai |
| Cái thùng vạch phấn ngược ở xóm, gỗ ấm, "có hôm ngoái lại đếm được năm" | | Trong thùng có gì, ai vạch từ phía trong |
| Bài vị để trống trong môn phái | | Chưa có cảnh trả |

- **Đồ thật hiện lên người** (hình ở `Runtime/Pixel/Gear.cs` và `FigureGear.cs`, tra theo id trong `items.p1.json`). Lõi không biết gì về hình: nó chỉ trả lời món ở ô này có được hiện hay không (`World.ShowsGear`).
  - Ba món ai cũng có từ đầu (kiếm vỏ vải, áo đi đường, giày cỏ) không có hình riêng, nên y phục đã chọn vẫn hiện. Mặc áo khác thì áo ấy thay y phục.
  - Trang Thời trang: phím 4 giấu hoặc hiện áo đang mặc, phím 5 mũ khăn, phím 6 đặt tên (trước là 4). Đổi y phục thì áo đang mặc tự giấu đi để thấy cái vừa chọn. Giấu không đổi chỉ số, và NPC vẫn nhận ra đồ như cũ.
  - Vũ khí không có vỏ (sào, liềm, néo) thì không vẽ vỏ kiếm. Chiêu ném kiếm và lúc đạp kiếm dùng đúng hình vũ khí đang cầm (`Runtime/HeldBlades.cs`).
  - Thêm món mặc được thì phải thêm hình trong `Gear.cs`, có test bắt nếu quên hoặc nếu hai món trông giống nhau.
  - Bản lưu schema 19, `save-v18.json` do bản f429fa9 ghi ra thật.

## Giả thuyết đang thử

- Kẻ chặn bến có thể dễ quá: bấm bừa nhưng luôn ngắm đúng vẫn thắng 165/200 trận mô phỏng.

- Từ lúc cầm dải vải, phím R không chơi lại ngay nữa, phải vào Tạm dừng, để không lỡ tay mất nhiệm vụ.

## Lỗi đã sửa

- Rà lỗi động phủ và câu cá ngày 31/12/2026, trước khi hai phần này được dựng trong Unity lần nào. Đóng bảng cá bằng Esc hay "Thôi" thì mất con cá, và mất luôn thẻ đồng của con già; nay cá vào túi, thẻ được gỡ. Lưu lúc bảng cá còn mở thì chờ đóng bảng rồi mới lưu. Chỗ nước có thể nằm đè lên chỗ cắm trại hoặc sát hang kẻ giữ cơ duyên (tới 9% số thế giới ở vài vùng); nay tránh hẳn. Mở động sau khi bế quan lâu năm thì không còn ai cho luống thuốc; nay người nối nghề cũng cho. Kiếm đang cầm không còn nằm cùng lúc trên giá. Dòng nhắc lúc cầm món đồ chỉ kể ba mối nối, mối khắc trước. Lính canh trong trấn, đồng môn trên núi và linh thú tự tìm đường vòng qua chỗ nước, trước đó họ đi thẳng qua mặt nước. Có test giữ.
- Hang và dấu chân của yêu thú lớn ở Đồng Ngoài Đê có thể dời chỗ khi nạp lại bản lưu vào chuyến xe bò khác, vì bản đồ hang né đúng con đường của chuyến đang chạy. Giờ né đường của mọi chuyến. Test: "Yêu thú lớn: hang không dời theo chuyến xe bò". Bản lưu cũ có thể thấy hang ở chỗ khác một lần.
- Biển "Bến đã thông" kẹt lại khi trận đánh mở lại sau hòa ước, và biển thắng thật có thể không hiện. Kolf báo ngày 25/12/2026. Có test giữ.

- Bản 4cb422c thiếu hình `ground_plain` nên game sẽ dừng ngay lúc mở cảnh: `WildView` đòi một tấm nền cho mỗi nơi trong `Wilds.Places`, mà đồng không có tấm nền riêng. Nay vùng rộng không nằm trong danh sách ấy, có test giữ. Tìm ra khi đọc code, chưa ai gặp trong game.

## Việc kế

- Kolf nhìn trước nhất ở tiếng đồn: có để ý thấy bảng cáo thị bên đường không, tiếng xì xào và người tìm tới có dày quá hay thưa quá không, danh xưng nghe có hay không, đọc tờ lệnh có hiểu là phải thay đồ không, giá đổi có nhận ra lý do không.
- Kolf nhìn trước nhất ở nghề câu: có để ý thấy chỗ nước khi đi ngang không, có tự hiểu giữ rồi thả để quăng không, có phân biệt được cá rỉa với cá cắn không, mũi tên ngả cần và vạch căng dây có dễ đọc không, cần và dây có nằm đúng trên tay không, giằng cá có quá dễ hay quá khó không, bảng hiện sau mỗi con cá có phiền không.
- Kolf nhìn trước nhất ở động phủ: có biết hỏi người khác xin đồ không, cầm món đồ rồi có hiểu là chỉ chuột để đặt không, đường nối xanh đỏ có dễ thấy trên nền đá không, có hiểu cửa khí là gì không, đồ có che người không, khách tới có thường quá hay hiếm quá không, đèn có sáng vừa không.
- Kolf nhìn trước nhất ở đài đấu: có thấy đài khi đi trên đồng không, bảng tên có tự hiểu không, vòng phấn và lúc sắp bị tính ra vòng có dễ thấy không, gió báo có kịp không, hai thanh máu lúc xem có che cảnh không, trận có quá dễ hay quá khó không, cược có vui không.
- Kolf nhìn trước nhất ở sổ tay: có biết bấm O không, dòng nhắc nhỏ ở góc có thấy không, đi theo một việc thì mũi tên có chỉ đúng và có vướng mắt lúc đánh không, dấu trên bản đồ có dễ thấy không, lời người ta kể có đủ để muốn đi xem không, tin báo trang mới có hiện quá dày không.
- Kolf nhìn trước nhất ở Chợ Quỷ: có tìm ra lối xuống không, bóng nói trên đầu khách có đọc kịp không, bảng giá có che cảnh hay đè lên chữ góc trái không, ba tiếng gọi có gấp quá không, giá có đắt quá không, bàn xẻ đá có tự hiểu không, chuột phải chấm mực có ăn không, có tối quá không.
- Kolf nhìn trước nhất ở Minh giới: có thấy thuyền đỏ trên đồng không, tối quá hay vừa, 60 giây đèn có gấp quá không, có tự hiểu là đứng yên soi đèn vào người quên tên không, vòng sáng quanh họ có dễ đọc không, có nhớ phím V không, trụ đèn có dễ thấy không.
- Kolf nhìn trước nhất ở pháp thuật: đốm sáng lúc ngồi ngộ có theo kịp không, có thấy chỗ ngồi khi đi ngang không, nhiều pháp cùng lúc có rối mắt không, có nhận ra ô nào đang được nuôi không, xô trụ có đổ đúng chỗ ngắm không, sen lửa có dễ tự đốt mình quá không.
- Kolf nhìn trước nhất ở xuất hồn: camera theo hồn có mượt không, xác ngồi lại có dễ thấy không, có biết đi hướng nào để tìm người lạc không, vạch báo quạ bổ có kịp chém không, lúc đứa trẻ mở mắt có nhận ra không, lôi kiếp thứ ba có rối không.
- Kolf nhìn trước nhất ở trận cờ: có kịp né không, có nhận ra lá nào đang rũ để chém không, trận có dài hay khó quá không, đòn của năm lá có phân biệt được không, trại và cờ có chắn lối không.
- Kolf nhìn trước nhất ở Biển Mây: mép đảo có rõ chỗ nào đứng được không, bay có sướng không, luồng gió có đọc được hướng không, vòng báo sét có kịp né không, vòng đua kế tiếp có dễ thấy không, lần đầu lên có khựng hình không (game vẽ hai mươi đảo lúc vào).
- Kolf nhìn trước nhất ở yêu thú lớn: thú quay trái phải có giật không, vòng báo đòn có đọc kịp không, cỏ động và gợn nước có đủ thấy không, ba con cáo có phân biệt được không.
- Kolf nhìn trước nhất ở mạch quá khứ: dòng việc có đủ để biết đi đâu không, lời ở nấm mộ có dài quá không, hình cạnh nấm mộ có hiện êm không.
- Kolf nhìn trước nhất ở mở đầu: hai bờ và nước trôi có mượt không, hình lan can có che người không, lần đầu bị trèo lên thuyền có hiểu phải làm gì không, đọc kịp lời giữa lúc đánh không, vệt báo đòn lao có rõ không.
- Kolf nhìn trước nhất ở chuyến hàng: xe và bò lúc rẽ, thùng xếp trên xe, người ôm thùng, lối mòn mới ra cổng bãi và cổng trấn.
- Kolf nhìn trước nhất ở luyện đan: thanh lửa có dễ đọc không, tay có theo kịp không, cây thuốc có lẫn vào cỏ không, lò đứng trước hay sau người.
- Kolf nhìn trước nhất ở đồ trên người: vũ khí dài lúc chém và lúc đứng yên, giày cà kheo, vật đeo ở hông có rối mắt không.
- Kolf nhìn trước nhất ở linh mạch: sợi khí khi bấm V, độ cao lúc đạp kiếm, camera khi trồi lên ở vùng khác, tu sĩ lúc so chiêu.
- Kolf nhìn trước nhất ở Trấn Cầm Canh: độ tối ban đêm, hình quạt của lính, đèn đường.
- Xem mặt nước ở Bãi Vọng Triều lên xuống có đúng không (SpriteMask, chưa thử trong Unity).
- Kolf nhìn trước nhất ở linh thú: có nhận ra lúc nào con chồn ngẩng lên không, bóng sỏi có dễ thấy không, đi theo mèo có biết mình gần quá hay xa quá không, con thú đi cùng có vướng mắt lúc đánh không, có biết bấm B không.
- Kolf nhìn trước nhất ở sơn môn: có thấy bậc đá ở mép tây đồng không, vòng sáng lúc dạy có dễ đọc không, có kịp lướt không, đêm có quá khó hay quá dễ, có biết kẻ lạ lên từ lối nào không, ba mặt đá có hiểu ngay không, lối qua vách đá có dễ tìm không, ban đêm có tối quá không.
- Lần đầu vào Đồng Ngoài Đê từng khựng chừng 0,6 giây trên máy Kolf, trong đó 0,37 giây là tìm đường cho xe bò. Đã sửa `WayFinder`: đo trên .NET ở máy ảo thì phần ấy còn khoảng một phần mười, đường đi giống hệt cũ. Đo lại trong bản Windows trên máy Kolf: phần ấy còn 0,016 giây, cả lần vào còn chừng 0,25 giây. Bãi Vọng Triều chừng 0,24 giây, Trấn Cầm Canh 0,1 giây.
- Trả tiếp mồi còn mở.

0. Kolf thử bế quan, độ khó của boss và bốn kiểu địch.
1. Vẽ lại cảnh nền cho hợp với nhân vật mới.
2. Chỉnh số của mười một chiêu mới sau khi Kolf thử. Chưa ai đánh thử bằng tay.
3. Trả tiếp các mồi còn mở. Kolf muốn cốt truyện đa dạng, có cài cắm.
4. Sửa tiếp theo nhận xét của Kolf.
