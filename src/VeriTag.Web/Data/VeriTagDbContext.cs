using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Entities;

namespace VeriTag.Web.Data;

public class VeriTagDbContext : DbContext
{
    public VeriTagDbContext(DbContextOptions<VeriTagDbContext> options) : base(options)
    {
    }

    public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
    public DbSet<DoiTac> DoiTacs => Set<DoiTac>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<LoSanPham> LoSanPhams => Set<LoSanPham>();
    public DbSet<DonViDongGoi> DonViDongGois => Set<DonViDongGoi>();
    public DbSet<TemXacThuc> TemXacThucs => Set<TemXacThuc>();
    public DbSet<PhieuGiaoNhan> PhieuGiaoNhans => Set<PhieuGiaoNhan>();
    public DbSet<ChiTietGiaoNhan> ChiTietGiaoNhans => Set<ChiTietGiaoNhan>();
    public DbSet<NhatKyHanhTrinh> NhatKyHanhTrinhs => Set<NhatKyHanhTrinh>();
    public DbSet<LichSuQuet> LichSuQuets => Set<LichSuQuet>();
    public DbSet<KhoaDoMaPin> KhoaDoMaPins => Set<KhoaDoMaPin>();
    public DbSet<BaoHanhDienTu> BaoHanhDienTus => Set<BaoHanhDienTu>();
    public DbSet<YeuCauBaoHanh> YeuCauBaoHanhs => Set<YeuCauBaoHanh>();
    public DbSet<DonDatMuaChuyenTiep> DonDatMuaChuyenTieps => Set<DonDatMuaChuyenTiep>();
    public DbSet<PhanAnhKhieuNai> PhanAnhKhieuNais => Set<PhanAnhKhieuNai>();
    public DbSet<ViDiemKhachHang> ViDiemKhachHangs => Set<ViDiemKhachHang>();
    public DbSet<LichSuTichDiem> LichSuTichDiems => Set<LichSuTichDiem>();
    public DbSet<QuaTangVoucher> QuaTangVouchers => Set<QuaTangVoucher>();
    public DbSet<EvoucherKhachHang> EvoucherKhachHangs => Set<EvoucherKhachHang>();
    public DbSet<CanhBaoGianLan> CanhBaoGianLans => Set<CanhBaoGianLan>();
    public DbSet<LenhKhoaMoMa> LenhKhoaMoMas => Set<LenhKhoaMoMa>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<HoaDonDichVu> HoaDonDichVus => Set<HoaDonDichVu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaiKhoan>(e =>
        {
            e.ToTable("TAI_KHOAN");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            e.Property(x => x.MatKhauHash).HasColumnName("mat_khau_hash").HasMaxLength(512).IsRequired();
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(150).IsRequired();
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai").HasMaxLength(20);
            e.Property(x => x.VaiTro).HasColumnName("vai_tro").HasMaxLength(20).IsRequired();
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.BatMfa).HasColumnName("bat_mfa");
            e.Property(x => x.MfaSecret).HasColumnName("mfa_secret").HasMaxLength(256);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<DoiTac>(e =>
        {
            e.ToTable("DOI_TAC");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.TenDonVi).HasColumnName("ten_don_vi").HasMaxLength(200).IsRequired();
            e.Property(x => x.LoaiDoiTac).HasColumnName("loai_doi_tac").HasMaxLength(30).IsRequired();
            e.Property(x => x.MaSoThue).HasColumnName("ma_so_thue").HasMaxLength(30).IsRequired();
            e.Property(x => x.GoiDichVu).HasColumnName("goi_dich_vu").HasMaxLength(30).IsRequired();
            e.Property(x => x.SoLuongMaDuKien).HasColumnName("so_luong_ma_du_kien");
            e.Property(x => x.HanMucMaQr).HasColumnName("han_muc_ma_qr");
            e.Property(x => x.SoMaDaDung).HasColumnName("so_ma_da_dung");
            e.Ignore(x => x.SoMaConLai);
            e.Property(x => x.DaDuyet).HasColumnName("da_duyet");
            e.Property(x => x.ChoPhepBanChinhHang).HasColumnName("cho_phep_ban_chinh_hang");
            e.Property(x => x.TinhThanh).HasColumnName("tinh_thanh").HasMaxLength(100).IsRequired();
            e.Property(x => x.DiaChi).HasColumnName("dia_chi").HasMaxLength(300).IsRequired();
            e.Property(x => x.SoDienThoaiLienHe).HasColumnName("so_dien_thoai_lien_he").HasMaxLength(20);
            e.Property(x => x.MoTaGiaoHang).HasColumnName("mo_ta_giao_hang").HasMaxLength(500);
            e.Property(x => x.HoSoPhapLy).HasColumnName("ho_so_phap_ly").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.HasIndex(x => x.TaiKhoanId).IsUnique();
            e.HasIndex(x => x.MaSoThue).IsUnique();
            e.HasOne(x => x.TaiKhoan).WithOne(x => x.DoiTac).HasForeignKey<DoiTac>(x => x.TaiKhoanId);
        });

        modelBuilder.Entity<SanPham>(e =>
        {
            e.ToTable("SAN_PHAM");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DoanhNghiepId).HasColumnName("doanh_nghiep_id");
            e.Property(x => x.MaVachEan13).HasColumnName("ma_vach_ean13").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenSanPham).HasColumnName("ten_san_pham").HasMaxLength(200).IsRequired();
            e.Property(x => x.ThuongHieu).HasColumnName("thuong_hieu").HasMaxLength(120).IsRequired();
            e.Property(x => x.XuatXu).HasColumnName("xuat_xu").HasMaxLength(120).IsRequired();
            e.Property(x => x.DonViTinh).HasColumnName("don_vi_tinh").HasMaxLength(50).IsRequired();
            e.Property(x => x.GiaThamKhao).HasColumnName("gia_tham_khao").HasPrecision(18, 2);
            e.Property(x => x.SoThangBaoHanh).HasColumnName("so_thang_bao_hanh");
            e.Property(x => x.DiemThuong).HasColumnName("diem_thuong");
            e.Property(x => x.AnhUrl).HasColumnName("anh_url").HasMaxLength(500);
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(2000);
            e.Property(x => x.ChungNhanUrl).HasColumnName("chung_nhan_url").HasMaxLength(500);
            e.Property(x => x.DanhMuc).HasColumnName("danh_muc").HasMaxLength(100);
            e.Property(x => x.QuyCach).HasColumnName("quy_cach").HasMaxLength(200);
            e.Property(x => x.ThanhPhan).HasColumnName("thanh_phan");
            e.Property(x => x.HuongDanSuDung).HasColumnName("huong_dan_su_dung");
            e.Property(x => x.BaoQuan).HasColumnName("bao_quan").HasMaxLength(500);
            e.Property(x => x.TieuChuanApDung).HasColumnName("tieu_chuan_ap_dung").HasMaxLength(300);
            e.Property(x => x.SoCongBo).HasColumnName("so_cong_bo").HasMaxLength(120);
            e.Property(x => x.NhanBietThatGia).HasColumnName("nhan_biet_that_gia");
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.HasIndex(x => x.MaVachEan13).IsUnique();
            e.HasOne(x => x.DoanhNghiep).WithMany(x => x.SanPhams).HasForeignKey(x => x.DoanhNghiepId);
        });

        modelBuilder.Entity<LoSanPham>(e =>
        {
            e.ToTable("LO_SAN_PHAM");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SanPhamId).HasColumnName("san_pham_id");
            e.Property(x => x.DoanhNghiepId).HasColumnName("doanh_nghiep_id");
            e.Property(x => x.SoLo).HasColumnName("so_lo").HasMaxLength(60).IsRequired();
            e.Property(x => x.NgaySanXuat).HasColumnName("ngay_san_xuat");
            e.Property(x => x.HanSuDung).HasColumnName("han_su_dung");
            e.Property(x => x.SoLuongTem).HasColumnName("so_luong_tem");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayDuyet).HasColumnName("ngay_duyet");
            e.HasIndex(x => x.SoLo).IsUnique();
            e.HasOne(x => x.SanPham).WithMany(x => x.LoSanPhams).HasForeignKey(x => x.SanPhamId);
            e.HasOne(x => x.DoanhNghiep).WithMany().HasForeignKey(x => x.DoanhNghiepId);
        });

        modelBuilder.Entity<DonViDongGoi>(e =>
        {
            e.ToTable("DON_VI_DONG_GOI");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.LoId).HasColumnName("lo_id");
            e.Property(x => x.MaDongGoi).HasColumnName("ma_dong_goi").HasMaxLength(60).IsRequired();
            e.Property(x => x.LoaiDongGoi).HasColumnName("loai_dong_goi").HasMaxLength(10).IsRequired();
            e.Property(x => x.ChaId).HasColumnName("cha_id");
            e.Property(x => x.DonViHienTaiId).HasColumnName("don_vi_hien_tai_id");
            e.Property(x => x.SoLuongTem).HasColumnName("so_luong_tem");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(300);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.HasIndex(x => x.MaDongGoi).IsUnique();
            e.HasOne(x => x.LoSanPham).WithMany(x => x.DonViDongGois).HasForeignKey(x => x.LoId);
            e.HasOne(x => x.Cha).WithMany(x => x.Cons).HasForeignKey(x => x.ChaId);
            e.HasOne(x => x.DonViHienTai).WithMany().HasForeignKey(x => x.DonViHienTaiId);
        });

        modelBuilder.Entity<TemXacThuc>(e =>
        {
            e.ToTable("TEM_XAC_THUC");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaTem).HasColumnName("ma_tem").HasMaxLength(20).IsRequired();
            e.Property(x => x.LoId).HasColumnName("lo_id");
            e.Property(x => x.DongGoiId).HasColumnName("dong_goi_id");
            e.Property(x => x.SoSeriTrongLo).HasColumnName("so_seri_trong_lo");
            e.Property(x => x.CapDoTem).HasColumnName("cap_do_tem").HasMaxLength(60).IsRequired();
            e.Property(x => x.PinSalt).HasColumnName("pin_salt").HasMaxLength(128).IsRequired();
            e.Property(x => x.PinHash).HasColumnName("pin_hash").HasMaxLength(256).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.SoLuotQuet).HasColumnName("so_luot_quet");
            e.Property(x => x.LanQuetDauLuc).HasColumnName("lan_quet_dau_luc");
            e.Property(x => x.SoLanXacThucPin).HasColumnName("so_lan_xac_thuc_pin");
            e.Property(x => x.LanXacThucPinDauLuc).HasColumnName("lan_xac_thuc_pin_dau_luc");
            e.Property(x => x.DonViHienTaiId).HasColumnName("don_vi_hien_tai_id");
            e.Property(x => x.GhiChuDemo).HasColumnName("ghi_chu_demo").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.HasIndex(x => x.MaTem).IsUnique();
            e.HasIndex(x => new { x.LoId, x.SoSeriTrongLo }).IsUnique();
            e.HasOne(x => x.LoSanPham).WithMany(x => x.Tems).HasForeignKey(x => x.LoId);
            e.HasOne(x => x.DongGoi).WithMany(x => x.Tems).HasForeignKey(x => x.DongGoiId);
            e.HasOne(x => x.DonViHienTai).WithMany().HasForeignKey(x => x.DonViHienTaiId);
        });

        modelBuilder.Entity<PhieuGiaoNhan>(e =>
        {
            e.ToTable("PHIEU_GIAO_NHAN");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaPhieu).HasColumnName("ma_phieu").HasMaxLength(40).IsRequired();
            e.Property(x => x.BenGiaoId).HasColumnName("ben_giao_id");
            e.Property(x => x.BenNhanId).HasColumnName("ben_nhan_id");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayXacNhan).HasColumnName("ngay_xac_nhan");
            e.HasIndex(x => x.MaPhieu).IsUnique();
            e.HasOne(x => x.BenGiao).WithMany().HasForeignKey(x => x.BenGiaoId);
            e.HasOne(x => x.BenNhan).WithMany().HasForeignKey(x => x.BenNhanId);
        });

        modelBuilder.Entity<ChiTietGiaoNhan>(e =>
        {
            e.ToTable("CHI_TIET_GIAO_NHAN");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PhieuId).HasColumnName("phieu_id");
            e.Property(x => x.DongGoiId).HasColumnName("dong_goi_id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.HasOne(x => x.PhieuGiaoNhan).WithMany(x => x.ChiTiets).HasForeignKey(x => x.PhieuId);
            e.HasOne(x => x.DongGoi).WithMany().HasForeignKey(x => x.DongGoiId);
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
        });

        modelBuilder.Entity<NhatKyHanhTrinh>(e =>
        {
            e.ToTable("NHAT_KY_HANH_TRINH", tb => tb.HasTrigger("TR_NHAT_KY_HANH_TRINH_APPEND_ONLY"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.DongGoiId).HasColumnName("dong_goi_id");
            e.Property(x => x.PhieuGiaoNhanId).HasColumnName("phieu_giao_nhan_id");
            e.Property(x => x.DonViThucHienId).HasColumnName("don_vi_thuc_hien_id");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(100).IsRequired();
            e.Property(x => x.NhanXacThuc).HasColumnName("nhan_xac_thuc").HasMaxLength(40).IsRequired();
            e.Property(x => x.DiaDiem).HasColumnName("dia_diem").HasMaxLength(200);
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
            e.HasOne(x => x.DongGoi).WithMany().HasForeignKey(x => x.DongGoiId);
            e.HasOne(x => x.PhieuGiaoNhan).WithMany().HasForeignKey(x => x.PhieuGiaoNhanId);
            e.HasOne(x => x.DonViThucHien).WithMany().HasForeignKey(x => x.DonViThucHienId);
        });

        modelBuilder.Entity<LichSuQuet>(e =>
        {
            e.ToTable("LICH_SU_QUET");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.KhachHangId).HasColumnName("khach_hang_id");
            e.Property(x => x.IpHash).HasColumnName("ip_hash").HasMaxLength(128).IsRequired();
            e.Property(x => x.DeviceHash).HasColumnName("device_hash").HasMaxLength(128).IsRequired();
            e.Property(x => x.ViDoLamTron).HasColumnName("vi_do_lam_tron").HasPrecision(9, 2);
            e.Property(x => x.KinhDoLamTron).HasColumnName("kinh_do_lam_tron").HasPrecision(9, 2);
            e.Property(x => x.KhuVuc).HasColumnName("khu_vuc").HasMaxLength(150);
            e.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(500);
            e.Property(x => x.KetQuaQuet).HasColumnName("ket_qua_quet").HasMaxLength(40).IsRequired();
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.KhachHangId);
        });

        modelBuilder.Entity<KhoaDoMaPin>(e =>
        {
            e.ToTable("KHOA_DO_MA_PIN");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.MaTem).HasColumnName("ma_tem").HasMaxLength(20).IsRequired();
            e.Property(x => x.IpHash).HasColumnName("ip_hash").HasMaxLength(128).IsRequired();
            e.Property(x => x.SoLanSai).HasColumnName("so_lan_sai");
            e.Property(x => x.LanSaiDauLuc).HasColumnName("lan_sai_dau_luc");
            e.Property(x => x.LanSaiCuoiLuc).HasColumnName("lan_sai_cuoi_luc");
            e.Property(x => x.BiKhoaDen).HasColumnName("bi_khoa_den");
            e.HasIndex(x => new { x.TemId, x.IpHash }).IsUnique();
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
        });

        modelBuilder.Entity<BaoHanhDienTu>(e =>
        {
            e.ToTable("BAO_HANH_DIEN_TU");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.KhachHangId).HasColumnName("khach_hang_id");
            e.Property(x => x.HoTenKhach).HasColumnName("ho_ten_khach").HasMaxLength(150);
            e.Property(x => x.SoDienThoaiMaHoa).HasColumnName("so_dien_thoai_ma_hoa").HasMaxLength(512);
            e.Property(x => x.SdtChe).HasColumnName("sdt_che").HasMaxLength(20);
            e.Property(x => x.KichHoatTaiCuaHang).HasColumnName("kich_hoat_tai_cua_hang");
            e.Property(x => x.DaiLyKichHoatId).HasColumnName("dai_ly_kich_hoat_id");
            e.Property(x => x.NgayKichHoat).HasColumnName("ngay_kich_hoat");
            e.Property(x => x.NgayHetHan).HasColumnName("ngay_het_han");
            e.HasIndex(x => x.TemId).IsUnique();
            e.HasOne(x => x.Tem).WithOne(x => x.BaoHanh).HasForeignKey<BaoHanhDienTu>(x => x.TemId);
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.KhachHangId);
            e.HasOne(x => x.DaiLyKichHoat).WithMany().HasForeignKey(x => x.DaiLyKichHoatId);
        });

        modelBuilder.Entity<YeuCauBaoHanh>(e =>
        {
            e.ToTable("YEU_CAU_BAO_HANH");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaYeuCau).HasColumnName("ma_yeu_cau").HasMaxLength(20).IsRequired();
            e.Property(x => x.BaoHanhId).HasColumnName("bao_hanh_id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.MoTaLoi).HasColumnName("mo_ta_loi").HasMaxLength(1000).IsRequired();
            e.Property(x => x.DiemBaoHanh).HasColumnName("diem_bao_hanh").HasMaxLength(250).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.GhiChuXuLy).HasColumnName("ghi_chu_xu_ly").HasMaxLength(1000);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.MaYeuCau).IsUnique();
            e.HasOne(x => x.BaoHanh).WithMany(x => x.YeuCauBaoHanhs).HasForeignKey(x => x.BaoHanhId);
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
        });

        modelBuilder.Entity<DonDatMuaChuyenTiep>(e =>
        {
            e.ToTable("DON_DAT_MUA_CHUYEN_TIEP");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaDon).HasColumnName("ma_don").HasMaxLength(30).IsRequired();
            e.Property(x => x.SanPhamId).HasColumnName("san_pham_id");
            e.Property(x => x.DaiLyId).HasColumnName("dai_ly_id");
            e.Property(x => x.KhachHangId).HasColumnName("khach_hang_id");
            e.Property(x => x.HoTenNguoiNhan).HasColumnName("ho_ten_nguoi_nhan").HasMaxLength(150).IsRequired();
            e.Property(x => x.Sdt4SoCuoi).HasColumnName("sdt_4_so_cuoi").HasMaxLength(4).IsFixedLength().IsRequired();
            e.Property(x => x.SdtChe).HasColumnName("sdt_che").HasMaxLength(20).IsRequired();
            e.Property(x => x.DiaChiGiao).HasColumnName("dia_chi_giao").HasMaxLength(300).IsRequired();
            e.Property(x => x.SoLuong).HasColumnName("so_luong");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.HasIndex(x => x.MaDon).IsUnique();
            e.HasOne(x => x.SanPham).WithMany().HasForeignKey(x => x.SanPhamId);
            e.HasOne(x => x.DaiLy).WithMany().HasForeignKey(x => x.DaiLyId);
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.KhachHangId);
        });

        modelBuilder.Entity<PhanAnhKhieuNai>(e =>
        {
            e.ToTable("PHAN_ANH_KHIEU_NAI");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaTicket).HasColumnName("ma_ticket").HasMaxLength(20).IsRequired();
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.LoaiPhanAnh).HasColumnName("loai_phan_anh").HasMaxLength(50).IsRequired();
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(200).IsRequired();
            e.Property(x => x.NoiDung).HasColumnName("noi_dung").HasMaxLength(2000).IsRequired();
            e.Property(x => x.AnhMinhChungUrl).HasColumnName("anh_minh_chung_url").HasMaxLength(500);
            e.Property(x => x.SdtLienHeChe).HasColumnName("sdt_lien_he_che").HasMaxLength(20);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(30).IsRequired();
            e.Property(x => x.KetLuan).HasColumnName("ket_luan").HasMaxLength(1000);
            e.Property(x => x.NguoiXuLyId).HasColumnName("nguoi_xu_ly_id");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.MaTicket).IsUnique();
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
            e.HasOne(x => x.NguoiXuLy).WithMany().HasForeignKey(x => x.NguoiXuLyId);
        });

        modelBuilder.Entity<ViDiemKhachHang>(e =>
        {
            e.ToTable("VI_DIEM_KHACH_HANG");
            e.HasKey(x => x.TaiKhoanId);
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.DiemHienCo).HasColumnName("diem_hien_co");
            e.Property(x => x.TongDiemDaNhan).HasColumnName("tong_diem_da_nhan");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.TaiKhoan).WithOne(x => x.ViDiem).HasForeignKey<ViDiemKhachHang>(x => x.TaiKhoanId);
        });

        modelBuilder.Entity<LichSuTichDiem>(e =>
        {
            e.ToTable("LICH_SU_TICH_DIEM");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.LoaiGiaoDich).HasColumnName("loai_giao_dich").HasMaxLength(30).IsRequired();
            e.Property(x => x.SoDiem).HasColumnName("so_diem");
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(300).IsRequired();
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.HasIndex(x => x.TemId)
                .IsUnique()
                .HasFilter("[tem_id] IS NOT NULL AND [loai_giao_dich] = 'CONG_QUET_TEM'");
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
        });

        modelBuilder.Entity<QuaTangVoucher>(e =>
        {
            e.ToTable("QUA_TANG_VOUCHER");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TenQua).HasColumnName("ten_qua").HasMaxLength(200).IsRequired();
            e.Property(x => x.LoaiQua).HasColumnName("loai_qua").HasMaxLength(20).IsRequired();
            e.Property(x => x.DiemCanDoi).HasColumnName("diem_can_doi");
            e.Property(x => x.TonKho).HasColumnName("ton_kho");
            e.Property(x => x.GiaTriHienThi).HasColumnName("gia_tri_hien_thi").HasMaxLength(100).IsRequired();
            e.Property(x => x.HanSuDungNgay).HasColumnName("han_su_dung_ngay");
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
        });

        modelBuilder.Entity<EvoucherKhachHang>(e =>
        {
            e.ToTable("EVOUCHER_KHACH_HANG");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaVoucher).HasColumnName("ma_voucher").HasMaxLength(20).IsRequired();
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.QuaTangId).HasColumnName("qua_tang_id");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.DaiLyXacNhanId).HasColumnName("dai_ly_xac_nhan_id");
            e.Property(x => x.NgayPhatHanh).HasColumnName("ngay_phat_hanh");
            e.Property(x => x.NgayHetHan).HasColumnName("ngay_het_han");
            e.Property(x => x.ThoiGianSuDung).HasColumnName("thoi_gian_su_dung");
            e.HasIndex(x => x.MaVoucher).IsUnique();
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
            e.HasOne(x => x.QuaTang).WithMany().HasForeignKey(x => x.QuaTangId);
            e.HasOne(x => x.DaiLyXacNhan).WithMany().HasForeignKey(x => x.DaiLyXacNhanId);
        });

        modelBuilder.Entity<CanhBaoGianLan>(e =>
        {
            e.ToTable("CANH_BAO_GIAN_LAN");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.LoId).HasColumnName("lo_id");
            e.Property(x => x.PhieuGiaoNhanId).HasColumnName("phieu_giao_nhan_id");
            e.Property(x => x.LoaiCanhBao).HasColumnName("loai_canh_bao").HasMaxLength(30).IsRequired();
            e.Property(x => x.MucDo).HasColumnName("muc_do").HasMaxLength(20).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(1000).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.ThoiGianPhatHien).HasColumnName("thoi_gian_phat_hien");
            e.Property(x => x.NgayXuLy).HasColumnName("ngay_xu_ly");
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
            e.HasOne(x => x.LoSanPham).WithMany().HasForeignKey(x => x.LoId);
            e.HasOne(x => x.PhieuGiaoNhan).WithMany().HasForeignKey(x => x.PhieuGiaoNhanId);
        });

        modelBuilder.Entity<LenhKhoaMoMa>(e =>
        {
            e.ToTable("LENH_KHOA_MO_MA");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TemId).HasColumnName("tem_id");
            e.Property(x => x.LoId).HasColumnName("lo_id");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(20).IsRequired();
            e.Property(x => x.LyDo).HasColumnName("ly_do").HasMaxLength(500).IsRequired();
            e.Property(x => x.AdminId).HasColumnName("admin_id");
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.HasOne(x => x.Tem).WithMany().HasForeignKey(x => x.TemId);
            e.HasOne(x => x.LoSanPham).WithMany().HasForeignKey(x => x.LoId);
            e.HasOne(x => x.Admin).WithMany().HasForeignKey(x => x.AdminId);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.ToTable("AUDIT_LOG", tb => tb.HasTrigger("TR_AUDIT_LOG_APPEND_ONLY"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.VaiTro).HasColumnName("vai_tro").HasMaxLength(20);
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(100).IsRequired();
            e.Property(x => x.DoiTuong).HasColumnName("doi_tuong").HasMaxLength(100).IsRequired();
            e.Property(x => x.DoiTuongId).HasColumnName("doi_tuong_id").HasMaxLength(60);
            e.Property(x => x.IpHash).HasColumnName("ip_hash").HasMaxLength(128);
            e.Property(x => x.ChiTiet).HasColumnName("chi_tiet").HasMaxLength(2000);
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
        });

        modelBuilder.Entity<HoaDonDichVu>(e =>
        {
            e.ToTable("HOA_DON_DICH_VU");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaHoaDon).HasColumnName("ma_hoa_don").HasMaxLength(30).IsRequired();
            e.Property(x => x.KyHieuHoaDon).HasColumnName("ky_hieu_hoa_don").HasMaxLength(20).IsRequired();
            e.Property(x => x.SoHoaDon).HasColumnName("so_hoa_don").HasMaxLength(20).IsRequired();
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.DoiTacId).HasColumnName("doi_tac_id");
            e.Property(x => x.GoiDichVu).HasColumnName("goi_dich_vu").HasMaxLength(30).IsRequired();
            e.Property(x => x.TenGoiHienThi).HasColumnName("ten_goi_hien_thi").HasMaxLength(150).IsRequired();
            e.Property(x => x.SoLuongMa).HasColumnName("so_luong_ma");
            e.Property(x => x.KemInTem).HasColumnName("kem_in_tem");
            e.Property(x => x.DonGiaMa).HasColumnName("don_gia_ma").HasPrecision(18, 2);
            e.Property(x => x.TamTinh).HasColumnName("tam_tinh").HasPrecision(18, 2);
            e.Property(x => x.ThueSuatVat).HasColumnName("thue_suat_vat");
            e.Property(x => x.TienThueVat).HasColumnName("tien_thue_vat").HasPrecision(18, 2);
            e.Property(x => x.TongThanhToan).HasColumnName("tong_thanh_toan").HasPrecision(18, 2);
            e.Property(x => x.TenDonViMua).HasColumnName("ten_don_vi_mua").HasMaxLength(200).IsRequired();
            e.Property(x => x.MaSoThueMua).HasColumnName("ma_so_thue_mua").HasMaxLength(30);
            e.Property(x => x.DiaChiMua).HasColumnName("dia_chi_mua").HasMaxLength(300).IsRequired();
            e.Property(x => x.EmailNhanHoaDon).HasColumnName("email_nhan_hoa_don").HasMaxLength(150).IsRequired();
            e.Property(x => x.SdtLienHe).HasColumnName("sdt_lien_he").HasMaxLength(20);
            e.Property(x => x.PhuongThucThanhToan).HasColumnName("phuong_thuc_thanh_toan").HasMaxLength(30).IsRequired();
            e.Property(x => x.TrangThaiThanhToan).HasColumnName("trang_thai_thanh_toan").HasMaxLength(30).IsRequired();
            e.Property(x => x.DaXuatHoaDon).HasColumnName("da_xuat_hoa_don");
            e.Property(x => x.NgayThanhToan).HasColumnName("ngay_thanh_toan");
            e.Property(x => x.NgayXuatHoaDon).HasColumnName("ngay_xuat_hoa_don");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.HasIndex(x => x.MaHoaDon).IsUnique();
            e.HasOne(x => x.TaiKhoan).WithMany().HasForeignKey(x => x.TaiKhoanId);
            e.HasOne(x => x.DoiTac).WithMany().HasForeignKey(x => x.DoiTacId);
        });
    }
}
