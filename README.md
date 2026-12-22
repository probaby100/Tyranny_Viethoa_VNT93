# Việt Hóa *Tyranny* (`v1.0.8`) — All-in-One (Bản 100% / Bản 50% / Tiếng Anh)

Bản Việt hóa hoàn chỉnh **100% nội dung game *Tyranny* (Base Game + Bastard's Wound + Tales from the Tiers + Portrait Pack)** gồm **50.151 chuỗi StringTable** và **179 dòng Credits** (**50.330 chuỗi**), tích hợp **2 bộ phông chữ tiếng Việt chuẩn dấu** và **3 chế độ hiển thị** chuyển đổi trực tiếp trong game mà **không ghi đè bất kỳ tệp gốc nào**.

## Tính năng nổi bật
- **3 chế độ hiển thị tức thì:**
  - **TIẾNG VIỆT 100%:** Việt hóa trọn vẹn lời thoại, giao diện, nhật ký nhiệm vụ, bách khoa toàn thư, kỹ năng, vật phẩm và danh sách thực hiện.
  - **TIẾNG VIỆT 50%:** Việt hóa lời thoại và ngữ cảnh sang tiếng Việt tự nhiên, giữ nguyên tiếng Anh đối với tên riêng, địa danh, phe phái, kỹ năng, vật phẩm và thuật ngữ cốt lõi.
  - **ENGLISH:** Nguyên bản tiếng Anh để đối chiếu bất cứ lúc nào.
- **2 bộ phông chữ tiếng Việt sắc nét (`134/134` ký tự Unicode dựng sẵn, căn giữa trục dọc khớp 100% phông gốc):**
  - **Lora (Phông gốc):** Phông chữ gốc của *Tyranny* đã bổ sung đầy đủ bộ dấu tiếng Việt cho toàn bộ 8 kiểu chữ (thường, nghiêng, đậm, đậm nghiêng cho cả bộ văn bản lẫn bộ nút bấm/tiêu đề giao diện).
  - **Be Vietnam Pro:** Phông chữ không chân hiện đại (đủ 8 kiểu chữ đồng bộ trục dọc giao diện), tối ưu độ dễ đọc cho các đoạn thoại và ghi chép dài.
- **Phân biệt giới tính nhân vật chính (Nam / Nữ):** Tích hợp **1.974 biến thể thoại Nữ** tự nhiên theo đúng giới tính Phán Quan Định Mệnh và bảo toàn nguyên vẹn toàn bộ lồng tiếng gốc.
- **Liên kết tra cứu thuật ngữ (`hover tooltip`):** Toàn bộ `20.660` liên kết `[url=glossary:...]` và `455` liên kết `[url=lore:...]` hoạt động chuẩn xác ở cả 3 chế độ hiển thị.

## Hướng dẫn cài đặt (không sửa tệp gốc của game)
1. Mở thư mục `Thư mục Việt Hóa\`.
2. Sao chép **toàn bộ** bên trong (`winhttp.dll`, `doorstop_config.ini`, `THIRD_PARTY_NOTICES.txt` và thư mục `TyrannyVietHoa\`) dán vào **thư mục cài đặt game** (nơi chứa `Tyranny.exe` và `Tyranny64.exe`).
3. Khởi động game bình thường bằng `Tyranny.exe` hoặc `Tyranny64.exe`.
   - *Lưu ý trên Linux / Steam Deck (Proton):* thêm vào Launch Options: `WINEDLLOVERRIDES="winhttp=n,b" %command%`.

## Phím tắt trong game
- **`Ctrl + F10`**: Mở / đóng bảng tùy chọn Việt hóa (đổi tức thì giữa **TIẾNG VIỆT 100%**, **TIẾNG VIỆT 50%**, **ENGLISH**, phông **Lora (Phông gốc)** ↔ **Be Vietnam Pro**, và độ **Giãn dòng đoạn văn: Gọn / Chuẩn +26% / Thoáng +36%**).
- **`F9`**: Chuyển nhanh giữa Tiếng Việt và Tiếng Anh gốc.
- **`F11`**: Tải lại tệp từ điển `tyranny_viethoa.tvh` không cần thoát game.

## Tài liệu tra cứu kèm theo
- `Thu_vien_thuat_ngu.xlsx`: Bảng tra cứu **266 thuật ngữ chuẩn** (Gốc — Dịch 100% — Dịch 50% — Phân loại — Giải thích ngắn gọn) dành cho người chơi.
- `Thu_vien_thuat_ngu_AI.json` & `Huong_dan_AI_dich.md`: Bộ từ điển chuẩn hóa và quy chuẩn văn phong chính thức của dự án.
- `Hướng dẫn\Ma_Nguon_CSharp\`: Mã nguồn C# đầy đủ của bộ nạp Việt hóa.

## Gỡ cài đặt (trả game về nguyên bản 100%)
- Chỉ cần xóa `winhttp.dll`, `doorstop_config.ini`, `THIRD_PARTY_NOTICES.txt` và thư mục `TyrannyVietHoa\` khỏi thư mục cài đặt game.
