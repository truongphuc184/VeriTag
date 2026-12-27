using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.Entities;

namespace VeriTag.Web.Services;

public sealed class PinThrottleService
{
    public const int MaxWrongAttemptsPer24Hours = 5;
    private readonly VeriTagDbContext _db;

    public PinThrottleService(VeriTagDbContext db)
    {
        _db = db;
    }

    public async Task<(bool IsLocked, DateTime? LockedUntilUtc)> CheckLockAsync(
        int temId,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var record = await _db.KhoaDoMaPins
            .FirstOrDefaultAsync(x => x.TemId == temId && x.IpHash == ipHash, cancellationToken);

        if (record is null)
        {
            return (false, null);
        }

        if (record.BiKhoaDen.HasValue && record.BiKhoaDen.Value > now)
        {
            return (true, record.BiKhoaDen.Value);
        }

        return (false, null);
    }

    public async Task<(bool LockedNow, int AttemptsInWindow)> RecordFailedAttemptAsync(
        int temId,
        string maTem,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var record = await _db.KhoaDoMaPins
            .FirstOrDefaultAsync(x => x.TemId == temId && x.IpHash == ipHash, cancellationToken);

        if (record is null)
        {
            record = new KhoaDoMaPin
            {
                TemId = temId,
                MaTem = maTem,
                IpHash = ipHash,
                SoLanSai = 1,
                LanSaiDauLuc = now,
                LanSaiCuoiLuc = now
            };
            _db.KhoaDoMaPins.Add(record);
        }
        else if ((now - record.LanSaiDauLuc).TotalHours >= 24)
        {
            record.SoLanSai = 1;
            record.LanSaiDauLuc = now;
            record.LanSaiCuoiLuc = now;
            record.BiKhoaDen = null;
        }
        else
        {
            record.SoLanSai += 1;
            record.LanSaiCuoiLuc = now;
            if (record.SoLanSai > MaxWrongAttemptsPer24Hours)
            {
                record.BiKhoaDen = record.LanSaiDauLuc.AddHours(24);
                _db.CanhBaoGianLans.Add(new CanhBaoGianLan
                {
                    TemId = temId,
                    LoaiCanhBao = "DO_MA_PIN",
                    MucDo = "CAO",
                    MoTa = $"Phát hiện nhập sai PIN quá {MaxWrongAttemptsPer24Hours} lần trong 24h cho tem {maTem}.",
                    TrangThai = "MOI",
                    ThoiGianPhatHien = now
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        var lockedNow = record.BiKhoaDen.HasValue && record.BiKhoaDen.Value > now;
        return (lockedNow, record.SoLanSai);
    }

    public async Task ResetAttemptsAsync(int temId, string ipHash, CancellationToken cancellationToken = default)
    {
        var record = await _db.KhoaDoMaPins
            .FirstOrDefaultAsync(x => x.TemId == temId && x.IpHash == ipHash, cancellationToken);
        if (record is not null)
        {
            record.SoLanSai = 0;
            record.BiKhoaDen = null;
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
