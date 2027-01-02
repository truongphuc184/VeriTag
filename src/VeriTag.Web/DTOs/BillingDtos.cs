using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record CreateServiceOrderRequest(
    [Required] string GoiDichVu,
    int? SoLuongMa,
    bool KemInTem,
    [Required, MaxLength(200)] string TenDonViMua,
    [MaxLength(30)] string? MaSoThueMua,
    [Required, MaxLength(300)] string DiaChiMua,
    [Required, EmailAddress, MaxLength(150)] string EmailNhanHoaDon,
    [MaxLength(20)] string? SdtLienHe,
    [Required] string PhuongThucThanhToan,
    [MaxLength(500)] string? GhiChu);

public sealed record ConfirmInvoicePaymentRequest(
    string? EmailXacNhan = null,
    string? MaGiaoDich = null);

public sealed record CancelInvoiceOrderRequest(
    [MaxLength(300)] string? LyDo = null,
    string? EmailXacNhan = null);
