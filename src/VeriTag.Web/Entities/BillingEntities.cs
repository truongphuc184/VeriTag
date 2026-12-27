namespace VeriTag.Web.Entities;

public class HoaDonDichVu
{
    public int Id { get; set; }
    public string MaHoaDon { get; set; } = string.Empty;
    public string KyHieuHoaDon { get; set; } = "1C26TVT";
    public string SoHoaDon { get; set; } = string.Empty;
    public int? TaiKhoanId { get; set; }
    public int? DoiTacId { get; set; }
    public string GoiDichVu { get; set; } = "GROWTH_QR";
    public string TenGoiHienThi { get; set; } = string.Empty;
    public int SoLuongMa { get; set; }
    public bool KemInTem { get; set; }
    public decimal DonGiaMa { get; set; }
    public decimal TamTinh { get; set; }
    public int ThueSuatVat { get; set; } = 10;
    public decimal TienThueVat { get; set; }
    public decimal TongThanhToan { get; set; }
    public string TenDonViMua { get; set; } = string.Empty;
    public string? MaSoThueMua { get; set; }
    public string DiaChiMua { get; set; } = string.Empty;
    public string EmailNhanHoaDon { get; set; } = string.Empty;
    public string? SdtLienHe { get; set; }
    public string PhuongThucThanhToan { get; set; } = "CHUYEN_KHOAN";
    public string TrangThaiThanhToan { get; set; } = "CHO_THANH_TOAN";
    public bool DaXuatHoaDon { get; set; }
    public DateTime? NgayThanhToan { get; set; }
    public DateTime? NgayXuatHoaDon { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }

    public TaiKhoan? TaiKhoan { get; set; }
    public DoiTac? DoiTac { get; set; }
}
