# 03. Bộ Sơ đồ Phân tích & Thiết kế OOAD + DFD — Hệ thống VeriTag

Tài liệu tổng hợp trọn bộ **15 sơ đồ phân tích thiết kế hướng đối tượng (UML/OOAD) và luồng dữ liệu (DFD)** bám sát 100% mã nguồn trong `src/VeriTag.Web/` và 23 bảng SQL Server trong `database/init-schema.sql`. Toàn bộ mã nguồn PlantUML (`.puml`) và ảnh PNG độ phân giải cao (nền trắng, đen trắng chuẩn in báo cáo A4) được lưu tại thư mục [`docs/diagrams/`](diagrams/).

---

## 1. Sơ đồ Use Case (4 sơ đồ)

### 1.1. Sơ đồ Use Case tổng quát (`uc-00-tong-quat`)
![Sơ đồ Use Case tổng quát VeriTag](diagrams/uc-00-tong-quat.png)

*Mã nguồn:* [`uc-00-tong-quat.puml`](diagrams/uc-00-tong-quat.puml)

Sơ đồ khái quát toàn bộ phạm vi chức năng của hệ thống VeriTag với 4 nhóm tác nhân phân bố cân đối hai bên: Khách vãng lai, Khách hàng (`KHACH_HANG` kế thừa Khách vãng lai), Đối tác chuỗi cung ứng (`DOI_TAC`) và Quản trị viên (`ADMIN`). Không có vai trò Cán bộ; mọi thao tác mua gói, phát hành tem, xác thực và kiểm toán đều quy chuẩn về 3 nhóm đăng nhập + khách vãng lai.

### 1.2. Phân rã Use Case nhóm Khách vãng lai & Khách hàng (`uc-01-khach-hang`)
![Sơ đồ Use Case Khách hàng](diagrams/uc-01-khach-hang.png)

*Mã nguồn:* [`uc-01-khach-hang.puml`](diagrams/uc-01-khach-hang.puml)

Phân rã chi tiết luồng người tiêu dùng gồm quét QR tem `VT...` / mã vạch EAN-13, xác thực PIN 6 số lớp cào (`<<include>>` băm kiểm tra & chống dò mã HTTP 429), phát sinh cảnh báo nghi ngờ khi quét lặp (`<<extend>>`), kích hoạt & theo dõi bảo hành 3 bước, đặt mua chuyển đơn, gửi khiếu nại, tích điểm chống cộng kép và đổi E-Voucher QR dùng 1 lần (`VTV...`).

### 1.3. Phân rã Use Case nhóm Đối tác chuỗi cung ứng (`uc-02-doi-tac`)
![Sơ đồ Use Case Đối tác chuỗi cung ứng](diagrams/uc-02-doi-tac.png)

*Mã nguồn:* [`uc-02-doi-tac.puml`](diagrams/uc-02-doi-tac.puml)

Phân rã chức năng theo 3 loại đối tác (`DOANH_NGHIEP_SX`, `NHA_PHAN_PHOI`, `DAI_LY_BAN_LE`): mua gói/mua lẻ mã QR & xuất hóa đơn GTGT, khai báo sản phẩm và lô đóng gói Thùng/Tờ theo hạn mức mã QR, giao nhận đa cấp (Xác nhận / Báo sai lệch / Trả lại), bán hàng POS, quét xác thực E-Voucher 1 lần và xử lý đơn đặt mua / bảo hành 3 bước.

### 1.4. Phân rã Use Case nhóm Quản trị viên (`uc-03-admin`)
![Sơ đồ Use Case Quản trị viên](diagrams/uc-03-admin.png)

*Mã nguồn:* [`uc-03-admin.puml`](diagrams/uc-03-admin.puml)

Phân rã nhóm quyền trung tâm của Quản trị viên: duyệt hồ sơ đối tác & quyền bán chính hãng, thẩm định lô (duyệt sinh mã QR + PIN trả bản rõ 1 lần, từ chối hoàn hạn mức, kích hoạt, thu hồi khẩn cấp), tra cứu nội bộ không tăng lượt quét, khóa/mở hàng loạt 1..1.000 mã, quản trị hóa đơn dịch vụ, quà tặng, cảnh báo gian lận, khiếu nại và nhật ký kiểm toán `AUDIT_LOG`.

---

## 2. Sơ đồ Hoạt động — Activity Diagram có Swimlane (4 sơ đồ)

### 2.1. Luồng Quét QR, Xác thực PIN 6 số & Cảnh báo gian lận (`ad-01-xac-thuc-tem`)
![Activity Diagram xác thực tem](diagrams/ad-01-xac-thuc-tem.png)

*Mã nguồn:* [`ad-01-xac-thuc-tem.puml`](diagrams/ad-01-xac-thuc-tem.puml)

Mô tả quy trình xác thực 2 lớp giữa Người tiêu dùng, `PublicController / PublicVerificationService` và SQL Server: ghi `LICH_SU_QUET` (băm `ip_hash`, `device_hash`, làm tròn GPS ~1,1 km), phân loại chính hãng/nghi ngờ lặp, so khớp PIN constant-time bằng `PinHashService` và tự động khóa tạm 24 giờ (`429`) khi nhập sai vượt quá 5 lần.

### 2.2. Luồng Duyệt lô, Sinh mã QR + PIN 1 lần & Kích hoạt/Thu hồi (`ad-02-duyet-sinh-ma-lo`)
![Activity Diagram duyệt lô và sinh mã](diagrams/ad-02-duyet-sinh-ma-lo.png)

*Mã nguồn:* [`ad-02-duyet-sinh-ma-lo.puml`](diagrams/ad-02-duyet-sinh-ma-lo.puml)

Trình bày trọn chu trình từ lúc Doanh nghiệp khai báo lô Thùng/Tờ (kiểm tra hạn mức mã QR) đến lúc Quản trị viên thẩm định: nếu duyệt, hệ thống sinh mã `VT...` + PIN 6 số, chỉ lưu salt+hash, trừ hạn mức trong Transaction `Serializable` và trả bản rõ PIN 1 lần duy nhất để xuất CSV/in A4; sau đó kích hoạt lưu hành hoặc thu hồi khẩn cấp khi có sự cố.

### 2.3. Luồng Giao nhận đa cấp Thùng / Tờ / Tem (`ad-03-giao-nhan-da-cap`)
![Activity Diagram giao nhận đa cấp](diagrams/ad-03-giao-nhan-da-cap.png)

*Mã nguồn:* [`ad-03-giao-nhan-da-cap.puml`](diagrams/ad-03-giao-nhan-da-cap.puml)

Mô tả quy trình bàn giao hàng hóa qua các cấp (DNSX → NPP → Đại lý): bên giao chọn Thùng/Tờ/Tem thuộc quyền sở hữu để lập phiếu `CHO_XAC_NHAN`, bên nhận phản hồi theo 3 nhánh **Xác nhận** (chuyển chủ sở hữu + ghi mốc `DOI_TAC_CHUOI_XAC_NHAN`), **Báo sai lệch** (sinh `CANH_BAO_GIAN_LAN`) hoặc **Trả lại**.

### 2.4. Luồng Tích điểm, Đổi E-Voucher 1 lần & Quét tại POS (`ad-04-tich-diem-voucher`)
![Activity Diagram tích điểm và E-Voucher](diagrams/ad-04-tich-diem-voucher.png)

*Mã nguồn:* [`ad-04-tich-diem-voucher.puml`](diagrams/ad-04-tich-diem-voucher.puml)

Biểu diễn vòng khép kín của chương trình khách hàng thân thiết: cộng điểm sau xác thực tem (chặn cộng kép bằng filtered unique index), đổi quà trừ điểm + tồn kho sinh mã E-Voucher `VTV...` trong 1 Transaction, và Đại lý quét tiêu thụ duy nhất 1 lần tại quầy POS (lần 2 trả `409 Conflict`).

---

## 3. Sơ đồ Tuần tự — Sequence Diagram (3 sơ đồ)

### 3.1. Tuần tự Quét QR & Xác thực mã PIN 6 số (`sd-01-xac-thuc-pin`)
![Sequence Diagram xác thực PIN](diagrams/sd-01-xac-thuc-pin.png)

*Mã nguồn:* [`sd-01-xac-thuc-pin.puml`](diagrams/sd-01-xac-thuc-pin.puml)

Khớp chính xác các lớp trong `src/VeriTag.Web/`: `PublicController`, `PublicVerificationService`, `PinThrottleService`, `PinHashService`, `TokenService` và `VeriTagDbContext`, thể hiện rõ các nhánh `alt` cho tem bị khóa/thu hồi, sai PIN quá 5 lần (`429`), và xác thực PIN hợp lệ cấp `verificationToken` (15 phút).

### 3.2. Tuần tự Bảo hành điện tử 3 bước (`sd-02-bao-hanh-3-buoc`)
![Sequence Diagram bảo hành 3 bước](diagrams/sd-02-bao-hanh-3-buoc.png)

*Mã nguồn:* [`sd-02-bao-hanh-3-buoc.puml`](diagrams/sd-02-bao-hanh-3-buoc.puml)

Mô tả tương tác kích hoạt bảo hành điện tử (`POST /api/public/warranty/activate` chống kích hoạt kép bằng `UNIQUE(tem_id)` + mã hóa & che SĐT), gửi phiếu yêu cầu `BH-XXXX` và quy trình Đối tác cập nhật tiến độ 3 bước (`YEU_CAU` → `DANG_XU_LY` → `HOAN_THANH`).

### 3.3. Tuần tự Quét & Tiêu thụ E-Voucher QR 1 lần tại POS (`sd-03-pos-evoucher`)
![Sequence Diagram POS E-Voucher](diagrams/sd-03-pos-evoucher.png)

*Mã nguồn:* [`sd-03-pos-evoucher.puml`](diagrams/sd-03-pos-evoucher.puml)

Trình bày chi tiết luồng đổi điểm sinh `VTV...` ở `CustomerController` và xác thực tiêu thụ tại `PartnerController.RedeemVoucherAsync` bên trong Transaction `Serializable`, bảo đảm mỗi mã E-Voucher chỉ dùng thành công duy nhất 1 lần và ghi nhật ký `AUDIT_LOG`.

---

## 4. Sơ đồ Lớp & Dữ liệu (2 sơ đồ)

### 4.1. Sơ đồ Lớp thực thể (`cd-01-class-diagram`)
![Sơ đồ Lớp thực thể VeriTag](diagrams/cd-01-class-diagram.png)

*Mã nguồn:* [`cd-01-class-diagram.puml`](diagrams/cd-01-class-diagram.puml)

Biểu diễn đầy đủ 23 lớp thực thể C# trong `src/VeriTag.Web/Entities/` (bao gồm `DoiTac` với `HanMucMaQr`, `SoMaDaDung` và `HoaDonDichVu`) cùng các quan hệ kết hợp, hợp thành và tự tham chiếu phân cấp `DonViDongGoi.ChaId`.

### 4.2. Sơ đồ ERD mức vật lý (`erd-01-database`)
![Sơ đồ ERD mức vật lý VeriTagDb](diagrams/erd-01-database.png)

*Mã nguồn:* [`erd-01-database.puml`](diagrams/erd-01-database.puml) *(xem mô tả chi tiết 23 bảng tại [`docs/02-thiet-ke-csdl-erd.md`](02-thiet-ke-csdl-erd.md))*

Khớp 100% với `database/init-schema.sql`, thể hiện đủ 23 bảng, PK/FK/UQ, filtered unique index chống cộng điểm kép và 2 trigger bất biến `THROW 50001`.

---

## 5. Sơ đồ Luồng dữ liệu — DFD (2 sơ đồ)

### 5.1. DFD mức 0 — Ngữ cảnh hệ thống (`dfd-00-ngu-canh`)
![DFD mức 0 ngữ cảnh hệ thống VeriTag](diagrams/dfd-00-ngu-canh.png)

*Mã nguồn:* [`dfd-00-ngu-canh.puml`](diagrams/dfd-00-ngu-canh.puml)

Khái quát luồng dữ liệu vào/ra giữa trung tâm xử lý **0. Hệ thống VeriTag** với 4 thực thể ngoài (Khách vãng lai / Khách hàng, Đối tác chuỗi cung ứng, Quản trị viên và API Open Food Facts dùng tra cứu tham khảo mã vạch 1D).

### 5.2. DFD mức 1 — Phân rã tiến trình & Kho dữ liệu (`dfd-01-muc-1`)
![DFD mức 1 phân rã tiến trình](diagrams/dfd-01-muc-1.png)

*Mã nguồn:* [`dfd-01-muc-1.puml`](diagrams/dfd-01-muc-1.puml)

Phân rã hệ thống thành các tiến trình nghiệp vụ chính (Quản trị định danh & gói dịch vụ, Phát hành & kích hoạt tem, Giao nhận & POS, Xác thực QR/PIN & chống giả, Bảo hành 3 bước & Khiếu nại, Tích điểm & E-Voucher) kết nối trực tiếp tới các kho dữ liệu (`D1`–`D6`).
