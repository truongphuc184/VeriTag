# VeriTag — Hệ thống Tem Xác Thực Điện Tử & Truy Xuất Nguồn Gốc Sản Phẩm

**VeriTag** là nền tảng Web-First giúp doanh nghiệp phát hành tem chống giả 2 lớp (QR độc bản `VT...` + mã bí mật 6 số lớp cào), quản trị đóng gói & giao nhận đa cấp (Thùng → Tờ → Tem), kích hoạt bảo hành điện tử 3 bước, tích điểm đổi E-Voucher QR dùng 1 lần (`VTV...`) và cảnh báo gian lận theo thời gian thực.

- **Backend:** ASP.NET Core Web API (`.NET 9` / `net9.0`), Entity Framework Core 9, Microsoft SQL Server (không cần Docker, không cần Redis).
- **Frontend:** Thuần HTML5 / CSS3 / Vanilla JavaScript trong `src/VeriTag.Web/wwwroot/` (chống XSS tuyệt đối bằng `textContent`, không dùng `innerHTML`).
- **Tài liệu báo cáo:** Xem thư mục [`docs/`](docs/):
  - [`docs/01-dac-ta-yeu-cau.md`](docs/01-dac-ta-yeu-cau.md) — Đặc tả yêu cầu, RBAC & 20 Use Case.
  - [`docs/02-thiet-ke-csdl-erd.md`](docs/02-thiet-ke-csdl-erd.md) — Thiết kế 22 bảng SQL Server & ERD (PlantUML).
  - [`docs/03-so-do-uml.md`](docs/03-so-do-uml.md) — Use Case, Activity & Sequence Diagrams (PlantUML).

---

## 1. Cài đặt & Khởi chạy cục bộ

### Yêu cầu môi trường
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`9.0.*`)
- Microsoft SQL Server Local (`.\SQLEXPRESS` hoặc LocalDB) và công cụ `sqlcmd`

### Bước 1: Khởi tạo CSDL `VeriTagDb`
```powershell
sqlcmd -S .\SQLEXPRESS -E -I -b -i database\init-schema.sql
```

### Bước 2: Cấu hình bí mật bằng `dotnet user-secrets`
Không hardcode mật khẩu DB, JWT Secret hay HMAC Pepper vào `appsettings.json`:
```powershell
dotnet user-secrets --project src/VeriTag.Web set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VeriTagDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets --project src/VeriTag.Web set "Security:JwtKey" "<khóa-ngẫu-nhiên-tối-thiểu-32-ký-tự>"
dotnet user-secrets --project src/VeriTag.Web set "Security:HmacPepper" "<chuỗi-pepper-ngẫu-nhiên>"
dotnet user-secrets --project src/VeriTag.Web set "Security:PhoneEncryptionKey" "<khóa-mã-hóa-sđt-ngẫu-nhiên>"
```

### Bước 3: Chạy ứng dụng (tự seed 65 tem demo idempotent)
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/VeriTag.Web --urls http://0.0.0.0:5000
```
Mở trình duyệt tại: `http://localhost:5000` (Swagger API tại `http://localhost:5000/swagger`).

### Bước 4: Mở HTTPS Tunnel để quét thật bằng điện thoại (Cloudflare Quick Tunnel / ngrok)
```powershell
# Cách 1: Cloudflare Tunnel (miễn phí, không cần tài khoản)
cloudflared tunnel --url http://localhost:5000

# Cách 2: ngrok
ngrok http 5000
```
Sau đó mở `/in-tem-demo.html`, dán link `https://...` vừa nhận vào ô **Base URL**, bấm **Cập nhật QR** rồi bấm **In bộ tem (A4)** hoặc **In cặp tem dán 2 chai nước**.

---

## 2. Danh sách tài khoản Demo (Mật khẩu chung: `VeriTagDemo@2026!`)

| Email | Vai trò | Mô tả |
|---|---|---|
| `admin@veritag.local` | `ADMIN` | Quản trị viên trung tâm (`/admin.html`) |
| `dnsx1@veritag.local` | `DOI_TAC` (`DOANH_NGHIEP_SX`) | Công ty CP Sơn & Nước Việt Xanh (`/partner.html`) |
| `dnsx2@veritag.local` | `DOI_TAC` (`DOANH_NGHIEP_SX`) | Công ty TNHH Nông Sản & Gia Dụng An Tâm (`/partner.html`) |
| `npp1@veritag.local` | `DOI_TAC` (`NHA_PHAN_PHOI`) | Công ty TNHH Phân Phối Bắc Nam (`/partner.html`) |
| `daily.hn@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | VeriMart Hà Nội — Đại lý chính hãng (`/partner.html`) |
| `daily.hcm@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | Sài Gòn Trust TP.HCM — Đại lý chính hãng (`/partner.html`) |
| `doitac.choduyet@veritag.local` | `DOI_TAC` (Chờ duyệt) | Minh Phát Đà Nẵng — dùng test Admin duyệt đối tác |
| `khach1@veritag.local` | `KHACH_HANG` | 145 điểm, E-Voucher `VTVDEMO0001`, phiếu BH `BH-0127` (`/customer.html`) |
| `khach2@veritag.local` | `KHACH_HANG` | 30 điểm (`/customer.html`) |

Xem thêm 10 mã tem câu chuyện & PIN mẫu tại [`database/demo-accounts-and-pins.md`](database/demo-accounts-and-pins.md).

---

## 3. Kịch bản Demo 2 chai nước thật trong 2 phút (trên lớp / hội đồng)

1. **Chuẩn bị (trước giờ trình bày):**
   - Chạy `VeriTag.Web` + mở HTTPS tunnel, vào `/in-tem-demo.html`, dán link HTTPS tunnel và bấm **In cặp tem dán 2 chai nước (1 thật + 1 giả photo trùng mã)**.
   - Dán **Nhãn 1 (`VTDEMO0001`)** lên **Chai A (Hàng thật)** và **Nhãn 2 (cùng mã `VTDEMO0001`)** lên **Chai B (Hàng giả photo trùng mã)**.
2. **Phút 0:00 – 0:40 (Xác thực Chai A — Hàng thật lần đầu):**
   - Dùng **Điện thoại 1** quét mã QR trên Chai A → Mở ngay `/s/VTDEMO0001` không cần cài app → Hiện thẻ xanh **“Hàng chính hãng — Quét hợp lệ lần đầu”**, `Lượt quét: 1`, `~1 thiết bị`, kèm điểm bán chính hãng cùng tỉnh.
   - Nhập PIN `123456` → Hiện thông báo **“Mã bí mật đúng. Đây là lần đầu mã này được nhập”** + Timeline chuỗi cung ứng.
3. **Phút 0:40 – 1:15 (Phát hiện Chai B — Hàng giả photo trùng mã):**
   - Mời giảng viên hoặc dùng **Điện thoại 2** quét mã QR trên Chai B → Hệ thống lập tức chuyển sang **Cảnh báo nghi ngờ — Tem đã được quét lặp (lượt thứ 2, ~2 thiết bị)** và tự tạo cảnh báo `NHAN_BAN_TEM` gửi về Admin!
4. **Phút 1:15 – 2:00 (Tích điểm, E-Voucher 1 lần & Kiểm soát Admin):**
   - Trên Điện thoại 1, đăng nhập `khach1@veritag.local` → Cộng điểm, đổi E-Voucher `VTV...` → Mở `/partner.html` (`daily.hn@veritag.local`) quét E-Voucher lần 1 báo thành công, quét lại lần 2 bị chặn **`409 Conflict`**.
   - Trên laptop mở `/admin.html` → Vào tab **Tra cứu nội bộ** gõ `VTDEMO0001` cho thấy cảnh báo nhân bản tem, IP băm HMAC và xác nhận tra cứu Admin **không cộng thêm lượt quét** nhưng được ghi đầy đủ trong `AUDIT_LOG`.
