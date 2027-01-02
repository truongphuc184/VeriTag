namespace VeriTag.Web.Entities;

public class TaiKhoan
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string MatKhauHash { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = "KHACH_HANG";
    public bool DangHoatDong { get; set; } = true;
    public bool BatMfa { get; set; }
    public string? MfaSecret { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

    public DoiTac? DoiTac { get; set; }
    public ViDiemKhachHang? ViDiem { get; set; }
}

public class DoiTac
{
    public int Id { get; set; }
    public int TaiKhoanId { get; set; }
    public string TenDonVi { get; set; } = string.Empty;
    public string LoaiDoiTac { get; set; } = string.Empty;
    public string MaSoThue { get; set; } = string.Empty;
    public string GoiDichVu { get; set; } = "MINI_QR";
    public int? SoLuongMaDuKien { get; set; }
    public int HanMucMaQr { get; set; }
    public int SoMaDaDung { get; set; }
    public int SoMaConLai => Math.Max(0, HanMucMaQr - SoMaDaDung);
    public bool DaDuyet { get; set; }
    public bool ChoPhepBanChinhHang { get; set; }
    public string TinhThanh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? SoDienThoaiLienHe { get; set; }
    public string? MoTaGiaoHang { get; set; }
    public string? HoSoPhapLy { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayDuyet { get; set; }

    public TaiKhoan TaiKhoan { get; set; } = null!;
    public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
