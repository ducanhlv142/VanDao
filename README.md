# Vạn Đạo – Nợ Trần

*"Tu đến trường sinh, vẫn chưa trả hết nợ trần."* Dự án cá nhân, đang ở mốc P0 "Một nhát kiếm ở Bến Tro".

## Chơi bản thử hình tạm

Cần Windows và Visual Studio Build Tools (chỉ để biên dịch). Không cần mạng.

```powershell
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Run
```

WASD di chuyển, chuột ngắm, chuột trái chém, chuột phải Kiếm Hồi Phong, Space lướt, E tương tác, I tủ đồ, Tab đổi bộ đồ thử, F5 lưu, F9 nạp, Esc tạm dừng. F2 vùng chạm, F3 số đo, F4 cảnh sạch hoặc nhiều hiệu ứng.

## Test

```powershell
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Test
```

`Build\Playtest\VanDao.Playtest.exe --check <thư mục>` tự chơi qua các tình huống chính và chụp ảnh từng cảnh.

## Cấu trúc

- `Assets/_VanDao/Core`: luật chơi, C# thuần
- `Assets/_VanDao/Data`: số liệu, kỹ năng, ngoại hình, chữ tiếng Việt
- `Tools/Playtest`: cửa sổ chơi thử bằng hình tạm, dùng chung lõi
- `Tests`: test logic
