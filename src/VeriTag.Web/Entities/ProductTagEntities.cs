namespace VeriTag.Web.Entities;

public class SanPham
{
    public int Id { get; set; }
    public int DoanhNghiepId { get; set; }
    public string MaVachEan13 { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string ThuongHieu { get; set; } = string.Empty;
    public string XuatXu { get; set; } = string.Empty;
    public string DonViTinh { get; set; } = string.Empty;
    public decimal GiaThamKhao { get; set; }
    public int SoThangBaoHanh { get; set; }
    public int DiemThuong { get; set; }
    public string? AnhUrl { get; set; }
    public string? MoTa { get; set; }
    public string? ChungNhanUrl { get; set; }
    public string? DanhMuc { get; set; }
    public string? QuyCach { get; set; }
    public string? ThanhPhan { get; set; }
    public string? HuongDanSuDung { get; set; }
    public string? BaoQuan { get; set; }
    public string? TieuChuanApDung { get; set; }
    public string? SoCongBo { get; set; }
    public string? NhanBietThatGia { get; set; }
    public bool DangHoatDong { get; set; } = true;
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public DoiTac DoanhNghiep { get; set; } = null!;
    public ICollection<LoSanPham> LoSanPhams { get; set; } = new List<LoSanPham>();
}

public class LoSanPham
{
    public int Id { get; set; }
    public int SanPhamId { get; set; }
    public int DoanhNghiepId { get; set; }
    public string SoLo { get; set; } = string.Empty;
    public DateOnly NgaySanXuat { get; set; }
    public DateOnly HanSuDung { get; set; }
    public int SoLuongTem { get; set; }
    public string TrangThai { get; set; } = "CHO_THAM_DINH";
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayDuyet { get; set; }

    public SanPham SanPham { get; set; } = null!;
    public DoiTac DoanhNghiep { get; set; } = null!;
    public ICollection<DonViDongGoi> DonViDongGois { get; set; } = new List<DonViDongGoi>();
    public ICollection<TemXacThuc> Tems { get; set; } = new List<TemXacThuc>();
}

public class DonViDongGoi
{
    public int Id { get; set; }
    public int LoId { get; set; }
    public string MaDongGoi { get; set; } = string.Empty;
    public string LoaiDongGoi { get; set; } = "THUNG";
    public int? ChaId { get; set; }
    public int? DonViHienTaiId { get; set; }
    public int SoLuongTem { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public LoSanPham LoSanPham { get; set; } = null!;
    public DonViDongGoi? Cha { get; set; }
    public ICollection<DonViDongGoi> Cons { get; set; } = new List<DonViDongGoi>();
    public DoiTac? DonViHienTai { get; set; }
    public ICollection<TemXacThuc> Tems { get; set; } = new List<TemXacThuc>();
}

public class TemXacThuc
{
    public int Id { get; set; }
    public string MaTem { get; set; } = string.Empty;
    public int LoId { get; set; }
    public int? DongGoiId { get; set; }
    public int SoSeriTrongLo { get; set; }
    public string CapDoTem { get; set; } = "Nâng cao (QR + Cào)";
    public string PinSalt { get; set; } = string.Empty;
    public string PinHash { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "CHUA_KICH_HOAT";
    public int SoLuotQuet { get; set; }
    public DateTime? LanQuetDauLuc { get; set; }
    public int SoLanXacThucPin { get; set; }
    public DateTime? LanXacThucPinDauLuc { get; set; }
    public int? DonViHienTaiId { get; set; }
    public string? GhiChuDemo { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public LoSanPham LoSanPham { get; set; } = null!;
    public DonViDongGoi? DongGoi { get; set; }
    public DoiTac? DonViHienTai { get; set; }
    public BaoHanhDienTu? BaoHanh { get; set; }
}
