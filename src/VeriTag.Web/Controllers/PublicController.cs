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
[Route("api/public")]
[AllowAnonymous]
public sealed class PublicController : ControllerBase
{
    private const long MaxComplaintImageBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly HashSet<string> AllowedImageExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> ValidComplaintTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "NGHI_HANG_GIA", "TEM_HONG_MO", "SAI_THONG_TIN", "BAO_HANH", "KHAC"
    };

    private readonly VeriTagDbContext _db;
    private readonly PublicVerificationService _verificationService;
    private readonly BarcodeLookupService _barcodeLookupService;
    private readonly TokenService _tokenService;
    private readonly PrivacyService _privacyService;
    private readonly CodeGeneratorService _codeGenerator;
    private readonly IWebHostEnvironment _env;

    public PublicController(
        VeriTagDbContext db,
        PublicVerificationService verificationService,
        BarcodeLookupService barcodeLookupService,
        TokenService tokenService,
        PrivacyService privacyService,
        CodeGeneratorService codeGenerator,
        IWebHostEnvironment env)
    {
        _db = db;
        _verificationService = verificationService;
        _barcodeLookupService = barcodeLookupService;
        _tokenService = tokenService;
        _privacyService = privacyService;
        _codeGenerator = codeGenerator;
        _env = env;
    }

    [HttpGet("scan/{maTem}")]
    public async Task<ActionResult<ScanResultResponse>> ScanAsync(
        string maTem,
        [FromQuery] decimal? viDo,
        [FromQuery] decimal? kinhDo,
        [FromQuery] string? khuVuc,
        [FromQuery] string? tinh,
        CancellationToken cancellationToken)
    {
        int? khachHangId = User.Identity?.IsAuthenticated == true && User.GetUserRole() == "KHACH_HANG"
            ? User.GetUserId()
            : null;

        var result = await _verificationService.ScanAsync(
            maTem: maTem,
            viDo: viDo,
            kinhDo: kinhDo,
            khuVuc: khuVuc,
            tinh: tinh,
            clientIp: HttpContext.GetClientIp(),
            userAgent: Request.Headers.UserAgent.ToString(),
            khachHangId: khachHangId,
            cancellationToken: cancellationToken);

        return Ok(result);
    }

    [HttpPost("scan/{maTem}/verify-pin")]
    public async Task<IActionResult> VerifyPinAsync(
        string maTem,
        [FromBody] VerifyPinRequest request,
        CancellationToken cancellationToken)
    {
        var (statusCode, body) = await _verificationService.VerifyPinAsync(
            maTem, request.Pin, HttpContext.GetClientIp(), cancellationToken);
        return StatusCode(statusCode, body);
    }

    [HttpGet("barcode/{ean}")]
    public async Task<ActionResult<BarcodeLookupResponse>> LookupBarcodeAsync(
        string ean,
        CancellationToken cancellationToken)
    {
        var result = await _barcodeLookupService.LookupAsync(ean, cancellationToken);
        return Ok(result);
    }

    [HttpPost("warranty/activate")]
    public async Task<IActionResult> ActivateWarrantyAsync(
        [FromBody] ActivateWarrantyRequest request,
        CancellationToken cancellationToken)
    {
        var verified = _tokenService.ValidateVerificationToken(request.VerificationToken);
        if (verified is null)
        {
            return Unauthorized(new { message = "VerificationToken không hợp lệ hoặc đã hết hạn (15 phút). Vui lòng xác thực lại mã PIN." });
        }

        int? khachHangId = User.Identity?.IsAuthenticated == true && User.GetUserRole() == "KHACH_HANG"
            ? User.GetUserId()
            : null;

        var now = DateTime.UtcNow;

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            var tag = await _db.TemXacThucs
                .Include(t => t.LoSanPham)
                    .ThenInclude(l => l.SanPham)
                .Include(t => t.BaoHanh)
                .FirstOrDefaultAsync(t => t.Id == verified.Value.TemId, cancellationToken);

            if (tag is null)
            {
                return NotFound(new { message = "Không tìm thấy tem." });
            }

            var months = tag.LoSanPham.SanPham.SoThangBaoHanh;
            if (months <= 0)
            {
                return BadRequest(new { message = "Sản phẩm này không áp dụng bảo hành điện tử." });
            }

            var encryptedPhone = _privacyService.EncryptPhone(request.SoDienThoai);
            var maskedPhone = _privacyService.MaskPhone(request.SoDienThoai);

            BaoHanhDienTu warranty;
            if (tag.BaoHanh is not null)
            {
                if (!string.IsNullOrWhiteSpace(tag.BaoHanh.HoTenKhach))
                {
                    return Conflict(new
                    {
                        message = "Tem này đã được kích hoạt bảo hành trước đó.",
                        sdtChe = tag.BaoHanh.SdtChe,
                        ngayHetHan = tag.BaoHanh.NgayHetHan
                    });
                }

                // Hoàn thiện hồ sơ khách mua cho bảo hành đã khởi tạo tại cửa hàng (vd: VTDEMO0004)
                warranty = tag.BaoHanh;
                warranty.KhachHangId = khachHangId;
                warranty.HoTenKhach = request.HoTenKhach.Trim();
                warranty.SoDienThoaiMaHoa = encryptedPhone;
                warranty.SdtChe = maskedPhone;
            }
            else
            {
                warranty = new BaoHanhDienTu
                {
                    TemId = tag.Id,
                    KhachHangId = khachHangId,
                    HoTenKhach = request.HoTenKhach.Trim(),
                    SoDienThoaiMaHoa = encryptedPhone,
                    SdtChe = maskedPhone,
                    KichHoatTaiCuaHang = false,
                    NgayKichHoat = now,
                    NgayHetHan = now.AddMonths(months)
                };
                _db.BaoHanhDienTus.Add(warranty);
            }

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return Ok(new
            {
                message = "Kích hoạt bảo hành điện tử thành công.",
                baoHanhId = warranty.Id,
                maTem = tag.MaTem,
                hoTenKhach = warranty.HoTenKhach,
                sdtChe = warranty.SdtChe,
                ngayKichHoat = warranty.NgayKichHoat,
                ngayHetHan = warranty.NgayHetHan
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            return Conflict(new { message = "Tem này đã được kích hoạt bảo hành trước đó (chống kích hoạt kép)." });
        }
    }

    [HttpPost("warranty-claims")]
    public async Task<IActionResult> CreateWarrantyClaimAsync(
        [FromBody] CreateWarrantyClaimRequest request,
        CancellationToken cancellationToken)
    {
        var code = request.MaTem.Trim().ToUpperInvariant();
        var warranty = await _db.BaoHanhDienTus
            .Include(b => b.Tem)
            .FirstOrDefaultAsync(b => b.Tem.MaTem == code, cancellationToken);

        if (warranty is null)
        {
            return NotFound(new { message = "Tem chưa được kích hoạt bảo hành điện tử." });
        }

        if (warranty.NgayHetHan < DateTime.UtcNow)
        {
            return BadRequest(new { message = "Sản phẩm đã hết thời hạn bảo hành.", ngayHetHan = warranty.NgayHetHan });
        }

        int? taiKhoanId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : warranty.KhachHangId;

        string claimCode;
        do
        {
            claimCode = _codeGenerator.GenerateWarrantyRequestCode();
        } while (await _db.YeuCauBaoHanhs.AnyAsync(c => c.MaYeuCau == claimCode, cancellationToken));

        var now = DateTime.UtcNow;
        var claim = new YeuCauBaoHanh
        {
            MaYeuCau = claimCode,
            BaoHanhId = warranty.Id,
            TaiKhoanId = taiKhoanId,
            MoTaLoi = request.MoTaLoi.Trim(),
            DiemBaoHanh = request.DiemBaoHanh.Trim(),
            TrangThai = "YEU_CAU",
            NgayTao = now,
            NgayCapNhat = now
        };
        _db.YeuCauBaoHanhs.Add(claim);
        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/public/warranty-claims/{claim.MaYeuCau}", new
        {
            maYeuCau = claim.MaYeuCau,
            maTem = warranty.Tem.MaTem,
            trangThai = claim.TrangThai,
            buocHienTai = 1,
            cacBuoc = new[] { "YEU_CAU", "DANG_XU_LY", "HOAN_THANH" },
            diemBaoHanh = claim.DiemBaoHanh,
            moTaLoi = claim.MoTaLoi,
            ngayTao = claim.NgayTao
        });
    }

    [HttpGet("warranty-claims/{maYeuCau}")]
    public async Task<IActionResult> GetWarrantyClaimAsync(string maYeuCau, CancellationToken cancellationToken)
    {
        var code = maYeuCau.Trim().ToUpperInvariant();
        var claim = await _db.YeuCauBaoHanhs
            .AsNoTracking()
            .Include(c => c.BaoHanh)
                .ThenInclude(b => b.Tem)
                    .ThenInclude(t => t.LoSanPham)
                        .ThenInclude(l => l.SanPham)
            .FirstOrDefaultAsync(c => c.MaYeuCau == code, cancellationToken);

        if (claim is null)
        {
            return NotFound(new { message = "Không tìm thấy phiếu yêu cầu bảo hành." });
        }

        var step = claim.TrangThai switch
        {
            "YEU_CAU" => 1,
            "DANG_XU_LY" => 2,
            "HOAN_THANH" => 3,
            _ => 0
        };

        return Ok(new
        {
            maYeuCau = claim.MaYeuCau,
            maTem = claim.BaoHanh.Tem.MaTem,
            tenSanPham = claim.BaoHanh.Tem.LoSanPham.SanPham.TenSanPham,
            hoTenKhach = claim.BaoHanh.HoTenKhach,
            sdtChe = claim.BaoHanh.SdtChe,
            diemBaoHanh = claim.DiemBaoHanh,
            moTaLoi = claim.MoTaLoi,
            trangThai = claim.TrangThai,
            buocHienTai = step,
            cacBuoc = new[] { "YEU_CAU", "DANG_XU_LY", "HOAN_THANH" },
            ghiChuXuLy = claim.GhiChuXuLy,
            ngayTao = claim.NgayTao,
            ngayCapNhat = claim.NgayCapNhat
        });
    }

    [HttpGet("sellers")]
    public async Task<IActionResult> GetSellersAsync([FromQuery] string? tinh, CancellationToken cancellationToken)
    {
        var query = _db.DoiTacs
            .AsNoTracking()
            .Where(d => d.DaDuyet && d.ChoPhepBanChinhHang);

        var sellers = await query.OrderBy(d => d.TinhThanh).ThenBy(d => d.TenDonVi).ToListAsync(cancellationToken);
        var result = sellers.Select(s => new
        {
            doiTacId = s.Id,
            tenDonVi = s.TenDonVi,
            tinhThanh = s.TinhThanh,
            diaChi = s.DiaChi,
            soDienThoaiLienHe = s.SoDienThoaiLienHe,
            moTaGiaoHang = s.MoTaGiaoHang,
            cungTinh = !string.IsNullOrWhiteSpace(tinh) &&
                       (s.TinhThanh.Contains(tinh.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        tinh.Trim().Contains(s.TinhThanh, StringComparison.OrdinalIgnoreCase))
        }).OrderByDescending(x => x.cungTinh).ToList();

        return Ok(result);
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateForwardOrderAsync(
        [FromBody] CreateForwardOrderRequest request,
        CancellationToken cancellationToken)
    {
        var product = await _db.SanPhams.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.SanPhamId && p.DangHoatDong, cancellationToken);
        if (product is null)
        {
            return NotFound(new { message = "Không tìm thấy sản phẩm." });
        }

        var seller = await _db.DoiTacs.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DaiLyId && d.DaDuyet && d.ChoPhepBanChinhHang, cancellationToken);
        if (seller is null)
        {
            return BadRequest(new { message = "Đại lý được chọn chưa được duyệt bán chính hãng." });
        }

        int? khachHangId = User.Identity?.IsAuthenticated == true && User.GetUserRole() == "KHACH_HANG"
            ? User.GetUserId()
            : null;

        var orderCode = $"DCM-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        while (await _db.DonDatMuaChuyenTieps.AnyAsync(o => o.MaDon == orderCode, cancellationToken))
        {
            orderCode = $"DCM-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        }

        var order = new DonDatMuaChuyenTiep
        {
            MaDon = orderCode,
            SanPhamId = product.Id,
            DaiLyId = seller.Id,
            KhachHangId = khachHangId,
            HoTenNguoiNhan = request.HoTenNguoiNhan.Trim(),
            Sdt4SoCuoi = _privacyService.GetPhoneLast4(request.SoDienThoai),
            SdtChe = _privacyService.MaskPhone(request.SoDienThoai),
            DiaChiGiao = request.DiaChiGiao.Trim(),
            SoLuong = request.SoLuong,
            GhiChu = request.GhiChu?.Trim(),
            TrangThai = "MOI_CHUYEN",
            NgayTao = DateTime.UtcNow
        };
        _db.DonDatMuaChuyenTieps.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/public/orders/track?maDon={order.MaDon}&sdt4SoCuoi={order.Sdt4SoCuoi}", new
        {
            message = "Đã chuyển đơn đặt mua tới đại lý chính hãng. VeriTag không thu tiền hộ; đại lý sẽ liên hệ xác nhận và giao hàng.",
            maDon = order.MaDon,
            sdt4SoCuoi = order.Sdt4SoCuoi,
            sdtChe = order.SdtChe,
            tenSanPham = product.TenSanPham,
            tenDaiLy = seller.TenDonVi,
            soLuong = order.SoLuong,
            trangThai = order.TrangThai,
            ngayTao = order.NgayTao
        });
    }

    [HttpGet("orders/track")]
    public async Task<IActionResult> TrackOrderAsync(
        [FromQuery] string maDon,
        [FromQuery] string sdt4SoCuoi,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maDon) || string.IsNullOrWhiteSpace(sdt4SoCuoi))
        {
            return BadRequest(new { message = "Cần cung cấp maDon và sdt4SoCuoi." });
        }

        var code = maDon.Trim().ToUpperInvariant();
        var last4 = new string(sdt4SoCuoi.Where(char.IsDigit).ToArray());

        var order = await _db.DonDatMuaChuyenTieps
            .AsNoTracking()
            .Include(o => o.SanPham)
            .Include(o => o.DaiLy)
            .FirstOrDefaultAsync(o => o.MaDon == code && o.Sdt4SoCuoi == last4, cancellationToken);

        if (order is null)
        {
            return NotFound(new { message = "Không tìm thấy đơn đặt mua khớp với mã đơn và 4 số cuối SĐT." });
        }

        return Ok(new
        {
            maDon = order.MaDon,
            tenSanPham = order.SanPham.TenSanPham,
            donViTinh = order.SanPham.DonViTinh,
            giaThamKhao = order.SanPham.GiaThamKhao,
            soLuong = order.SoLuong,
            tenDaiLy = order.DaiLy.TenDonVi,
            moTaGiaoHang = order.DaiLy.MoTaGiaoHang,
            hoTenNguoiNhan = order.HoTenNguoiNhan,
            sdtChe = order.SdtChe,
            diaChiGiao = order.DiaChiGiao,
            trangThai = order.TrangThai,
            ghiChu = order.GhiChu,
            ngayTao = order.NgayTao
        });
    }

    [HttpPost("complaints")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> CreateComplaintAsync(CancellationToken cancellationToken)
    {
        string? maTem;
        string loaiPhanAnh;
        string tieuDe;
        string noiDung;
        string? soDienThoai;
        string? savedImageUrl = null;

        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            maTem = form["maTem"].FirstOrDefault();
            loaiPhanAnh = (form["loaiPhanAnh"].FirstOrDefault() ?? string.Empty).Trim().ToUpperInvariant();
            tieuDe = (form["tieuDe"].FirstOrDefault() ?? string.Empty).Trim();
            noiDung = (form["noiDung"].FirstOrDefault() ?? string.Empty).Trim();
            soDienThoai = form["soDienThoai"].FirstOrDefault();

            var file = form.Files.GetFile("anhMinhChung") ?? form.Files.FirstOrDefault();
            if (file is not null && file.Length > 0)
            {
                if (file.Length > MaxComplaintImageBytes)
                {
                    return BadRequest(new { message = "Ảnh minh chứng vượt quá dung lượng tối đa 5MB." });
                }

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedImageExts.Contains(ext) || !IsSafeImageSignature(file))
                {
                    return BadRequest(new { message = "Chỉ chấp nhận tệp ảnh hợp lệ (.jpg, .jpeg, .png, .webp)." });
                }

                var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads", "complaints");
                Directory.CreateDirectory(uploadsDir);
                var safeName = $"{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploadsDir, safeName);
                await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await file.CopyToAsync(fs, cancellationToken);
                savedImageUrl = $"/uploads/complaints/{safeName}";
            }
        }
        else
        {
            var body = await Request.ReadFromJsonAsync<CreateComplaintJsonRequest>(cancellationToken);
            if (body is null)
            {
                return BadRequest(new { message = "Dữ liệu phản ánh không hợp lệ." });
            }

            maTem = body.MaTem;
            loaiPhanAnh = body.LoaiPhanAnh.Trim().ToUpperInvariant();
            tieuDe = body.TieuDe.Trim();
            noiDung = body.NoiDung.Trim();
            soDienThoai = body.SoDienThoai;
        }

        if (!ValidComplaintTypes.Contains(loaiPhanAnh))
        {
            return BadRequest(new { message = "loaiPhanAnh không hợp lệ (NGHI_HANG_GIA, TEM_HONG_MO, SAI_THONG_TIN, BAO_HANH, KHAC)." });
        }

        if (string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
        {
            return BadRequest(new { message = "Tiêu đề và nội dung phản ánh là bắt buộc." });
        }

        int? temId = null;
        if (!string.IsNullOrWhiteSpace(maTem))
        {
            var code = maTem.Trim().ToUpperInvariant();
            temId = await _db.TemXacThucs.Where(t => t.MaTem == code).Select(t => (int?)t.Id).FirstOrDefaultAsync(cancellationToken);
        }

        string ticketCode;
        do
        {
            ticketCode = _codeGenerator.GenerateTicketCode();
        } while (await _db.PhanAnhKhieuNais.AnyAsync(c => c.MaTicket == ticketCode, cancellationToken));

        var now = DateTime.UtcNow;
        var complaint = new PhanAnhKhieuNai
        {
            MaTicket = ticketCode,
            TemId = temId,
            TaiKhoanId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null,
            LoaiPhanAnh = loaiPhanAnh,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            AnhMinhChungUrl = savedImageUrl,
            SdtLienHeChe = string.IsNullOrWhiteSpace(soDienThoai) ? null : _privacyService.MaskPhone(soDienThoai),
            TrangThai = "MOI_TIEP_NHAN",
            NgayTao = now,
            NgayCapNhat = now
        };
        _db.PhanAnhKhieuNais.Add(complaint);
        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/public/complaints/{complaint.MaTicket}", new
        {
            maTicket = complaint.MaTicket,
            loaiPhanAnh = complaint.LoaiPhanAnh,
            tieuDe = complaint.TieuDe,
            anhMinhChungUrl = complaint.AnhMinhChungUrl,
            sdtLienHeChe = complaint.SdtLienHeChe,
            trangThai = complaint.TrangThai,
            ngayTao = complaint.NgayTao
        });
    }

    [HttpGet("complaints/{maTicket}")]
    public async Task<IActionResult> GetComplaintAsync(string maTicket, CancellationToken cancellationToken)
    {
        var code = maTicket.Trim().ToUpperInvariant();
        var item = await _db.PhanAnhKhieuNais
            .AsNoTracking()
            .Include(c => c.Tem)
            .FirstOrDefaultAsync(c => c.MaTicket == code, cancellationToken);

        if (item is null)
        {
            return NotFound(new { message = "Không tìm thấy mã phản ánh." });
        }

        return Ok(new
        {
            maTicket = item.MaTicket,
            maTem = item.Tem?.MaTem,
            loaiPhanAnh = item.LoaiPhanAnh,
            tieuDe = item.TieuDe,
            noiDung = item.NoiDung,
            anhMinhChungUrl = item.AnhMinhChungUrl,
            sdtLienHeChe = item.SdtLienHeChe,
            trangThai = item.TrangThai,
            ketLuan = item.KetLuan,
            ngayTao = item.NgayTao,
            ngayCapNhat = item.NgayCapNhat
        });
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> GetRewardsAsync(CancellationToken cancellationToken)
    {
        var rewards = await _db.QuaTangVouchers
            .AsNoTracking()
            .Where(r => r.DangHoatDong)
            .OrderBy(r => r.DiemCanDoi)
            .Select(r => new
            {
                r.Id,
                r.TenQua,
                r.LoaiQua,
                r.DiemCanDoi,
                r.TonKho,
                r.GiaTriHienThi,
                r.HanSuDungNgay,
                r.MoTa
            })
            .ToListAsync(cancellationToken);

        return Ok(rewards);
    }

    [HttpGet("demo-stories")]
    public async Task<ActionResult<IReadOnlyList<DemoStoryDto>>> GetDemoStoriesAsync(
        [FromQuery] bool includeAll = false,
        CancellationToken cancellationToken = default)
    {
        // KHÔNG bao giờ trả mã PIN thật — chỉ trả metadata phục vụ trang in / giới thiệu
        var query = _db.TemXacThucs
            .AsNoTracking()
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.DoanhNghiep)
            .Include(t => t.DongGoi)
            .Include(t => t.DonViHienTai)
            .AsQueryable();

        if (!includeAll)
        {
            query = query.Where(t => t.GhiChuDemo != null);
        }

        var stories = await query
            .OrderBy(t => t.LoId)
            .ThenBy(t => t.SoSeriTrongLo)
            .Select(t => new DemoStoryDto(
                t.MaTem,
                t.SoSeriTrongLo,
                t.LoSanPham.SoLo,
                t.LoSanPham.SanPham.TenSanPham,
                t.LoSanPham.DoanhNghiep.TenDonVi,
                t.LoSanPham.NgaySanXuat,
                t.LoSanPham.HanSuDung,
                t.LoSanPham.SanPham.MaVachEan13,
                t.TrangThai,
                t.SoLuotQuet,
                t.DongGoi != null ? t.DongGoi.MaDongGoi : null,
                t.DonViHienTai != null ? t.DonViHienTai.TenDonVi : null,
                t.GhiChuDemo))
            .ToListAsync(cancellationToken);

        return Ok(stories);
    }

    private static bool IsSafeImageSignature(IFormFile file)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        var read = stream.Read(header);
        if (read < 8)
        {
            return false;
        }

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return true;
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
        {
            return true;
        }

        // WEBP: RIFF....WEBP
        if (read >= 12 &&
            header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
            header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P')
        {
            return true;
        }

        return false;
    }
}
