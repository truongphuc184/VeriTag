-- =============================================================================
-- VeriTag - SQL Server Database Initialization Script
-- Target: Microsoft SQL Server (VeriTagDb)
-- =============================================================================

SET NOCOUNT ON;
GO

IF DB_ID(N'VeriTagDb') IS NULL
BEGIN
    CREATE DATABASE [VeriTagDb];
END;
GO

USE [VeriTagDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- =============================================================================
-- 1. TAI KHOAN & DOI TAC
-- =============================================================================

IF OBJECT_ID(N'dbo.TAI_KHOAN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TAI_KHOAN (
        id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TAI_KHOAN PRIMARY KEY,
        email           NVARCHAR(255) NOT NULL CONSTRAINT UQ_TAI_KHOAN_EMAIL UNIQUE,
        mat_khau_hash   NVARCHAR(512) NOT NULL,
        ho_ten          NVARCHAR(150) NOT NULL,
        so_dien_thoai   NVARCHAR(20) NULL,
        vai_tro         NVARCHAR(20) NOT NULL
                        CONSTRAINT CK_TAI_KHOAN_VAI_TRO CHECK (vai_tro IN ('KHACH_HANG', 'DOI_TAC', 'ADMIN')),
        dang_hoat_dong  BIT NOT NULL CONSTRAINT DF_TAI_KHOAN_HOAT_DONG DEFAULT (1),
        bat_mfa         BIT NOT NULL CONSTRAINT DF_TAI_KHOAN_BAT_MFA DEFAULT (0),
        mfa_secret      NVARCHAR(256) NULL,
        ngay_tao        DATETIME2 NOT NULL CONSTRAINT DF_TAI_KHOAN_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_cap_nhat   DATETIME2 NOT NULL CONSTRAINT DF_TAI_KHOAN_NGAY_CAP_NHAT DEFAULT (SYSUTCDATETIME())
    );
END;
GO

IF OBJECT_ID(N'dbo.DOI_TAC', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DOI_TAC (
        id                      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DOI_TAC PRIMARY KEY,
        tai_khoan_id            INT NOT NULL CONSTRAINT UQ_DOI_TAC_TAI_KHOAN UNIQUE,
        ten_don_vi              NVARCHAR(200) NOT NULL,
        loai_doi_tac            NVARCHAR(30) NOT NULL
                                CONSTRAINT CK_DOI_TAC_LOAI CHECK (loai_doi_tac IN ('DOANH_NGHIEP_SX', 'NHA_PHAN_PHOI', 'DAI_LY_BAN_LE')),
        ma_so_thue              NVARCHAR(30) NOT NULL CONSTRAINT UQ_DOI_TAC_MST UNIQUE,
        goi_dich_vu             NVARCHAR(30) NOT NULL CONSTRAINT DF_DOI_TAC_GOI DEFAULT ('MINI_QR')
                                CONSTRAINT CK_DOI_TAC_GOI CHECK (goi_dich_vu IN ('MUA_LE', 'MINI_QR', 'BRAND_QR', 'GROWTH_QR', 'DISTRIBUTION_QR')),
        so_luong_ma_du_kien     INT NULL CONSTRAINT CK_DOI_TAC_SL_DU_KIEN CHECK (so_luong_ma_du_kien IS NULL OR so_luong_ma_du_kien > 0),
        han_muc_ma_qr           INT NOT NULL CONSTRAINT DF_DOI_TAC_HAN_MUC DEFAULT (0)
                                CONSTRAINT CK_DOI_TAC_HAN_MUC CHECK (han_muc_ma_qr >= 0),
        so_ma_da_dung           INT NOT NULL CONSTRAINT DF_DOI_TAC_DA_DUNG DEFAULT (0)
                                CONSTRAINT CK_DOI_TAC_DA_DUNG CHECK (so_ma_da_dung >= 0),
        da_duyet                BIT NOT NULL CONSTRAINT DF_DOI_TAC_DA_DUYET DEFAULT (0),
        cho_phep_ban_chinh_hang BIT NOT NULL CONSTRAINT DF_DOI_TAC_BAN_CHINH_HANG DEFAULT (0),
        tinh_thanh              NVARCHAR(100) NOT NULL,
        dia_chi                 NVARCHAR(300) NOT NULL,
        so_dien_thoai_lien_he   NVARCHAR(20) NULL,
        mo_ta_giao_hang         NVARCHAR(500) NULL,
        ho_so_phap_ly           NVARCHAR(500) NULL,
        ngay_tao                DATETIME2 NOT NULL CONSTRAINT DF_DOI_TAC_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_duyet              DATETIME2 NULL,
        CONSTRAINT FK_DOI_TAC_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_DOI_TAC_LOAI_DUYET ON dbo.DOI_TAC (loai_doi_tac, da_duyet, tinh_thanh);
END;
GO

-- Idempotent migration for existing VeriTagDb: allow MUA_LE & add so_luong_ma_du_kien
IF EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_DOI_TAC_GOI' AND parent_object_id = OBJECT_ID(N'dbo.DOI_TAC')
      AND definition NOT LIKE '%MUA_LE%'
)
BEGIN
    ALTER TABLE dbo.DOI_TAC DROP CONSTRAINT CK_DOI_TAC_GOI;
    ALTER TABLE dbo.DOI_TAC ADD CONSTRAINT CK_DOI_TAC_GOI
        CHECK (goi_dich_vu IN ('MUA_LE', 'MINI_QR', 'BRAND_QR', 'GROWTH_QR', 'DISTRIBUTION_QR'));
END;
IF COL_LENGTH(N'dbo.DOI_TAC', N'so_luong_ma_du_kien') IS NULL
BEGIN
    ALTER TABLE dbo.DOI_TAC ADD so_luong_ma_du_kien INT NULL
        CONSTRAINT CK_DOI_TAC_SL_DU_KIEN CHECK (so_luong_ma_du_kien IS NULL OR so_luong_ma_du_kien > 0);
END;
IF COL_LENGTH(N'dbo.DOI_TAC', N'han_muc_ma_qr') IS NULL
BEGIN
    ALTER TABLE dbo.DOI_TAC ADD han_muc_ma_qr INT NOT NULL
        CONSTRAINT DF_DOI_TAC_HAN_MUC DEFAULT (0)
        CONSTRAINT CK_DOI_TAC_HAN_MUC CHECK (han_muc_ma_qr >= 0);
END;
IF COL_LENGTH(N'dbo.DOI_TAC', N'so_ma_da_dung') IS NULL
BEGIN
    ALTER TABLE dbo.DOI_TAC ADD so_ma_da_dung INT NOT NULL
        CONSTRAINT DF_DOI_TAC_DA_DUNG DEFAULT (0)
        CONSTRAINT CK_DOI_TAC_DA_DUNG CHECK (so_ma_da_dung >= 0);
END;
GO

-- =============================================================================
-- 2. SAN PHAM, LO SAN PHAM, DONG GOI DA CAP & TEM XAC THUC
-- =============================================================================

IF OBJECT_ID(N'dbo.SAN_PHAM', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAN_PHAM (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAN_PHAM PRIMARY KEY,
        doanh_nghiep_id     INT NOT NULL,
        ma_vach_ean13       NVARCHAR(20) NOT NULL CONSTRAINT UQ_SAN_PHAM_EAN13 UNIQUE,
        ten_san_pham        NVARCHAR(200) NOT NULL,
        thuong_hieu         NVARCHAR(120) NOT NULL,
        xuat_xu             NVARCHAR(120) NOT NULL,
        don_vi_tinh         NVARCHAR(50) NOT NULL,
        gia_tham_khao       DECIMAL(18,2) NOT NULL CONSTRAINT CK_SAN_PHAM_GIA CHECK (gia_tham_khao >= 0),
        so_thang_bao_hanh   INT NOT NULL CONSTRAINT DF_SAN_PHAM_BAO_HANH DEFAULT (0)
                            CONSTRAINT CK_SAN_PHAM_BAO_HANH CHECK (so_thang_bao_hanh >= 0),
        diem_thuong         INT NOT NULL CONSTRAINT DF_SAN_PHAM_DIEM DEFAULT (0)
                            CONSTRAINT CK_SAN_PHAM_DIEM CHECK (diem_thuong >= 0),
        anh_url             NVARCHAR(500) NULL,
        mo_ta               NVARCHAR(2000) NULL,
        chung_nhan_url      NVARCHAR(500) NULL,
        danh_muc            NVARCHAR(100) NULL,
        quy_cach            NVARCHAR(200) NULL,
        thanh_phan          NVARCHAR(MAX) NULL,
        huong_dan_su_dung   NVARCHAR(MAX) NULL,
        bao_quan            NVARCHAR(500) NULL,
        tieu_chuan_ap_dung  NVARCHAR(300) NULL,
        so_cong_bo          NVARCHAR(120) NULL,
        nhan_biet_that_gia  NVARCHAR(MAX) NULL,
        dang_hoat_dong      BIT NOT NULL CONSTRAINT DF_SAN_PHAM_HOAT_DONG DEFAULT (1),
        ngay_tao            DATETIME2 NOT NULL CONSTRAINT DF_SAN_PHAM_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_SAN_PHAM_DOANH_NGHIEP FOREIGN KEY (doanh_nghiep_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_SAN_PHAM_DOANH_NGHIEP ON dbo.SAN_PHAM (doanh_nghiep_id);
END;
GO

-- Idempotent migration for existing VeriTagDb databases
IF COL_LENGTH(N'dbo.SAN_PHAM', N'danh_muc') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD danh_muc NVARCHAR(100) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'quy_cach') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD quy_cach NVARCHAR(200) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'thanh_phan') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD thanh_phan NVARCHAR(MAX) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'huong_dan_su_dung') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD huong_dan_su_dung NVARCHAR(MAX) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'bao_quan') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD bao_quan NVARCHAR(500) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'tieu_chuan_ap_dung') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD tieu_chuan_ap_dung NVARCHAR(300) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'so_cong_bo') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD so_cong_bo NVARCHAR(120) NULL;
IF COL_LENGTH(N'dbo.SAN_PHAM', N'nhan_biet_that_gia') IS NULL
    ALTER TABLE dbo.SAN_PHAM ADD nhan_biet_that_gia NVARCHAR(MAX) NULL;
GO

IF OBJECT_ID(N'dbo.LO_SAN_PHAM', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LO_SAN_PHAM (
        id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LO_SAN_PHAM PRIMARY KEY,
        san_pham_id     INT NOT NULL,
        doanh_nghiep_id INT NOT NULL,
        so_lo           NVARCHAR(60) NOT NULL CONSTRAINT UQ_LO_SAN_PHAM_SO_LO UNIQUE,
        ngay_san_xuat   DATE NOT NULL,
        han_su_dung     DATE NOT NULL,
        so_luong_tem    INT NOT NULL CONSTRAINT DF_LO_SAN_PHAM_SL DEFAULT (0)
                        CONSTRAINT CK_LO_SAN_PHAM_SL CHECK (so_luong_tem >= 0),
        trang_thai      NVARCHAR(30) NOT NULL CONSTRAINT DF_LO_SAN_PHAM_TRANG_THAI DEFAULT ('CHO_THAM_DINH')
                        CONSTRAINT CK_LO_SAN_PHAM_TRANG_THAI CHECK (trang_thai IN ('CHO_THAM_DINH', 'DA_DUYET', 'DA_KICH_HOAT', 'THU_HOI', 'TU_CHOI')),
        ghi_chu         NVARCHAR(500) NULL,
        ngay_tao        DATETIME2 NOT NULL CONSTRAINT DF_LO_SAN_PHAM_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_duyet      DATETIME2 NULL,
        CONSTRAINT CK_LO_SAN_PHAM_HSD CHECK (han_su_dung >= ngay_san_xuat),
        CONSTRAINT FK_LO_SAN_PHAM_SAN_PHAM FOREIGN KEY (san_pham_id) REFERENCES dbo.SAN_PHAM(id),
        CONSTRAINT FK_LO_SAN_PHAM_DOANH_NGHIEP FOREIGN KEY (doanh_nghiep_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_LO_SAN_PHAM_SP_TT ON dbo.LO_SAN_PHAM (san_pham_id, trang_thai);
END;
GO

IF OBJECT_ID(N'dbo.DON_VI_DONG_GOI', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DON_VI_DONG_GOI (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DON_VI_DONG_GOI PRIMARY KEY,
        lo_id               INT NOT NULL,
        ma_dong_goi         NVARCHAR(60) NOT NULL CONSTRAINT UQ_DON_VI_DONG_GOI_MA UNIQUE,
        loai_dong_goi       NVARCHAR(10) NOT NULL
                            CONSTRAINT CK_DON_VI_DONG_GOI_LOAI CHECK (loai_dong_goi IN ('THUNG', 'TO')),
        cha_id              INT NULL,
        don_vi_hien_tai_id  INT NULL,
        so_luong_tem        INT NOT NULL CONSTRAINT DF_DON_VI_DONG_GOI_SL DEFAULT (0)
                            CONSTRAINT CK_DON_VI_DONG_GOI_SL CHECK (so_luong_tem >= 0),
        ghi_chu             NVARCHAR(300) NULL,
        ngay_tao            DATETIME2 NOT NULL CONSTRAINT DF_DON_VI_DONG_GOI_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_DON_VI_DONG_GOI_LO FOREIGN KEY (lo_id) REFERENCES dbo.LO_SAN_PHAM(id),
        CONSTRAINT FK_DON_VI_DONG_GOI_CHA FOREIGN KEY (cha_id) REFERENCES dbo.DON_VI_DONG_GOI(id),
        CONSTRAINT FK_DON_VI_DONG_GOI_DON_VI FOREIGN KEY (don_vi_hien_tai_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_DON_VI_DONG_GOI_LO_CHA ON dbo.DON_VI_DONG_GOI (lo_id, cha_id);
END;
GO

IF OBJECT_ID(N'dbo.TEM_XAC_THUC', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TEM_XAC_THUC (
        id                      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TEM_XAC_THUC PRIMARY KEY,
        ma_tem                  NVARCHAR(20) NOT NULL CONSTRAINT UQ_TEM_XAC_THUC_MA_TEM UNIQUE,
        lo_id                   INT NOT NULL,
        dong_goi_id             INT NULL,
        so_seri_trong_lo        INT NOT NULL CONSTRAINT CK_TEM_SO_SERI CHECK (so_seri_trong_lo > 0),
        cap_do_tem              NVARCHAR(60) NOT NULL CONSTRAINT DF_TEM_CAP_DO DEFAULT (N'Nâng cao (QR + Cào)'),
        pin_salt                NVARCHAR(128) NOT NULL,
        pin_hash                NVARCHAR(256) NOT NULL,
        trang_thai              NVARCHAR(30) NOT NULL CONSTRAINT DF_TEM_TRANG_THAI DEFAULT ('CHUA_KICH_HOAT')
                                CONSTRAINT CK_TEM_TRANG_THAI CHECK (trang_thai IN ('CHUA_KICH_HOAT', 'BINH_THUONG', 'DA_BAN', 'BI_KHOA', 'THU_HOI')),
        so_luot_quet            INT NOT NULL CONSTRAINT DF_TEM_LUOT_QUET DEFAULT (0)
                                CONSTRAINT CK_TEM_LUOT_QUET CHECK (so_luot_quet >= 0),
        lan_quet_dau_luc        DATETIME2 NULL,
        so_lan_xac_thuc_pin     INT NOT NULL CONSTRAINT DF_TEM_LAN_PIN DEFAULT (0)
                                CONSTRAINT CK_TEM_LAN_PIN CHECK (so_lan_xac_thuc_pin >= 0),
        lan_xac_thuc_pin_dau_luc DATETIME2 NULL,
        don_vi_hien_tai_id      INT NULL,
        ghi_chu_demo            NVARCHAR(500) NULL,
        ngay_tao                DATETIME2 NOT NULL CONSTRAINT DF_TEM_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_TEM_MA_PREFIX CHECK (ma_tem LIKE 'VT%'),
        CONSTRAINT UQ_TEM_LO_SERI UNIQUE (lo_id, so_seri_trong_lo),
        CONSTRAINT FK_TEM_LO FOREIGN KEY (lo_id) REFERENCES dbo.LO_SAN_PHAM(id),
        CONSTRAINT FK_TEM_DONG_GOI FOREIGN KEY (dong_goi_id) REFERENCES dbo.DON_VI_DONG_GOI(id),
        CONSTRAINT FK_TEM_DON_VI FOREIGN KEY (don_vi_hien_tai_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_TEM_LO_TRANG_THAI ON dbo.TEM_XAC_THUC (lo_id, trang_thai);
    CREATE INDEX IX_TEM_DONG_GOI ON dbo.TEM_XAC_THUC (dong_goi_id);
END;
GO

-- =============================================================================
-- 3. HANH TRINH, GIAO NHAN, QUET TEM & CHONG DO MA PIN
-- =============================================================================

IF OBJECT_ID(N'dbo.PHIEU_GIAO_NHAN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PHIEU_GIAO_NHAN (
        id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PHIEU_GIAO_NHAN PRIMARY KEY,
        ma_phieu        NVARCHAR(40) NOT NULL CONSTRAINT UQ_PHIEU_GIAO_NHAN_MA UNIQUE,
        ben_giao_id     INT NOT NULL,
        ben_nhan_id     INT NOT NULL,
        trang_thai      NVARCHAR(30) NOT NULL CONSTRAINT DF_PHIEU_GN_TRANG_THAI DEFAULT ('CHO_XAC_NHAN')
                        CONSTRAINT CK_PHIEU_GN_TRANG_THAI CHECK (trang_thai IN ('CHO_XAC_NHAN', 'DA_NHAN', 'SAI_LECH', 'TRA_LAI')),
        ghi_chu         NVARCHAR(500) NULL,
        ngay_tao        DATETIME2 NOT NULL CONSTRAINT DF_PHIEU_GN_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_xac_nhan   DATETIME2 NULL,
        CONSTRAINT CK_PHIEU_GN_KHAC_BEN CHECK (ben_giao_id <> ben_nhan_id),
        CONSTRAINT FK_PHIEU_GN_BEN_GIAO FOREIGN KEY (ben_giao_id) REFERENCES dbo.DOI_TAC(id),
        CONSTRAINT FK_PHIEU_GN_BEN_NHAN FOREIGN KEY (ben_nhan_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_PHIEU_GN_GIAO_NHAN ON dbo.PHIEU_GIAO_NHAN (ben_giao_id, ben_nhan_id, trang_thai);
END;
GO

IF OBJECT_ID(N'dbo.CHI_TIET_GIAO_NHAN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CHI_TIET_GIAO_NHAN (
        id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CHI_TIET_GIAO_NHAN PRIMARY KEY,
        phieu_id        INT NOT NULL,
        dong_goi_id     INT NULL,
        tem_id          INT NULL,
        trang_thai      NVARCHAR(30) NOT NULL CONSTRAINT DF_CT_GN_TRANG_THAI DEFAULT ('CHO_XAC_NHAN')
                        CONSTRAINT CK_CT_GN_TRANG_THAI CHECK (trang_thai IN ('CHO_XAC_NHAN', 'DA_NHAN', 'SAI_LECH', 'TRA_LAI')),
        ghi_chu         NVARCHAR(500) NULL,
        CONSTRAINT CK_CT_GN_TARGET CHECK (dong_goi_id IS NOT NULL OR tem_id IS NOT NULL),
        CONSTRAINT FK_CT_GN_PHIEU FOREIGN KEY (phieu_id) REFERENCES dbo.PHIEU_GIAO_NHAN(id),
        CONSTRAINT FK_CT_GN_DONG_GOI FOREIGN KEY (dong_goi_id) REFERENCES dbo.DON_VI_DONG_GOI(id),
        CONSTRAINT FK_CT_GN_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id)
    );

    CREATE INDEX IX_CT_GN_PHIEU ON dbo.CHI_TIET_GIAO_NHAN (phieu_id);
END;
GO

IF OBJECT_ID(N'dbo.NHAT_KY_HANH_TRINH', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NHAT_KY_HANH_TRINH (
        id                  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NHAT_KY_HANH_TRINH PRIMARY KEY,
        tem_id              INT NULL,
        dong_goi_id         INT NULL,
        phieu_giao_nhan_id  INT NULL,
        don_vi_thuc_hien_id INT NULL,
        hanh_dong           NVARCHAR(100) NOT NULL,
        nhan_xac_thuc       NVARCHAR(40) NOT NULL
                            CONSTRAINT CK_NKHT_NHAN_XAC_THUC CHECK (nhan_xac_thuc IN ('DOANH_NGHIEP_TU_KHAI', 'DOI_TAC_CHUOI_XAC_NHAN', 'HE_THONG_XAC_NHAN')),
        dia_diem            NVARCHAR(200) NULL,
        mo_ta               NVARCHAR(500) NULL,
        thoi_gian           DATETIME2 NOT NULL CONSTRAINT DF_NKHT_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_NKHT_TARGET CHECK (tem_id IS NOT NULL OR dong_goi_id IS NOT NULL),
        CONSTRAINT FK_NKHT_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_NKHT_DONG_GOI FOREIGN KEY (dong_goi_id) REFERENCES dbo.DON_VI_DONG_GOI(id),
        CONSTRAINT FK_NKHT_PHIEU FOREIGN KEY (phieu_giao_nhan_id) REFERENCES dbo.PHIEU_GIAO_NHAN(id),
        CONSTRAINT FK_NKHT_DON_VI FOREIGN KEY (don_vi_thuc_hien_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_NKHT_TEM_TIME ON dbo.NHAT_KY_HANH_TRINH (tem_id, thoi_gian);
    CREATE INDEX IX_NKHT_DONG_GOI_TIME ON dbo.NHAT_KY_HANH_TRINH (dong_goi_id, thoi_gian);
END;
GO

IF OBJECT_ID(N'dbo.LICH_SU_QUET', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LICH_SU_QUET (
        id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LICH_SU_QUET PRIMARY KEY,
        tem_id          INT NOT NULL,
        khach_hang_id   INT NULL,
        ip_hash         NVARCHAR(128) NOT NULL,
        device_hash     NVARCHAR(128) NOT NULL,
        vi_do_lam_tron  DECIMAL(9,2) NULL,
        kinh_do_lam_tron DECIMAL(9,2) NULL,
        khu_vuc         NVARCHAR(150) NULL,
        user_agent      NVARCHAR(500) NULL,
        ket_qua_quet    NVARCHAR(40) NOT NULL CONSTRAINT DF_LSQ_KET_QUA DEFAULT ('HOP_LE'),
        thoi_gian       DATETIME2 NOT NULL CONSTRAINT DF_LSQ_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_LSQ_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_LSQ_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_LSQ_TEM_TIME ON dbo.LICH_SU_QUET (tem_id, thoi_gian DESC);
    CREATE INDEX IX_LSQ_KHACH_TIME ON dbo.LICH_SU_QUET (khach_hang_id, thoi_gian DESC);
END;
GO

IF OBJECT_ID(N'dbo.KHOA_DO_MA_PIN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KHOA_DO_MA_PIN (
        id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KHOA_DO_MA_PIN PRIMARY KEY,
        tem_id          INT NOT NULL,
        ma_tem          NVARCHAR(20) NOT NULL,
        ip_hash         NVARCHAR(128) NOT NULL,
        so_lan_sai      INT NOT NULL CONSTRAINT DF_KHOA_PIN_SO_LAN DEFAULT (0)
                        CONSTRAINT CK_KHOA_PIN_SO_LAN CHECK (so_lan_sai >= 0),
        lan_sai_dau_luc DATETIME2 NOT NULL CONSTRAINT DF_KHOA_PIN_DAU DEFAULT (SYSUTCDATETIME()),
        lan_sai_cuoi_luc DATETIME2 NOT NULL CONSTRAINT DF_KHOA_PIN_CUOI DEFAULT (SYSUTCDATETIME()),
        bi_khoa_den     DATETIME2 NULL,
        CONSTRAINT UQ_KHOA_PIN_TEM_IP UNIQUE (tem_id, ip_hash),
        CONSTRAINT FK_KHOA_PIN_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id)
    );
END;
GO

-- =============================================================================
-- 4. BAO HANH DIEN TU 3 BUOC, DON CHUYEN TIEP & KHIEU NAI
-- =============================================================================

IF OBJECT_ID(N'dbo.BAO_HANH_DIEN_TU', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BAO_HANH_DIEN_TU (
        id                      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BAO_HANH_DIEN_TU PRIMARY KEY,
        tem_id                  INT NOT NULL CONSTRAINT UQ_BAO_HANH_TEM UNIQUE,
        khach_hang_id           INT NULL,
        ho_ten_khach            NVARCHAR(150) NULL,
        so_dien_thoai_ma_hoa    NVARCHAR(512) NULL,
        sdt_che                 NVARCHAR(20) NULL,
        kich_hoat_tai_cua_hang  BIT NOT NULL CONSTRAINT DF_BH_TAI_CUA_HANG DEFAULT (0),
        dai_ly_kich_hoat_id     INT NULL,
        ngay_kich_hoat          DATETIME2 NOT NULL CONSTRAINT DF_BH_NGAY_KH DEFAULT (SYSUTCDATETIME()),
        ngay_het_han            DATETIME2 NOT NULL,
        CONSTRAINT CK_BH_HAN CHECK (ngay_het_han >= ngay_kich_hoat),
        CONSTRAINT FK_BH_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_BH_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.TAI_KHOAN(id),
        CONSTRAINT FK_BH_DAI_LY FOREIGN KEY (dai_ly_kich_hoat_id) REFERENCES dbo.DOI_TAC(id)
    );
END;
GO

IF OBJECT_ID(N'dbo.YEU_CAU_BAO_HANH', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YEU_CAU_BAO_HANH (
        id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_YEU_CAU_BAO_HANH PRIMARY KEY,
        ma_yeu_cau      NVARCHAR(20) NOT NULL CONSTRAINT UQ_YCBH_MA UNIQUE,
        bao_hanh_id     INT NOT NULL,
        tai_khoan_id    INT NULL,
        mo_ta_loi       NVARCHAR(1000) NOT NULL,
        diem_bao_hanh   NVARCHAR(250) NOT NULL,
        trang_thai      NVARCHAR(20) NOT NULL CONSTRAINT DF_YCBH_TRANG_THAI DEFAULT ('YEU_CAU')
                        CONSTRAINT CK_YCBH_TRANG_THAI CHECK (trang_thai IN ('YEU_CAU', 'DANG_XU_LY', 'HOAN_THANH', 'TU_CHOI')),
        ghi_chu_xu_ly   NVARCHAR(1000) NULL,
        ngay_tao        DATETIME2 NOT NULL CONSTRAINT DF_YCBH_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_cap_nhat   DATETIME2 NOT NULL CONSTRAINT DF_YCBH_NGAY_CAP_NHAT DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_YCBH_MA_PREFIX CHECK (ma_yeu_cau LIKE 'BH-%'),
        CONSTRAINT FK_YCBH_BAO_HANH FOREIGN KEY (bao_hanh_id) REFERENCES dbo.BAO_HANH_DIEN_TU(id),
        CONSTRAINT FK_YCBH_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_YCBH_BAO_HANH_TT ON dbo.YEU_CAU_BAO_HANH (bao_hanh_id, trang_thai);
END;
GO

IF OBJECT_ID(N'dbo.DON_DAT_MUA_CHUYEN_TIEP', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DON_DAT_MUA_CHUYEN_TIEP (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DON_DAT_MUA_CHUYEN_TIEP PRIMARY KEY,
        ma_don              NVARCHAR(30) NOT NULL CONSTRAINT UQ_DDMCT_MA_DON UNIQUE,
        san_pham_id         INT NOT NULL,
        dai_ly_id           INT NOT NULL,
        khach_hang_id       INT NULL,
        ho_ten_nguoi_nhan   NVARCHAR(150) NOT NULL,
        sdt_4_so_cuoi       CHAR(4) NOT NULL,
        sdt_che             NVARCHAR(20) NOT NULL,
        dia_chi_giao        NVARCHAR(300) NOT NULL,
        so_luong            INT NOT NULL CONSTRAINT DF_DDMCT_SL DEFAULT (1)
                            CONSTRAINT CK_DDMCT_SL CHECK (so_luong > 0),
        ghi_chu             NVARCHAR(500) NULL,
        trang_thai          NVARCHAR(30) NOT NULL CONSTRAINT DF_DDMCT_TRANG_THAI DEFAULT ('MOI_CHUYEN')
                            CONSTRAINT CK_DDMCT_TRANG_THAI CHECK (trang_thai IN ('MOI_CHUYEN', 'DAI_LY_DA_LIEN_HE', 'HOAN_TAT', 'DA_HUY')),
        ngay_tao            DATETIME2 NOT NULL CONSTRAINT DF_DDMCT_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_DDMCT_SAN_PHAM FOREIGN KEY (san_pham_id) REFERENCES dbo.SAN_PHAM(id),
        CONSTRAINT FK_DDMCT_DAI_LY FOREIGN KEY (dai_ly_id) REFERENCES dbo.DOI_TAC(id),
        CONSTRAINT FK_DDMCT_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_DDMCT_DAI_LY_TT ON dbo.DON_DAT_MUA_CHUYEN_TIEP (dai_ly_id, trang_thai);
END;
GO

IF OBJECT_ID(N'dbo.PHAN_ANH_KHIEU_NAI', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PHAN_ANH_KHIEU_NAI (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PHAN_ANH_KHIEU_NAI PRIMARY KEY,
        ma_ticket           NVARCHAR(20) NOT NULL CONSTRAINT UQ_PAKN_MA_TICKET UNIQUE,
        tem_id              INT NULL,
        tai_khoan_id        INT NULL,
        loai_phan_anh       NVARCHAR(50) NOT NULL
                            CONSTRAINT CK_PAKN_LOAI CHECK (loai_phan_anh IN ('NGHI_HANG_GIA', 'TEM_HONG_MO', 'SAI_THONG_TIN', 'BAO_HANH', 'KHAC')),
        tieu_de             NVARCHAR(200) NOT NULL,
        noi_dung            NVARCHAR(2000) NOT NULL,
        anh_minh_chung_url  NVARCHAR(500) NULL,
        sdt_lien_he_che     NVARCHAR(20) NULL,
        trang_thai          NVARCHAR(30) NOT NULL CONSTRAINT DF_PAKN_TRANG_THAI DEFAULT ('MOI_TIEP_NHAN')
                            CONSTRAINT CK_PAKN_TRANG_THAI CHECK (trang_thai IN ('MOI_TIEP_NHAN', 'DANG_XAC_MINH', 'DA_XU_LY', 'TU_CHOI')),
        ket_luan            NVARCHAR(1000) NULL,
        nguoi_xu_ly_id      INT NULL,
        ngay_tao            DATETIME2 NOT NULL CONSTRAINT DF_PAKN_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        ngay_cap_nhat       DATETIME2 NOT NULL CONSTRAINT DF_PAKN_NGAY_CAP_NHAT DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_PAKN_MA_PREFIX CHECK (ma_ticket LIKE 'TK-%'),
        CONSTRAINT FK_PAKN_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_PAKN_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id),
        CONSTRAINT FK_PAKN_NGUOI_XU_LY FOREIGN KEY (nguoi_xu_ly_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_PAKN_TRANG_THAI ON dbo.PHAN_ANH_KHIEU_NAI (trang_thai, ngay_tao DESC);
END;
GO

-- =============================================================================
-- 5. TICH DIEM & E-VOUCHER QR DUNG 1 LAN
-- =============================================================================

IF OBJECT_ID(N'dbo.VI_DIEM_KHACH_HANG', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VI_DIEM_KHACH_HANG (
        tai_khoan_id        INT NOT NULL CONSTRAINT PK_VI_DIEM_KHACH_HANG PRIMARY KEY,
        diem_hien_co        INT NOT NULL CONSTRAINT DF_VI_DIEM_HIEN_CO DEFAULT (0)
                            CONSTRAINT CK_VI_DIEM_HIEN_CO CHECK (diem_hien_co >= 0),
        tong_diem_da_nhan   INT NOT NULL CONSTRAINT DF_VI_DIEM_TONG DEFAULT (0)
                            CONSTRAINT CK_VI_DIEM_TONG CHECK (tong_diem_da_nhan >= 0),
        ngay_cap_nhat       DATETIME2 NOT NULL CONSTRAINT DF_VI_DIEM_CAP_NHAT DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_VI_DIEM_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id)
    );
END;
GO

IF OBJECT_ID(N'dbo.LICH_SU_TICH_DIEM', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LICH_SU_TICH_DIEM (
        id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LICH_SU_TICH_DIEM PRIMARY KEY,
        tai_khoan_id    INT NOT NULL,
        tem_id          INT NULL,
        loai_giao_dich  NVARCHAR(30) NOT NULL
                        CONSTRAINT CK_LSTD_LOAI CHECK (loai_giao_dich IN ('CONG_QUET_TEM', 'DOI_QUA', 'DIEU_CHINH', 'HOAN_DIEM')),
        so_diem         INT NOT NULL,
        mo_ta           NVARCHAR(300) NOT NULL,
        thoi_gian       DATETIME2 NOT NULL CONSTRAINT DF_LSTD_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_LSTD_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id),
        CONSTRAINT FK_LSTD_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id)
    );

    CREATE INDEX IX_LSTD_TAI_KHOAN_TIME ON dbo.LICH_SU_TICH_DIEM (tai_khoan_id, thoi_gian DESC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_LICH_SU_TICH_DIEM_TEM_CONG'
      AND object_id = OBJECT_ID(N'dbo.LICH_SU_TICH_DIEM')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_LICH_SU_TICH_DIEM_TEM_CONG
        ON dbo.LICH_SU_TICH_DIEM (tem_id)
        WHERE tem_id IS NOT NULL AND loai_giao_dich = 'CONG_QUET_TEM';
END;
GO

IF OBJECT_ID(N'dbo.QUA_TANG_VOUCHER', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.QUA_TANG_VOUCHER (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QUA_TANG_VOUCHER PRIMARY KEY,
        ten_qua             NVARCHAR(200) NOT NULL,
        loai_qua            NVARCHAR(20) NOT NULL
                            CONSTRAINT CK_QUA_TANG_LOAI CHECK (loai_qua IN ('VOUCHER', 'THE_CAO', 'SAN_PHAM')),
        diem_can_doi        INT NOT NULL CONSTRAINT CK_QUA_TANG_DIEM CHECK (diem_can_doi > 0),
        ton_kho             INT NOT NULL CONSTRAINT DF_QUA_TANG_TON DEFAULT (0)
                            CONSTRAINT CK_QUA_TANG_TON CHECK (ton_kho >= 0),
        gia_tri_hien_thi    NVARCHAR(100) NOT NULL,
        han_su_dung_ngay    INT NOT NULL CONSTRAINT DF_QUA_TANG_HSD DEFAULT (30)
                            CONSTRAINT CK_QUA_TANG_HSD CHECK (han_su_dung_ngay > 0),
        mo_ta               NVARCHAR(500) NULL,
        dang_hoat_dong      BIT NOT NULL CONSTRAINT DF_QUA_TANG_HOAT_DONG DEFAULT (1),
        ngay_tao            DATETIME2 NOT NULL CONSTRAINT DF_QUA_TANG_NGAY_TAO DEFAULT (SYSUTCDATETIME())
    );
END;
GO

IF OBJECT_ID(N'dbo.EVOUCHER_KHACH_HANG', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EVOUCHER_KHACH_HANG (
        id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EVOUCHER_KHACH_HANG PRIMARY KEY,
        ma_voucher          NVARCHAR(20) NOT NULL CONSTRAINT UQ_EVOUCHER_MA UNIQUE,
        tai_khoan_id        INT NOT NULL,
        qua_tang_id         INT NOT NULL,
        trang_thai          NVARCHAR(20) NOT NULL CONSTRAINT DF_EVOUCHER_TRANG_THAI DEFAULT ('CHUA_DUNG')
                            CONSTRAINT CK_EVOUCHER_TRANG_THAI CHECK (trang_thai IN ('CHUA_DUNG', 'DA_DUNG', 'HET_HAN')),
        dai_ly_xac_nhan_id  INT NULL,
        ngay_phat_hanh      DATETIME2 NOT NULL CONSTRAINT DF_EVOUCHER_PHAT_HANH DEFAULT (SYSUTCDATETIME()),
        ngay_het_han        DATETIME2 NOT NULL,
        thoi_gian_su_dung   DATETIME2 NULL,
        CONSTRAINT CK_EVOUCHER_MA_PREFIX CHECK (ma_voucher LIKE 'VTV%'),
        CONSTRAINT FK_EVOUCHER_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id),
        CONSTRAINT FK_EVOUCHER_QUA_TANG FOREIGN KEY (qua_tang_id) REFERENCES dbo.QUA_TANG_VOUCHER(id),
        CONSTRAINT FK_EVOUCHER_DAI_LY FOREIGN KEY (dai_ly_xac_nhan_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_EVOUCHER_KHACH_TT ON dbo.EVOUCHER_KHACH_HANG (tai_khoan_id, trang_thai);
END;
GO

-- =============================================================================
-- 6. CHONG GIAN LAN, KHOA/MO MA & KIEM TOAN (AUDIT LOG)
-- =============================================================================

IF OBJECT_ID(N'dbo.CANH_BAO_GIAN_LAN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CANH_BAO_GIAN_LAN (
        id                  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CANH_BAO_GIAN_LAN PRIMARY KEY,
        tem_id              INT NULL,
        lo_id               INT NULL,
        phieu_giao_nhan_id  INT NULL,
        loai_canh_bao       NVARCHAR(30) NOT NULL
                            CONSTRAINT CK_CBGL_LOAI CHECK (loai_canh_bao IN ('NHAN_BAN_TEM', 'DO_MA_PIN', 'SAI_LECH_GIAO_NHAN', 'TRAN_VUNG')),
        muc_do              NVARCHAR(20) NOT NULL CONSTRAINT DF_CBGL_MUC_DO DEFAULT ('TRUNG_BINH')
                            CONSTRAINT CK_CBGL_MUC_DO CHECK (muc_do IN ('THAP', 'TRUNG_BINH', 'CAO', 'NGHIEM_TRONG')),
        mo_ta               NVARCHAR(1000) NOT NULL,
        trang_thai          NVARCHAR(20) NOT NULL CONSTRAINT DF_CBGL_TRANG_THAI DEFAULT ('MOI')
                            CONSTRAINT CK_CBGL_TRANG_THAI CHECK (trang_thai IN ('MOI', 'DANG_KIEM_TRA', 'DA_XU_LY', 'BO_QUA')),
        thoi_gian_phat_hien DATETIME2 NOT NULL CONSTRAINT DF_CBGL_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        ngay_xu_ly          DATETIME2 NULL,
        CONSTRAINT FK_CBGL_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_CBGL_LO FOREIGN KEY (lo_id) REFERENCES dbo.LO_SAN_PHAM(id),
        CONSTRAINT FK_CBGL_PHIEU FOREIGN KEY (phieu_giao_nhan_id) REFERENCES dbo.PHIEU_GIAO_NHAN(id)
    );

    CREATE INDEX IX_CBGL_TRANG_THAI ON dbo.CANH_BAO_GIAN_LAN (trang_thai, loai_canh_bao, thoi_gian_phat_hien DESC);
END;
GO

IF OBJECT_ID(N'dbo.LENH_KHOA_MO_MA', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LENH_KHOA_MO_MA (
        id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LENH_KHOA_MO_MA PRIMARY KEY,
        tem_id      INT NULL,
        lo_id       INT NULL,
        hanh_dong   NVARCHAR(20) NOT NULL
                    CONSTRAINT CK_LKMM_HANH_DONG CHECK (hanh_dong IN ('KHOA_TEM', 'MO_KHOA_TEM', 'THU_HOI_LO')),
        ly_do       NVARCHAR(500) NOT NULL,
        admin_id    INT NOT NULL,
        thoi_gian   DATETIME2 NOT NULL CONSTRAINT DF_LKMM_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_LKMM_TARGET CHECK (tem_id IS NOT NULL OR lo_id IS NOT NULL),
        CONSTRAINT FK_LKMM_TEM FOREIGN KEY (tem_id) REFERENCES dbo.TEM_XAC_THUC(id),
        CONSTRAINT FK_LKMM_LO FOREIGN KEY (lo_id) REFERENCES dbo.LO_SAN_PHAM(id),
        CONSTRAINT FK_LKMM_ADMIN FOREIGN KEY (admin_id) REFERENCES dbo.TAI_KHOAN(id)
    );
END;
GO

IF OBJECT_ID(N'dbo.AUDIT_LOG', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AUDIT_LOG (
        id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AUDIT_LOG PRIMARY KEY,
        tai_khoan_id    INT NULL,
        vai_tro         NVARCHAR(20) NULL,
        hanh_dong       NVARCHAR(100) NOT NULL,
        doi_tuong       NVARCHAR(100) NOT NULL,
        doi_tuong_id    NVARCHAR(60) NULL,
        ip_hash         NVARCHAR(128) NULL,
        chi_tiet        NVARCHAR(2000) NULL,
        thoi_gian       DATETIME2 NOT NULL CONSTRAINT DF_AUDIT_LOG_THOI_GIAN DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_AUDIT_LOG_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id)
    );

    CREATE INDEX IX_AUDIT_LOG_TIME ON dbo.AUDIT_LOG (thoi_gian DESC);
    CREATE INDEX IX_AUDIT_LOG_DOI_TUONG ON dbo.AUDIT_LOG (doi_tuong, doi_tuong_id);
END;
GO

-- =============================================================================
-- 6B. MUA GOI DICH VU & HOA DON DIEN TU GTGT (VAT INVOICE)
-- =============================================================================

IF OBJECT_ID(N'dbo.HOA_DON_DICH_VU', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HOA_DON_DICH_VU (
        id                      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HOA_DON_DICH_VU PRIMARY KEY,
        ma_hoa_don              NVARCHAR(30) NOT NULL CONSTRAINT UQ_HDDV_MA UNIQUE,
        ky_hieu_hoa_don         NVARCHAR(20) NOT NULL CONSTRAINT DF_HDDV_KY_HIEU DEFAULT (N'1C26TVT'),
        so_hoa_don              NVARCHAR(20) NOT NULL,
        tai_khoan_id            INT NULL,
        doi_tac_id              INT NULL,
        goi_dich_vu             NVARCHAR(30) NOT NULL
                                CONSTRAINT CK_HDDV_GOI CHECK (goi_dich_vu IN ('MUA_LE', 'MINI_QR', 'BRAND_QR', 'GROWTH_QR', 'DISTRIBUTION_QR')),
        ten_goi_hien_thi        NVARCHAR(150) NOT NULL,
        so_luong_ma             INT NOT NULL CONSTRAINT CK_HDDV_SL CHECK (so_luong_ma > 0),
        kem_in_tem              BIT NOT NULL CONSTRAINT DF_HDDV_IN_TEM DEFAULT (0),
        don_gia_ma              DECIMAL(18,2) NOT NULL CONSTRAINT CK_HDDV_DON_GIA CHECK (don_gia_ma >= 0),
        tam_tinh                DECIMAL(18,2) NOT NULL CONSTRAINT CK_HDDV_TAM_TINH CHECK (tam_tinh >= 0),
        thue_suat_vat           INT NOT NULL CONSTRAINT DF_HDDV_VAT_RATE DEFAULT (10),
        tien_thue_vat           DECIMAL(18,2) NOT NULL CONSTRAINT CK_HDDV_VAT CHECK (tien_thue_vat >= 0),
        tong_thanh_toan         DECIMAL(18,2) NOT NULL CONSTRAINT CK_HDDV_TONG CHECK (tong_thanh_toan >= 0),
        ten_don_vi_mua          NVARCHAR(200) NOT NULL,
        ma_so_thue_mua          NVARCHAR(30) NULL,
        dia_chi_mua             NVARCHAR(300) NOT NULL,
        email_nhan_hoa_don      NVARCHAR(150) NOT NULL,
        sdt_lien_he             NVARCHAR(20) NULL,
        phuong_thuc_thanh_toan  NVARCHAR(30) NOT NULL CONSTRAINT DF_HDDV_PTTT DEFAULT ('CHUYEN_KHOAN')
                                CONSTRAINT CK_HDDV_PTTT CHECK (phuong_thuc_thanh_toan IN ('CHUYEN_KHOAN', 'THE_NOI_DIA', 'VI_DIEN_TU')),
        trang_thai_thanh_toan   NVARCHAR(30) NOT NULL CONSTRAINT DF_HDDV_TT DEFAULT ('CHO_THANH_TOAN')
                                CONSTRAINT CK_HDDV_TT CHECK (trang_thai_thanh_toan IN ('CHO_THANH_TOAN', 'DA_THANH_TOAN', 'DA_HUY')),
        da_xuat_hoa_don         BIT NOT NULL CONSTRAINT DF_HDDV_DA_XUAT DEFAULT (0),
        ngay_thanh_toan         DATETIME2 NULL,
        ngay_xuat_hoa_don       DATETIME2 NULL,
        ghi_chu                 NVARCHAR(500) NULL,
        ngay_tao                DATETIME2 NOT NULL CONSTRAINT DF_HDDV_NGAY_TAO DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_HDDV_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(id),
        CONSTRAINT FK_HDDV_DOI_TAC FOREIGN KEY (doi_tac_id) REFERENCES dbo.DOI_TAC(id)
    );

    CREATE INDEX IX_HDDV_TAI_KHOAN ON dbo.HOA_DON_DICH_VU (tai_khoan_id, ngay_tao DESC);
    CREATE INDEX IX_HDDV_DOI_TAC ON dbo.HOA_DON_DICH_VU (doi_tac_id, ngay_tao DESC);
    CREATE INDEX IX_HDDV_TRANG_THAI ON dbo.HOA_DON_DICH_VU (trang_thai_thanh_toan, ngay_tao DESC);
END;
GO

-- =============================================================================
-- 7. APPEND-ONLY TRIGGERS (CHAN MOI UPDATE VA DELETE - THROW 50001)
-- =============================================================================

CREATE OR ALTER TRIGGER dbo.TR_NHAT_KY_HANH_TRINH_APPEND_ONLY
ON dbo.NHAT_KY_HANH_TRINH
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N'NHAT_KY_HANH_TRINH la bang nhat ky bat bien (append-only). Khong duoc phep UPDATE hoac DELETE.', 1;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_AUDIT_LOG_APPEND_ONLY
ON dbo.AUDIT_LOG
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N'AUDIT_LOG la bang kiem toan bat bien (append-only). Khong duoc phep UPDATE hoac DELETE.', 1;
END;
GO

PRINT N'VeriTagDb schema initialized successfully.';
GO
