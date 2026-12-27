using System.ComponentModel.DataAnnotations;

namespace VeriTag.Web.DTOs;

public sealed record ClaimPointsRequest(
    string? MaTem,
    string? VerificationToken);

public sealed record RedeemRewardResponse(
    string MaVoucher,
    string TenQua,
    string GiaTriHienThi,
    int DiemDaTru,
    int DiemConLai,
    string TrangThai,
    DateTime NgayHetHan);
