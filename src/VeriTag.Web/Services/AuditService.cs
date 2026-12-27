using VeriTag.Web.Data;
using VeriTag.Web.Entities;

namespace VeriTag.Web.Services;

public sealed class AuditService
{
    private readonly VeriTagDbContext _db;

    public AuditService(VeriTagDbContext db)
    {
        _db = db;
    }

    public async Task WriteAsync(
        int? taiKhoanId,
        string? vaiTro,
        string hanhDong,
        string doiTuong,
        string? doiTuongId,
        string? ipHash,
        string? chiTiet,
        CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            TaiKhoanId = taiKhoanId,
            VaiTro = vaiTro,
            HanhDong = hanhDong,
            DoiTuong = doiTuong,
            DoiTuongId = doiTuongId,
            IpHash = ipHash,
            ChiTiet = chiTiet,
            ThoiGian = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
