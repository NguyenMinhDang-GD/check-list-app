# Game Checklist (WPF .NET 9 Portable)

Ứng dụng checklist siêu nhẹ dành cho Windows 10/11 chuyên theo dõi **tiến độ 100% Completion** trong game offline / RPG (nhiệm vụ, boss, vật phẩm sưu tầm, achievement).

> Lightweight, zero-setup portable Windows checklist app for tracking 100% game completion — 0% GPU (software-rendered, no Direct3D/VRAM footprint), 0% idle CPU, low RAM (uncompressed single-file memory-mapped `.exe`), Vietnamese & English UI, Dark & Light themes.

---

## Tính năng nổi bật

- **Cấu trúc 3 cấp linh hoạt**: `Game` → `Nhóm / Khu vực` → `Mục tiêu`, hỗ trợ thêm:
  - **Các bước con (`Sub-tasks`)**: Hoàn thành hết các bước con tự động tick mục tiêu cha.
  - **Bộ đếm số lượng (`x/y`)**: Nút `-` / `+` trực tiếp ngay trên từng dòng (vd `2/5`).
  - **Nhãn `Dễ bỏ lỡ / Missable`**, tags tùy ý, ghi chú chi tiết và **Link Wiki** (`http://` / `https://`).
- **Nhập nhanh hàng loạt**:
  - Ô thêm nhanh 1 dòng (`Enter` để tạo ngay).
  - Hộp thoại **Dán hàng loạt** hỗ trợ dán danh sách nhiều dòng (`- [ ]`, `- [x]`, đánh số), **tự động đánh số thứ tự liên tiếp** (nối tiếp theo số mục hiện có trong nhóm), dòng thụt lề làm mục con, bộ đếm `[0/10]`, `[missable]` / `[dễ bỏ lỡ]`, `| ghi chú` và `[Tên](https://...)`.
- **Tối ưu khi đang chơi game**:
  - **Ghim nổi (`Always-on-Top`, `Ctrl+Shift+T`)** & **Chế độ Mini (`Ctrl+Shift+M`)**.
  - Không can thiệp vào tiến trình game (**0% tụt FPS**, an toàn anti-cheat).
  - Lưu riêng vị trí và kích thước cho cả Chế độ Đầy đủ và Chế độ Mini.
- **Song ngữ & Giao diện tùy chọn**:
  - Chuyển đổi trực tiếp **Tiếng Việt / English** và **Dark Mode / Light Mode** ngay trên thanh tiêu đề.
- **Portable & An toàn dữ liệu**:
  - Đóng gói thành **1 file `GameChecklist.exe` duy nhất**, tải về là chạy ngay.
  - Tự tạo thư mục `./data/` ngay cạnh file `.exe` (`checklists.json` + `settings.json`), lưu tự động theo cơ chế **atomic write** kèm file sao lưu `.bak` tự động khôi phục nếu file chính gặp sự cố.

---

## Cú pháp nhập nhanh & dán hàng loạt

```text
- [ ] Golden Seed [0/5] | Tìm dưới các gốc cây vàng nhỏ
- [ ] Chuỗi Quest Blaidd [missable] https://eldenring.wiki.fextralife.com/Blaidd
  - [x] Nhận cử chỉ Finger Snap từ Kalé
  - [ ] Búng tay tại Mistwood Ruins
- [x] [Margit, the Fell Omen](https://eldenring.wiki.fextralife.com/Margit,+the+Fell+Omen)
```

### Phím tắt

| Phím tắt | Chức năng |
|---|---|
| `Ctrl + F` | Nhảy nhanh vào ô tìm kiếm |
| `Ctrl + Shift + M` | Bật / tắt Chế độ Mini |
| `Ctrl + Shift + T` | Bật / tắt Ghim nổi (Always-on-Top) |

---

## Đóng gói Portable (.exe) & Chạy test

Yêu cầu máy phát triển có [.NET 9 SDK](https://dotnet.microsoft.com/download).

```powershell
# 1. Build và chạy Unit Tests
dotnet test GameChecklist.sln -c Release

# 2. Đóng gói 1 file .exe portable (self-contained, không cần cài .NET trên máy đích)
powershell -ExecutionPolicy Bypass -File scripts/publish-portable.ps1
```

File đầu ra nằm tại `publish/portable/GameChecklist.exe`. Bạn chỉ cần copy file `.exe` này sang bất kỳ thư mục hoặc USB nào và mở lên dùng ngay.

*(Tùy chọn: nếu máy đích đã cài sẵn .NET 9 Desktop Runtime và muốn file `.exe` nhỏ hơn nữa, thêm cờ `-FrameworkDependent` khi chạy script.)*

---

## Lưu trữ & Backup bằng Git

Dự án đã cấu hình sẵn `.gitignore` chuẩn `.NET` (tự loại trừ `bin/`, `obj/`, `publish/`, `data/` để không đẩy nhầm file build hay dữ liệu cá nhân lên repo).

```powershell
# Kiểm tra trạng thái & lịch sử commit
git status
git log --oneline

# Gắn remote GitHub để backup mã nguồn (chỉ cần làm 1 lần)
git remote add origin https://github.com/<username>/<repo-name>.git
git push -u origin main

# Các lần backup sau khi chỉnh sửa code
git add .
git commit -m "mô tả thay đổi"
git push
```

> **Mẹo backup tiến độ game**: Toàn bộ checklist cá nhân nằm gọn trong thư mục `data/` cạnh `GameChecklist.exe` (`checklists.json`, `checklists.json.bak`, `settings.json`). Bạn có thể copy thư mục `data/` sang USB hoặc cloud bất cứ lúc nào.
