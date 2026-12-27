using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record PartnerProductUpsertRequest(
    [Required, MaxLength(20)] string MaVachEan13,
    [Required, MaxLength(200)] string TenSanPham,
    [Required, MaxLength(120)] string ThuongHieu,
    [Required, MaxLength(120)] string XuatXu,
    [Required, MaxLength(50)] string DonViTinh,
    [Range(0, 1_000_000_000)] decimal GiaThamKhao,
    [Range(0, 120)] int SoThangBaoHanh,
    [Range(0, 100_000)] int DiemThuong,
    [MaxLength(500)] string? AnhUrl = null,
    [MaxLength(2000)] string? MoTa = null,
    [MaxLength(500)] string? ChungNhanUrl = null,
    [MaxLength(100)] string? DanhMuc = null,
    [MaxLength(200)] string? QuyCach = null,
    string? ThanhPhan = null,
    string? HuongDanSuDung = null,
    [MaxLength(500)] string? BaoQuan = null,
    [MaxLength(300)] string? TieuChuanApDung = null,
    [MaxLength(120)] string? SoCongBo = null,
    string? NhanBietThatGia = null);

public sealed record CreateBatchRequest(
    [Required] int SanPhamId,
    [Required, MaxLength(60)] string SoLo,
    [Required] DateOnly NgaySanXuat,
    [Required] DateOnly HanSuDung,
    [Range(1, 5000)] int SoLuongTem,
    [Range(0, 100)] int SoThung = 1,
    [Range(0, 50)] int SoToMoiThung = 2,
    [MaxLength(500)] string? GhiChu = null);

public sealed record CreateHandoverRequest(
    [Required] int BenNhanId,
    List<string>? MaDongGois,
    List<string>? MaTems,
    [MaxLength(500)] string? GhiChu = null);

public sealed record RespondHandoverRequest(
    [Required] string HanhDong, // XAC_NHAN | SAI_LECH | TRA_LAI
    [MaxLength(500)] string? GhiChu = null);

public sealed record PosSellRequest(
    [Required] string MaTem,
    bool KichHoatBaoHanhTaiCuaHang = false,
    [MaxLength(150)] string? HoTenKhach = null,
    [MaxLength(20)] string? SoDienThoai = null);

public sealed record RedeemVoucherAtPartnerRequest(
    [Required, MaxLength(20)] string MaVoucher);

public sealed record UpdateOrderStatusRequest(
    [Required] string TrangThai,
    [MaxLength(500)] string? GhiChu = null);

public sealed record UpdateWarrantyClaimStatusRequest(
    [Required] string TrangThai,
    [MaxLength(1000)] string? GhiChuXuLy = null);
