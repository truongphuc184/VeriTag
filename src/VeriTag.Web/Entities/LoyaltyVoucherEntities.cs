namespace VeriTag.Web.Entities;

public class ViDiemKhachHang
{
    public int TaiKhoanId { get; set; }
    public int DiemHienCo { get; set; }
    public int TongDiemDaNhan { get; set; }
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

    public TaiKhoan TaiKhoan { get; set; } = null!;
}

public class LichSuTichDiem
{
    public long Id { get; set; }
    public int TaiKhoanId { get; set; }
    public int? TemId { get; set; }
    public string LoaiGiaoDich { get; set; } = string.Empty;
    public int SoDiem { get; set; }
    public string MoTa { get; set; } = string.Empty;
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    public TaiKhoan TaiKhoan { get; set; } = null!;
    public TemXacThuc? Tem { get; set; }
}

public class QuaTangVoucher
{
    public int Id { get; set; }
    public string TenQua { get; set; } = string.Empty;
    public string LoaiQua { get; set; } = "VOUCHER";
    public int DiemCanDoi { get; set; }
    public int TonKho { get; set; }
    public string GiaTriHienThi { get; set; } = string.Empty;
    public int HanSuDungNgay { get; set; } = 30;
    public string? MoTa { get; set; }
    public bool DangHoatDong { get; set; } = true;
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
}

public class EvoucherKhachHang
{
    public int Id { get; set; }
    public string MaVoucher { get; set; } = string.Empty;
    public int TaiKhoanId { get; set; }
    public int QuaTangId { get; set; }
    public string TrangThai { get; set; } = "CHUA_DUNG";
    public int? DaiLyXacNhanId { get; set; }
    public DateTime NgayPhatHanh { get; set; } = DateTime.UtcNow;
    public DateTime NgayHetHan { get; set; }
    public DateTime? ThoiGianSuDung { get; set; }

    public TaiKhoan TaiKhoan { get; set; } = null!;
    public QuaTangVoucher QuaTang { get; set; } = null!;
    public DoiTac? DaiLyXacNhan { get; set; }
}
