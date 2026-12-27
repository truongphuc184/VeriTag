# 03. Bộ Sơ đồ UML hệ thống VeriTag (PlantUML)

Tài liệu chứa mã nguồn **PlantUML** chuẩn khớp trực tiếp với các luồng xử lý đã cài đặt trong mã nguồn VeriTag.

---

## 1. Sơ đồ Use Case tổng quát

```plantuml
@startuml VeriTag_UseCase
left to right direction
skinparam packageStyle rectangle

actor "Khách vãng lai" as Guest
actor "Khách hàng\n(KHACH_HANG)" as Customer
actor "Đối tác chuỗi cung ứng\n(DOI_TAC)" as Partner
actor "Quản trị viên\n(ADMIN)" as Admin

Customer -|> Guest

rectangle "Hệ thống VeriTag" {
  usecase "Quét QR tem VT...\n& Tra mã vạch EAN" as UC_Scan
  usecase "Xác thực PIN 6 số\n& Xem hành trình" as UC_Pin
  usecase "Kích hoạt & Tra cứu\nbảo hành 3 bước" as UC_Warranty
  usecase "Đặt mua chuyển đơn\n& Gửi khiếu nại" as UC_OrderComp
  usecase "Tạo mã QR &\nXem Demo 3 tình huống" as UC_Tools

  usecase "Tích điểm từ tem\n(chống cộng kép)" as UC_Points
  usecase "Đổi quà & Nhận\nE-Voucher QR 1 lần" as UC_Redeem

  usecase "Khai báo SP & Lô\nThùng/Tờ (DNSX)" as UC_Batch
  usecase "Giao nhận đa cấp\n(Xác nhận / Sai lệch / Trả lại)" as UC_Handover
  usecase "Bán POS & Quét\nE-Voucher 1 lần" as UC_PosVoucher
  usecase "Xử lý đơn chuyển tiếp\n& Cập nhật bảo hành" as UC_PartnerOps

  usecase "Duyệt đối tác &\nQuyền bán chính hãng" as UC_ApprovePartner
  usecase "Duyệt lô, Sinh mã QR+PIN 1 lần\nKích hoạt / Thu hồi lô" as UC_ApproveBatch
  usecase "Tra cứu nội bộ (không tăng lượt)\n& Khóa/Mở 1..1.000 mã" as UC_AdminLookup
  usecase "Xử lý Cảnh báo, Khiếu nại,\nQuà tặng & Audit Log" as UC_AdminGov
}

Guest --> UC_Scan
Guest --> UC_Pin
Guest --> UC_Warranty
Guest --> UC_OrderComp
Guest --> UC_Tools

Customer --> UC_Points
Customer --> UC_Redeem

Partner --> UC_Batch
Partner --> UC_Handover
Partner --> UC_PosVoucher
Partner --> UC_PartnerOps

Admin --> UC_ApprovePartner
Admin --> UC_ApproveBatch
Admin --> UC_AdminLookup
Admin --> UC_AdminGov
@enduml
```

---

## 2. Activity Diagram — Quét QR & Nhập mã bí mật PIN 6 số

```plantuml
@startuml VeriTag_Activity_Scan_Pin
start
:Người dùng quét QR hoặc mở /s/{maTem};
:Gọi GET /api/public/scan/{maTem};

if (Mã tem tồn tại trong TEM_XAC_THUC?) then (Không)
  :Trả trạng thái KHONG_TON_TAI (cảnh báo đỏ);
  stop
else (Có)
  :Mở Transaction SQL;
  :Tăng so_luot_quet, lưu LICH_SU_QUET\n(ip_hash, device_hash, GPS làm tròn 2 chữ số);
  if (Tem bị BI_KHOA hoặc THU_HOI?) then (Có)
    :Hiển thị cảnh báo đỏ BI_KHOA / THU_HOI;
    stop
  else (Đang hoạt động)
    if (Lượt quét == 1?) then (Có)
      :Hiển thị thẻ xanh CHINH_HANG_LAN_DAU;
    else (Lượt >= 2)
      :Đếm số device_hash khác nhau;
      :Tạo CANH_BAO_GIAN_LAN (NHAN_BAN_TEM) nếu vượt ngưỡng;
      :Hiển thị cảnh báo NGHI_NGO_QUET_LAP;
    endif
  endif
endif

:Người dùng cào lớp phủ và nhập PIN 6 số;
:Gọi POST /api/public/scan/{maTem}/verify-pin;

if (KHOA_DO_MA_PIN đang khóa IP + tem này?) then (Có)
  :Trả HTTP 429 Too Many Requests;
  stop
else (Không)
  :Băm PIN với pin_salt + pepper và so khớp\nbằng CryptographicOperations.FixedTimeEquals;
  if (PIN khớp?) then (Không)
    :Tăng so_lan_sai trong cửa sổ 24h;
    if (so_lan_sai > 5?) then (Có)
      :Khóa 24h + sinh cảnh báo DO_MA_PIN;
      :Trả HTTP 429 Too Many Requests;
      stop
    else (<= 5)
      :Trả HTTP 400 (kèm số lần còn lại);
      stop
    endif
  else (Đúng)
    :Reset bộ đếm sai;
    :Cập nhật so_lan_xac_thuc_pin & lan_xac_thuc_pin_dau_luc;
    :Cấp verificationToken (hiệu lực 15 phút);
    :Hiển thị Timeline hành trình, Lịch sử quét & Bảo hành;
    stop
  endif
endif
@enduml
```

---

## 3. Sequence Diagram — Đổi điểm & Quét E-Voucher QR dùng 1 lần

```plantuml
@startuml VeriTag_Sequence_EVoucher
actor "Khách hàng" as C
participant "customer.html" as UI_C
participant "CustomerController" as API_C
database "SQL Server\n(VeriTagDb)" as DB
actor "Đại lý bán lẻ" as P
participant "partner.html" as UI_P
participant "PartnerController" as API_P

C -> UI_C : Bấm "Đổi ngay" quà tặng
UI_C -> API_C : POST /api/customer/rewards/{id}/redeem (JWT)
API_C -> DB : BEGIN TRANSACTION (Serializable)
API_C -> DB : Kiểm tra ton_kho > 0 & diem_hien_co >= diem_can_doi
API_C -> DB : Trừ ton_kho, trừ diem_hien_co,\nghi LICH_SU_TICH_DIEM (DOI_QUA)
API_C -> DB : INSERT EVOUCHER_KHACH_HANG (ma_voucher = VTV..., CHUA_DUNG)
API_C -> DB : COMMIT & ghi AUDIT_LOG
API_C --> UI_C : 200 OK { maVoucher, diemConLai }
UI_C --> C : Vẽ mã QR E-Voucher VTV... trong ví

== Tại quầy đại lý chính hãng ==
C -> P : Đưa mã QR E-Voucher VTV...
P -> UI_P : Quét QR hoặc nhập mã VTV...
UI_P -> API_P : POST /api/partner/vouchers/redeem (JWT DOI_TAC)
API_P -> DB : BEGIN TRANSACTION (Serializable)
API_P -> DB : SELECT EVOUCHER_KHACH_HANG WHERE ma_voucher = VTV...
alt Trạng thái == CHUA_DUNG và còn hạn
  API_P -> DB : UPDATE trang_thai = 'DA_DUNG', dai_ly_xac_nhan_id, thoi_gian_su_dung
  API_P -> DB : COMMIT & ghi AUDIT_LOG
  API_P --> UI_P : 200 OK (Áp dụng thành công)
else Trạng thái == DA_DUNG (quét lại lần 2)
  API_P -> DB : ROLLBACK
  API_P --> UI_P : 409 Conflict (E-Voucher đã sử dụng trước đó)
end
@enduml
```

---

## 4. Sequence Diagram — Giao nhận đa cấp (Thùng / Tờ / Tem)

```plantuml
@startuml VeriTag_Sequence_Handover
actor "Bên giao\n(DNSX / NPP)" as Sender
actor "Bên nhận\n(NPP / Đại lý)" as Receiver
participant "PartnerController" as API
database "SQL Server\n(VeriTagDb)" as DB

Sender -> API : POST /api/partner/handovers\n{ benNhanId, maDongGois, maTems }
API -> DB : Kiểm tra quyền sở hữu hiện tại\n(don_vi_hien_tai_id == benGiaoId)
API -> DB : BEGIN TRANSACTION
API -> DB : INSERT PHIEU_GIAO_NHAN (CHO_XAC_NHAN)\n+ CHI_TIET_GIAO_NHAN
API -> DB : INSERT NHAT_KY_HANH_TRINH (XUAT_KHO_CHUYEN_GIAO)
API -> DB : COMMIT
API --> Sender : 201 Created { maPhieu }

Receiver -> API : PATCH /api/partner/handovers/{id}/respond\n{ hanhDong: XAC_NHAN | SAI_LECH | TRA_LAI }
API -> DB : Kiểm tra ben_nhan_id == caller.doiTacId\n& trang_thai == CHO_XAC_NHAN
API -> DB : BEGIN TRANSACTION (Serializable)

alt hanhDong == XAC_NHAN
  API -> DB : UPDATE PHIEU/CHI_TIET -> DA_NHAN
  API -> DB : Chuyển don_vi_hien_tai_id = ben_nhan_id\ncho Thùng, Tờ con và toàn bộ Tem thuộc thùng
  API -> DB : INSERT NHAT_KY_HANH_TRINH (DOI_TAC_CHUOI_XAC_NHAN)
else hanhDong == SAI_LECH
  API -> DB : UPDATE PHIEU/CHI_TIET -> SAI_LECH
  API -> DB : INSERT CANH_BAO_GIAN_LAN (SAI_LECH_GIAO_NHAN)
  API -> DB : INSERT NHAT_KY_HANH_TRINH (DOI_TAC_CHUOI_XAC_NHAN)
else hanhDong == TRA_LAI
  API -> DB : UPDATE PHIEU/CHI_TIET -> TRA_LAI
  API -> DB : Hoàn trả don_vi_hien_tai_id = ben_giao_id
  API -> DB : INSERT NHAT_KY_HANH_TRINH (DOI_TAC_CHUOI_XAC_NHAN)
end

API -> DB : COMMIT
API --> Receiver : 200 OK { trangThai, soTemCapNhat }
@enduml
```
