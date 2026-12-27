# 01. Đặc tả yêu cầu hệ thống VeriTag

## 1. Tổng quan hệ thống
**VeriTag** là hệ thống **tem xác thực điện tử 2 lớp & truy xuất nguồn gốc sản phẩm** theo hướng Web-First (không cần cài ứng dụng di động), được xây dựng bằng **ASP.NET Core Web API (.NET 9)**, **Entity Framework Core 9**, **Microsoft SQL Server** và giao diện **HTML5 / CSS3 / Vanilla JavaScript**.

Hệ thống giải quyết trọn vẹn 5 bài toán cốt lõi:
1. **Chống làm giả & nhân bản tem:** Mỗi sản phẩm mang một mã tem độc bản `VT` + 8 ký tự Base32 an toàn kết hợp mã bí mật 6 số (PIN lớp cào, chỉ lưu băm PBKDF2-SHA256).
2. **Truy xuất chuỗi cung ứng minh bạch:** Đóng gói đa cấp Thùng → Tờ → Tem, giao nhận có xác nhận 2 chiều và nhật ký hành trình bất biến gắn nhãn xác thực (`DOANH_NGHIEP_TU_KHAI`, `DOI_TAC_CHUOI_XAC_NHAN`, `HE_THONG_XAC_NHAN`).
3. **Bảo hành điện tử 3 bước:** Kích hoạt 1 lần chống trùng (`tem_id` UNIQUE), che SĐT công khai (`090****099`) và theo dõi tiến độ `YEU_CAU → DANG_XU_LY → HOAN_THANH`.
4. **Tích điểm & E-Voucher QR dùng 1 lần:** Mỗi tem chỉ cộng điểm 1 lần (filtered unique index); đổi điểm sinh mã `VTV...` dùng 1 lần tại đại lý (lần 2 trả HTTP `409`).
5. **Giám sát gian lận & kiểm toán bất biến:** Cảnh báo quét lặp/nhân bản tem, khóa dò PIN quá 5 lần/24h (HTTP `429`), khóa hàng loạt 1..1.000 mã/transaction, thu hồi lô khẩn cấp và `AUDIT_LOG` chặn `UPDATE`/`DELETE` bằng trigger SQL Server (`THROW 50001`).

---

## 2. Phân quyền người dùng (3 nhóm đăng nhập + Khách vãng lai)
Hệ thống sử dụng mô hình RBAC tinh gọn gồm **3 vai trò đăng nhập** và **Khách vãng lai** (không tạo vai trò Cán bộ):

| Nhóm người dùng | Vai trò (`vai_tro`) | Phạm vi quyền hạn |
|---|---|---|
| **Khách vãng lai** | *(Không đăng nhập)* | Quét QR tem `VT...`, nhập PIN 6 số, tra mã vạch EAN-13/8 tham khảo, xem điểm bán chính hãng cùng tỉnh, đặt mua chuyển đơn, kích hoạt/tra cứu bảo hành, gửi/tra khiếu nại, dùng công cụ Quét QR / Tạo QR / Demo tương tác. |
| **Khách hàng** | `KHACH_HANG` | Toàn bộ quyền khách vãng lai + cộng điểm thưởng từ tem đã xác thực, xem thống kê cá nhân, đổi quà lấy E-Voucher `VTV...` dùng 1 lần, quản lý ví E-Voucher và phiếu bảo hành. |
| **Đối tác chuỗi cung ứng** | `DOI_TAC` (`da_duyet = 1`) | Chia 3 loại (`loai_doi_tac`):<br>• `DOANH_NGHIEP_SX`: Quản lý sản phẩm, khai báo lô & đóng gói Thùng/Tờ, xuất kho.<br>• `NHA_PHAN_PHOI`: Nhận hàng từ doanh nghiệp, phân phối tới đại lý, phản hồi phiếu giao.<br>• `DAI_LY_BAN_LE`: Nhận hàng, bán POS, kích hoạt bảo hành tại cửa hàng, quét E-Voucher `VTV...` 1 lần, xử lý đơn chuyển tiếp & bảo hành 3 bước. |
| **Quản trị viên** | `ADMIN` | Toàn quyền hệ thống: duyệt đối tác & quyền bán chính hãng, thẩm định lô & sinh cặp QR/PIN 1 lần, kích hoạt/thu hồi lô khẩn cấp, tra cứu nội bộ không tăng lượt quét (ghi `VIEW_ADMIN_LOOKUP`), khóa/mở 1..1.000 tem, CRUD quà tặng, xử lý cảnh báo/khiếu nại và xem `AUDIT_LOG`. |

---

## 3. Danh sách 20 Use Case chức năng

| Mã UC | Tên Use Case | Tác nhân chính | Endpoint / Trang thực thi |
|---|---|---|---|
| **UC-01** | Đăng nhập & xác thực MFA OTP 6 số | Khách hàng, Đối tác, Admin | `POST /api/auth/login`, `/login.html` |
| **UC-02** | Đăng ký tài khoản Khách hàng (tạo ví 0 điểm) | Khách vãng lai | `POST /api/auth/register-customer`, `/login.html` |
| **UC-03** | Đăng ký hồ sơ Đối tác kèm gói dịch vụ | Khách vãng lai | `POST /api/auth/register-partner`, `/bang-gia.html` |
| **UC-04** | Quét QR tem xác thực `VT...` (tự đếm thiết bị ước tính & gợi ý điểm bán cùng tỉnh) | Khách vãng lai, Khách hàng | `GET /api/public/scan/{maTem}`, `/s/{maTem}` |
| **UC-05** | Xác thực lớp 2 bằng mã bí mật PIN 6 số (chống dò quá 5 lần/24h → `429`) | Khách vãng lai, Khách hàng | `POST /api/public/scan/{maTem}/verify-pin` |
| **UC-06** | Quét QR & tra mã vạch EAN-13/8 online (nội bộ + fallback Open Food Facts) | Khách vãng lai | `GET /api/public/barcode/{ean}`, `/quet-qr.html` |
| **UC-07** | Tạo mã QR tĩnh miễn phí (URL/Văn bản/WiFi/SĐT, xuất PNG & SVG) | Khách vãng lai | `/tao-qr.html` |
| **UC-08** | Trải nghiệm Demo tương tác 3 tình huống (Hàng thật / Nghi ngờ / Hàng giả) | Khách vãng lai | `/demo.html` |
| **UC-09** | Kích hoạt bảo hành điện tử & tra cứu tiến độ 3 bước | Khách vãng lai, Khách hàng | `POST /api/public/warranty/activate`, `POST/GET /api/public/warranty-claims` |
| **UC-10** | Đặt mua chuyển đơn tới đại lý chính hãng & theo dõi bằng mã đơn + 4 số cuối SĐT | Khách vãng lai, Khách hàng | `POST /api/public/orders`, `GET /api/public/orders/track` |
| **UC-11** | Gửi phản ánh/khiếu nại kèm ảnh minh chứng & tra mã ticket `TK-XXXX` | Khách vãng lai, Khách hàng | `POST/GET /api/public/complaints` |
| **UC-12** | Cộng điểm thưởng từ tem đã xác thực (chống cộng 2 lần cùng tem) | Khách hàng | `POST /api/customer/points/claim`, `/customer.html` |
| **UC-13** | Đổi điểm lấy quà / sinh E-Voucher QR dùng 1 lần (`VTV...`) | Khách hàng | `POST /api/customer/rewards/{id}/redeem`, `/customer.html` |
| **UC-14** | Khai báo sản phẩm (EAN-13, điểm thưởng, ĐVT) & khai báo lô đóng gói Thùng/Tờ | Đối tác (`DOANH_NGHIEP_SX`) | `GET/POST/PUT /api/partner/products`, `POST /api/partner/batches`, `/partner.html` |
| **UC-15** | Tạo phiếu giao nhận đa cấp & phản hồi phiếu đến (`XAC_NHAN` / `SAI_LECH` / `TRA_LAI`) | Đối tác chuỗi cung ứng | `POST /api/partner/handovers`, `PATCH /api/partner/handovers/{id}/respond` |
| **UC-16** | Bán POS tại cửa hàng & quét xác nhận E-Voucher `VTV...` dùng 1 lần | Đối tác (`DAI_LY_BAN_LE`) | `POST /api/partner/pos/sell`, `POST /api/partner/vouchers/redeem` |
| **UC-17** | Xử lý đơn chuyển tiếp & cập nhật tiến độ bảo hành 3 bước | Đối tác | `PATCH /api/partner/orders/{id}`, `PATCH /api/partner/warranty-claims/{id}/status` |
| **UC-18** | Duyệt hồ sơ đối tác, bật/tắt quyền bán chính hãng & quản lý danh mục quà | Quản trị viên (`ADMIN`) | `PATCH /api/admin/partners/{id}/approve`, `CRUD /api/admin/rewards`, `/admin.html` |
| **UC-19** | Thẩm định lô, sinh mã tem + PIN 1 lần để in, kích hoạt lô & thu hồi lô khẩn cấp | Quản trị viên (`ADMIN`) | `POST /api/admin/batches/{id}/approve-and-generate`, `activate`, `recall` |
| **UC-20** | Tra cứu nội bộ không cộng lượt quét (ghi `AUDIT_LOG`), khóa/mở 1..1.000 mã & xử lý cảnh báo/khiếu nại | Quản trị viên (`ADMIN`) | `GET /api/admin/stamps/lookup/{ma}`, `POST /api/admin/stamps/bulk-status`, `GET /api/admin/audit-logs` |

---

## 4. Yêu cầu phi chức năng & Bảo mật
- **Băm mật khẩu & PIN:** Sử dụng `Rfc2898DeriveBytes.Pbkdf2` (SHA-256, 100.000 vòng) kèm `salt` ngẫu nhiên và `pepper`; so khớp constant-time bằng `CryptographicOperations.FixedTimeEquals`.
- **Bảo vệ quyền riêng tư:** IP băm HMAC-SHA256 (`ip_hash`), thiết bị băm HMAC (`device_hash`), tọa độ GPS làm tròn 2 chữ số thập phân (~1,1 km), SĐT bảo hành mã hóa AES-256-GCM và hiển thị công khai dạng che `090****099`.
- **Chống XSS & Quản lý bí mật:** Toàn bộ giao diện dùng `textContent`/DOM API (không dùng `innerHTML`); bí mật JWT/Pepper/DB lưu bằng `dotnet user-secrets`.
- **Toàn vẹn dữ liệu đồng thời:** Dùng SQL Server Transaction (`Serializable`/`ReadCommitted`), unique constraints và 2 trigger append-only (`THROW 50001`).
