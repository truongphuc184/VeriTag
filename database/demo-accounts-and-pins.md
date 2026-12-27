# Bảng tra cứu tài khoản & mã tem Demo (Môi trường Development)

> **Mật khẩu dùng chung cho tất cả tài khoản demo:** `VeriTagDemo@2026!`
> **Lưu ý bảo mật:** Mã PIN lớp cào KHÔNG lưu bản rõ trong SQL Server (chỉ lưu `pin_salt` + `pin_hash` PBKDF2-SHA256 kèm pepper). File này chỉ phục vụ kiểm thử nội bộ ở môi trường Development.

## 1. Danh sách tài khoản đăng nhập

| Email | Vai trò | Loại đối tác / Ghi chú | Trạng thái duyệt |
|---|---|---|---|
| `admin@veritag.local` | `ADMIN` | Quản trị hệ thống VeriTag | Đang hoạt động |
| `dnsx1@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty CP Sơn & Nước Giải Khát Việt Xanh (Hà Nội) | Đã duyệt |
| `dnsx2@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty TNHH Nông Sản & Gia Dụng An Tâm (TP.HCM) | Đã duyệt |
| `npp1@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Công ty TNHH Phân Phối Tổng Hợp Bắc Nam (Hà Nội) | Đã duyệt |
| `daily.hn@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Chính Hãng VeriMart Hà Nội (bán chính hãng) | Đã duyệt |
| `daily.hcm@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Chính Hãng Sài Gòn Trust (bán chính hãng) | Đã duyệt |
| `doitac.choduyet@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Gia Dụng Minh Phát Đà Nẵng | **Chờ duyệt** |
| `khach1@veritag.local` | `KHACH_HANG` | Trần Minh Quân — **145 điểm**, E-Voucher `VTVDEMO0001` (`CHUA_DUNG`), phiếu BH `BH-0127` (`DANG_XU_LY`) | Đang hoạt động |
| `khach2@veritag.local` | `KHACH_HANG` | Lê Thu Hà — 30 điểm | Đang hoạt động |

## 2. 10 Mã tem câu chuyện riêng & Mã PIN lớp cào

| STT | Mã tem | Mã PIN 6 số | Sản phẩm / Lô | Trạng thái tem | Kịch bản demo |
|---|---|---|---|---|---|
| 1 | `VTDEMO0001` | `123456` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `BINH_THUONG` | Hàng thật chưa ai quét (dùng để dán chai nước thật demo lần đầu) |
| 2 | `VTDEMO0002` | `234567` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `DA_BAN` | Đã bán, quét 2 lần qua 4 cấp chuỗi cung ứng (trạng thái Nghi ngờ + cảnh báo `NHAN_BAN_TEM`) |
| 3 | `VTDEMO0003` | `345678` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `DA_BAN` | Đã bán, bảo hành đã có người mua (`khach1`, `090****099`) + yêu cầu bảo hành `BH-0127` đang xử lý |
| 4 | `VTDEMO0004` | `456789` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `DA_BAN` | Đã bán, bảo hành **chưa có người mua** (nhập mã bí mật để khách tự kích hoạt) |
| 5 | `VTDEMO0005` | `567890` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BINH_THUONG` | Thùng `THUNG-SON-01` bị trả lại nhà phân phối (`PGN-2026-0003`) |
| 6 | `VTDEMO0006` | `678901` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BINH_THUONG` | Có lần giao hàng báo sai lệch (`PGN-2026-0004`) kèm cảnh báo gian lận `SAI_LECH_GIAO_NHAN` |
| 7 | `VTDEMO0007` | `789012` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `BINH_THUONG` | Thùng `THUNG-NOICOM-02` đang chờ đại lý Sài Gòn Trust xác nhận nhận hàng (`PGN-2026-0005`) |
| 8 | `VTDEMO0008` | `890123` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `BINH_THUONG` | Tờ 2 (`TO-NUOC-01B`), còn tồn ở kho nhà phân phối Bắc Nam |
| 9 | `VTDEMO0009` | `901234` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BI_KHOA` | Tem đã bị Admin khóa (`LENH_KHOA_MO_MA`) |
| 10 | `VTDEMO0010` | `012345` | Mật ong hoa rừng 500ml (`LO-MATONG-2026-01`) | `THU_HOI` | Tem thuộc lô bị thu hồi khẩn cấp (`THU_HOI`) |

## 3. Mã E-Voucher & Phiếu nghiệp vụ demo khác

- **E-Voucher 1 lần:** `VTVDEMO0001` — thuộc `khach1@veritag.local`, quà `Voucher mua sắm chính hãng 50.000đ`, trạng thái `CHUA_DUNG`.
- **Phiếu yêu cầu bảo hành:** `BH-0127` — tem `VTDEMO0003`, trạng thái `DANG_XU_LY`.
- **Ticket phản ánh:** `TK-1001` — tem `VTDEMO0002`, loại `NGHI_HANG_GIA`, trạng thái `DANG_XAC_MINH`.
- **Đơn đặt mua chuyển tiếp:** `DCM-2026-0001` — sản phẩm Nồi cơm điện tử 1,8L tại VeriMart Hà Nội, 4 số cuối SĐT `4099`.
