namespace VeriTag.Web.DTOs;

public sealed record SystemSummaryDto(
    string Status,
    string Framework,
    int TotalAccounts,
    int TotalPartners,
    int TotalProducts,
    int TotalBatches,
    int TotalTags,
    int TotalRewards,
    int TotalAlerts,
    DateTime ServerUtc);

public sealed record DemoTagOverviewDto(
    string MaTem,
    string TenSanPham,
    string SoLo,
    string TrangThai,
    int SoLuotQuet,
    string? GhiChuDemo);
