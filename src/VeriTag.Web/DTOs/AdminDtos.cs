using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record ApprovePartnerRequest(
    bool? DaDuyet,
    bool? ChoPhepBanChinhHang,
    bool? DangHoatDong,
    string? GhiChu);

public sealed record ApproveAndGenerateBatchRequest(
    [Range(1, 5000)] int? SoLuongTem,
    [MaxLength(60)] string? CapDoTem);

public sealed record GeneratedStampPrintItem(
    string MaTem,
    int SoSeriTrongLo,
    string Pin6So,
    string? MaDongGoi);

public sealed record BatchRecallRequest(
    [Required, MaxLength(500)] string LyDo);

public sealed record BulkStampStatusRequest(
    [Required, MinLength(1), MaxLength(1000)] List<string> MaTems,
    [Required] string HanhDong, // KHOA_TEM | MO_KHOA_TEM
    [Required, MaxLength(500)] string LyDo);

public sealed record RewardUpsertRequest(
    [Required, MaxLength(200)] string TenQua,
    [Required] string LoaiQua,
    [Range(1, 1_000_000)] int DiemCanDoi,
    [Range(0, 1_000_000)] int TonKho,
    [Required, MaxLength(100)] string GiaTriHienThi,
    [Range(1, 3650)] int HanSuDungNgay = 30,
    [MaxLength(500)] string? MoTa = null,
    bool DangHoatDong = true);

public sealed record UpdateAlertRequest(
    [Required] string TrangThai,
    [MaxLength(500)] string? GhiChu = null);

public sealed record UpdateComplaintRequest(
    [Required] string TrangThai,
    [MaxLength(1000)] string? KetLuan = null);
