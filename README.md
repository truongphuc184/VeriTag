# VeriTag — Hệ thống Tem Xác Thực Điện Tử & Truy Xuất Nguồn Gốc Sản Phẩm

**VeriTag** là nền tảng Web-First giúp doanh nghiệp mua gói/mua lẻ hạn mức mã QR chống giả, phát hành tem 2 lớp (QR độc bản `VT...` + mã bí mật 6 số lớp cào), quản trị đóng gói & giao nhận đa cấp (Thùng → Tờ → Tem), kích hoạt bảo hành điện tử 3 bước, tích điểm đổi E-Voucher QR dùng 1 lần (`VTV...`), xuất hóa đơn GTGT và cảnh báo gian lận theo thời gian thực.

- **Backend:** ASP.NET Core Web API (`.NET 9` / `net9.0`), Entity Framework Core 9, Microsoft SQL Server (không cần Docker, không cần Redis).
- **Frontend:** Thuần HTML5 / CSS3 / Vanilla JavaScript trong `src/VeriTag.Web/wwwroot/` (chống XSS tuyệt đối bằng `textContent`, không dùng `innerHTML`).
- **Tài liệu báo cáo & Sơ đồ OOAD/DFD:** Xem thư mục [`docs/`](docs/):
  - [`docs/01-dac-ta-yeu-cau.md`](docs/01-dac-ta-yeu-cau.md) — Đặc tả yêu cầu, RBAC & 20 Use Case.
  - [`docs/02-thiet-ke-csdl-erd.md`](docs/02-thiet-ke-csdl-erd.md) — Thiết kế **23 bảng SQL Server** & Sơ đồ ERD mức vật lý.
  - [`docs/03-so-do-uml.md`](docs/03-so-do-uml.md) — Bộ **15 sơ đồ OOAD & DFD** (Use Case, Activity Swimlane, Sequence, Class, ERD, DFD) kèm ảnh PNG độ phân giải cao trong `docs/diagrams/`.

---

## 1. Cài đặt & Khởi chạy cục bộ

### Yêu cầu môi trường
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`9.0.*`)
- Microsoft SQL Server Local (`.\SQLEXPRESS` hoặc LocalDB) và công cụ `sqlcmd`

### Bước 1: Khởi tạo CSDL `VeriTagDb` (23 bảng + 2 trigger append-only)
```powershell
sqlcmd -S .\SQLEXPRESS -E -I -b -i database\init-schema.sql
```

### Bước 2: Cấu hình bí mật bằng `dotnet user-secrets`
Không hardcode mật khẩu DB, JWT Secret hay HMAC Pepper vào `appsettings.json`:
```powershell
dotnet user-secrets --project src/VeriTag.Web set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VeriTagDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
dotnet user-secrets --project src/VeriTag.Web set "Security:JwtKey" "<khóa-ngẫu-nhiên-tối-thiểu-32-ký-tự>"
dotnet user-secrets --project src/VeriTag.Web set "Security:HmacPepper" "<chuỗi-pepper-ngẫu-nhiên>"
dotnet user-secrets --project src/VeriTag.Web set "Security:PhoneEncryptionKey" "<khóa-mã-hóa-sđt-ngẫu-nhiên>"
```

### Bước 3: Chạy ứng dụng (tự seed 100 tem chuẩn · 4 sản phẩm · 4 lô idempotent)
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
Sau đó mở `/in-tem-demo.html` (hoặc vào từ Cổng Admin → **In bộ tem A4**), dán link `https://...` vừa nhận vào ô **Base URL**, bấm **Cập nhật QR** rồi bấm **In bộ tem (A4)** hoặc **In nhanh 2 tem trùng mã**.

---

## 2. Danh sách tài khoản Demo (Mật khẩu chung: `VeriTagDemo@2026!`)

| Email | Vai trò | Đơn vị / Mô tả | Trạng thái |
|---|---|---|---|
| `admin@veritag.local` | `ADMIN` | Quản trị viên trung tâm (`/admin.html`) | Hoạt động |
| `sonlam@veritag.local` | `DOI_TAC` (`DOANH_NGHIEP_SX`) | Công ty CP Nông sản Sơn Lâm — gói `GROWTH_QR` (hạn mức **300.000** mã, đã phát hành 50) | Đã duyệt |
| `minhquang@veritag.local` | `DOI_TAC` (`DOANH_NGHIEP_SX`) | Công ty TNHH Điện gia dụng Minh Quang — gói `DISTRIBUTION_QR` (hạn mức **1.000.000** mã, đã phát hành 50) | Đã duyệt |
| `phuongnam@veritag.local` | `DOI_TAC` (`NHA_PHAN_PHOI`) | Nhà phân phối Phương Nam (TP.HCM) | Đã duyệt |
| `saoviet@veritag.local` | `DOI_TAC` (`NHA_PHAN_PHOI`) | Nhà phân phối Sao Việt (Hà Nội) | Đã duyệt |
| `taman@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | Đại lý Tâm An (Hà Nội · Bán chính hãng) | Đã duyệt |
| `cantho@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | Đại lý Miền Tây (Cần Thơ · Bán chính hãng) | Đã duyệt |
| `hoanglong@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | Đại lý Hoàng Long (Hà Nội · Bán chính hãng) | Đã duyệt |
| `doitacmoi@veritag.local` | `DOI_TAC` (`DAI_LY_BAN_LE`) | Cửa hàng Chính Hãng An Bình (Đà Nẵng) — dùng test Admin duyệt | **Chờ duyệt** |
| `khach1@veritag.local` | `KHACH_HANG` | Trần Minh Quân — **145 điểm**, E-Voucher `VTVDEMO0001` (`CHUA_DUNG`), phiếu BH `BH-0127` (`DANG_XU_LY`) | Hoạt động |
| `khach2@veritag.local` | `KHACH_HANG` | Lê Thu Hà — **0 điểm** (test tích điểm mới) | Hoạt động |

Xem đầy đủ bảng **20 tem có câu chuyện riêng** và **100 mã tem + PIN dev** tại [`database/demo-accounts-and-pins.md`](database/demo-accounts-and-pins.md).

---

## 3. Luồng thương mại bán mã QR chống giả (Khép kín)

1. **Chọn gói / Tính giá mua lẻ:** Truy cập `/bang-gia.html` (4 gói lớn `MINI_QR`, `BRAND_QR`, `GROWTH_QR`, `DISTRIBUTION_QR` và bộ tính giá **Mua lẻ `MUA_LE`** từ 100 mã) hoặc `/in-tem.html`.
2. **Đặt mua & Xuất hóa đơn GTGT:** Chuyển sang `/mua-goi.html`, đăng nhập tài khoản Đối tác (tự điền thông tin công ty/MST), tạo đơn và xác nhận thanh toán → hệ thống tự xuất hóa đơn GTGT điện tử (`/hoa-don.html`) và **cộng tự động số mã QR vào hạn mức** (`han_muc_ma_qr`).
3. **Khai báo lô & Duyệt phát hành tem:** Doanh nghiệp vào `/partner.html` khai báo lô (chặn nếu vượt hạn mức còn lại) → Admin vào `/admin.html` bấm **Duyệt & Sinh mã tem** (trừ `so_ma_da_dung` nguyên tử trong transaction, xuất QR + PIN 6 số đúng 1 lần duy nhất để in) hoặc **Từ chối lô** để hoàn lại hạn mức tạm giữ.

---

## 4. Kịch bản Demo 2 chai/hũ sản phẩm thật trong 2 phút

1. **Chuẩn bị (trước giờ trình bày):**
   - Chạy `VeriTag.Web` + mở HTTPS tunnel, vào `/in-tem-demo.html`, dán link HTTPS tunnel và bấm **In nhanh 2 tem trùng mã** cho mã **`VT6P2Q7V5D`** (Lô `SL2610-01` #3 — Mật ong hoa rừng Bắc Hà 500 ml, PIN `332 613`, trạng thái đã bán, 0 lượt quét).
   - Dán **Nhãn 1 (`VT6P2Q7V5D`)** lên **Sản phẩm A (Hàng thật)** và **Nhãn 2 (cùng mã `VT6P2Q7V5D`)** lên **Sản phẩm B (Hàng giả photo trùng mã)**.
2. **Phút 0:00 – 0:40 (Xác thực Sản phẩm A — Hàng thật lần đầu):**
   - Dùng **Điện thoại 1** quét mã QR trên Sản phẩm A → Mở ngay `/s/VT6P2Q7V5D` không cần cài app → Hiện thẻ xanh **“Hàng chính hãng — Quét hợp lệ lần đầu”**, `Lượt quét: 1`, `~1 thiết bị`, đầy đủ thông số sản phẩm, chứng nhận kiểm định và điểm bán chính hãng cùng tỉnh.
   - Nhập PIN `332613` → Hiện thông báo **“Mã bí mật đúng. Đây là lần đầu mã này được nhập”** + Timeline chuỗi cung ứng.
3. **Phút 0:40 – 1:15 (Phát hiện Sản phẩm B — Hàng giả photo trùng mã):**
   - Mời giảng viên hoặc dùng **Điện thoại 2** quét mã QR trên Sản phẩm B → Hệ thống lập tức chuyển sang **Cảnh báo nghi ngờ — Tem đã được quét lặp (lượt thứ 2, ~2 thiết bị)** và tự tạo cảnh báo `NHAN_BAN_TEM` gửi về Admin.
4. **Phút 1:15 – 2:00 (Tích điểm, E-Voucher 1 lần & Kiểm soát Admin):**
   - Trên Điện thoại 1, đăng nhập `khach1@veritag.local` → Cộng điểm, đổi E-Voucher `VTV...` → Mở `/partner.html` (`taman@veritag.local`) quét E-Voucher lần 1 báo thành công, quét lại lần 2 bị chặn **`409 Conflict`**.
   - Trên laptop mở `/admin.html` → Vào tab **Tra cứu nội bộ** gõ `VT6P2Q7V5D` (hoặc `VTKZD2GQJ9`) cho thấy cảnh báo nhân bản tem, IP băm HMAC và xác nhận tra cứu Admin **không cộng thêm lượt quét** nhưng được ghi đầy đủ trong `AUDIT_LOG`.
