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
[Route("api/admin")]
[Authorize(Roles = "ADMIN")]
public sealed class AdminController : ControllerBase
{
    private static readonly HashSet<string> ValidRewardTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "VOUCHER", "THE_CAO", "SAN_PHAM"
    };

    private static readonly HashSet<string> ValidAlertStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "MOI", "DANG_KIEM_TRA", "DA_XU_LY", "BO_QUA"
    };

    private static readonly HashSet<string> ValidComplaintStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "MOI_TIEP_NHAN", "DANG_XAC_MINH", "DA_XU_LY", "TU_CHOI"
    };

    private readonly VeriTagDbContext _db;
    private readonly CodeGeneratorService _codeGenerator;
    private readonly PinHashService _pinHashService;
    private readonly PrivacyService _privacyService;
    private readonly AuditService _auditService;
    private readonly IHostEnvironment _environment;

    public AdminController(
        VeriTagDbContext db,
        CodeGeneratorService codeGenerator,
        PinHashService pinHashService,
        PrivacyService privacyService,
        AuditService auditService,
        IHostEnvironment environment)
    {
        _db = db;
        _codeGenerator = codeGenerator;
        _pinHashService = pinHashService;
        _privacyService = privacyService;
        _auditService = auditService;
        _environment = environment;
    }

    [HttpGet("demo-print-sheet")]
    public async Task<IActionResult> GetDemoPrintSheetAsync(CancellationToken cancellationToken)
    {
        var demoLotCodes = new[] { "SL2610-01", "TS2610-02", "MQ2610-01", "MQ2611-02" };
        var tags = await _db.TemXacThucs
            .AsNoTracking()
            .Include(t => t.LoSanPham).ThenInclude(l => l.SanPham)
            .Include(t => t.LoSanPham).ThenInclude(l => l.DoanhNghiep)
            .Include(t => t.DongGoi)
            .Include(t => t.DonViHienTai)
            .Where(t => demoLotCodes.Contains(t.LoSanPham.SoLo))
            .OrderBy(t => t.LoId)
            .ThenBy(t => t.SoSeriTrongLo)
            .ToListAsync(cancellationToken);

        var isDev = _environment.IsDevelopment();
        var result = tags.Select(t => new
        {
            t.MaTem,
            t.SoSeriTrongLo,
            soLo = t.LoSanPham.SoLo,
            tenSanPham = t.LoSanPham.SanPham.TenSanPham,
            tenDoanhNghiep = t.LoSanPham.DoanhNghiep.TenDonVi,
            ngaySanXuat = t.LoSanPham.NgaySanXuat,
            hanSuDung = t.LoSanPham.HanSuDung,
            maVachEan13 = t.LoSanPham.SanPham.MaVachEan13,
            t.TrangThai,
            t.SoLuotQuet,
            maDongGoi = t.DongGoi?.MaDongGoi,
            donViHienTai = t.DonViHienTai?.TenDonVi,
            t.GhiChuDemo,
            // Chỉ tính PIN bộ demo trong môi trường Development cho Admin in thử; KHÔNG bao giờ lưu bản rõ PIN trong DB
            pin6So = isDev ? DemoDataSeeder.ComputeDeterministicDemoPin(t.LoSanPham.SoLo, t.SoSeriTrongLo) : null
        }).ToList();

        return Ok(result);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var startDate = DateTime.UtcNow.Date.AddDays(-6);

        var rawScans = await _db.LichSuQuets
            .AsNoTracking()
            .Where(s => s.ThoiGian >= startDate)
            .GroupBy(s => s.ThoiGian.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var scanMap = rawScans.ToDictionary(x => x.Date, x => x.Count);
        var chart7Days = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var d = startDate.AddDays(offset);
                return new { ngay = d.ToString("yyyy-MM-dd"), soLuotQuet = scanMap.GetValueOrDefault(d, 0) };
            })
            .ToList();

        var tagStats = await _db.TemXacThucs
            .AsNoTracking()
            .GroupBy(t => t.TrangThai)
            .Select(g => new { trangThai = g.Key, soLuong = g.Count() })
            .ToListAsync(cancellationToken);

        var alertStats = await _db.CanhBaoGianLans
            .AsNoTracking()
            .GroupBy(a => new { a.LoaiCanhBao, a.TrangThai })
            .Select(g => new { g.Key.LoaiCanhBao, g.Key.TrangThai, soLuong = g.Count() })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            kpi = new
            {
                tongTaiKhoan = await _db.TaiKhoans.CountAsync(cancellationToken),
                tongDoiTac = await _db.DoiTacs.CountAsync(cancellationToken),
                doiTacChoDuyet = await _db.DoiTacs.CountAsync(d => !d.DaDuyet, cancellationToken),
                tongSanPham = await _db.SanPhams.CountAsync(cancellationToken),
                tongLo = await _db.LoSanPhams.CountAsync(cancellationToken),
                loChoThamDinh = await _db.LoSanPhams.CountAsync(l => l.TrangThai == "CHO_THAM_DINH", cancellationToken),
                tongTem = await _db.TemXacThucs.CountAsync(cancellationToken),
                tongLuotQuet = await _db.LichSuQuets.CountAsync(cancellationToken),
                canhBaoMoi = await _db.CanhBaoGianLans.CountAsync(a => a.TrangThai == "MOI", cancellationToken),
                khieuNaiMoi = await _db.PhanAnhKhieuNais.CountAsync(c => c.TrangThai == "MOI_TIEP_NHAN", cancellationToken)
            },
            bieuDoQuet7Ngay = chart7Days,
            thongKeTrangThaiTem = tagStats,
            thongKeCanhBao = alertStats
        });
    }

    [HttpGet("partners")]
    public async Task<IActionResult> GetPartnersAsync([FromQuery] bool? daDuyet, CancellationToken cancellationToken)
    {
        var query = _db.DoiTacs
            .AsNoTracking()
            .Include(d => d.TaiKhoan)
            .AsQueryable();

        if (daDuyet.HasValue)
        {
            query = query.Where(d => d.DaDuyet == daDuyet.Value);
        }

        var list = await query.OrderBy(d => d.DaDuyet).ThenByDescending(d => d.NgayTao)
            .Select(d => new
            {
                d.Id,
                d.TaiKhoanId,
                email = d.TaiKhoan.Email,
                hoTen = d.TaiKhoan.HoTen,
                dangHoatDong = d.TaiKhoan.DangHoatDong,
                d.TenDonVi,
                d.LoaiDoiTac,
                d.MaSoThue,
                d.GoiDichVu,
                d.SoLuongMaDuKien,
                d.HanMucMaQr,
                d.SoMaDaDung,
                soMaConLai = d.HanMucMaQr > d.SoMaDaDung ? d.HanMucMaQr - d.SoMaDaDung : 0,
                d.DaDuyet,
                d.ChoPhepBanChinhHang,
                d.TinhThanh,
                d.DiaChi,
                d.SoDienThoaiLienHe,
                d.MoTaGiaoHang,
                d.HoSoPhapLy,
                d.NgayTao,
                d.NgayDuyet
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPatch("partners/{id:int}/approve")]
    public async Task<IActionResult> ApprovePartnerAsync(
        int id,
        [FromBody] ApprovePartnerRequest request,
        CancellationToken cancellationToken)
    {
        var partner = await _db.DoiTacs
            .Include(d => d.TaiKhoan)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (partner is null)
        {
            return NotFound(new { message = "Không tìm thấy đối tác." });
        }

        var now = DateTime.UtcNow;
        if (request.DaDuyet.HasValue)
        {
            partner.DaDuyet = request.DaDuyet.Value;
            if (request.DaDuyet.Value)
            {
                partner.NgayDuyet ??= now;
            }
        }

        if (request.ChoPhepBanChinhHang.HasValue)
        {
            partner.ChoPhepBanChinhHang = request.ChoPhepBanChinhHang.Value;
        }

        if (request.DangHoatDong.HasValue)
        {
            partner.TaiKhoan.DangHoatDong = request.DangHoatDong.Value;
            partner.TaiKhoan.NgayCapNhat = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "ADMIN_APPROVE_PARTNER", "DOI_TAC", partner.Id.ToString(),
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Cập nhật đối tác {partner.TenDonVi}: daDuyet={partner.DaDuyet}, choPhepBanChinhHang={partner.ChoPhepBanChinhHang}, dangHoatDong={partner.TaiKhoan.DangHoatDong}. {request.GhiChu}".Trim(),
            cancellationToken);

        return Ok(new
        {
            message = "Cập nhật trạng thái đối tác thành công.",
            partner.Id,
            partner.TenDonVi,
            partner.DaDuyet,
            partner.ChoPhepBanChinhHang,
            dangHoatDong = partner.TaiKhoan.DangHoatDong
        });
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetBatchesAsync([FromQuery] string? trangThai, CancellationToken cancellationToken)
    {
        var query = _db.LoSanPhams
            .AsNoTracking()
            .Include(l => l.SanPham)
            .Include(l => l.DoanhNghiep)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            var tt = trangThai.Trim().ToUpperInvariant();
            query = query.Where(l => l.TrangThai == tt);
        }

        var list = await query.OrderByDescending(l => l.NgayTao)
            .Select(l => new
            {
                l.Id,
                l.SoLo,
                tenSanPham = l.SanPham.TenSanPham,
                tenDoanhNghiep = l.DoanhNghiep.TenDonVi,
                l.NgaySanXuat,
                l.HanSuDung,
                l.SoLuongTem,
                soTemDaSinh = l.Tems.Count(),
                hanMucMaQr = l.DoanhNghiep.HanMucMaQr,
                soMaDaDung = l.DoanhNghiep.SoMaDaDung,
                soMaConLai = l.DoanhNghiep.HanMucMaQr > l.DoanhNghiep.SoMaDaDung
                    ? l.DoanhNghiep.HanMucMaQr - l.DoanhNghiep.SoMaDaDung
                    : 0,
                l.TrangThai,
                l.GhiChu,
                l.NgayTao,
                l.NgayDuyet
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("batches/{id:int}/approve-and-generate")]
    public async Task<IActionResult> ApproveAndGenerateBatchAsync(
        int id,
        [FromBody] ApproveAndGenerateBatchRequest? request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var capDoTem = string.IsNullOrWhiteSpace(request?.CapDoTem) ? "Nâng cao (QR + Cào)" : request!.CapDoTem!.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var batch = await _db.LoSanPhams
            .Include(l => l.DoanhNghiep)
            .Include(l => l.DonViDongGois)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound(new { message = "Không tìm thấy lô sản phẩm." });
        }

        if (batch.TrangThai == "THU_HOI" || batch.TrangThai == "TU_CHOI")
        {
            return BadRequest(new { message = $"Không thể sinh mã cho lô đang ở trạng thái {batch.TrangThai}." });
        }

        var existingCount = await _db.TemXacThucs.CountAsync(t => t.LoId == batch.Id, cancellationToken);
        if (existingCount > 0)
        {
            return Conflict(new { message = $"Lô {batch.SoLo} đã được sinh {existingCount} mã tem trước đó. Bản rõ PIN chỉ trả về đúng 1 lần duy nhất." });
        }

        var countToGenerate = request?.SoLuongTem ?? batch.SoLuongTem;
        if (countToGenerate is < 1 or > 5000)
        {
            return BadRequest(new { message = "Số lượng tem cần sinh phải nằm trong khoảng 1..5000." });
        }

        if (batch.DoanhNghiep.SoMaConLai < countToGenerate)
        {
            return BadRequest(new
            {
                message = $"Doanh nghiệp {batch.DoanhNghiep.TenDonVi} chỉ còn {batch.DoanhNghiep.SoMaConLai:N0} mã QR trong hạn mức ({batch.DoanhNghiep.SoMaDaDung:N0}/{batch.DoanhNghiep.HanMucMaQr:N0}), không đủ để phát hành {countToGenerate:N0} tem. Doanh nghiệp cần mua thêm gói hoặc mua lẻ mã QR."
            });
        }

        // Phân bổ tem vào các đơn vị đóng gói lá (TO nếu có, ngược lại THUNG)
        var leafPackages = batch.DonViDongGois
            .Where(p => p.LoaiDongGoi == "TO")
            .OrderBy(p => p.Id)
            .ToList();
        if (leafPackages.Count == 0)
        {
            leafPackages = batch.DonViDongGois.OrderBy(p => p.Id).ToList();
        }

        var existingCodes = new HashSet<string>(
            await _db.TemXacThucs.AsNoTracking().Select(t => t.MaTem).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var newTags = new List<TemXacThuc>(countToGenerate);
        var printItems = new List<GeneratedStampPrintItem>(countToGenerate);

        for (var seri = 1; seri <= countToGenerate; seri++)
        {
            string code;
            do
            {
                code = _codeGenerator.GenerateTagCode();
            } while (!existingCodes.Add(code));

            var plainPin = _codeGenerator.GeneratePin6();
            var (salt, hash) = _pinHashService.HashPin(plainPin);

            DonViDongGoi? assignedPkg = leafPackages.Count > 0
                ? leafPackages[(seri - 1) % leafPackages.Count]
                : null;

            newTags.Add(new TemXacThuc
            {
                MaTem = code,
                LoId = batch.Id,
                DongGoiId = assignedPkg?.Id,
                SoSeriTrongLo = seri,
                CapDoTem = capDoTem,
                PinSalt = salt,
                PinHash = hash,
                TrangThai = "CHUA_KICH_HOAT",
                DonViHienTaiId = batch.DoanhNghiepId,
                NgayTao = now
            });

            printItems.Add(new GeneratedStampPrintItem(code, seri, plainPin, assignedPkg?.MaDongGoi));
        }

        batch.SoLuongTem = countToGenerate;
        batch.TrangThai = "DA_DUYET";
        batch.NgayDuyet = now;
        batch.DoanhNghiep.SoMaDaDung += countToGenerate;

        _db.TemXacThucs.AddRange(newTags);
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "APPROVE_AND_GENERATE_BATCH", "LO_SAN_PHAM", batch.SoLo,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Duyệt lô {batch.SoLo} và sinh {countToGenerate:N0} mã tem VT... (bản rõ PIN chỉ trả 1 lần để in). Trừ hạn mức đối tác, còn lại {batch.DoanhNghiep.SoMaConLai:N0}/{batch.DoanhNghiep.HanMucMaQr:N0} mã.",
            cancellationToken);

        return Ok(new
        {
            message = "Duyệt lô và sinh mã tem thành công. Lưu ý: Danh sách mã PIN 6 số dưới đây CHỈ trả về 1 lần duy nhất để xuất in ấn.",
            loId = batch.Id,
            soLo = batch.SoLo,
            trangThai = batch.TrangThai,
            soLuongDaSinh = printItems.Count,
            hanMucMaQr = batch.DoanhNghiep.HanMucMaQr,
            soMaDaDung = batch.DoanhNghiep.SoMaDaDung,
            hanMucConLai = batch.DoanhNghiep.SoMaConLai,
            items = printItems
        });
    }

    [HttpPost("batches/{id:int}/activate")]
    public async Task<IActionResult> ActivateBatchAsync(int id, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var batch = await _db.LoSanPhams
            .Include(l => l.DonViDongGois)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound(new { message = "Không tìm thấy lô sản phẩm." });
        }

        if (batch.TrangThai != "DA_DUYET")
        {
            return BadRequest(new { message = $"Chỉ có thể kích hoạt lô đang ở trạng thái DA_DUYET (hiện tại: {batch.TrangThai})." });
        }

        var tags = await _db.TemXacThucs
            .Where(t => t.LoId == batch.Id && t.TrangThai == "CHUA_KICH_HOAT")
            .ToListAsync(cancellationToken);

        if (tags.Count == 0)
        {
            return BadRequest(new { message = "Lô chưa có tem ở trạng thái CHUA_KICH_HOAT để kích hoạt." });
        }

        batch.TrangThai = "DA_KICH_HOAT";
        foreach (var tag in tags)
        {
            tag.TrangThai = "BINH_THUONG";
        }

        var targetPackages = batch.DonViDongGois.Where(d => d.LoaiDongGoi == "THUNG").ToList();
        if (targetPackages.Count > 0)
        {
            foreach (var pkg in targetPackages)
            {
                _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
                {
                    DongGoiId = pkg.Id,
                    HanhDong = "KICH_HOAT_LO_PHAT_HANH",
                    NhanXacThuc = "HE_THONG_XAC_NHAN",
                    DiaDiem = "Hệ thống VeriTag",
                    MoTa = $"Admin kích hoạt phát hành lô {batch.SoLo} ({tags.Count} tem).",
                    ThoiGian = now
                });
            }
        }
        else
        {
            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                TemId = tags[0].Id,
                HanhDong = "KICH_HOAT_LO_PHAT_HANH",
                NhanXacThuc = "HE_THONG_XAC_NHAN",
                DiaDiem = "Hệ thống VeriTag",
                MoTa = $"Admin kích hoạt phát hành lô {batch.SoLo} ({tags.Count} tem).",
                ThoiGian = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "ACTIVATE_BATCH", "LO_SAN_PHAM", batch.SoLo,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Kích hoạt phát hành lô {batch.SoLo} ({tags.Count} tem -> BINH_THUONG).",
            cancellationToken);

        return Ok(new
        {
            message = $"Đã kích hoạt lô {batch.SoLo} thành công.",
            batch.Id,
            batch.SoLo,
            batch.TrangThai,
            soTemKichHoat = tags.Count
        });
    }

    [HttpPost("batches/{id:int}/recall")]
    public async Task<IActionResult> RecallBatchAsync(
        int id,
        [FromBody] BatchRecallRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = User.GetUserId()!.Value;
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var batch = await _db.LoSanPhams
            .Include(l => l.DonViDongGois)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound(new { message = "Không tìm thấy lô sản phẩm." });
        }

        var tags = await _db.TemXacThucs.Where(t => t.LoId == batch.Id).ToListAsync(cancellationToken);
        batch.TrangThai = "THU_HOI";
        batch.GhiChu = request.LyDo.Trim();

        foreach (var tag in tags)
        {
            tag.TrangThai = "THU_HOI";
        }

        _db.LenhKhoaMoMas.Add(new LenhKhoaMoMa
        {
            LoId = batch.Id,
            HanhDong = "THU_HOI_LO",
            LyDo = request.LyDo.Trim(),
            AdminId = adminId,
            ThoiGian = now
        });

        var targetPackages = batch.DonViDongGois.Where(d => d.LoaiDongGoi == "THUNG").ToList();
        if (targetPackages.Count > 0)
        {
            foreach (var pkg in targetPackages)
            {
                _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
                {
                    DongGoiId = pkg.Id,
                    HanhDong = "THU_HOI_LO_KHAN_CAP",
                    NhanXacThuc = "HE_THONG_XAC_NHAN",
                    DiaDiem = "Toàn quốc",
                    MoTa = $"Thu hồi lô {batch.SoLo}: {request.LyDo.Trim()}",
                    ThoiGian = now
                });
            }
        }
        else if (tags.Count > 0)
        {
            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                TemId = tags[0].Id,
                HanhDong = "THU_HOI_LO_KHAN_CAP",
                NhanXacThuc = "HE_THONG_XAC_NHAN",
                DiaDiem = "Toàn quốc",
                MoTa = $"Thu hồi lô {batch.SoLo}: {request.LyDo.Trim()}",
                ThoiGian = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            adminId, "ADMIN", "RECALL_BATCH", "LO_SAN_PHAM", batch.SoLo,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Thu hồi khẩn cấp lô {batch.SoLo} ({tags.Count} tem). Lý do: {request.LyDo.Trim()}",
            cancellationToken);

        return Ok(new
        {
            message = $"Đã thu hồi khẩn cấp lô {batch.SoLo}.",
            batch.Id,
            batch.SoLo,
            batch.TrangThai,
            soTemThuHoi = tags.Count
        });
    }

    [HttpPost("batches/{id:int}/reject")]
    public async Task<IActionResult> RejectBatchAsync(
        int id,
        [FromBody] BatchRecallRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = User.GetUserId()!.Value;
        var lyDo = request.LyDo.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var batch = await _db.LoSanPhams
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound(new { message = "Không tìm thấy lô sản phẩm." });
        }

        if (batch.TrangThai != "CHO_THAM_DINH")
        {
            return BadRequest(new { message = $"Chỉ có thể từ chối lô đang chờ thẩm định (hiện tại: {batch.TrangThai})." });
        }

        var existingTags = await _db.TemXacThucs.CountAsync(t => t.LoId == batch.Id, cancellationToken);
        if (existingTags > 0)
        {
            return Conflict(new { message = $"Lô {batch.SoLo} đã được phát hành {existingTags} tem, không thể từ chối." });
        }

        batch.TrangThai = "TU_CHOI";
        var note = $"[Từ chối] {lyDo}";
        batch.GhiChu = note.Length > 500 ? note[..500] : note;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            adminId, "ADMIN", "REJECT_BATCH", "LO_SAN_PHAM", batch.SoLo,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Từ chối lô {batch.SoLo} ({batch.SoLuongTem:N0} tem), giải phóng hạn mức mã QR tạm giữ. Lý do: {lyDo}",
            cancellationToken);

        return Ok(new
        {
            message = $"Đã từ chối lô {batch.SoLo} và giải phóng {batch.SoLuongTem:N0} mã QR tạm giữ.",
            batch.Id,
            batch.SoLo,
            batch.TrangThai
        });
    }

    [HttpGet("stamps/lookup/{ma}")]
    public async Task<IActionResult> LookupStampOrPackageAsync(string ma, CancellationToken cancellationToken)
    {
        // KHÔNG tăng so_luot_quet, KHÔNG chèn LICH_SU_QUET, BẮT BUỘC ghi AUDIT_LOG (VIEW_ADMIN_LOOKUP)
        var code = ma.Trim().ToUpperInvariant();
        var adminId = User.GetUserId();
        var ipHash = _privacyService.HashIp(HttpContext.GetClientIp());

        var tag = await _db.TemXacThucs
            .AsNoTracking()
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.DoanhNghiep)
            .Include(t => t.DongGoi)
                .ThenInclude(d => d!.Cha)
            .Include(t => t.DonViHienTai)
            .Include(t => t.BaoHanh)
            .FirstOrDefaultAsync(t => t.MaTem == code, cancellationToken);

        if (tag is not null)
        {
            var pkgIds = new List<int>();
            if (tag.DongGoiId.HasValue)
            {
                pkgIds.Add(tag.DongGoiId.Value);
                if (tag.DongGoi?.ChaId.HasValue == true) pkgIds.Add(tag.DongGoi.ChaId.Value);
            }

            var journey = await _db.NhatKyHanhTrinhs.AsNoTracking()
                .Include(n => n.DonViThucHien)
                .Where(n => n.TemId == tag.Id || (n.DongGoiId.HasValue && pkgIds.Contains(n.DongGoiId.Value)))
                .OrderBy(n => n.ThoiGian)
                .Select(n => new
                {
                    n.Id, n.HanhDong, n.NhanXacThuc,
                    tenDonVi = n.DonViThucHien != null ? n.DonViThucHien.TenDonVi : null,
                    n.DiaDiem, n.MoTa, n.ThoiGian
                })
                .ToListAsync(cancellationToken);

            var handovers = await _db.ChiTietGiaoNhans.AsNoTracking()
                .Include(c => c.PhieuGiaoNhan).ThenInclude(p => p.BenGiao)
                .Include(c => c.PhieuGiaoNhan).ThenInclude(p => p.BenNhan)
                .Where(c => c.TemId == tag.Id || (c.DongGoiId.HasValue && pkgIds.Contains(c.DongGoiId.Value)))
                .Select(c => new
                {
                    c.PhieuGiaoNhan.MaPhieu,
                    benGiao = c.PhieuGiaoNhan.BenGiao.TenDonVi,
                    benNhan = c.PhieuGiaoNhan.BenNhan.TenDonVi,
                    trangThai = c.PhieuGiaoNhan.TrangThai,
                    c.PhieuGiaoNhan.NgayTao,
                    c.PhieuGiaoNhan.NgayXacNhan
                })
                .ToListAsync(cancellationToken);

            var alerts = await _db.CanhBaoGianLans.AsNoTracking()
                .Where(a => a.TemId == tag.Id || a.LoId == tag.LoId)
                .OrderByDescending(a => a.ThoiGianPhatHien)
                .Select(a => new { a.Id, a.LoaiCanhBao, a.MucDo, a.MoTa, a.TrangThai, a.ThoiGianPhatHien })
                .ToListAsync(cancellationToken);

            var complaints = await _db.PhanAnhKhieuNais.AsNoTracking()
                .Where(c => c.TemId == tag.Id)
                .OrderByDescending(c => c.NgayTao)
                .Select(c => new { c.MaTicket, c.LoaiPhanAnh, c.TieuDe, c.TrangThai, c.NgayTao })
                .ToListAsync(cancellationToken);

            var recentScans = await _db.LichSuQuets.AsNoTracking()
                .Where(s => s.TemId == tag.Id)
                .OrderByDescending(s => s.ThoiGian)
                .Take(20)
                .Select(s => new
                {
                    s.Id, s.KhachHangId, s.IpHash, s.DeviceHash,
                    s.ViDoLamTron, s.KinhDoLamTron, s.KhuVuc, s.KetQuaQuet, s.ThoiGian
                })
                .ToListAsync(cancellationToken);

            await _auditService.WriteAsync(
                adminId, "ADMIN", "VIEW_ADMIN_LOOKUP", "TEM_XAC_THUC", tag.MaTem, ipHash,
                $"Tra cứu nội bộ tem {tag.MaTem} (không tăng lượt quét).",
                cancellationToken);

            return Ok(new
            {
                loaiTraCuu = "TEM",
                tem = new
                {
                    tag.Id,
                    tag.MaTem,
                    tag.SoSeriTrongLo,
                    tag.CapDoTem,
                    tag.TrangThai,
                    tag.SoLuotQuet,
                    tag.LanQuetDauLuc,
                    tag.SoLanXacThucPin,
                    tag.LanXacThucPinDauLuc,
                    donViHienTai = tag.DonViHienTai?.TenDonVi,
                    maDongGoi = tag.DongGoi?.MaDongGoi,
                    maThungCha = tag.DongGoi?.Cha?.MaDongGoi,
                    tag.GhiChuDemo
                },
                lo = new
                {
                    tag.LoSanPham.Id,
                    tag.LoSanPham.SoLo,
                    tag.LoSanPham.TrangThai,
                    tag.LoSanPham.NgaySanXuat,
                    tag.LoSanPham.HanSuDung,
                    tenSanPham = tag.LoSanPham.SanPham.TenSanPham,
                    tenDoanhNghiep = tag.LoSanPham.DoanhNghiep.TenDonVi
                },
                baoHanh = tag.BaoHanh is null ? null : new
                {
                    tag.BaoHanh.HoTenKhach,
                    tag.BaoHanh.SdtChe,
                    tag.BaoHanh.KichHoatTaiCuaHang,
                    tag.BaoHanh.NgayKichHoat,
                    tag.BaoHanh.NgayHetHan
                },
                giaoNhan = handovers,
                hanhTrinh = journey,
                canhBao = alerts,
                phanAnh = complaints,
                luotQuetGanNhat = recentScans
            });
        }

        // Thử tìm theo mã đóng gói (THUNG / TO)
        var pkg = await _db.DonViDongGois
            .AsNoTracking()
            .Include(d => d.LoSanPham).ThenInclude(l => l.SanPham)
            .Include(d => d.Cha)
            .Include(d => d.Cons)
            .Include(d => d.DonViHienTai)
            .FirstOrDefaultAsync(d => d.MaDongGoi == code, cancellationToken);

        if (pkg is null)
        {
            await _auditService.WriteAsync(
                adminId, "ADMIN", "VIEW_ADMIN_LOOKUP", "UNKNOWN", code, ipHash,
                $"Tra cứu nội bộ mã {code} không tìm thấy.",
                cancellationToken);
            return NotFound(new { message = "Không tìm thấy mã tem hoặc mã Thùng/Tờ tương ứng." });
        }

        var childIds = pkg.Cons.Select(c => c.Id).ToList();
        var scopePkgIds = new List<int> { pkg.Id };
        scopePkgIds.AddRange(childIds);
        if (pkg.ChaId.HasValue) scopePkgIds.Add(pkg.ChaId.Value);

        var pkgTags = await _db.TemXacThucs.AsNoTracking()
            .Where(t => t.DongGoiId.HasValue && (t.DongGoiId == pkg.Id || childIds.Contains(t.DongGoiId.Value)))
            .OrderBy(t => t.SoSeriTrongLo)
            .Select(t => new { t.MaTem, t.SoSeriTrongLo, t.TrangThai, t.SoLuotQuet })
            .ToListAsync(cancellationToken);

        var pkgTagIds = await _db.TemXacThucs.AsNoTracking()
            .Where(t => t.DongGoiId.HasValue && (t.DongGoiId == pkg.Id || childIds.Contains(t.DongGoiId.Value)))
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        var pkgHandovers = await _db.ChiTietGiaoNhans.AsNoTracking()
            .Include(c => c.PhieuGiaoNhan).ThenInclude(p => p.BenGiao)
            .Include(c => c.PhieuGiaoNhan).ThenInclude(p => p.BenNhan)
            .Where(c => c.DongGoiId.HasValue && scopePkgIds.Contains(c.DongGoiId.Value))
            .Select(c => new
            {
                c.PhieuGiaoNhan.MaPhieu,
                benGiao = c.PhieuGiaoNhan.BenGiao.TenDonVi,
                benNhan = c.PhieuGiaoNhan.BenNhan.TenDonVi,
                trangThai = c.PhieuGiaoNhan.TrangThai,
                c.PhieuGiaoNhan.NgayTao,
                c.PhieuGiaoNhan.NgayXacNhan
            })
            .ToListAsync(cancellationToken);

        var pkgScans = await _db.LichSuQuets.AsNoTracking()
            .Where(s => pkgTagIds.Contains(s.TemId))
            .OrderByDescending(s => s.ThoiGian)
            .Take(20)
            .Select(s => new { s.Id, s.TemId, s.IpHash, s.DeviceHash, s.KhuVuc, s.KetQuaQuet, s.ThoiGian })
            .ToListAsync(cancellationToken);

        await _auditService.WriteAsync(
            adminId, "ADMIN", "VIEW_ADMIN_LOOKUP", "DON_VI_DONG_GOI", pkg.MaDongGoi, ipHash,
            $"Tra cứu nội bộ đơn vị đóng gói {pkg.MaDongGoi} (không tăng lượt quét).",
            cancellationToken);

        return Ok(new
        {
            loaiTraCuu = pkg.LoaiDongGoi,
            dongGoi = new
            {
                pkg.Id,
                pkg.MaDongGoi,
                pkg.LoaiDongGoi,
                maCha = pkg.Cha?.MaDongGoi,
                cacDonViCon = pkg.Cons.Select(c => new { c.MaDongGoi, c.LoaiDongGoi, c.SoLuongTem }),
                donViHienTai = pkg.DonViHienTai?.TenDonVi,
                pkg.SoLuongTem,
                pkg.GhiChu
            },
            lo = new
            {
                pkg.LoSanPham.Id,
                pkg.LoSanPham.SoLo,
                pkg.LoSanPham.TrangThai,
                tenSanPham = pkg.LoSanPham.SanPham.TenSanPham
            },
            danhSachTem = pkgTags,
            giaoNhan = pkgHandovers,
            luotQuetGanNhat = pkgScans
        });
    }

    [HttpPost("stamps/bulk-status")]
    public async Task<IActionResult> BulkStampStatusAsync(
        [FromBody] BulkStampStatusRequest request,
        CancellationToken cancellationToken)
    {
        var action = request.HanhDong.Trim().ToUpperInvariant();
        if (action is not ("KHOA_TEM" or "MO_KHOA_TEM"))
        {
            return BadRequest(new { message = "HanhDong phải là KHOA_TEM hoặc MO_KHOA_TEM." });
        }

        var codes = request.MaTems
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (codes.Count is < 1 or > 1000)
        {
            return BadRequest(new { message = "Số lượng mã tem mỗi lần xử lý phải từ 1 đến 1.000 mã." });
        }

        if (string.IsNullOrWhiteSpace(request.LyDo))
        {
            return BadRequest(new { message = "Lý do khóa/mở mã là bắt buộc." });
        }

        var adminId = User.GetUserId()!.Value;
        var now = DateTime.UtcNow;
        var targetState = action == "KHOA_TEM" ? "BI_KHOA" : "BINH_THUONG";

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var tags = await _db.TemXacThucs
            .Where(t => codes.Contains(t.MaTem))
            .ToListAsync(cancellationToken);

        if (tags.Count != codes.Count)
        {
            var foundSet = tags.Select(t => t.MaTem).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = codes.Where(c => !foundSet.Contains(c)).Take(20).ToList();
            return NotFound(new { message = "Một hoặc nhiều mã tem không tồn tại.", maKhongTonTai = missing });
        }

        foreach (var tag in tags)
        {
            tag.TrangThai = targetState;
            _db.LenhKhoaMoMas.Add(new LenhKhoaMoMa
            {
                TemId = tag.Id,
                LoId = tag.LoId,
                HanhDong = action,
                LyDo = request.LyDo.Trim(),
                AdminId = adminId,
                ThoiGian = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            adminId, "ADMIN", $"BULK_{action}", "TEM_XAC_THUC", $"{tags.Count} mã",
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Thực thi {action} cho {tags.Count} mã tem. Lý do: {request.LyDo.Trim()}",
            cancellationToken);

        return Ok(new
        {
            message = $"Đã cập nhật {tags.Count} mã tem sang trạng thái {targetState}.",
            hanhDong = action,
            soLuong = tags.Count,
            lyDo = request.LyDo.Trim()
        });
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> GetRewardsAsync(CancellationToken cancellationToken)
    {
        var list = await _db.QuaTangVouchers.AsNoTracking()
            .OrderByDescending(r => r.DangHoatDong)
            .ThenBy(r => r.DiemCanDoi)
            .ToListAsync(cancellationToken);
        return Ok(list);
    }

    [HttpPost("rewards")]
    public async Task<IActionResult> CreateRewardAsync(
        [FromBody] RewardUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var loai = request.LoaiQua.Trim().ToUpperInvariant();
        if (!ValidRewardTypes.Contains(loai))
        {
            return BadRequest(new { message = "LoaiQua phải là VOUCHER, THE_CAO hoặc SAN_PHAM." });
        }

        var reward = new QuaTangVoucher
        {
            TenQua = request.TenQua.Trim(),
            LoaiQua = loai,
            DiemCanDoi = request.DiemCanDoi,
            TonKho = request.TonKho,
            GiaTriHienThi = request.GiaTriHienThi.Trim(),
            HanSuDungNgay = request.HanSuDungNgay,
            MoTa = request.MoTa?.Trim(),
            DangHoatDong = request.DangHoatDong,
            NgayTao = DateTime.UtcNow
        };
        _db.QuaTangVouchers.Add(reward);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "CREATE_REWARD", "QUA_TANG_VOUCHER", reward.Id.ToString(),
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Tạo quà tặng {reward.TenQua} ({reward.DiemCanDoi} điểm).",
            cancellationToken);

        return Created($"/api/admin/rewards/{reward.Id}", reward);
    }

    [HttpPut("rewards/{id:int}")]
    public async Task<IActionResult> UpdateRewardAsync(
        int id,
        [FromBody] RewardUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var loai = request.LoaiQua.Trim().ToUpperInvariant();
        if (!ValidRewardTypes.Contains(loai))
        {
            return BadRequest(new { message = "LoaiQua phải là VOUCHER, THE_CAO hoặc SAN_PHAM." });
        }

        var reward = await _db.QuaTangVouchers.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reward is null)
        {
            return NotFound(new { message = "Không tìm thấy quà tặng." });
        }

        reward.TenQua = request.TenQua.Trim();
        reward.LoaiQua = loai;
        reward.DiemCanDoi = request.DiemCanDoi;
        reward.TonKho = request.TonKho;
        reward.GiaTriHienThi = request.GiaTriHienThi.Trim();
        reward.HanSuDungNgay = request.HanSuDungNgay;
        reward.MoTa = request.MoTa?.Trim();
        reward.DangHoatDong = request.DangHoatDong;

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "UPDATE_REWARD", "QUA_TANG_VOUCHER", reward.Id.ToString(),
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Cập nhật quà tặng {reward.TenQua}.",
            cancellationToken);

        return Ok(reward);
    }

    [HttpDelete("rewards/{id:int}")]
    public async Task<IActionResult> DeleteRewardAsync(int id, CancellationToken cancellationToken)
    {
        var reward = await _db.QuaTangVouchers.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reward is null)
        {
            return NotFound(new { message = "Không tìm thấy quà tặng." });
        }

        var hasIssuedVouchers = await _db.EvoucherKhachHangs.AnyAsync(v => v.QuaTangId == id, cancellationToken);
        if (hasIssuedVouchers)
        {
            reward.DangHoatDong = false;
            await _db.SaveChangesAsync(cancellationToken);
            return Ok(new { message = "Quà tặng đã có E-Voucher phát hành nên đã chuyển sang ngừng hoạt động." });
        }

        _db.QuaTangVouchers.Remove(reward);
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa quà tặng thành công." });
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlertsAsync([FromQuery] string? trangThai, CancellationToken cancellationToken)
    {
        var query = _db.CanhBaoGianLans
            .AsNoTracking()
            .Include(a => a.Tem)
            .Include(a => a.LoSanPham)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            var tt = trangThai.Trim().ToUpperInvariant();
            query = query.Where(a => a.TrangThai == tt);
        }

        var list = await query.OrderByDescending(a => a.ThoiGianPhatHien)
            .Take(200)
            .Select(a => new
            {
                a.Id,
                maTem = a.Tem != null ? a.Tem.MaTem : null,
                soLo = a.LoSanPham != null ? a.LoSanPham.SoLo : null,
                a.PhieuGiaoNhanId,
                a.LoaiCanhBao,
                a.MucDo,
                a.MoTa,
                a.TrangThai,
                a.ThoiGianPhatHien,
                a.NgayXuLy
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPatch("alerts/{id:long}")]
    public async Task<IActionResult> UpdateAlertAsync(
        long id,
        [FromBody] UpdateAlertRequest request,
        CancellationToken cancellationToken)
    {
        var status = request.TrangThai.Trim().ToUpperInvariant();
        if (!ValidAlertStatuses.Contains(status))
        {
            return BadRequest(new { message = "Trạng thái cảnh báo phải là MOI, DANG_KIEM_TRA, DA_XU_LY hoặc BO_QUA." });
        }

        var alert = await _db.CanhBaoGianLans.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (alert is null)
        {
            return NotFound(new { message = "Không tìm thấy cảnh báo gian lận." });
        }

        alert.TrangThai = status;
        if (status is "DA_XU_LY" or "BO_QUA")
        {
            alert.NgayXuLy = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "UPDATE_ALERT", "CANH_BAO_GIAN_LAN", alert.Id.ToString(),
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Cập nhật cảnh báo #{alert.Id} -> {status}. {request.GhiChu}".Trim(),
            cancellationToken);

        return Ok(new { message = "Cập nhật cảnh báo thành công.", alert.Id, alert.TrangThai, alert.NgayXuLy });
    }

    [HttpGet("complaints")]
    public async Task<IActionResult> GetComplaintsAsync([FromQuery] string? trangThai, CancellationToken cancellationToken)
    {
        var query = _db.PhanAnhKhieuNais
            .AsNoTracking()
            .Include(c => c.Tem)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            var tt = trangThai.Trim().ToUpperInvariant();
            query = query.Where(c => c.TrangThai == tt);
        }

        var list = await query.OrderByDescending(c => c.NgayTao)
            .Take(200)
            .Select(c => new
            {
                c.Id,
                c.MaTicket,
                maTem = c.Tem != null ? c.Tem.MaTem : null,
                c.LoaiPhanAnh,
                c.TieuDe,
                c.NoiDung,
                c.AnhMinhChungUrl,
                c.SdtLienHeChe,
                c.TrangThai,
                c.KetLuan,
                c.NgayTao,
                c.NgayCapNhat
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPatch("complaints/{id:int}")]
    public async Task<IActionResult> UpdateComplaintAsync(
        int id,
        [FromBody] UpdateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var status = request.TrangThai.Trim().ToUpperInvariant();
        if (!ValidComplaintStatuses.Contains(status))
        {
            return BadRequest(new { message = "Trạng thái khiếu nại phải là MOI_TIEP_NHAN, DANG_XAC_MINH, DA_XU_LY hoặc TU_CHOI." });
        }

        var complaint = await _db.PhanAnhKhieuNais.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (complaint is null)
        {
            return NotFound(new { message = "Không tìm thấy phiếu phản ánh." });
        }

        complaint.TrangThai = status;
        complaint.KetLuan = request.KetLuan?.Trim();
        complaint.NguoiXuLyId = User.GetUserId();
        complaint.NgayCapNhat = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), "ADMIN", "UPDATE_COMPLAINT", "PHAN_ANH_KHIEU_NAI", complaint.MaTicket,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Cập nhật phản ánh {complaint.MaTicket} -> {status}.",
            cancellationToken);

        return Ok(new { message = "Cập nhật khiếu nại thành công.", complaint.Id, complaint.MaTicket, complaint.TrangThai, complaint.KetLuan });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogsAsync(
        [FromQuery] string? hanhDong,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(limit, 1, 500);
        var query = _db.AuditLogs
            .AsNoTracking()
            .Include(a => a.TaiKhoan)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(hanhDong))
        {
            var act = hanhDong.Trim().ToUpperInvariant();
            query = query.Where(a => a.HanhDong == act);
        }

        var list = await query
            .OrderByDescending(a => a.ThoiGian)
            .Take(take)
            .Select(a => new
            {
                a.Id,
                a.TaiKhoanId,
                email = a.TaiKhoan != null ? a.TaiKhoan.Email : null,
                a.VaiTro,
                a.HanhDong,
                a.DoiTuong,
                a.DoiTuongId,
                a.IpHash,
                a.ChiTiet,
                a.ThoiGian
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }
}
