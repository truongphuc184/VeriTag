using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.DTOs;
using VeriTag.Web.Entities;
using VeriTag.Web.Security;
using VeriTag.Web.Services;

namespace VeriTag.Web.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private static readonly HashSet<string> ValidPartnerTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "DOANH_NGHIEP_SX", "NHA_PHAN_PHOI", "DAI_LY_BAN_LE"
    };

    private static readonly HashSet<string> ValidServicePackages = new(StringComparer.OrdinalIgnoreCase)
    {
        "MUA_LE", "MINI_QR", "BRAND_QR", "GROWTH_QR", "DISTRIBUTION_QR"
    };

    private readonly VeriTagDbContext _db;
    private readonly PasswordHasher _passwordHasher;
    private readonly TokenService _tokenService;
    private readonly PrivacyService _privacyService;
    private readonly AuditService _auditService;

    public AuthController(
        VeriTagDbContext db,
        PasswordHasher passwordHasher,
        TokenService tokenService,
        PrivacyService privacyService,
        AuditService auditService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _privacyService = privacyService;
        _auditService = auditService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await _db.TaiKhoans
            .Include(a => a.DoiTac)
            .FirstOrDefaultAsync(a => a.Email == email, cancellationToken);

        if (account is null || !_passwordHasher.VerifyPassword(request.MatKhau, account.MatKhauHash))
        {
            return Unauthorized(new { message = "Email hoặc mật khẩu không chính xác." });
        }

        if (!account.DangHoatDong)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Tài khoản đang bị tạm khóa." });
        }

        if (account.BatMfa)
        {
            if (string.IsNullOrWhiteSpace(request.OtpCode))
            {
                return Unauthorized(new { message = "Tài khoản yêu cầu mã OTP 6 số (MFA).", yeuCauMfa = true });
            }

            if (!TotpHelper.VerifyOtp(account.MfaSecret, request.OtpCode))
            {
                return Unauthorized(new { message = "Mã OTP 6 số không hợp lệ hoặc đã hết hạn.", yeuCauMfa = true });
            }
        }

        var token = _tokenService.CreateAccessToken(account, account.DoiTac);
        await _auditService.WriteAsync(
            account.Id, account.VaiTro, "LOGIN", "TAI_KHOAN", account.Id.ToString(),
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Đăng nhập thành công ({account.Email}).",
            cancellationToken);

        return Ok(new AuthResponse(
            AccessToken: token,
            TaiKhoanId: account.Id,
            Email: account.Email,
            HoTen: account.HoTen,
            VaiTro: account.VaiTro,
            DoiTacId: account.DoiTac?.Id,
            LoaiDoiTac: account.DoiTac?.LoaiDoiTac,
            DaDuyet: account.DoiTac?.DaDuyet));
    }

    [HttpPost("register-customer")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterCustomerAsync(
        [FromBody] RegisterCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.TaiKhoans.AnyAsync(a => a.Email == email, cancellationToken))
        {
            return Conflict(new { message = "Email đã được đăng ký trong hệ thống." });
        }

        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var account = new TaiKhoan
        {
            Email = email,
            MatKhauHash = _passwordHasher.HashPassword(request.MatKhau),
            HoTen = request.HoTen.Trim(),
            SoDienThoai = request.SoDienThoai?.Trim(),
            VaiTro = "KHACH_HANG",
            DangHoatDong = true,
            NgayTao = now,
            NgayCapNhat = now
        };
        _db.TaiKhoans.Add(account);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ViDiemKhachHangs.Add(new ViDiemKhachHang
        {
            TaiKhoanId = account.Id,
            DiemHienCo = 0,
            TongDiemDaNhan = 0,
            NgayCapNhat = now
        });
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        var token = _tokenService.CreateAccessToken(account);
        return Created(string.Empty, new AuthResponse(
            AccessToken: token,
            TaiKhoanId: account.Id,
            Email: account.Email,
            HoTen: account.HoTen,
            VaiTro: account.VaiTro,
            DoiTacId: null,
            LoaiDoiTac: null,
            DaDuyet: null));
    }

    [HttpPost("register-partner")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterPartnerAsync(
        [FromBody] RegisterPartnerRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var mst = request.MaSoThue.Trim();
        var loaiDoiTac = request.LoaiDoiTac.Trim().ToUpperInvariant();
        var goiDichVu = request.GoiDichVu.Trim().ToUpperInvariant();

        if (!ValidPartnerTypes.Contains(loaiDoiTac))
        {
            return BadRequest(new { message = "loaiDoiTac không hợp lệ. Chỉ chấp nhận DOANH_NGHIEP_SX, NHA_PHAN_PHOI, DAI_LY_BAN_LE." });
        }

        if (!ValidServicePackages.Contains(goiDichVu))
        {
            return BadRequest(new { message = "goiDichVu không hợp lệ. Chỉ chấp nhận MUA_LE, MINI_QR, BRAND_QR, GROWTH_QR, DISTRIBUTION_QR." });
        }

        if (request.SoLuongMaDuKien.HasValue && request.SoLuongMaDuKien.Value < 100)
        {
            return BadRequest(new { message = "Số lượng mã dự kiến khi mua lẻ tối thiểu là 100 mã." });
        }

        if (await _db.TaiKhoans.AnyAsync(a => a.Email == email, cancellationToken))
        {
            return Conflict(new { message = "Email đã tồn tại trong hệ thống." });
        }

        if (await _db.DoiTacs.AnyAsync(d => d.MaSoThue == mst, cancellationToken))
        {
            return Conflict(new { message = "Mã số thuế đã được đăng ký bởi đối tác khác." });
        }

        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var account = new TaiKhoan
        {
            Email = email,
            MatKhauHash = _passwordHasher.HashPassword(request.MatKhau),
            HoTen = request.HoTen.Trim(),
            SoDienThoai = request.SoDienThoai?.Trim(),
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now,
            NgayCapNhat = now
        };
        _db.TaiKhoans.Add(account);
        await _db.SaveChangesAsync(cancellationToken);

        var partner = new DoiTac
        {
            TaiKhoanId = account.Id,
            TenDonVi = request.TenDonVi.Trim(),
            LoaiDoiTac = loaiDoiTac,
            MaSoThue = mst,
            GoiDichVu = goiDichVu,
            SoLuongMaDuKien = request.SoLuongMaDuKien,
            DaDuyet = false,
            ChoPhepBanChinhHang = false,
            TinhThanh = request.TinhThanh.Trim(),
            DiaChi = request.DiaChi.Trim(),
            SoDienThoaiLienHe = request.SoDienThoaiLienHe?.Trim(),
            MoTaGiaoHang = request.MoTaGiaoHang?.Trim(),
            HoSoPhapLy = request.HoSoPhapLy?.Trim(),
            NgayTao = now
        };
        _db.DoiTacs.Add(partner);
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Created(string.Empty, new
        {
            message = "Đăng ký đối tác thành công. Hồ sơ đang chờ quản trị viên xét duyệt.",
            taiKhoanId = account.Id,
            doiTacId = partner.Id,
            email = account.Email,
            tenDonVi = partner.TenDonVi,
            loaiDoiTac = partner.LoaiDoiTac,
            goiDichVu = partner.GoiDichVu,
            soLuongMaDuKien = partner.SoLuongMaDuKien,
            daDuyet = partner.DaDuyet
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> MeAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var account = await _db.TaiKhoans
            .AsNoTracking()
            .Include(a => a.DoiTac)
            .FirstOrDefaultAsync(a => a.Id == userId.Value, cancellationToken);

        if (account is null)
        {
            return Unauthorized();
        }

        return Ok(new MeResponse(
            TaiKhoanId: account.Id,
            Email: account.Email,
            HoTen: account.HoTen,
            SoDienThoaiChe: string.IsNullOrWhiteSpace(account.SoDienThoai) ? null : _privacyService.MaskPhone(account.SoDienThoai),
            VaiTro: account.VaiTro,
            BatMfa: account.BatMfa,
            DoiTacId: account.DoiTac?.Id,
            TenDonVi: account.DoiTac?.TenDonVi,
            LoaiDoiTac: account.DoiTac?.LoaiDoiTac,
            GoiDichVu: account.DoiTac?.GoiDichVu,
            DaDuyet: account.DoiTac?.DaDuyet,
            ChoPhepBanChinhHang: account.DoiTac?.ChoPhepBanChinhHang));
    }
}
