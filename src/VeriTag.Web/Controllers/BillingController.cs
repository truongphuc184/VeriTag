using System.Data;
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
[Route("api/billing")]
public sealed class BillingController : ControllerBase
{
    private static readonly HashSet<string> ValidPaymentMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "CHUYEN_KHOAN", "THE_NOI_DIA", "VI_DIEN_TU"
    };

    private readonly VeriTagDbContext _db;
    private readonly PrivacyService _privacyService;
    private readonly AuditService _auditService;

    public BillingController(VeriTagDbContext db, PrivacyService privacyService, AuditService auditService)
    {
        _db = db;
        _privacyService = privacyService;
        _auditService = auditService;
    }

    [HttpGet("prefill")]
    [Authorize]
    public async Task<IActionResult> GetPrefillAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var acc = await _db.TaiKhoans
            .AsNoTracking()
            .Include(a => a.DoiTac)
            .FirstOrDefaultAsync(a => a.Id == userId.Value, cancellationToken);

        if (acc is null) return NotFound();

        return Ok(new
        {
            hoTen = acc.HoTen,
            email = acc.Email,
            soDienThoai = acc.DoiTac?.SoDienThoaiLienHe ?? acc.SoDienThoai,
            tenDonViMua = acc.DoiTac?.TenDonVi ?? acc.HoTen,
            maSoThueMua = acc.DoiTac?.MaSoThue ?? "",
            diaChiMua = acc.DoiTac?.DiaChi ?? "",
            goiHienTai = acc.DoiTac?.GoiDichVu,
            vaiTro = acc.VaiTro,
            laDoiTac = acc.DoiTac is not null,
            hanMucMaQr = acc.DoiTac?.HanMucMaQr ?? 0,
            soMaDaDung = acc.DoiTac?.SoMaDaDung ?? 0,
            soMaConLai = acc.DoiTac?.SoMaConLai ?? 0
        });
    }

    [HttpPost("orders")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateOrderAsync(
        [FromBody] CreateServiceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var plan = request.GoiDichVu.Trim().ToUpperInvariant();
        var payMethod = request.PhuongThucThanhToan.Trim().ToUpperInvariant();
        if (!ValidPaymentMethods.Contains(payMethod))
        {
            return BadRequest(new { message = "Phương thức thanh toán không hợp lệ." });
        }

        if (!TryCalculatePlan(plan, request.SoLuongMa, request.KemInTem, out var spec, out var errorMsg))
        {
            return BadRequest(new { message = errorMsg });
        }

        var userId = User.GetUserId();
        int? doiTacId = null;
        if (userId is not null)
        {
            doiTacId = await _db.DoiTacs
                .AsNoTracking()
                .Where(d => d.TaiKhoanId == userId.Value)
                .Select(d => (int?)d.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var vatRate = 10;
        var vatAmount = Math.Round(spec.TamTinh * vatRate / 100m, 0, MidpointRounding.AwayFromZero);
        var total = spec.TamTinh + vatAmount;
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var nextNum = await _db.HoaDonDichVus.CountAsync(cancellationToken) + 1;
        string maHoaDon;
        string soHoaDon;
        do
        {
            soHoaDon = nextNum.ToString("D7");
            maHoaDon = $"HD-VT-{now.Year}-{nextNum:D4}";
            nextNum++;
        }
        while (await _db.HoaDonDichVus.AnyAsync(h => h.MaHoaDon == maHoaDon, cancellationToken));

        var invoice = new HoaDonDichVu
        {
            MaHoaDon = maHoaDon,
            KyHieuHoaDon = $"1C{now.Year % 100:D2}TVT",
            SoHoaDon = soHoaDon,
            TaiKhoanId = userId,
            DoiTacId = doiTacId,
            GoiDichVu = plan,
            TenGoiHienThi = spec.TenGoiHienThi,
            SoLuongMa = spec.SoLuongMa,
            KemInTem = spec.KemInTem,
            DonGiaMa = spec.DonGiaMa,
            TamTinh = spec.TamTinh,
            ThueSuatVat = vatRate,
            TienThueVat = vatAmount,
            TongThanhToan = total,
            TenDonViMua = request.TenDonViMua.Trim(),
            MaSoThueMua = string.IsNullOrWhiteSpace(request.MaSoThueMua) ? null : request.MaSoThueMua.Trim(),
            DiaChiMua = request.DiaChiMua.Trim(),
            EmailNhanHoaDon = request.EmailNhanHoaDon.Trim().ToLowerInvariant(),
            SdtLienHe = string.IsNullOrWhiteSpace(request.SdtLienHe) ? null : request.SdtLienHe.Trim(),
            PhuongThucThanhToan = payMethod,
            TrangThaiThanhToan = "CHO_THANH_TOAN",
            DaXuatHoaDon = false,
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim(),
            NgayTao = now
        };

        _db.HoaDonDichVus.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            userId, User.GetUserRole() ?? "KHACH_VANG_LAI", "CREATE_SERVICE_ORDER", "HOA_DON_DICH_VU", invoice.MaHoaDon,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Tạo đơn mua gói {invoice.GoiDichVu} ({invoice.SoLuongMa:N0} mã), tổng {invoice.TongThanhToan:N0}đ.",
            cancellationToken);

        await tx.CommitAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Đã tạo đơn mua gói dịch vụ. Vui lòng hoàn tất thanh toán để hệ thống tự động xuất hóa đơn GTGT.",
            invoice = MapInvoiceDto(invoice, includeFullContact: true),
            thongTinChuyenKhoan = new
            {
                nganHang = "Vietcombank — Chi nhánh Sở Giao Dịch Hà Nội",
                soTaiKhoan = "0011008868686",
                chuTaiKhoan = "CONG TY CO PHAN CONG NGHE VERITAG",
                soTien = invoice.TongThanhToan,
                noiDung = $"VERITAG {invoice.MaHoaDon}",
                qrPayload = $"VIETQR|VCB|0011008868686|{invoice.TongThanhToan:0}|VERITAG {invoice.MaHoaDon}"
            }
        });
    }

    [HttpPost("orders/{maHoaDon}/confirm-payment")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmPaymentAsync(
        string maHoaDon,
        [FromBody] ConfirmInvoicePaymentRequest? request,
        CancellationToken cancellationToken)
    {
        var code = maHoaDon.Trim().ToUpperInvariant();
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        var isAdmin = string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var invoice = await _db.HoaDonDichVus
            .Include(h => h.DoiTac)
            .FirstOrDefaultAsync(h => h.MaHoaDon == code, cancellationToken);

        if (invoice is null)
        {
            return NotFound(new { message = "Không tìm thấy đơn hàng / hóa đơn này." });
        }

        if (invoice.TaiKhoanId is not null)
        {
            if (!isAdmin && userId != invoice.TaiKhoanId)
            {
                return Forbid();
            }
        }
        else if (!isAdmin)
        {
            var confirmEmail = (request?.EmailXacNhan ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(confirmEmail) || confirmEmail != invoice.EmailNhanHoaDon)
            {
                return Forbid();
            }
        }

        if (invoice.TrangThaiThanhToan == "DA_HUY")
        {
            return Conflict(new { message = "Đơn hàng này đã bị hủy, không thể xác nhận thanh toán." });
        }

        if (invoice.TrangThaiThanhToan == "DA_THANH_TOAN")
        {
            return Ok(new
            {
                message = "Đơn hàng đã được thanh toán và xuất hóa đơn GTGT trước đó.",
                invoice = MapInvoiceDto(invoice, includeFullContact: true),
                hanMuc = invoice.DoiTac is null ? null : new
                {
                    hanMucMaQr = invoice.DoiTac.HanMucMaQr,
                    soMaDaDung = invoice.DoiTac.SoMaDaDung,
                    soMaConLai = invoice.DoiTac.SoMaConLai
                }
            });
        }

        var now = DateTime.UtcNow;

        invoice.TrangThaiThanhToan = "DA_THANH_TOAN";
        invoice.DaXuatHoaDon = true;
        invoice.NgayThanhToan = now;
        invoice.NgayXuatHoaDon = now;

        if (!string.IsNullOrWhiteSpace(request?.MaGiaoDich))
        {
            var notePrefix = string.IsNullOrWhiteSpace(invoice.GhiChu) ? "" : invoice.GhiChu + " | ";
            invoice.GhiChu = (notePrefix + "Mã GD: " + request.MaGiaoDich.Trim()).Trim();
            if (invoice.GhiChu.Length > 500) invoice.GhiChu = invoice.GhiChu[..500];
        }

        if (invoice.DoiTac is not null)
        {
            invoice.DoiTac.GoiDichVu = invoice.GoiDichVu;
            invoice.DoiTac.HanMucMaQr += invoice.SoLuongMa;
            if (invoice.GoiDichVu == "MUA_LE")
            {
                invoice.DoiTac.SoLuongMaDuKien = invoice.SoLuongMa;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var quotaAuditNote = invoice.DoiTac is not null
            ? $" Cộng +{invoice.SoLuongMa:N0} mã QR vào hạn mức đối tác (còn lại {invoice.DoiTac.SoMaConLai:N0}/{invoice.DoiTac.HanMucMaQr:N0})."
            : "";

        await _auditService.WriteAsync(
            userId, role ?? "KHACH_VANG_LAI", "CONFIRM_INVOICE_PAYMENT", "HOA_DON_DICH_VU", invoice.MaHoaDon,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Xác nhận thanh toán & xuất hóa đơn GTGT số {invoice.SoHoaDon} ({invoice.TongThanhToan:N0}đ).{quotaAuditNote}",
            cancellationToken);

        await tx.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = invoice.DoiTac is not null
                ? $"Thanh toán thành công! Đã cộng +{invoice.SoLuongMa:N0} mã QR vào hạn mức và phát hành hóa đơn GTGT."
                : "Thanh toán thành công! Hóa đơn GTGT điện tử đã được phát hành.",
            invoice = MapInvoiceDto(invoice, includeFullContact: true),
            hanMuc = invoice.DoiTac is null ? null : new
            {
                hanMucMaQr = invoice.DoiTac.HanMucMaQr,
                soMaDaDung = invoice.DoiTac.SoMaDaDung,
                soMaConLai = invoice.DoiTac.SoMaConLai
            }
        });
    }

    [HttpPost("orders/{maHoaDon}/cancel")]
    [AllowAnonymous]
    public async Task<IActionResult> CancelOrderAsync(
        string maHoaDon,
        [FromBody] CancelInvoiceOrderRequest? request,
        CancellationToken cancellationToken)
    {
        var code = maHoaDon.Trim().ToUpperInvariant();
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        var isAdmin = string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var invoice = await _db.HoaDonDichVus
            .FirstOrDefaultAsync(h => h.MaHoaDon == code, cancellationToken);

        if (invoice is null)
        {
            return NotFound(new { message = "Không tìm thấy đơn hàng / hóa đơn này." });
        }

        if (invoice.TaiKhoanId is not null)
        {
            if (!isAdmin && userId != invoice.TaiKhoanId)
            {
                return Forbid();
            }
        }
        else if (!isAdmin)
        {
            var confirmEmail = (request?.EmailXacNhan ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(confirmEmail) || confirmEmail != invoice.EmailNhanHoaDon)
            {
                return Forbid();
            }
        }

        if (invoice.TrangThaiThanhToan == "DA_THANH_TOAN")
        {
            return Conflict(new { message = "Đơn hàng đã thanh toán và phát hành hóa đơn GTGT, không thể hủy." });
        }

        if (invoice.TrangThaiThanhToan == "DA_HUY")
        {
            return Ok(new
            {
                message = "Đơn hàng này đã được hủy trước đó.",
                invoice = MapInvoiceDto(invoice, includeFullContact: true)
            });
        }

        invoice.TrangThaiThanhToan = "DA_HUY";
        var lyDo = request?.LyDo?.Trim();
        if (!string.IsNullOrWhiteSpace(lyDo))
        {
            var prefix = string.IsNullOrWhiteSpace(invoice.GhiChu) ? "" : invoice.GhiChu + " | ";
            var combined = (prefix + "Hủy đơn: " + lyDo).Trim();
            invoice.GhiChu = combined.Length > 500 ? combined[..500] : combined;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            userId, role ?? "KHACH_VANG_LAI", "CANCEL_SERVICE_ORDER", "HOA_DON_DICH_VU", invoice.MaHoaDon,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Hủy đơn mua gói {invoice.MaHoaDon} ({invoice.GoiDichVu}, {invoice.SoLuongMa:N0} mã).{(string.IsNullOrWhiteSpace(lyDo) ? "" : " Lý do: " + lyDo)}",
            cancellationToken);

        await tx.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = $"Đã hủy đơn {invoice.MaHoaDon}.",
            invoice = MapInvoiceDto(invoice, includeFullContact: true)
        });
    }

    [HttpGet("invoices/{maHoaDon}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetInvoiceAsync(string maHoaDon, CancellationToken cancellationToken)
    {
        var code = maHoaDon.Trim().ToUpperInvariant();
        var invoice = await _db.HoaDonDichVus
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.MaHoaDon == code, cancellationToken);

        if (invoice is null)
        {
            return NotFound(new { message = "Không tìm thấy hóa đơn với mã " + code });
        }

        var userId = User.GetUserId();
        var isAdmin = string.Equals(User.GetUserRole(), "ADMIN", StringComparison.OrdinalIgnoreCase);
        var isOwner = userId is not null && invoice.TaiKhoanId == userId;

        return Ok(new
        {
            donViBan = new
            {
                tenDonVi = "CÔNG TY CỔ PHẦN CÔNG NGHỆ VERITAG",
                maSoThue = "0109886868",
                diaChi = "Tầng 8, Tòa nhà Công nghệ VeriTag, Cầu Giấy, TP. Hà Nội",
                dienThoai = "1900 8868",
                website = "veritag.vn",
                soTaiKhoan = "0011008868686 — Vietcombank Sở Giao Dịch Hà Nội"
            },
            invoice = MapInvoiceDto(invoice, includeFullContact: isAdmin || isOwner)
        });
    }

    [HttpGet("my-invoices")]
    [Authorize]
    public async Task<IActionResult> GetMyInvoicesAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null) return Unauthorized();

        DoiTac? currentPartner = null;
        IQueryable<HoaDonDichVu> query = _db.HoaDonDichVus.AsNoTracking();
        if (!string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            currentPartner = await _db.DoiTacs
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.TaiKhoanId == userId.Value, cancellationToken);

            var doiTacId = currentPartner?.Id;
            query = query.Where(h => h.TaiKhoanId == userId.Value || (doiTacId != null && h.DoiTacId == doiTacId));
        }

        var rows = await query
            .OrderByDescending(h => h.NgayTao)
            .Take(200)
            .ToListAsync(cancellationToken);

        var items = rows.Select(h => MapInvoiceDto(h, includeFullContact: true)).ToList();
        var paidTotal = rows.Where(h => h.TrangThaiThanhToan == "DA_THANH_TOAN").Sum(h => h.TongThanhToan);
        var paidCount = rows.Count(h => h.TrangThaiThanhToan == "DA_THANH_TOAN");
        var pendingCount = rows.Count(h => h.TrangThaiThanhToan == "CHO_THANH_TOAN");

        return Ok(new
        {
            tongDoanhThu = paidTotal,
            soDaThanhToan = paidCount,
            soChoThanhToan = pendingCount,
            hanMuc = currentPartner is null ? null : new
            {
                hanMucMaQr = currentPartner.HanMucMaQr,
                soMaDaDung = currentPartner.SoMaDaDung,
                soMaConLai = currentPartner.SoMaConLai
            },
            items
        });
    }

    private sealed record PlanCalculation(string TenGoiHienThi, int SoLuongMa, bool KemInTem, decimal DonGiaMa, decimal TamTinh);

    private static bool TryCalculatePlan(string plan, int? requestedQty, bool kemInTem, out PlanCalculation spec, out string errorMsg)
    {
        errorMsg = "";
        switch (plan)
        {
            case "MUA_LE":
                var qty = requestedQty ?? 1000;
                if (qty < 100 || qty > 5_000_000)
                {
                    spec = default!;
                    errorMsg = "Gói Mua lẻ yêu cầu số lượng từ 100 đến 5.000.000 mã.";
                    return false;
                }
                decimal basePrice = qty < 1000 ? 500m : (qty < 5000 ? 300m : (qty < 10_000 ? 200m : 120m));
                decimal unitPrice = basePrice + (kemInTem ? 150m : 0m);
                var suffix = kemInTem ? "kèm in tem vỡ phủ cào chống giả" : "xuất file mã QR điện tử";
                spec = new PlanCalculation(
                    $"Mua lẻ mã QR VeriTag ({qty:N0} mã — {suffix})",
                    qty,
                    kemInTem,
                    unitPrice,
                    qty * unitPrice);
                return true;

            case "MINI_QR":
                spec = new PlanCalculation("Gói MINI QR — 50.000 mã QR chống giả điện tử", 50_000, false, 70m, 3_500_000m);
                return true;

            case "BRAND_QR":
                spec = new PlanCalculation("Gói BRAND QR — 100.000 mã QR chống giả + Bảo hành 3 bước", 100_000, false, 80m, 8_000_000m);
                return true;

            case "GROWTH_QR":
                spec = new PlanCalculation("Gói GROWTH QR — 300.000 mã QR chống giả + Bảo hành 3 bước & E-Voucher", 300_000, false, 40m, 12_000_000m);
                return true;

            case "DISTRIBUTION_QR":
                spec = new PlanCalculation("Gói DISTRIBUTION QR — 1.000.000 mã QR + Quản trị phân phối đa cấp", 1_000_000, false, 30m, 30_000_000m);
                return true;

            default:
                spec = default!;
                errorMsg = "Gói dịch vụ không hợp lệ. Chỉ hỗ trợ MUA_LE, MINI_QR, BRAND_QR, GROWTH_QR, DISTRIBUTION_QR.";
                return false;
        }
    }

    private object MapInvoiceDto(HoaDonDichVu h, bool includeFullContact) => new
    {
        id = h.Id,
        maHoaDon = h.MaHoaDon,
        kyHieuHoaDon = h.KyHieuHoaDon,
        soHoaDon = h.SoHoaDon,
        goiDichVu = h.GoiDichVu,
        tenGoiHienThi = h.TenGoiHienThi,
        soLuongMa = h.SoLuongMa,
        kemInTem = h.KemInTem,
        donGiaMa = h.DonGiaMa,
        tamTinh = h.TamTinh,
        thueSuatVat = h.ThueSuatVat,
        tienThueVat = h.TienThueVat,
        tongThanhToan = h.TongThanhToan,
        tenDonViMua = h.TenDonViMua,
        maSoThueMua = h.MaSoThueMua,
        diaChiMua = h.DiaChiMua,
        emailNhanHoaDon = includeFullContact ? h.EmailNhanHoaDon : MaskEmail(h.EmailNhanHoaDon),
        sdtLienHe = includeFullContact ? h.SdtLienHe : _privacyService.MaskPhone(h.SdtLienHe),
        phuongThucThanhToan = h.PhuongThucThanhToan,
        trangThaiThanhToan = h.TrangThaiThanhToan,
        daXuatHoaDon = h.DaXuatHoaDon,
        ngayThanhToan = h.NgayThanhToan,
        ngayXuatHoaDon = h.NgayXuatHoaDon,
        ghiChu = h.GhiChu,
        ngayTao = h.NgayTao
    };

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 2) return "***" + (at >= 0 ? email[at..] : "");
        return email[..2] + "***" + email[at..];
    }
}
