using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record ScanSellerDto(
    int DoiTacId,
    string TenDonVi,
    string TinhThanh,
    string DiaChi,
    string? SoDienThoaiLienHe,
    string? MoTaGiaoHang,
    bool CungTinh,
    decimal GiaThamKhao,
    string DonViTinh);

public sealed record ScanProductDto(
    int SanPhamId,
    string TenSanPham,
    string ThuongHieu,
    string XuatXu,
    string DonViTinh,
    string MaVachEan13,
    decimal GiaThamKhao,
    int SoThangBaoHanh,
    int DiemThuong,
    string? AnhUrl,
    string? MoTa,
    string? ChungNhanUrl,
    string? DanhMuc,
    string? QuyCach,
    string? ThanhPhan,
    string? HuongDanSuDung,
    string? BaoQuan,
    string? TieuChuanApDung,
    string? SoCongBo,
    string? NhanBietThatGia,
    string TenDoanhNghiep,
    string MaSoThue,
    string DiaChi,
    string TinhThanh);

public sealed record ScanBatchDto(
    int LoId,
    string SoLo,
    DateOnly NgaySanXuat,
    DateOnly HanSuDung,
    string TrangThaiLo);

public sealed record ScanResultResponse(
    string MaTem,
    string TrangThaiXacThuc,
    string ThongBao,
    string? TrangThaiTem,
    int? SoSeriTrongLo,
    string? CapDoTem,
    int SoLuotQuet,
    int LuotQuetThuMay,
    int SoThietBiUocTinh,
    DateTime? LanQuetDauLuc,
    string? KhuVucUocTinh,
    ScanProductDto? SanPham,
    ScanBatchDto? Lo,
    IReadOnlyList<ScanSellerDto> DiemBanChinhHang);

public sealed record VerifyPinRequest(
    [Required, StringLength(6, MinimumLength = 6)] string Pin);

public sealed record JourneyItemDto(
    long Id,
    string HanhDong,
    string NhanXacThuc,
    string? TenDonVi,
    string? DiaDiem,
    string? MoTa,
    DateTime ThoiGian);

public sealed record WarrantyPublicInfoDto(
    bool HoTroBaoHanh,
    int SoThangBaoHanh,
    bool DaKichHoat,
    bool ChoKhachTuKichHoat,
    string? HoTenKhach,
    string? SdtChe,
    DateTime? NgayKichHoat,
    DateTime? NgayHetHan,
    string? MaYeuCauGanNhat,
    string? TrangThaiYeuCauGanNhat);

public sealed record ScanHistorySummaryDto(
    int TongLuotQuet,
    int SoThietBiUocTinh,
    DateTime? LanQuetDauLuc,
    IReadOnlyList<ScanHistoryBriefItemDto> QuetGanNhat);

public sealed record ScanHistoryBriefItemDto(
    string? KhuVuc,
    decimal? ViDoLamTron,
    decimal? KinhDoLamTron,
    string KetQuaQuet,
    DateTime ThoiGian);

public sealed record VerifyPinResponse(
    bool HopLe,
    string MaTem,
    bool LaLanDauNhapPin,
    int SoLanXacThucPin,
    DateTime? LanNhapPinDauLuc,
    string VerificationToken,
    int TokenHetHanPhut,
    IReadOnlyList<JourneyItemDto> HanhTrinh,
    WarrantyPublicInfoDto BaoHanh,
    ScanHistorySummaryDto ThongKeQuet);

public sealed record BarcodeLookupResponse(
    string Ean,
    bool TimThay,
    string Nguon,
    bool ChiThamKhao,
    string CanhBao,
    string? TenSanPham,
    string? ThuongHieu,
    string? XuatXu,
    string? DonViTinh,
    decimal? GiaThamKhao,
    string? AnhUrl,
    string? MoTa);

public sealed record ActivateWarrantyRequest(
    [Required] string VerificationToken,
    [Required, MaxLength(150)] string HoTenKhach,
    [Required, MaxLength(20)] string SoDienThoai);

public sealed record CreateWarrantyClaimRequest(
    [Required] string MaTem,
    [Required, MaxLength(1000)] string MoTaLoi,
    [Required, MaxLength(250)] string DiemBaoHanh);

public sealed record CreateForwardOrderRequest(
    [Required] int SanPhamId,
    [Required] int DaiLyId,
    [Required, MaxLength(150)] string HoTenNguoiNhan,
    [Required, MaxLength(20)] string SoDienThoai,
    [Required, MaxLength(300)] string DiaChiGiao,
    [Range(1, 1000)] int SoLuong = 1,
    [MaxLength(500)] string? GhiChu = null);

public sealed record CreateComplaintJsonRequest(
    string? MaTem,
    [Required] string LoaiPhanAnh,
    [Required, MaxLength(200)] string TieuDe,
    [Required, MaxLength(2000)] string NoiDung,
    [MaxLength(20)] string? SoDienThoai);

public sealed record DemoStoryDto(
    string MaTem,
    int SoSeriTrongLo,
    string SoLo,
    string TenSanPham,
    string TenDoanhNghiep,
    DateOnly NgaySanXuat,
    DateOnly HanSuDung,
    string MaVachEan13,
    string TrangThai,
    int SoLuotQuet,
    string? MaDongGoi,
    string? DonViHienTai,
    string? GhiChuDemo);
