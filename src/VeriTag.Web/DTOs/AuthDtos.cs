using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string MatKhau,
    string? OtpCode = null);

public sealed record RegisterCustomerRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string MatKhau,
    [Required, MaxLength(150)] string HoTen,
    [MaxLength(20)] string? SoDienThoai);

public sealed record RegisterPartnerRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string MatKhau,
    [Required, MaxLength(150)] string HoTen,
    [MaxLength(20)] string? SoDienThoai,
    [Required, MaxLength(200)] string TenDonVi,
    [Required] string LoaiDoiTac,
    [Required, MaxLength(30)] string MaSoThue,
    [Required] string GoiDichVu,
    [Required, MaxLength(100)] string TinhThanh,
    [Required, MaxLength(300)] string DiaChi,
    [MaxLength(20)] string? SoDienThoaiLienHe,
    [MaxLength(500)] string? MoTaGiaoHang,
    [MaxLength(500)] string? HoSoPhapLy,
    int? SoLuongMaDuKien = null);

public sealed record AuthResponse(
    string AccessToken,
    int TaiKhoanId,
    string Email,
    string HoTen,
    string VaiTro,
    int? DoiTacId,
    string? LoaiDoiTac,
    bool? DaDuyet);

public sealed record MeResponse(
    int TaiKhoanId,
    string Email,
    string HoTen,
    string? SoDienThoaiChe,
    string VaiTro,
    bool BatMfa,
    int? DoiTacId,
    string? TenDonVi,
    string? LoaiDoiTac,
    string? GoiDichVu,
    bool? DaDuyet,
    bool? ChoPhepBanChinhHang);
