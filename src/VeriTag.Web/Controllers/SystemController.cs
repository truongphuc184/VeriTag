using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.DTOs;

namespace VeriTag.Web.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController : ControllerBase
{
    private readonly VeriTagDbContext _db;

    public SystemController(VeriTagDbContext db)
    {
        _db = db;
    }

    [HttpGet("health")]
    public async Task<ActionResult<SystemSummaryDto>> GetHealthAsync(CancellationToken cancellationToken)
    {
        var summary = new SystemSummaryDto(
            Status: "OK",
            Framework: ".NET 9 (net9.0)",
            TotalAccounts: await _db.TaiKhoans.CountAsync(cancellationToken),
            TotalPartners: await _db.DoiTacs.CountAsync(cancellationToken),
            TotalProducts: await _db.SanPhams.CountAsync(cancellationToken),
            TotalBatches: await _db.LoSanPhams.CountAsync(cancellationToken),
            TotalTags: await _db.TemXacThucs.CountAsync(cancellationToken),
            TotalRewards: await _db.QuaTangVouchers.CountAsync(cancellationToken),
            TotalAlerts: await _db.CanhBaoGianLans.CountAsync(cancellationToken),
            ServerUtc: DateTime.UtcNow);

        return Ok(summary);
    }

    [HttpGet("demo-tags")]
    public async Task<ActionResult<IReadOnlyList<DemoTagOverviewDto>>> GetDemoTagsAsync(CancellationToken cancellationToken)
    {
        var tags = await _db.TemXacThucs
            .AsNoTracking()
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Where(t => t.GhiChuDemo != null)
            .OrderBy(t => t.MaTem)
            .Select(t => new DemoTagOverviewDto(
                t.MaTem,
                t.LoSanPham.SanPham.TenSanPham,
                t.LoSanPham.SoLo,
                t.TrangThai,
                t.SoLuotQuet,
                t.GhiChuDemo))
            .ToListAsync(cancellationToken);

        return Ok(tags);
    }
}
