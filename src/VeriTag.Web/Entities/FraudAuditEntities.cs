namespace VeriTag.Web.Entities;

public class CanhBaoGianLan
{
    public long Id { get; set; }
    public int? TemId { get; set; }
    public int? LoId { get; set; }
    public int? PhieuGiaoNhanId { get; set; }
    public string LoaiCanhBao { get; set; } = string.Empty;
    public string MucDo { get; set; } = "TRUNG_BINH";
    public string MoTa { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "MOI";
    public DateTime ThoiGianPhatHien { get; set; } = DateTime.UtcNow;
    public DateTime? NgayXuLy { get; set; }

    public TemXacThuc? Tem { get; set; }
    public LoSanPham? LoSanPham { get; set; }
    public PhieuGiaoNhan? PhieuGiaoNhan { get; set; }
}

public class LenhKhoaMoMa
{
    public int Id { get; set; }
    public int? TemId { get; set; }
    public int? LoId { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
    public int AdminId { get; set; }
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    public TemXacThuc? Tem { get; set; }
    public LoSanPham? LoSanPham { get; set; }
    public TaiKhoan Admin { get; set; } = null!;
}

public class AuditLog
{
    public long Id { get; set; }
    public int? TaiKhoanId { get; set; }
    public string? VaiTro { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string DoiTuong { get; set; } = string.Empty;
    public string? DoiTuongId { get; set; }
    public string? IpHash { get; set; }
    public string? ChiTiet { get; set; }
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    public TaiKhoan? TaiKhoan { get; set; }
}
