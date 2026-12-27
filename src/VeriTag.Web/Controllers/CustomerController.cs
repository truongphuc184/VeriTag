using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.DTOs;
using VeriTag.Web.Entities;
using VeriTag.Web.Security;
using VeriTag.Web.Services;

namespace VeriTag.Web.Controllers;

[ApiController]
[Route("api/customer")]
[Authorize(Roles = "KHACH_HANG")]
public sealed class CustomerController : ControllerBase
{
    private readonly VeriTagDbContext _db;
    private readonly TokenService _tokenService;
    private readonly CodeGeneratorService _codeGenerator;
    private readonly PrivacyService _privacyService;
    private readonly AuditService _auditService;

    public CustomerController(
        VeriTagDbContext db,
        TokenService tokenService,
        CodeGeneratorService codeGenerator,
        PrivacyService privacyService,
        AuditService auditService)
    {
        _db = db;
        _tokenService = tokenService;
        _codeGenerator = codeGenerator;
        _privacyService = privacyService;
        _auditService = auditService;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfileAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var account = await _db.TaiKhoans
            .AsNoTracking()
            .Include(a => a.ViDiem)
            .FirstOrDefaultAsync(a => a.Id == userId.Value, cancellationToken);

        if (account is null)
        {
            return Unauthorized();
        }

        var scans = await _db.LichSuQuets
            .AsNoTracking()
            .Include(s => s.Tem)
                .ThenInclude(t => t.LoSanPham)
                    .ThenInclude(l => l.SanPham)
            .Where(s => s.KhachHangId == userId.Value)
            .OrderByDescending(s => s.ThoiGian)
            .Take(50)
            .ToListAsync(cancellationToken);

        var soMaDaQuet = await _db.LichSuQuets
            .Where(s => s.KhachHangId == userId.Value)
            .Select(s => s.TemId)
            .Distinct()
            .CountAsync(cancellationToken);

        var soSanPham = await _db.LichSuQuets
            .Where(s => s.KhachHangId == userId.Value)
            .Select(s => s.Tem.LoSanPham.SanPhamId)
            .Distinct()
            .CountAsync(cancellationToken);

        var pointHistory = await _db.LichSuTichDiems
            .AsNoTracking()
            .Include(p => p.Tem)
            .Where(p => p.TaiKhoanId == userId.Value)
            .OrderByDescending(p => p.ThoiGian)
            .Take(50)
            .Select(p => new
            {
                p.Id,
                maTem = p.Tem != null ? p.Tem.MaTem : null,
                p.LoaiGiaoDich,
                p.SoDiem,
                p.MoTa,
                p.ThoiGian
            })
            .ToListAsync(cancellationToken);

        var vouchers = await _db.EvoucherKhachHangs
            .AsNoTracking()
            .Include(v => v.QuaTang)
            .Include(v => v.DaiLyXacNhan)
            .Where(v => v.TaiKhoanId == userId.Value)
            .OrderByDescending(v => v.NgayPhatHanh)
            .Select(v => new
            {
                v.Id,
                v.MaVoucher,
                tenQua = v.QuaTang.TenQua,
                loaiQua = v.QuaTang.LoaiQua,
                giaTriHienThi = v.QuaTang.GiaTriHienThi,
                v.TrangThai,
                daiLyXacNhan = v.DaiLyXacNhan != null ? v.DaiLyXacNhan.TenDonVi : null,
                v.NgayPhatHanh,
                v.NgayHetHan,
                v.ThoiGianSuDung
            })
            .ToListAsync(cancellationToken);

        var warrantyClaims = await _db.YeuCauBaoHanhs
            .AsNoTracking()
            .Include(c => c.BaoHanh)
                .ThenInclude(b => b.Tem)
                    .ThenInclude(t => t.LoSanPham)
                        .ThenInclude(l => l.SanPham)
            .Where(c => c.TaiKhoanId == userId.Value || c.BaoHanh.KhachHangId == userId.Value)
            .OrderByDescending(c => c.NgayTao)
            .Select(c => new
            {
                c.Id,
                c.MaYeuCau,
                maTem = c.BaoHanh.Tem.MaTem,
                tenSanPham = c.BaoHanh.Tem.LoSanPham.SanPham.TenSanPham,
                c.MoTaLoi,
                c.DiemBaoHanh,
                c.TrangThai,
                c.GhiChuXuLy,
                c.NgayTao,
                c.NgayCapNhat
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            taiKhoan = new
            {
                account.Id,
                account.Email,
                account.HoTen,
                sdtChe = string.IsNullOrWhiteSpace(account.SoDienThoai) ? null : _privacyService.MaskPhone(account.SoDienThoai)
            },
            thongKe = new
            {
                soMaDaQuet,
                soSanPham,
                diemHienCo = account.ViDiem?.DiemHienCo ?? 0,
                tongDiemDaNhan = account.ViDiem?.TongDiemDaNhan ?? 0,
                soEvoucher = vouchers.Count,
                soEvoucherChuaDung = vouchers.Count(v => v.TrangThai == "CHUA_DUNG")
            },
            lichSuQuet = scans.Select(s => new
            {
                s.Id,
                maTem = s.Tem.MaTem,
                tenSanPham = s.Tem.LoSanPham.SanPham.TenSanPham,
                soLo = s.Tem.LoSanPham.SoLo,
                s.KhuVuc,
                s.KetQuaQuet,
                s.ThoiGian
            }),
            lichSuDiem = pointHistory,
            viEvoucher = vouchers,
            yeuCauBaoHanh = warrantyClaims
        });
    }

    [HttpPost("points/claim")]
    public async Task<IActionResult> ClaimPointsAsync(
        [FromBody] ClaimPointsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        int? targetTemId = null;
        string? normalizedCode = null;
        var hasValidVerificationToken = false;

        if (!string.IsNullOrWhiteSpace(request.VerificationToken))
        {
            var validated = _tokenService.ValidateVerificationToken(request.VerificationToken);
            if (validated is null)
            {
                return Unauthorized(new { message = "VerificationToken không hợp lệ hoặc đã hết hạn." });
            }

            targetTemId = validated.Value.TemId;
            normalizedCode = validated.Value.MaTem;
            hasValidVerificationToken = true;
        }
        else if (!string.IsNullOrWhiteSpace(request.MaTem))
        {
            normalizedCode = request.MaTem.Trim().ToUpperInvariant();
        }
        else
        {
            return BadRequest(new { message = "Cần cung cấp verificationToken hoặc maTem đã xác thực." });
        }

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            var tag = targetTemId.HasValue
                ? await _db.TemXacThucs
                    .Include(t => t.LoSanPham)
                        .ThenInclude(l => l.SanPham)
                    .FirstOrDefaultAsync(t => t.Id == targetTemId.Value, cancellationToken)
                : await _db.TemXacThucs
                    .Include(t => t.LoSanPham)
                        .ThenInclude(l => l.SanPham)
                    .FirstOrDefaultAsync(t => t.MaTem == normalizedCode, cancellationToken);

            if (tag is null)
            {
                return NotFound(new { message = "Không tìm thấy mã tem." });
            }

            if (tag.TrangThai == "BI_KHOA" || tag.TrangThai == "THU_HOI" || tag.TrangThai == "CHUA_KICH_HOAT")
            {
                return BadRequest(new { message = "Tem không ở trạng thái hợp lệ để tích điểm." });
            }

            if (!hasValidVerificationToken && tag.SoLanXacThucPin <= 0)
            {
                return BadRequest(new { message = "Vui lòng nhập mã PIN 6 số lớp cào để xác thực tem trước khi nhận điểm." });
            }

            var points = tag.LoSanPham.SanPham.DiemThuong;
            if (points <= 0)
            {
                return BadRequest(new { message = "Sản phẩm này không áp dụng tích điểm thưởng." });
            }

            var alreadyClaimed = await _db.LichSuTichDiems.AnyAsync(
                x => x.TemId == tag.Id && x.LoaiGiaoDich == "CONG_QUET_TEM",
                cancellationToken);
            if (alreadyClaimed)
            {
                return Conflict(new { message = "Tem này đã được cộng điểm thưởng trước đó." });
            }

            var wallet = await _db.ViDiemKhachHangs
                .FirstOrDefaultAsync(w => w.TaiKhoanId == userId.Value, cancellationToken);
            var now = DateTime.UtcNow;

            if (wallet is null)
            {
                wallet = new ViDiemKhachHang
                {
                    TaiKhoanId = userId.Value,
                    DiemHienCo = points,
                    TongDiemDaNhan = points,
                    NgayCapNhat = now
                };
                _db.ViDiemKhachHangs.Add(wallet);
            }
            else
            {
                wallet.DiemHienCo += points;
                wallet.TongDiemDaNhan += points;
                wallet.NgayCapNhat = now;
            }

            _db.LichSuTichDiems.Add(new LichSuTichDiem
            {
                TaiKhoanId = userId.Value,
                TemId = tag.Id,
                LoaiGiaoDich = "CONG_QUET_TEM",
                SoDiem = points,
                MoTa = $"Cộng điểm xác thực tem {tag.MaTem} ({tag.LoSanPham.SanPham.TenSanPham}).",
                ThoiGian = now
            });

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return Ok(new
            {
                message = $"Cộng thành công {points} điểm thưởng.",
                maTem = tag.MaTem,
                diemCong = points,
                diemHienCo = wallet.DiemHienCo,
                tongDiemDaNhan = wallet.TongDiemDaNhan
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            return Conflict(new { message = "Tem này đã được cộng điểm thưởng trước đó (ràng buộc duy nhất)." });
        }
    }

    [HttpPost("rewards/{rewardId:int}/redeem")]
    public async Task<ActionResult<RedeemRewardResponse>> RedeemRewardAsync(
        int rewardId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var reward = await _db.QuaTangVouchers
            .FirstOrDefaultAsync(r => r.Id == rewardId && r.DangHoatDong, cancellationToken);
        if (reward is null)
        {
            return NotFound(new { message = "Quà tặng / E-Voucher không tồn tại hoặc đã ngừng áp dụng." });
        }

        if (reward.TonKho <= 0)
        {
            return Conflict(new { message = "Quà tặng này đã hết tồn kho." });
        }

        var wallet = await _db.ViDiemKhachHangs
            .FirstOrDefaultAsync(w => w.TaiKhoanId == userId.Value, cancellationToken);
        if (wallet is null || wallet.DiemHienCo < reward.DiemCanDoi)
        {
            return BadRequest(new
            {
                message = "Số điểm hiện có không đủ để đổi quà này.",
                diemHienCo = wallet?.DiemHienCo ?? 0,
                diemCanDoi = reward.DiemCanDoi
            });
        }

        string voucherCode;
        do
        {
            voucherCode = _codeGenerator.GenerateVoucherCode();
        } while (await _db.EvoucherKhachHangs.AnyAsync(v => v.MaVoucher == voucherCode, cancellationToken));

        wallet.DiemHienCo -= reward.DiemCanDoi;
        wallet.NgayCapNhat = now;
        reward.TonKho -= 1;

        var voucher = new EvoucherKhachHang
        {
            MaVoucher = voucherCode,
            TaiKhoanId = userId.Value,
            QuaTangId = reward.Id,
            TrangThai = "CHUA_DUNG",
            NgayPhatHanh = now,
            NgayHetHan = now.AddDays(reward.HanSuDungNgay)
        };
        _db.EvoucherKhachHangs.Add(voucher);

        _db.LichSuTichDiems.Add(new LichSuTichDiem
        {
            TaiKhoanId = userId.Value,
            TemId = null,
            LoaiGiaoDich = "DOI_QUA",
            SoDiem = -reward.DiemCanDoi,
            MoTa = $"Đổi {reward.DiemCanDoi} điểm lấy {reward.TenQua} (mã {voucherCode}).",
            ThoiGian = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            userId.Value, "KHACH_HANG", "REDEEM_REWARD", "EVOUCHER_KHACH_HANG", voucherCode,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Đổi quà #{reward.Id} ({reward.TenQua}) trừ {reward.DiemCanDoi} điểm.",
            cancellationToken);

        return Ok(new RedeemRewardResponse(
            MaVoucher: voucher.MaVoucher,
            TenQua: reward.TenQua,
            GiaTriHienThi: reward.GiaTriHienThi,
            DiemDaTru: reward.DiemCanDoi,
            DiemConLai: wallet.DiemHienCo,
            TrangThai: voucher.TrangThai,
            NgayHetHan: voucher.NgayHetHan));
    }
}
