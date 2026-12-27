# PROJECT_RULES — VeriTag

Tài liệu quy định các ràng buộc kỹ thuật, bảo mật và kiến trúc **bắt buộc tuân thủ** cho toàn bộ hệ thống **VeriTag — Hệ thống tem xác thực điện tử & truy xuất nguồn gốc sản phẩm**.

---

## 1. Kiến trúc & Tech Stack
- **Backend:** C# ASP.NET Core Web API target **`net9.0`** (.NET 9), Entity Framework Core 9 và Microsoft SQL Server.
  - Các gói NuGet chuẩn:
    - `Microsoft.EntityFrameworkCore.SqlServer` phiên bản `9.*`
    - `Microsoft.AspNetCore.Authentication.JwtBearer` phiên bản `9.*`
    - `Swashbuckle.AspNetCore` phiên bản mới tương thích `.NET 9`
- **Không dùng Docker**, **không dùng Redis** (sử dụng trực tiếp SQL Server local và cơ chế lưu trạng thái trong SQL Server / bộ nhớ tiến trình khi cần).
- **Frontend:** Thuần HTML5 / CSS3 / Vanilla JavaScript đặt tại `src/VeriTag.Web/wwwroot/`. Không dùng React, Vue, Angular hay bundler SPA nặng.
- **Cấu trúc thư mục chuẩn:**
  - `VeriTag.sln`
  - `PROJECT_RULES.md`
  - `database/init-schema.sql`
  - `database/demo-accounts-and-pins.md`
  - `src/VeriTag.Web/` (`Controllers/`, `Data/`, `Entities/`, `DTOs/`, `Services/`, `Security/`, `wwwroot/`)
  - `docs/`

---

## 2. Quy tắc sinh mã tem & E-Voucher
- **Mã tem chống giả:** Tiền tố `VT` + **8 ký tự Base32 ngẫu nhiên an toàn** sử dụng `System.Security.Cryptography.RandomNumberGenerator`.
- **Mã E-Voucher dùng 1 lần:** Tiền tố `VTV` + **8 ký tự Base32 ngẫu nhiên an toàn** sử dụng `RandomNumberGenerator`.
- **Bảng chữ cái an toàn (loại bỏ ký tự dễ nhầm `0, O, 1, I, L`):**
  `ABCDEFGHJKMNPQRSTUVWXYZ23456789`
- Không dùng `System.Random` cho bất kỳ mã xác thực, mã PIN, salt hay token nào.

---

## 3. Bảo mật mã bí mật 6 số (PIN lớp cào) & chống dò mã
- **Tuyệt đối KHÔNG lưu bản rõ mã PIN vào CSDL.**
- Chỉ lưu `pin_salt` (ngẫu nhiên cho từng tem) và `pin_hash` (PBKDF2-SHA256 / HMAC-SHA256).
- Mọi thao tác so khớp mã PIN **bắt buộc** dùng `CryptographicOperations.FixedTimeEquals` để chống tấn công thời gian (timing attack).
- Bản rõ mã PIN **chỉ được trả về đúng 1 lần duy nhất** tại thời điểm Admin sinh lô tem mới để xuất dữ liệu in ấn (ngoại trừ file tài liệu dev `database/demo-accounts-and-pins.md` dành riêng cho dữ liệu demo).
- **Chống dò mã PIN (Rate Limiting):** Nếu nhập sai mã PIN quá **5 lần trong 24 giờ** trên cùng cặp `(tem_id, ip_hash)`, hệ thống tạm khóa kiểm tra PIN cho cặp đó và trả về **HTTP `429 Too Many Requests`** (lưu vết tại bảng `KHOA_DO_MA_PIN` và tạo cảnh báo `DO_MA_PIN` khi vượt ngưỡng).

---

## 4. Bảo vệ dữ liệu riêng tư (Privacy by Design)
- **Địa chỉ IP:** Không lưu IP bản rõ. Chỉ lưu dạng băm HMAC-SHA256 với secret pepper (`ip_hash`).
- **Định danh thiết bị gần đúng:** Chỉ lưu dạng băm HMAC-SHA256 (`device_hash`) sinh từ `ip_hash + "|" + user_agent`.
- **Tọa độ GPS:** Mọi vĩ độ / kinh độ đều phải làm tròn về **2 chữ số thập phân** (độ chính xác ~1,1 km) trước khi lưu vào `LICH_SU_QUET`.
- **Số điện thoại công khai:** Bắt buộc che phần giữa theo định dạng `090****099` (giữ 3 số đầu và 3 số cuối; đơn chuyển tiếp lưu thêm 4 số cuối để đối chiếu).

---

## 5. Toàn vẹn nhật ký (Append-only)
- Hai bảng `NHAT_KY_HANH_TRINH` và `AUDIT_LOG` là nhật ký bất biến (chỉ cho phép `INSERT` và `SELECT`).
- Bắt buộc gắn trigger SQL Server (`INSTEAD OF UPDATE, DELETE`) chặn mọi lệnh `UPDATE` và `DELETE` bằng **`THROW 50001`**.

---

## 6. Phân quyền chuẩn (RBAC)
Hệ thống có đúng **3 vai trò đăng nhập** + **Khách vãng lai** (KHÔNG tạo vai trò Cán bộ):
1. **Khách vãng lai (Anonymous):** Quét tem, xem nguồn gốc sản phẩm, tra cứu điểm bán chính hãng, gửi đơn chuyển tiếp / phản ánh.
2. **`KHACH_HANG`:** Toàn bộ quyền khách vãng lai + kích hoạt/yêu cầu bảo hành, ví điểm, đổi E-Voucher 1 lần, theo dõi lịch sử quét và phản ánh cá nhân.
3. **`DOI_TAC`:** Phân loại theo `loai_doi_tac`:
   - `DOANH_NGHIEP_SX`: Quản lý sản phẩm, tạo lô, đóng gói Thùng/Tờ, xuất kho.
   - `NHA_PHAN_PHOI`: Nhận hàng từ doanh nghiệp, phân phối xuống đại lý, xác nhận phiếu giao nhận.
   - `DAI_LY_BAN_LE`: Nhận hàng, bán hàng chính hãng, kích hoạt bảo hành tại cửa hàng, xác nhận dùng E-Voucher 1 lần.
4. **`ADMIN`:** Duyệt đối tác, thẩm định/duyệt lô, sinh mã tem, khóa/mở khóa tem, thu hồi lô khẩn cấp, xử lý cảnh báo gian lận và khiếu nại, xem `AUDIT_LOG`.

---

## 7. Quản lý bí mật cấu hình (Secrets)
- **Tuyệt đối không hardcode** mật khẩu SQL Server, JWT Signing Key hay HMAC Pepper trong `appsettings.json` hoặc mã nguồn commit lên Git.
- Cấu hình thông qua **`dotnet user-secrets`** (hoặc biến môi trường ở Production), kèm cơ chế fallback an toàn chỉ kích hoạt khi `ASPNETCORE_ENVIRONMENT=Development`.

---

## 8. Chống XSS ở Frontend (`wwwroot/`)
- Mọi dữ liệu đến từ API hoặc người dùng nhập vào **bắt buộc** hiển thị bằng `element.textContent` (hoặc tạo DOM node bằng `document.createElement`).
- **Tuyệt đối KHÔNG** nối chuỗi dữ liệu động vào `innerHTML`, `outerHTML` hoặc `insertAdjacentHTML`.
