# Tài liệu kiến trúc VeriTag

## Tổng quan
**VeriTag** là hệ thống tem xác thực điện tử & truy xuất nguồn gốc sản phẩm sử dụng ASP.NET Core Web API (.NET 9), Entity Framework Core 9, Microsoft SQL Server và giao diện thuần HTML5 / CSS3 / Vanilla JavaScript.

## Cấu trúc thư mục
- `PROJECT_RULES.md`: Quy tắc kỹ thuật, bảo mật và phân quyền bắt buộc.
- `database/init-schema.sql`: Script khởi tạo CSDL `VeriTagDb`, toàn bộ bảng, ràng buộc, chỉ mục và 2 trigger append-only.
- `database/demo-accounts-and-pins.md`: Bảng tra cứu tài khoản demo, 10 mã tem kịch bản và PIN mẫu (tự sinh từ `DemoDataSeeder`).
- `src/VeriTag.Web/`:
  - `Controllers/`: API endpoints (Health, xác thực, tra cứu).
  - `Data/`: `VeriTagDbContext` và `DemoDataSeeder`.
  - `Entities/`: Entity EF Core ánh xạ 1-1 với schema SQL Server.
  - `DTOs/`: Data Transfer Objects.
  - `Services/`: Nghiệp vụ ứng dụng.
  - `Security/`: `PasswordHasher`, `PinHashService`, `PrivacyService`, `TokenService`, `CodeGeneratorService`.
  - `wwwroot/`: Giao diện HTML5/CSS3/Vanilla JS tuân thủ chống XSS (`textContent`).

## Thiết lập môi trường Development
1. Chạy script khởi tạo SQL Server:
   ```powershell
   sqlcmd -S .\SQLEXPRESS -E -i database\init-schema.sql
   ```
2. Cấu hình bí mật bằng `dotnet user-secrets` trong `src/VeriTag.Web`:
   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VeriTagDb;Trusted_Connection=True;TrustServerCertificate=True;"
   dotnet user-secrets set "Security:JwtKey" "<khóa-ngẫu-nhiên-tối-thiểu-32-ký-tự>"
   dotnet user-secrets set "Security:HmacPepper" "<chuỗi-pepper-ngẫu-nhiên>"
   dotnet user-secrets set "Security:PhoneEncryptionKey" "<khóa-mã-hóa-sđt>"
   ```
3. Chạy ứng dụng (tự động seed dữ liệu mẫu khi chạy Development hoặc với tham số `--seed-only`):
   ```powershell
   dotnet run --project src/VeriTag.Web
   ```
