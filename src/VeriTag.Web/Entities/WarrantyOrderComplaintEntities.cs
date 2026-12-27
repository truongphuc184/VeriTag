namespace VeriTag.Web.Entities;

public class BaoHanhDienTu
{
    public int Id { get; set; }
    public int TemId { get; set; }
    public int? KhachHangId { get; set; }
    public string? HoTenKhach { get; set; }
    public string? SoDienThoaiMaHoa { get; set; }
    public string? SdtChe { get; set; }
    public bool KichHoatTaiCuaHang { get; set; }
    public int? DaiLyKichHoatId { get; set; }
    public DateTime NgayKichHoat { get; set; } = DateTime.UtcNow;
    public DateTime NgayHetHan { get; set; }

    public TemXacThuc Tem { get; set; } = null!;
    public TaiKhoan? KhachHang { get; set; }
    public DoiTac? DaiLyKichHoat { get; set; }
    public ICollection<YeuCauBaoHanh> YeuCauBaoHanhs { get; set; } = new List<YeuCauBaoHanh>();
}

public class YeuCauBaoHanh
{
    public int Id { get; set; }
    public string MaYeuCau { get; set; } = string.Empty;
    public int BaoHanhId { get; set; }
    public int? TaiKhoanId { get; set; }
    public string MoTaLoi { get; set; } = string.Empty;
    public string DiemBaoHanh { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "YEU_CAU";
    public string? GhiChuXuLy { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

    public BaoHanhDienTu BaoHanh { get; set; } = null!;
    public TaiKhoan? TaiKhoan { get; set; }
}

public class DonDatMuaChuyenTiep
{
    public int Id { get; set; }
    public string MaDon { get; set; } = string.Empty;
    public int SanPhamId { get; set; }
    public int DaiLyId { get; set; }
    public int? KhachHangId { get; set; }
    public string HoTenNguoiNhan { get; set; } = string.Empty;
    public string Sdt4SoCuoi { get; set; } = string.Empty;
    public string SdtChe { get; set; } = string.Empty;
    public string DiaChiGiao { get; set; } = string.Empty;
    public int SoLuong { get; set; } = 1;
    public string? GhiChu { get; set; }
    public string TrangThai { get; set; } = "MOI_CHUYEN";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public SanPham SanPham { get; set; } = null!;
    public DoiTac DaiLy { get; set; } = null!;
    public TaiKhoan? KhachHang { get; set; }
}

public class PhanAnhKhieuNai
{
    public int Id { get; set; }
    public string MaTicket { get; set; } = string.Empty;
    public int? TemId { get; set; }
    public int? TaiKhoanId { get; set; }
    public string LoaiPhanAnh { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? AnhMinhChungUrl { get; set; }
    public string? SdtLienHeChe { get; set; }
    public string TrangThai { get; set; } = "MOI_TIEP_NHAN";
    public string? KetLuan { get; set; }
    public int? NguoiXuLyId { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

    public TemXacThuc? Tem { get; set; }
    public TaiKhoan? TaiKhoan { get; set; }
    public TaiKhoan? NguoiXuLy { get; set; }
}
