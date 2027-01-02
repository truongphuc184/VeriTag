# Bảng tra cứu tài khoản & 100 mã tem Demo VeriTag (Môi trường Development)

> **Mật khẩu dùng chung cho tất cả tài khoản demo:** `VeriTagDemo@2026!`
> **Lưu ý bảo mật:** Mã PIN lớp cào KHÔNG lưu bản rõ trong SQL Server (chỉ lưu `pin_salt` + `pin_hash` PBKDF2-SHA256 kèm pepper). File này chỉ phục vụ kiểm thử nội bộ ở môi trường Development.

## 1. Danh sách tài khoản đăng nhập (11 tài khoản · 8 đối tác)

| Email | Vai trò | Loại đối tác / Ghi chú | Trạng thái |
|---|---|---|---|
| `admin@veritag.local` | `ADMIN` | Quản trị viên trung tâm (`/admin.html`) | Hoạt động |
| `sonlam@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty CP Nông sản Sơn Lâm (`GROWTH_QR`, Lào Cai / Hà Nội) | Đã duyệt |
| `minhquang@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty TNHH Điện gia dụng Minh Quang (`DISTRIBUTION_QR`, Hà Nội) | Đã duyệt |
| `phuongnam@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Nhà phân phối Phương Nam (TP.HCM) | Đã duyệt |
| `saoviet@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Nhà phân phối Sao Việt (Hà Nội) | Đã duyệt |
| `taman@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Tâm An (Hà Nội · Bán chính hãng) | Đã duyệt |
| `cantho@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Miền Tây (Cần Thơ · Bán chính hãng) | Đã duyệt |
| `hoanglong@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Hoàng Long (Hà Nội · Bán chính hãng) | Đã duyệt |
| `doitacmoi@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Chính Hãng An Bình (Đà Nẵng) | **Chờ duyệt** |
| `khach1@veritag.local` | `KHACH_HANG` | Trần Minh Quân — **145 điểm**, E-Voucher `VTVDEMO0001` (`CHUA_DUNG`), phiếu BH `BH-0127` (`DANG_XU_LY`) | Hoạt động |
| `khach2@veritag.local` | `KHACH_HANG` | Lê Thu Hà — **0 điểm** (test tích điểm mới) | Hoạt động |

## 2. Danh sách 20 tem có câu chuyện riêng

| STT | Mã tem | Sản phẩm | Lô | Số | Mã bí mật (Dev) | Trạng thái | Điểm nổi bật / Kịch bản |
|---|---|---|---|---|---|---|---|
| 1 | `VTKZD2GQJ9` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #1 | `913 396` | `DA_BAN` | Đã bán tại Đại lý Tâm An, đã quét 2 lần qua đủ 4 cấp (Sơn Lâm → Phương Nam → Sao Việt → Tâm An). |
| 2 | `VTGS54747P` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #2 | `425 249` | `DA_BAN` | Đã bán tại Đại lý Tâm An, đã quét 1 lần hợp lệ. |
| 3 | `VT6P2Q7V5D` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #3 | `332 613` | `DA_BAN` | Đã bán tại Đại lý Tâm An, chưa ai quét (dùng thử quét lần đầu & dán chai demo). |
| 4 | `VTPVCJA3ZM` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #4 | `841 425` | `BINH_THUONG` | Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách). |
| 5 | `VTJW3D4ARN` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #7 | `476 719` | `BINH_THUONG` | Thuộc Thùng bị trả lại Nhà phân phối Phương Nam (phiếu TRA_LAI). |
| 6 | `VT6KR2NCA7` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #19 | `424 994` | `DA_BAN` | Bán ở Đại lý Miền Tây (Cần Thơ), có lần giao hàng báo sai lệch (kèm cảnh báo gian lận). |
| 7 | `VTSZU7PN28` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #25 | `898 104` | `BINH_THUONG` | Còn tồn ở kho Nhà phân phối Phương Nam. |
| 8 | `VTBEB9WGXG` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #29 | `131 841` | `BI_KHOA` | Tem đã bị Quản trị viên khóa (BI_KHOA kèm LENH_KHOA_MO_MA). |
| 9 | `VTF3TC3UH5` | Mật ong hoa rừng Bắc Hà, chai 500 ml | `SL2610-01` | #30 | `035 436` | `THU_HOI` | Tem mô phỏng trạng thái thu hồi (THU_HOI) để kiểm thử cảnh báo đỏ. |
| 10 | `VT78C6SQRE` | Trà shan tuyết cổ thụ, hộp 200 g | `TS2610-02` | #1 | `948 883` | `DA_BAN` | Đã bán, đã quét 2 lần, giao nhận theo Tờ (Tờ 1 — TO-TS2610-02-1). |
| 11 | `VTCJMN4UFQ` | Trà shan tuyết cổ thụ, hộp 200 g | `TS2610-02` | #2 | `567 582` | `DA_BAN` | Đã bán tại Đại lý Tâm An, chưa ai quét. |
| 12 | `VTPGJERFBW` | Trà shan tuyết cổ thụ, hộp 200 g | `TS2610-02` | #11 | `324 040` | `BINH_THUONG` | Thuộc Tờ 2 (TO-TS2610-02-2), còn tồn ở kho Nhà phân phối Phương Nam. |
| 13 | `VT2GK3DBKU` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #1 | `311 706` | `DA_BAN` | Đã bán, bảo hành 12 tháng đã có tên người mua (kích hoạt tại cửa hàng, 090****099) + phiếu BH-0127 đang xử lý. |
| 14 | `VTDCU3A3JZ` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #2 | `448 248` | `DA_BAN` | Đã bán, bảo hành chưa có người mua (nhập mã bí mật 6 số để khách tự kích hoạt). |
| 15 | `VTKW7FA23S` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #3 | `401 707` | `DA_BAN` | Đã bán, đã kích hoạt bảo hành điện tử 12 tháng. |
| 16 | `VT57ZMJ6ZT` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #4 | `673 907` | `BINH_THUONG` | Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách). |
| 17 | `VTRSYYHHR6` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #6 | `231 457` | `BINH_THUONG` | Thuộc Thùng đang chờ Nhà phân phối Sao Việt xác nhận (CHO_XAC_NHAN). |
| 18 | `VT4YYFURAW` | Nồi cơm điện tử 1,8 lít MQ-18 | `MQ2610-01` | #16 | `284 856` | `DA_BAN` | Đã bán tại Đại lý Hoàng Long, người mua đã tự kích hoạt bảo hành điện tử. |
| 19 | `VT6YU63MDA` | Quạt đứng điều khiển từ xa MQ-F5 | `MQ2611-02` | #1 | `579 269` | `DA_BAN` | Đã bán tại Đại lý Hoàng Long, đã kích hoạt bảo hành điện tử 24 tháng. |
| 20 | `VTKFMCU895` | Quạt đứng điều khiển từ xa MQ-F5 | `MQ2611-02` | #11 | `567 050` | `BINH_THUONG` | Thuộc Tờ 2 (TO-MQ2611-02-2), còn tồn ở kho Nhà phân phối Phương Nam. |

## 3. Toàn bộ 100 mã tem & PIN theo 4 lô hàng

### Lô `SL2610-01` — Mật ong hoa rừng Bắc Hà, chai 500 ml (30 tem · NSX 21/10/2026 · HSD 21/10/2028)

| Số | Mã tem | Mã bí mật | Trạng thái | Lượt quét | Ghi chú câu chuyện |
|---|---|---|---|---|---|
| #1 | `VTKZD2GQJ9` | `913 396` | `DA_BAN` | 2 | **★ Đã bán tại Đại lý Tâm An, đã quét 2 lần qua đủ 4 cấp (Sơn Lâm → Phương Nam → Sao Việt → Tâm An).** |
| #2 | `VTGS54747P` | `425 249` | `DA_BAN` | 1 | **★ Đã bán tại Đại lý Tâm An, đã quét 1 lần hợp lệ.** |
| #3 | `VT6P2Q7V5D` | `332 613` | `DA_BAN` | 0 | **★ Đã bán tại Đại lý Tâm An, chưa ai quét (dùng thử quét lần đầu & dán chai demo).** |
| #4 | `VTPVCJA3ZM` | `841 425` | `BINH_THUONG` | 0 | **★ Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách).** |
| #5 | `VTXH9YGMKD` | `678 960` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #6 | `VTUD2HH3UR` | `191 684` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #7 | `VTJW3D4ARN` | `476 719` | `BINH_THUONG` | 0 | **★ Thuộc Thùng bị trả lại Nhà phân phối Phương Nam (phiếu TRA_LAI).** |
| #8 | `VTJCMAE9SQ` | `285 486` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #9 | `VTW6U2F8JT` | `897 045` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #10 | `VTRJJHEC7V` | `825 265` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #11 | `VTTPRATP29` | `997 780` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #12 | `VTZ269YDM9` | `176 171` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #13 | `VTYDK52UKZ` | `078 337` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #14 | `VT4UEB4R6K` | `919 533` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #15 | `VTRHBWGBQH` | `116 414` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #16 | `VTGX79GU5M` | `495 362` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #17 | `VTF58MMGC5` | `001 677` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #18 | `VTZ9U5JANB` | `352 470` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #19 | `VT6KR2NCA7` | `424 994` | `DA_BAN` | 1 | **★ Bán ở Đại lý Miền Tây (Cần Thơ), có lần giao hàng báo sai lệch (kèm cảnh báo gian lận).** |
| #20 | `VTHSJZ59CB` | `399 296` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #21 | `VT2K4Y2N62` | `106 971` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #22 | `VTS7MP9PJR` | `012 771` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #23 | `VTQ3FHDJ3K` | `634 880` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #24 | `VTWPDDYV2T` | `288 286` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #25 | `VTSZU7PN28` | `898 104` | `BINH_THUONG` | 0 | **★ Còn tồn ở kho Nhà phân phối Phương Nam.** |
| #26 | `VTSPPBTWFZ` | `108 455` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #27 | `VTY8SQEFUA` | `069 739` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #28 | `VTJXUYTT2S` | `792 173` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #29 | `VTBEB9WGXG` | `131 841` | `BI_KHOA` | 2 | **★ Tem đã bị Quản trị viên khóa (BI_KHOA kèm LENH_KHOA_MO_MA).** |
| #30 | `VTF3TC3UH5` | `035 436` | `THU_HOI` | 0 | **★ Tem mô phỏng trạng thái thu hồi (THU_HOI) để kiểm thử cảnh báo đỏ.** |

### Lô `TS2610-02` — Trà shan tuyết cổ thụ, hộp 200 g (20 tem · NSX 13/10/2026 · HSD 13/04/2028)

| Số | Mã tem | Mã bí mật | Trạng thái | Lượt quét | Ghi chú câu chuyện |
|---|---|---|---|---|---|
| #1 | `VT78C6SQRE` | `948 883` | `DA_BAN` | 2 | **★ Đã bán, đã quét 2 lần, giao nhận theo Tờ (Tờ 1 — TO-TS2610-02-1).** |
| #2 | `VTCJMN4UFQ` | `567 582` | `DA_BAN` | 0 | **★ Đã bán tại Đại lý Tâm An, chưa ai quét.** |
| #3 | `VTJ7CXSPF3` | `735 658` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #4 | `VTK5GGD383` | `974 917` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #5 | `VT3UE28TAU` | `868 930` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #6 | `VT6BWUKDPA` | `455 610` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #7 | `VTA46N9URM` | `263 380` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #8 | `VTZHNGVPNF` | `387 587` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #9 | `VT6BPJZM9H` | `566 225` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #10 | `VTK7A3R7U8` | `895 387` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #11 | `VTPGJERFBW` | `324 040` | `BINH_THUONG` | 0 | **★ Thuộc Tờ 2 (TO-TS2610-02-2), còn tồn ở kho Nhà phân phối Phương Nam.** |
| #12 | `VTPRYP8UZG` | `179 475` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #13 | `VTHAWWFN49` | `365 568` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #14 | `VTRUBY2XKP` | `993 727` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #15 | `VT6HARGYAM` | `050 547` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #16 | `VTSHBYVEEK` | `667 302` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #17 | `VT6JTJU2ZZ` | `288 693` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #18 | `VT28JHH7HB` | `230 310` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #19 | `VTU5RD938J` | `451 700` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #20 | `VTTTMCAQJ3` | `707 974` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |

### Lô `MQ2610-01` — Nồi cơm điện tử 1,8 lít MQ-18 (30 tem · NSX 28/10/2026 · HSD 28/10/2029)

| Số | Mã tem | Mã bí mật | Trạng thái | Lượt quét | Ghi chú câu chuyện |
|---|---|---|---|---|---|
| #1 | `VT2GK3DBKU` | `311 706` | `DA_BAN` | 1 | **★ Đã bán, bảo hành 12 tháng đã có tên người mua (kích hoạt tại cửa hàng, 090****099) + phiếu BH-0127 đang xử lý.** |
| #2 | `VTDCU3A3JZ` | `448 248` | `DA_BAN` | 1 | **★ Đã bán, bảo hành chưa có người mua (nhập mã bí mật 6 số để khách tự kích hoạt).** |
| #3 | `VTKW7FA23S` | `401 707` | `DA_BAN` | 1 | **★ Đã bán, đã kích hoạt bảo hành điện tử 12 tháng.** |
| #4 | `VT57ZMJ6ZT` | `673 907` | `BINH_THUONG` | 0 | **★ Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách).** |
| #5 | `VTGFS76UGV` | `223 729` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #6 | `VTRSYYHHR6` | `231 457` | `BINH_THUONG` | 0 | **★ Thuộc Thùng đang chờ Nhà phân phối Sao Việt xác nhận (CHO_XAC_NHAN).** |
| #7 | `VT342DYN27` | `752 398` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #8 | `VTFWX2BJ3E` | `684 640` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #9 | `VTDZ58AAY8` | `793 896` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #10 | `VTX7H9UJ4M` | `881 341` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #11 | `VTKN8A92F5` | `566 382` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #12 | `VTCCCDXXW5` | `857 545` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #13 | `VT7N49H7TV` | `951 843` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #14 | `VTSCQGN4GB` | `954 979` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #15 | `VTMWB37BUS` | `015 955` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #16 | `VT4YYFURAW` | `284 856` | `DA_BAN` | 1 | **★ Đã bán tại Đại lý Hoàng Long, người mua đã tự kích hoạt bảo hành điện tử.** |
| #17 | `VT6JRUGSX2` | `173 365` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #18 | `VTD36GXBC8` | `705 746` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #19 | `VT24F3Q6XS` | `090 177` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #20 | `VTF48655SG` | `078 361` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #21 | `VTCCDR3J2E` | `146 197` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #22 | `VT9K8AXZMH` | `554 920` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #23 | `VTG6Q7MQAJ` | `801 497` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #24 | `VTWXM5U3ZA` | `559 488` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #25 | `VTRX26ERKC` | `228 021` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #26 | `VTNRKN3RG7` | `882 231` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #27 | `VT2CH2XRC4` | `297 318` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #28 | `VTHR8KETSN` | `663 503` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #29 | `VTG8XAKUE8` | `597 535` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #30 | `VTXH39Z7NY` | `557 991` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |

### Lô `MQ2611-02` — Quạt đứng điều khiển từ xa MQ-F5 (20 tem · NSX 22/11/2026 · HSD 22/11/2030)

| Số | Mã tem | Mã bí mật | Trạng thái | Lượt quét | Ghi chú câu chuyện |
|---|---|---|---|---|---|
| #1 | `VT6YU63MDA` | `579 269` | `DA_BAN` | 1 | **★ Đã bán tại Đại lý Hoàng Long, đã kích hoạt bảo hành điện tử 24 tháng.** |
| #2 | `VT4K7NYPR8` | `899 985` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #3 | `VTQF8NXA5M` | `522 173` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #4 | `VTQHB2CR2P` | `815 581` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #5 | `VTFRCHE66V` | `069 863` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #6 | `VT4HCNNE34` | `787 905` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #7 | `VTM9FBGB8A` | `023 573` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #8 | `VT8EB96MUD` | `836 556` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #9 | `VT5TNDP3PB` | `033 759` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #10 | `VT4ZHD7WVB` | `300 245` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #11 | `VTKFMCU895` | `567 050` | `BINH_THUONG` | 0 | **★ Thuộc Tờ 2 (TO-MQ2611-02-2), còn tồn ở kho Nhà phân phối Phương Nam.** |
| #12 | `VT8CFTK6ZE` | `381 032` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #13 | `VTRUZJQY8U` | `510 448` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #14 | `VTEDRGS9G2` | `575 171` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #15 | `VTH6BJWM6B` | `457 001` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #16 | `VT64GUB2X4` | `538 181` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #17 | `VTJA5ERBF7` | `474 267` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #18 | `VTEQ2UKUQ6` | `431 327` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #19 | `VTRMRY6VU6` | `034 181` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |
| #20 | `VTSZKQCWW9` | `917 916` | `BINH_THUONG` | 0 | Hàng chuẩn sẵn sàng quét lần đầu |

