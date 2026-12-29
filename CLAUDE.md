# Vạn Đạo – Nợ Trần

Tu tiên 2D vẽ tay, nhìn chéo từ trên xuống, PvE chơi đơn, offline, Windows. Đặc tả gốc là `VAN-DAO-MASTER-PROMPT-v3.md` ở thư mục này (chỉ có trên máy Kolf, không đưa lên GitHub vì repo công khai). Đầu phiên đọc `PROJECT_STATUS.md`.

- Claude là đồng thiết kế theo mục 0.1–0.5 của đặc tả: tự sáng tác, thử, tinh chỉnh. Hỏi Kolf trước khi đổi trụ cột, đổi engine, tốn tiền, có thể mất dữ liệu.
- Viết với Kolf bằng tiếng Việt. Tên trong code bằng tiếng Anh, chữ trong game bằng tiếng Việt có dấu (`Assets/_VanDao/Data/text.vi.json`).
- `Assets/_VanDao/Core` là C# thuần, không dùng UnityEngine. `World` là nơi duy nhất đổi máu, linh lực, hồi chiêu và ký ức NPC. Phần hiển thị chỉ đọc.
- Số chiến đấu nằm trong `Assets/_VanDao/Data/combat.p0.json`. Mọi mốc thời gian là bội số của 10 ms (một tick).
- Skin chỉ có trường hiển thị, trường lạ bị từ chối khi nạp. NPC chỉ nói theo ký ức của chính họ.
- `GameFlow` trong lõi giữ màn hình, nhập liệu, chơi lại và lưu. `Assets/_VanDao/Runtime` chỉ hiển thị và chuyển phím thành `GameAction`.
- Chạy test sau mỗi thay đổi ở lõi: `powershell -ExecutionPolicy Bypass -File Tools/test.ps1`.
- Kolf tự chơi thử game thật để đỡ tốn token (Kolf dặn ngày 25/12/2026). Claude build xong thì đưa một danh sách ngắn những gì cần thử. Không tự chạy `Tools/unity.ps1 -Check` hay `-Bench`, không tự soi ảnh game, trừ khi Kolf nhờ. Test logic vẫn chạy như trên.
- Build bằng `Tools/unity.ps1 -Build`. Unity Editor phải đóng vì mỗi dự án chỉ mở được một lần.
- `Tools/unity.ps1 -Setup` dựng lại cài đặt, sprite và cảnh từ `Assets/_VanDao/Editor/ProjectSetup.cs`, ghi đè cảnh sửa bằng tay. Hình vẽ bằng `Tools/art.ps1`. `-Build` tự gọi `-Setup` khi danh sách hình đã đổi.
- Đồ hoạ là pixel (Kolf chọn ngày 29/12/2026): 42 điểm ảnh mỗi đơn vị. Đồ vật, cảnh, biểu tượng vẽ trong `Tools/ArtGen`. Người do game tự vẽ lúc chạy bằng `Assets/_VanDao/Runtime/Pixel` (C# thuần). Không phóng to thu nhỏ hình trong cảnh, cần cỡ khác thì vẽ hình khác.
- Không ghi "đạt" cho thứ chưa chạy. Phân biệt test logic, xem ảnh và người thật chơi.
- Được commit và push lên `origin` sau mỗi mốc chạy được (Kolf đồng ý ngày 25/12/2026).
