namespace VeriTag.Web.Entities;

public class PhieuGiaoNhan
{
    public int Id { get; set; }
    public string MaPhieu { get; set; } = string.Empty;
    public int BenGiaoId { get; set; }
    public int BenNhanId { get; set; }
    public string TrangThai { get; set; } = "CHO_XAC_NHAN";
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayXacNhan { get; set; }

    public DoiTac BenGiao { get; set; } = null!;
    public DoiTac BenNhan { get; set; } = null!;
    public ICollection<ChiTietGiaoNhan> ChiTiets { get; set; } = new List<ChiTietGiaoNhan>();
}

public class ChiTietGiaoNhan
{
    public int Id { get; set; }
    public int PhieuId { get; set; }
    public int? DongGoiId { get; set; }
    public int? TemId { get; set; }
    public string TrangThai { get; set; } = "CHO_XAC_NHAN";
    public string? GhiChu { get; set; }

    public PhieuGiaoNhan PhieuGiaoNhan { get; set; } = null!;
    public DonViDongGoi? DongGoi { get; set; }
    public TemXacThuc? Tem { get; set; }
}

public class NhatKyHanhTrinh
{
    public long Id { get; set; }
    public int? TemId { get; set; }
    public int? DongGoiId { get; set; }
    public int? PhieuGiaoNhanId { get; set; }
    public int? DonViThucHienId { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string NhanXacThuc { get; set; } = "HE_THONG_XAC_NHAN";
    public string? DiaDiem { get; set; }
    public string? MoTa { get; set; }
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    public TemXacThuc? Tem { get; set; }
    public DonViDongGoi? DongGoi { get; set; }
    public PhieuGiaoNhan? PhieuGiaoNhan { get; set; }
    public DoiTac? DonViThucHien { get; set; }
}

public class LichSuQuet
{
    public long Id { get; set; }
    public int TemId { get; set; }
    public int? KhachHangId { get; set; }
    public string IpHash { get; set; } = string.Empty;
    public string DeviceHash { get; set; } = string.Empty;
    public decimal? ViDoLamTron { get; set; }
    public decimal? KinhDoLamTron { get; set; }
    public string? KhuVuc { get; set; }
    public string? UserAgent { get; set; }
    public string KetQuaQuet { get; set; } = "HOP_LE";
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    public TemXacThuc Tem { get; set; } = null!;
    public TaiKhoan? KhachHang { get; set; }
}

public class KhoaDoMaPin
{
    public long Id { get; set; }
    public int TemId { get; set; }
    public string MaTem { get; set; } = string.Empty;
    public string IpHash { get; set; } = string.Empty;
    public int SoLanSai { get; set; }
    public DateTime LanSaiDauLuc { get; set; } = DateTime.UtcNow;
    public DateTime LanSaiCuoiLuc { get; set; } = DateTime.UtcNow;
    public DateTime? BiKhoaDen { get; set; }

    public TemXacThuc Tem { get; set; } = null!;
}
