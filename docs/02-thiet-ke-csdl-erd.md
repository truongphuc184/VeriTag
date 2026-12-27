# 02. Thiết kế Cơ sở dữ liệu & Sơ đồ ERD (`VeriTagDb`)

## 1. Tổng quan CSDL SQL Server
Script khởi tạo chuẩn đặt tại [`database/init-schema.sql`](../database/init-schema.sql), tự tạo CSDL **`VeriTagDb`** gồm **22 bảng chuẩn hóa**, khóa ngoại đầy đủ, các ràng buộc `CHECK`, chỉ mục tối ưu truy vấn và **2 trigger bất biến**.

### Danh mục 22 bảng theo phân hệ
1. **Tài khoản & Đối tác:** `TAI_KHOAN`, `DOI_TAC`.
2. **Sản phẩm, Lô & Đóng gói đa cấp:** `SAN_PHAM`, `LO_SAN_PHAM`, `DON_VI_DONG_GOI` (tự tham chiếu `cha_id` biểu diễn Thùng → Tờ), `TEM_XAC_THUC`.
3. **Chuỗi cung ứng, Quét & Chống dò PIN:** `PHIEU_GIAO_NHAN`, `CHI_TIET_GIAO_NHAN`, `NHAT_KY_HANH_TRINH` *(append-only)*, `LICH_SU_QUET`, `KHOA_DO_MA_PIN`.
4. **Bảo hành 3 bước, Đơn chuyển tiếp & Khiếu nại:** `BAO_HANH_DIEN_TU`, `YEU_CAU_BAO_HANH`, `DON_DAT_MUA_CHUYEN_TIEP`, `PHAN_ANH_KHIEU_NAI`.
5. **Tích điểm & E-Voucher QR 1 lần:** `VI_DIEM_KHACH_HANG`, `LICH_SU_TICH_DIEM`, `QUA_TANG_VOUCHER`, `EVOUCHER_KHACH_HANG`.
6. **Chống gian lận & Kiểm toán:** `CANH_BAO_GIAN_LAN`, `LENH_KHOA_MO_MA`, `AUDIT_LOG` *(append-only)*.

### Các ràng buộc toàn vẹn đặc biệt
- **Chống kích hoạt bảo hành kép:** `BAO_HANH_DIEN_TU.tem_id` có ràng buộc `UNIQUE`.
- **Chống cộng điểm 2 lần cùng 1 tem:** Filtered Unique Index `UX_LICH_SU_TICH_DIEM_TEM_CONG` trên `LICH_SU_TICH_DIEM(tem_id) WHERE tem_id IS NOT NULL AND loai_giao_dich = 'CONG_QUET_TEM'`.
- **Chống sửa/xóa nhật ký:**
  - `TR_NHAT_KY_HANH_TRINH_APPEND_ONLY` (`INSTEAD OF UPDATE, DELETE` → `THROW 50001`).
  - `TR_AUDIT_LOG_APPEND_ONLY` (`INSTEAD OF UPDATE, DELETE` → `THROW 50001`).

---

## 2. Sơ đồ ERD (PlantUML)

```plantuml
@startuml VeriTag_ERD
hide circle
skinparam linetype ortho
skinparam entity {
  BackgroundColor #F8FAFC
  BorderColor #0B5ED7
  HeaderBackgroundColor #0A2558
  HeaderFontColor #FFFFFF
}

entity "TAI_KHOAN" as TK {
  *id : INT <<PK>>
  --
  *email : NVARCHAR(255) <<UQ>>
  *mat_khau_hash : NVARCHAR(512)
  *ho_ten : NVARCHAR(150)
  so_dien_thoai : NVARCHAR(20)
  *vai_tro : NVARCHAR(20)
  *dang_hoat_dong : BIT
  *bat_mfa : BIT
  mfa_secret : NVARCHAR(256)
}

entity "DOI_TAC" as DT {
  *id : INT <<PK>>
  --
  *tai_khoan_id : INT <<FK, UQ>>
  *ten_don_vi : NVARCHAR(200)
  *loai_doi_tac : NVARCHAR(30)
  *ma_so_thue : NVARCHAR(30) <<UQ>>
  *goi_dich_vu : NVARCHAR(30)
  *da_duyet : BIT
  *cho_phep_ban_chinh_hang : BIT
  *tinh_thanh : NVARCHAR(100)
  *dia_chi : NVARCHAR(300)
  mo_ta_giao_hang : NVARCHAR(500)
}

entity "SAN_PHAM" as SP {
  *id : INT <<PK>>
  --
  *doanh_nghiep_id : INT <<FK>>
  *ma_vach_ean13 : NVARCHAR(20) <<UQ>>
  *ten_san_pham : NVARCHAR(200)
  *don_vi_tinh : NVARCHAR(50)
  *gia_tham_khao : DECIMAL(18,2)
  *so_thang_bao_hanh : INT
  *diem_thuong : INT
}

entity "LO_SAN_PHAM" as LO {
  *id : INT <<PK>>
  --
  *san_pham_id : INT <<FK>>
  *doanh_nghiep_id : INT <<FK>>
  *so_lo : NVARCHAR(60) <<UQ>>
  *ngay_san_xuat : DATE
  *han_su_dung : DATE
  *trang_thai : NVARCHAR(30)
}

entity "DON_VI_DONG_GOI" as DG {
  *id : INT <<PK>>
  --
  *lo_id : INT <<FK>>
  *ma_dong_goi : NVARCHAR(60) <<UQ>>
  *loai_dong_goi : NVARCHAR(10)
  cha_id : INT <<FK>>
  don_vi_hien_tai_id : INT <<FK>>
}

entity "TEM_XAC_THUC" as TEM {
  *id : INT <<PK>>
  --
  *ma_tem : NVARCHAR(20) <<UQ>>
  *lo_id : INT <<FK>>
  dong_goi_id : INT <<FK>>
  *so_seri_trong_lo : INT
  *pin_salt : NVARCHAR(128)
  *pin_hash : NVARCHAR(256)
  *trang_thai : NVARCHAR(30)
  *so_luot_quet : INT
  *so_lan_xac_thuc_pin : INT
  don_vi_hien_tai_id : INT <<FK>>
}

entity "PHIEU_GIAO_NHAN" as PGN {
  *id : INT <<PK>>
  --
  *ma_phieu : NVARCHAR(40) <<UQ>>
  *ben_giao_id : INT <<FK>>
  *ben_nhan_id : INT <<FK>>
  *trang_thai : NVARCHAR(30)
}

entity "CHI_TIET_GIAO_NHAN" as CTGN {
  *id : INT <<PK>>
  --
  *phieu_id : INT <<FK>>
  dong_goi_id : INT <<FK>>
  tem_id : INT <<FK>>
  *trang_thai : NVARCHAR(30)
}

entity "NHAT_KY_HANH_TRINH" as NKHT {
  *id : BIGINT <<PK>>
  --
  tem_id : INT <<FK>>
  dong_goi_id : INT <<FK>>
  phieu_giao_nhan_id : INT <<FK>>
  don_vi_thuc_hien_id : INT <<FK>>
  *hanh_dong : NVARCHAR(100)
  *nhan_xac_thuc : NVARCHAR(40)
  *thoi_gian : DATETIME2
}

entity "LICH_SU_QUET" as LSQ {
  *id : BIGINT <<PK>>
  --
  *tem_id : INT <<FK>>
  khach_hang_id : INT <<FK>>
  *ip_hash : NVARCHAR(128)
  *device_hash : NVARCHAR(128)
  vi_do_lam_tron : DECIMAL(9,2)
  kinh_do_lam_tron : DECIMAL(9,2)
}

entity "KHOA_DO_MA_PIN" as KPIN {
  *id : BIGINT <<PK>>
  --
  *tem_id : INT <<FK>>
  *ip_hash : NVARCHAR(128)
  *so_lan_sai : INT
  bi_khoa_den : DATETIME2
}

entity "BAO_HANH_DIEN_TU" as BH {
  *id : INT <<PK>>
  --
  *tem_id : INT <<FK, UQ>>
  khach_hang_id : INT <<FK>>
  ho_ten_khach : NVARCHAR(150)
  so_dien_thoai_ma_hoa : NVARCHAR(512)
  sdt_che : NVARCHAR(20)
  *ngay_het_han : DATETIME2
}

entity "YEU_CAU_BAO_HANH" as YCBH {
  *id : INT <<PK>>
  --
  *ma_yeu_cau : NVARCHAR(20) <<UQ>>
  *bao_hanh_id : INT <<FK>>
  *trang_thai : NVARCHAR(20)
}

entity "DON_DAT_MUA_CHUYEN_TIEP" as DCM {
  *id : INT <<PK>>
  --
  *ma_don : NVARCHAR(30) <<UQ>>
  *san_pham_id : INT <<FK>>
  *dai_ly_id : INT <<FK>>
  *sdt_4_so_cuoi : CHAR(4)
  *trang_thai : NVARCHAR(30)
}

entity "PHAN_ANH_KHIEU_NAI" as PAKN {
  *id : INT <<PK>>
  --
  *ma_ticket : NVARCHAR(20) <<UQ>>
  tem_id : INT <<FK>>
  *loai_phan_anh : NVARCHAR(50)
  *trang_thai : NVARCHAR(30)
}

entity "VI_DIEM_KHACH_HANG" as VI {
  *tai_khoan_id : INT <<PK, FK>>
  --
  *diem_hien_co : INT
  *tong_diem_da_nhan : INT
}

entity "LICH_SU_TICH_DIEM" as LSTD {
  *id : BIGINT <<PK>>
  --
  *tai_khoan_id : INT <<FK>>
  tem_id : INT <<FK>>
  *loai_giao_dich : NVARCHAR(30)
  *so_diem : INT
}

entity "QUA_TANG_VOUCHER" as QTV {
  *id : INT <<PK>>
  --
  *ten_qua : NVARCHAR(200)
  *diem_can_doi : INT
  *ton_kho : INT
}

entity "EVOUCHER_KHACH_HANG" as EV {
  *id : INT <<PK>>
  --
  *ma_voucher : NVARCHAR(20) <<UQ>>
  *tai_khoan_id : INT <<FK>>
  *qua_tang_id : INT <<FK>>
  *trang_thai : NVARCHAR(20)
  dai_ly_xac_nhan_id : INT <<FK>>
}

entity "CANH_BAO_GIAN_LAN" as CBGL {
  *id : BIGINT <<PK>>
  --
  tem_id : INT <<FK>>
  lo_id : INT <<FK>>
  *loai_canh_bao : NVARCHAR(30)
  *trang_thai : NVARCHAR(20)
}

entity "LENH_KHOA_MO_MA" as LKMM {
  *id : INT <<PK>>
  --
  tem_id : INT <<FK>>
  lo_id : INT <<FK>>
  *hanh_dong : NVARCHAR(20)
  *admin_id : INT <<FK>>
}

entity "AUDIT_LOG" as AL {
  *id : BIGINT <<PK>>
  --
  tai_khoan_id : INT <<FK>>
  *hanh_dong : NVARCHAR(100)
  *doi_tuong : NVARCHAR(100)
  *thoi_gian : DATETIME2
}

TK ||--o| DT
TK ||--o| VI
DT ||--o{ SP
SP ||--o{ LO
LO ||--o{ DG
DG ||--o{ DG : cha_id
LO ||--o{ TEM
DG ||--o{ TEM
DT ||--o{ PGN : ben_giao / ben_nhan
PGN ||--o{ CTGN
TEM ||--o{ LSQ
TEM ||--o{ KPIN
TEM ||--o{ NKHT
TEM ||--o| BH
BH ||--o{ YCBH
SP ||--o{ DCM
DT ||--o{ DCM
TEM ||--o{ PAKN
TK ||--o{ LSTD
TEM ||--o{ LSTD
TK ||--o{ EV
QTV ||--o{ EV
TEM ||--o{ CBGL
TEM ||--o{ LKMM
TK ||--o{ AL
@enduml
```
