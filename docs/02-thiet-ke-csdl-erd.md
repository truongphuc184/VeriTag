# 02. Thiết kế Cơ sở dữ liệu & Sơ đồ ERD (`VeriTagDb`)

## 1. Tổng quan CSDL SQL Server
Script khởi tạo chuẩn đặt tại [`database/init-schema.sql`](../database/init-schema.sql), tự tạo CSDL **`VeriTagDb`** gồm **23 bảng chuẩn hóa**, khóa ngoại đầy đủ, các ràng buộc `CHECK`, chỉ mục tối ưu truy vấn và **2 trigger bất biến**.

### Danh mục 23 bảng theo phân hệ
1. **Tài khoản & Đối tác (2):** `TAI_KHOAN`, `DOI_TAC` *(có `so_luong_ma_du_kien`, `han_muc_ma_qr`, `so_ma_da_dung`, hỗ trợ 5 gói gồm `MUA_LE`)*.
2. **Sản phẩm, Lô & Đóng gói đa cấp (4):** `SAN_PHAM` *(gồm 8 cột thông số chi tiết & nhận biết thật/giả)*, `LO_SAN_PHAM`, `DON_VI_DONG_GOI` *(tự tham chiếu `cha_id` biểu diễn Thùng → Tờ)*, `TEM_XAC_THUC`.
3. **Chuỗi cung ứng, Quét & Chống dò PIN (5):** `PHIEU_GIAO_NHAN`, `CHI_TIET_GIAO_NHAN`, `NHAT_KY_HANH_TRINH` *(append-only)*, `LICH_SU_QUET`, `KHOA_DO_MA_PIN`.
4. **Bảo hành 3 bước, Đơn chuyển tiếp & Khiếu nại (4):** `BAO_HANH_DIEN_TU`, `YEU_CAU_BAO_HANH`, `DON_DAT_MUA_CHUYEN_TIEP`, `PHAN_ANH_KHIEU_NAI`.
5. **Tích điểm & E-Voucher QR 1 lần (4):** `VI_DIEM_KHACH_HANG`, `LICH_SU_TICH_DIEM`, `QUA_TANG_VOUCHER`, `EVOUCHER_KHACH_HANG`.
6. **Chống gian lận & Kiểm toán (3):** `CANH_BAO_GIAN_LAN`, `LENH_KHOA_MO_MA`, `AUDIT_LOG` *(append-only)*.
7. **Thanh toán gói dịch vụ & Hóa đơn GTGT (1):** `HOA_DON_DICH_VU`.

### Các ràng buộc toàn vẹn đặc biệt
- **Kiểm soát hạn mức mã QR thương mại:** `DOI_TAC.han_muc_ma_qr >= 0` và `so_ma_da_dung >= 0`; thanh toán `HOA_DON_DICH_VU` cộng hạn mức trong transaction `Serializable` (chống cộng trùng), còn khai báo lô và duyệt phát hành tem kiểm tra & trừ hạn mức nguyên tử.
- **Chống kích hoạt bảo hành kép:** `BAO_HANH_DIEN_TU.tem_id` có ràng buộc `UNIQUE`.
- **Chống cộng điểm 2 lần cùng 1 tem:** Filtered Unique Index `UX_LICH_SU_TICH_DIEM_TEM_CONG` trên `LICH_SU_TICH_DIEM(tem_id) WHERE tem_id IS NOT NULL AND loai_giao_dich = 'CONG_QUET_TEM'`.
- **Chống sửa/xóa nhật ký:**
  - `TR_NHAT_KY_HANH_TRINH_APPEND_ONLY` (`INSTEAD OF UPDATE, DELETE` → `THROW 50001`).
  - `TR_AUDIT_LOG_APPEND_ONLY` (`INSTEAD OF UPDATE, DELETE` → `THROW 50001`).

---

## 2. Sơ đồ ERD mức vật lý (23 bảng SQL Server)

![Sơ đồ ERD mức vật lý VeriTagDb 23 bảng](diagrams/erd-01-database.png)

*Mã nguồn PlantUML:* [`docs/diagrams/erd-01-database.puml`](diagrams/erd-01-database.puml)

Sơ đồ ERD mức vật lý biểu diễn trọn vẹn **23 bảng** trong `database/init-schema.sql` kèm đầy đủ khóa chính (`<<PK>>`), khóa ngoại (`<<FK>>`), ràng buộc duy nhất (`<<UQ>>`) và mối quan hệ phân cấp tự tham chiếu `cha_id` của `DON_VI_DONG_GOI`. Toàn bộ dữ liệu nhạy cảm đều được bảo vệ ngay tại tầng lưu trữ: mã PIN chỉ lưu `pin_salt` + `pin_hash`, IP/thiết bị chỉ lưu dạng băm HMAC, và hai bảng nhật ký `NHAT_KY_HANH_TRINH` cùng `AUDIT_LOG` được bảo vệ bất biến bằng trigger SQL Server (`THROW 50001`).
