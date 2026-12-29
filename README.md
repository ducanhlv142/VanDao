# Vạn Đạo – Nợ Trần

*"Tu đến trường sinh, vẫn chưa trả hết nợ trần."* Dự án cá nhân, đang ở bước đầu của P1, "Bến Tro có người ở".

## Chơi

Bản Windows nằm ở `Build\Windows\VanDao.exe` sau khi build. Không cần mạng. Bản lưu ở `%USERPROFILE%\AppData\LocalLow\KUVKO\VanDao\slot1.json`, kèm một bản dự phòng `.bak`.

WASD di chuyển, chuột ngắm, chuột trái chém, chuột phải Kiếm Hồi Phong, Space lướt, E tương tác, I tủ đồ, Tab đổi bộ đồ thử, F5 lưu, F9 nạp, Esc tạm dừng, M bản đồ, N tắt tiếng. Ngoài ba vùng rộng: V vọng khí, G đạp kiếm (từ Trúc Cơ). F2 vùng chạm, F3 số đo, F4 cảnh sạch hoặc nhiều hiệu ứng.

## Mở trong Unity

Unity 6.3 LTS `6000.3.31f1`. Mở thư mục này bằng Unity Hub, mở `Assets/_VanDao/Scenes/BenTro.unity`, bấm Play.

## Lệnh

```powershell
powershell -ExecutionPolicy Bypass -File Tools\test.ps1            # test logic, không cần Unity
powershell -ExecutionPolicy Bypass -File Tools\test.ps1 names 7    # in thử tên NPC của thế giới có seed "7"
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Build    # build bản Windows, đóng Unity trước khi chạy
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Check    # bản build tự chơi và chụp ảnh vào Build\Check
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Bench    # đo khung hình, khoảng bảy phút
powershell -ExecutionPolicy Bypass -File Tools\art.ps1             # vẽ lại sprite tạm
powershell -ExecutionPolicy Bypass -File Tools\art.ps1 -Sheet nhan-vat.png   # chỉ vẽ bảng ghép nhân vật để xem
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Setup    # dựng lại cài đặt, sprite và cảnh từ code
```

`-Setup` ghi đè cảnh `BenTro.unity`. Đừng chạy nếu đã sửa cảnh bằng tay.

## Cấu trúc

- `Assets/_VanDao/Core`: luật chơi, màn hình và lưu/nạp, C# thuần, không dùng Unity
- `Assets/_VanDao/Data`: số liệu, kỹ năng, ngoại hình, chữ tiếng Việt
- `Assets/_VanDao/Runtime`: hiển thị, nhập liệu, HUD, tiếng. Chỉ đọc lõi
- `Assets/_VanDao/Editor`: dựng cài đặt, cảnh và bản build từ code
- `Assets/_VanDao/Art/Placeholder`: hình tạm do `Tools/ArtGen` vẽ
- `Tests`: test logic
