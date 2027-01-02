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
[Route("api/partner")]
[Authorize(Roles = "DOI_TAC,ADMIN")]
public sealed class PartnerController : ControllerBase
{
    private static readonly HashSet<string> ValidOrderStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "MOI_CHUYEN", "DAI_LY_DA_LIEN_HE", "HOAN_TAT", "DA_HUY"
    };

    private static readonly HashSet<string> ValidClaimStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "YEU_CAU", "DANG_XU_LY", "HOAN_THANH", "TU_CHOI"
    };

    private readonly VeriTagDbContext _db;
    private readonly PrivacyService _privacyService;
    private readonly AuditService _auditService;

    public PartnerController(
        VeriTagDbContext db,
        PrivacyService privacyService,
        AuditService auditService)
    {
        _db = db;
        _privacyService = privacyService;
        _auditService = auditService;
    }

    private async Task<(DoiTac? Partner, bool IsAdmin, IActionResult? Error)> ResolveContextAsync(
        int? requestedPartnerId,
        CancellationToken cancellationToken)
    {
        var role = User.GetUserRole();
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return (null, false, Unauthorized());
        }

        if (role == "ADMIN")
        {
            if (requestedPartnerId.HasValue)
            {
                var p = await _db.DoiTacs.FirstOrDefaultAsync(d => d.Id == requestedPartnerId.Value, cancellationToken);
                if (p is null)
                {
                    return (null, true, NotFound(new { message = "Không tìm thấy đối tác theo doiTacId." }));
                }
                return (p, true, null);
            }

            return (null, true, null);
        }

        var partner = await _db.DoiTacs.FirstOrDefaultAsync(d => d.TaiKhoanId == userId.Value, cancellationToken);
        if (partner is null)
        {
            return (null, false, Forbid());
        }

        if (!partner.DaDuyet)
        {
            return (null, false, StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Tài khoản đối tác chưa được quản trị viên duyệt."
            }));
        }

        return (partner, false, null);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var startDate = DateTime.UtcNow.Date.AddDays(-6);

        var productsQuery = _db.SanPhams.AsNoTracking();
        var batchesQuery = _db.LoSanPhams.AsNoTracking();
        var tagsQuery = _db.TemXacThucs.AsNoTracking();
        var handoversQuery = _db.PhieuGiaoNhans.AsNoTracking();
        var ordersQuery = _db.DonDatMuaChuyenTieps.AsNoTracking();
        var scansQuery = _db.LichSuQuets.AsNoTracking().Where(s => s.ThoiGian >= startDate);

        if (partner is not null)
        {
            productsQuery = productsQuery.Where(p => p.DoanhNghiepId == partner.Id);
            batchesQuery = batchesQuery.Where(b => b.DoanhNghiepId == partner.Id);
            tagsQuery = tagsQuery.Where(t => t.DonViHienTaiId == partner.Id || t.LoSanPham.DoanhNghiepId == partner.Id);
            handoversQuery = handoversQuery.Where(h => h.BenGiaoId == partner.Id || h.BenNhanId == partner.Id);
            ordersQuery = ordersQuery.Where(o => o.DaiLyId == partner.Id);
            scansQuery = scansQuery.Where(s =>
                s.Tem.DonViHienTaiId == partner.Id || s.Tem.LoSanPham.DoanhNghiepId == partner.Id);
        }

        var rawScans = await scansQuery
            .GroupBy(s => s.ThoiGian.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var scanMap = rawScans.ToDictionary(x => x.Date, x => x.Count);
        var chart7Days = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var d = startDate.AddDays(offset);
                return new
                {
                    ngay = d.ToString("yyyy-MM-dd"),
                    soLuotQuet = scanMap.GetValueOrDefault(d, 0)
                };
            })
            .ToList();

        return Ok(new
        {
            doiTac = partner is null ? null : new
            {
                partner.Id,
                partner.TenDonVi,
                partner.LoaiDoiTac,
                partner.GoiDichVu,
                partner.HanMucMaQr,
                partner.SoMaDaDung,
                partner.SoMaConLai
            },
            laAdmin = isAdmin,
            kpi = new
            {
                tongSanPham = await productsQuery.CountAsync(cancellationToken),
                tongLo = await batchesQuery.CountAsync(cancellationToken),
                tongTemLienQuan = await tagsQuery.CountAsync(cancellationToken),
                phieuGiaoChoXacNhan = await handoversQuery.CountAsync(h => h.TrangThai == "CHO_XAC_NHAN", cancellationToken),
                donChuyenTiepMoi = await ordersQuery.CountAsync(o => o.TrangThai == "MOI_CHUYEN", cancellationToken),
                luotQuet7Ngay = chart7Days.Sum(x => x.soLuotQuet),
                hanMucMaQr = partner?.HanMucMaQr ?? 0,
                soMaDaDung = partner?.SoMaDaDung ?? 0,
                soMaConLai = partner?.SoMaConLai ?? 0
            },
            bieuDoQuet7Ngay = chart7Days
        });
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProductsAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        if (!isAdmin && partner!.LoaiDoiTac != "DOANH_NGHIEP_SX")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ Doanh nghiệp sản xuất mới được quản lý danh mục sản phẩm." });
        }

        var query = _db.SanPhams.AsNoTracking().Include(p => p.DoanhNghiep).AsQueryable();
        if (partner is not null)
        {
            query = query.Where(p => p.DoanhNghiepId == partner.Id);
        }

        var list = await query.OrderByDescending(p => p.NgayTao)
            .Select(p => new
            {
                p.Id,
                p.DoanhNghiepId,
                tenDoanhNghiep = p.DoanhNghiep.TenDonVi,
                p.MaVachEan13,
                p.TenSanPham,
                p.ThuongHieu,
                p.XuatXu,
                p.DonViTinh,
                p.GiaThamKhao,
                p.SoThangBaoHanh,
                p.DiemThuong,
                p.AnhUrl,
                p.MoTa,
                p.ChungNhanUrl,
                p.DanhMuc,
                p.QuyCach,
                p.ThanhPhan,
                p.HuongDanSuDung,
                p.BaoQuan,
                p.TieuChuanApDung,
                p.SoCongBo,
                p.NhanBietThatGia,
                p.DangHoatDong,
                p.NgayTao
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProductAsync(
        [FromBody] PartnerProductUpsertRequest request,
        [FromQuery] int? doiTacId,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        if (partner is null)
        {
            return BadRequest(new { message = "Admin cần truyền query doiTacId của Doanh nghiệp sản xuất." });
        }

        if (!isAdmin && partner.LoaiDoiTac != "DOANH_NGHIEP_SX")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ Doanh nghiệp sản xuất mới được khai báo sản phẩm." });
        }

        var ean = request.MaVachEan13.Trim();
        if (await _db.SanPhams.AnyAsync(p => p.MaVachEan13 == ean, cancellationToken))
        {
            return Conflict(new { message = "Mã vạch EAN-13 này đã tồn tại trên hệ thống." });
        }

        var sp = new SanPham
        {
            DoanhNghiepId = partner.Id,
            MaVachEan13 = ean,
            TenSanPham = request.TenSanPham.Trim(),
            ThuongHieu = request.ThuongHieu.Trim(),
            XuatXu = request.XuatXu.Trim(),
            DonViTinh = request.DonViTinh.Trim(),
            GiaThamKhao = request.GiaThamKhao,
            SoThangBaoHanh = request.SoThangBaoHanh,
            DiemThuong = request.DiemThuong,
            AnhUrl = request.AnhUrl?.Trim(),
            MoTa = request.MoTa?.Trim(),
            ChungNhanUrl = request.ChungNhanUrl?.Trim(),
            DanhMuc = request.DanhMuc?.Trim(),
            QuyCach = request.QuyCach?.Trim(),
            ThanhPhan = request.ThanhPhan?.Trim(),
            HuongDanSuDung = request.HuongDanSuDung?.Trim(),
            BaoQuan = request.BaoQuan?.Trim(),
            TieuChuanApDung = request.TieuChuanApDung?.Trim(),
            SoCongBo = request.SoCongBo?.Trim(),
            NhanBietThatGia = request.NhanBietThatGia?.Trim(),
            DangHoatDong = true,
            NgayTao = DateTime.UtcNow
        };
        _db.SanPhams.Add(sp);
        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/partner/products/{sp.Id}", new { sp.Id, sp.MaVachEan13, sp.TenSanPham, sp.DonViTinh, sp.DiemThuong });
    }

    [HttpPut("products/{id:int}")]
    public async Task<IActionResult> UpdateProductAsync(
        int id,
        [FromBody] PartnerProductUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(null, cancellationToken);
        if (error is not null) return error;

        if (!isAdmin && partner!.LoaiDoiTac != "DOANH_NGHIEP_SX")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ Doanh nghiệp sản xuất mới được cập nhật sản phẩm." });
        }

        var sp = await _db.SanPhams.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (sp is null)
        {
            return NotFound(new { message = "Không tìm thấy sản phẩm." });
        }

        if (!isAdmin && sp.DoanhNghiepId != partner!.Id)
        {
            return Forbid();
        }

        var ean = request.MaVachEan13.Trim();
        if (await _db.SanPhams.AnyAsync(p => p.MaVachEan13 == ean && p.Id != id, cancellationToken))
        {
            return Conflict(new { message = "Mã vạch EAN-13 đã trùng với sản phẩm khác." });
        }

        sp.MaVachEan13 = ean;
        sp.TenSanPham = request.TenSanPham.Trim();
        sp.ThuongHieu = request.ThuongHieu.Trim();
        sp.XuatXu = request.XuatXu.Trim();
        sp.DonViTinh = request.DonViTinh.Trim();
        sp.GiaThamKhao = request.GiaThamKhao;
        sp.SoThangBaoHanh = request.SoThangBaoHanh;
        sp.DiemThuong = request.DiemThuong;
        sp.AnhUrl = request.AnhUrl?.Trim();
        sp.MoTa = request.MoTa?.Trim();
        sp.ChungNhanUrl = request.ChungNhanUrl?.Trim();
        sp.DanhMuc = request.DanhMuc?.Trim();
        sp.QuyCach = request.QuyCach?.Trim();
        sp.ThanhPhan = request.ThanhPhan?.Trim();
        sp.HuongDanSuDung = request.HuongDanSuDung?.Trim();
        sp.BaoQuan = request.BaoQuan?.Trim();
        sp.TieuChuanApDung = request.TieuChuanApDung?.Trim();
        sp.SoCongBo = request.SoCongBo?.Trim();
        sp.NhanBietThatGia = request.NhanBietThatGia?.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Cập nhật sản phẩm thành công.", sp.Id, sp.MaVachEan13, sp.TenSanPham });
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetBatchesAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        if (!isAdmin && partner!.LoaiDoiTac != "DOANH_NGHIEP_SX")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ Doanh nghiệp sản xuất mới được quản lý lô sản phẩm." });
        }

        var query = _db.LoSanPhams
            .AsNoTracking()
            .Include(l => l.SanPham)
            .Include(l => l.DonViDongGois)
            .AsQueryable();

        if (partner is not null)
        {
            query = query.Where(l => l.DoanhNghiepId == partner.Id);
        }

        var list = await query.OrderByDescending(l => l.NgayTao)
            .Select(l => new
            {
                l.Id,
                l.SoLo,
                sanPhamId = l.SanPhamId,
                tenSanPham = l.SanPham.TenSanPham,
                l.NgaySanXuat,
                l.HanSuDung,
                l.SoLuongTem,
                l.TrangThai,
                l.GhiChu,
                l.NgayTao,
                l.NgayDuyet,
                dongGoi = l.DonViDongGois.Select(d => new
                {
                    d.Id,
                    d.MaDongGoi,
                    d.LoaiDongGoi,
                    d.ChaId,
                    d.SoLuongTem
                })
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("batches")]
    public async Task<IActionResult> CreateBatchAsync(
        [FromBody] CreateBatchRequest request,
        [FromQuery] int? doiTacId,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        if (!isAdmin && partner!.LoaiDoiTac != "DOANH_NGHIEP_SX")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ Doanh nghiệp sản xuất mới được khai báo lô sản phẩm." });
        }

        if (request.HanSuDung < request.NgaySanXuat)
        {
            return BadRequest(new { message = "Hạn sử dụng phải lớn hơn hoặc bằng ngày sản xuất." });
        }

        var product = await _db.SanPhams.FirstOrDefaultAsync(p => p.Id == request.SanPhamId, cancellationToken);
        if (product is null)
        {
            return NotFound(new { message = "Không tìm thấy sản phẩm." });
        }

        if (!isAdmin && product.DoanhNghiepId != partner!.Id)
        {
            return Forbid();
        }

        var soLo = request.SoLo.Trim().ToUpperInvariant();
        if (await _db.LoSanPhams.AnyAsync(l => l.SoLo == soLo, cancellationToken))
        {
            return Conflict(new { message = "Số lô này đã tồn tại." });
        }

        var ownerId = product.DoanhNghiepId;
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var owner = await _db.DoiTacs.AsNoTracking().FirstAsync(d => d.Id == ownerId, cancellationToken);
        var pendingReserved = await _db.LoSanPhams
            .AsNoTracking()
            .Where(l => l.DoanhNghiepId == ownerId && l.TrangThai == "CHO_THAM_DINH")
            .SumAsync(l => (int?)l.SoLuongTem, cancellationToken) ?? 0;

        var availableQuota = Math.Max(0, owner.SoMaConLai - pendingReserved);
        if (request.SoLuongTem > availableQuota)
        {
            return BadRequest(new
            {
                message = $"Hạn mức mã QR không đủ để khai báo lô {request.SoLuongTem:N0} tem (còn khả dụng {availableQuota:N0} mã; tổng đã mua {owner.HanMucMaQr:N0}, đã phát hành {owner.SoMaDaDung:N0}, đang chờ duyệt {pendingReserved:N0}). Vui lòng mua thêm gói hoặc mua lẻ mã QR."
            });
        }

        var batch = new LoSanPham
        {
            SanPhamId = product.Id,
            DoanhNghiepId = ownerId,
            SoLo = soLo,
            NgaySanXuat = request.NgaySanXuat,
            HanSuDung = request.HanSuDung,
            SoLuongTem = request.SoLuongTem,
            TrangThai = "CHO_THAM_DINH",
            GhiChu = request.GhiChu?.Trim(),
            NgayTao = now
        };
        _db.LoSanPhams.Add(batch);
        await _db.SaveChangesAsync(cancellationToken);

        var createdPackages = new List<DonViDongGoi>();
        var thungCount = Math.Max(1, request.SoThung);
        var toPerThung = Math.Max(0, request.SoToMoiThung);
        var totalLeaves = toPerThung > 0 ? thungCount * toPerThung : thungCount;
        var basePerLeaf = request.SoLuongTem / totalLeaves;
        var remainder = request.SoLuongTem % totalLeaves;
        var leafIndex = 0;

        for (var i = 1; i <= thungCount; i++)
        {
            var thungCode = $"THUNG-{soLo}-{i:D2}";
            var thung = new DonViDongGoi
            {
                LoId = batch.Id,
                MaDongGoi = thungCode,
                LoaiDongGoi = "THUNG",
                DonViHienTaiId = ownerId,
                SoLuongTem = 0,
                GhiChu = $"Thùng {i}/{thungCount} của lô {soLo}",
                NgayTao = now
            };
            _db.DonViDongGois.Add(thung);
            await _db.SaveChangesAsync(cancellationToken);
            createdPackages.Add(thung);

            if (toPerThung > 0)
            {
                var thungSum = 0;
                for (var j = 1; j <= toPerThung; j++)
                {
                    var qty = basePerLeaf + (leafIndex < remainder ? 1 : 0);
                    leafIndex++;
                    thungSum += qty;

                    var to = new DonViDongGoi
                    {
                        LoId = batch.Id,
                        MaDongGoi = $"TO-{soLo}-{i:D2}-{j:D2}",
                        LoaiDongGoi = "TO",
                        ChaId = thung.Id,
                        DonViHienTaiId = ownerId,
                        SoLuongTem = qty,
                        GhiChu = $"Tờ {j} thuộc {thungCode}",
                        NgayTao = now
                    };
                    _db.DonViDongGois.Add(to);
                    createdPackages.Add(to);
                }

                thung.SoLuongTem = thungSum;
                await _db.SaveChangesAsync(cancellationToken);
            }
            else
            {
                thung.SoLuongTem = basePerLeaf + (leafIndex < remainder ? 1 : 0);
                leafIndex++;
                await _db.SaveChangesAsync(cancellationToken);
            }

            // Tự động ghi mốc DOANH_NGHIEP_TU_KHAI
            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                DongGoiId = thung.Id,
                DonViThucHienId = ownerId,
                HanhDong = "KHAI_BAO_LO_VA_DONG_GOI",
                NhanXacThuc = "DOANH_NGHIEP_TU_KHAI",
                DiaDiem = owner.TinhThanh,
                MoTa = $"Doanh nghiệp khai báo lô {soLo} và đóng gói {thung.MaDongGoi} ({thung.SoLuongTem} tem).",
                ThoiGian = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Created($"/api/partner/batches/{batch.Id}", new
        {
            batch.Id,
            batch.SoLo,
            batch.TrangThai,
            batch.SoLuongTem,
            dongGoi = createdPackages.Select(p => new { p.Id, p.MaDongGoi, p.LoaiDongGoi, p.ChaId, p.SoLuongTem })
        });
    }

    [HttpGet("counterparties")]
    public async Task<IActionResult> GetCounterpartiesAsync(CancellationToken cancellationToken)
    {
        var (partner, _, error) = await ResolveContextAsync(null, cancellationToken);
        if (error is not null) return error;

        var list = await _db.DoiTacs
            .AsNoTracking()
            .Where(d => d.DaDuyet && (partner == null || d.Id != partner.Id))
            .OrderBy(d => d.LoaiDoiTac)
            .ThenBy(d => d.TenDonVi)
            .Select(d => new { d.Id, d.TenDonVi, d.LoaiDoiTac, d.TinhThanh })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("handovers")]
    public async Task<IActionResult> GetHandoversAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, _, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var query = _db.PhieuGiaoNhans
            .AsNoTracking()
            .Include(h => h.BenGiao)
            .Include(h => h.BenNhan)
            .Include(h => h.ChiTiets)
                .ThenInclude(c => c.DongGoi)
            .Include(h => h.ChiTiets)
                .ThenInclude(c => c.Tem)
            .AsQueryable();

        if (partner is not null)
        {
            query = query.Where(h => h.BenGiaoId == partner.Id || h.BenNhanId == partner.Id);
        }

        var list = await query.OrderByDescending(h => h.NgayTao)
            .Select(h => new
            {
                h.Id,
                h.MaPhieu,
                h.BenGiaoId,
                tenBenGiao = h.BenGiao.TenDonVi,
                h.BenNhanId,
                tenBenNhan = h.BenNhan.TenDonVi,
                h.TrangThai,
                h.GhiChu,
                h.NgayTao,
                h.NgayXacNhan,
                chiTiets = h.ChiTiets.Select(c => new
                {
                    c.Id,
                    maDongGoi = c.DongGoi != null ? c.DongGoi.MaDongGoi : null,
                    maTem = c.Tem != null ? c.Tem.MaTem : null,
                    c.TrangThai,
                    c.GhiChu
                })
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("handovers")]
    public async Task<IActionResult> CreateHandoverAsync(
        [FromBody] CreateHandoverRequest request,
        [FromQuery] int? doiTacId,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;
        if (partner is null)
        {
            return BadRequest(new { message = "Admin cần truyền query doiTacId làm bên giao." });
        }

        var receiver = await _db.DoiTacs.FirstOrDefaultAsync(d => d.Id == request.BenNhanId && d.DaDuyet, cancellationToken);
        if (receiver is null)
        {
            return BadRequest(new { message = "Bên nhận không tồn tại hoặc chưa được duyệt." });
        }

        if (receiver.Id == partner.Id)
        {
            return BadRequest(new { message = "Bên giao và bên nhận không được trùng nhau." });
        }

        var pkgCodes = (request.MaDongGois ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();
        var tagCodes = (request.MaTems ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();

        if (pkgCodes.Count == 0 && tagCodes.Count == 0)
        {
            return BadRequest(new { message = "Cần chọn ít nhất một mã Thùng/Tờ hoặc mã Tem để tạo phiếu giao." });
        }

        var packages = pkgCodes.Count == 0
            ? new List<DonViDongGoi>()
            : await _db.DonViDongGois.Where(p => pkgCodes.Contains(p.MaDongGoi)).ToListAsync(cancellationToken);

        if (packages.Count != pkgCodes.Count)
        {
            return NotFound(new { message = "Một hoặc nhiều mã đóng gói không tồn tại." });
        }

        if (!isAdmin && packages.Any(p => p.DonViHienTaiId != partner.Id))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Bạn chỉ được giao các Thùng/Tờ mà đơn vị mình đang sở hữu." });
        }

        var tags = tagCodes.Count == 0
            ? new List<TemXacThuc>()
            : await _db.TemXacThucs.Where(t => tagCodes.Contains(t.MaTem)).ToListAsync(cancellationToken);

        if (tags.Count != tagCodes.Count)
        {
            return NotFound(new { message = "Một hoặc nhiều mã tem không tồn tại." });
        }

        if (!isAdmin && tags.Any(t => t.DonViHienTaiId != partner.Id))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Bạn chỉ được giao các tem mà đơn vị mình đang sở hữu." });
        }

        var now = DateTime.UtcNow;
        var maPhieu = $"PGN-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        while (await _db.PhieuGiaoNhans.AnyAsync(h => h.MaPhieu == maPhieu, cancellationToken))
        {
            maPhieu = $"PGN-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var handover = new PhieuGiaoNhan
        {
            MaPhieu = maPhieu,
            BenGiaoId = partner.Id,
            BenNhanId = receiver.Id,
            TrangThai = "CHO_XAC_NHAN",
            GhiChu = request.GhiChu?.Trim(),
            NgayTao = now
        };
        _db.PhieuGiaoNhans.Add(handover);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var pkg in packages)
        {
            _db.ChiTietGiaoNhans.Add(new ChiTietGiaoNhan
            {
                PhieuId = handover.Id,
                DongGoiId = pkg.Id,
                TrangThai = "CHO_XAC_NHAN"
            });
            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                DongGoiId = pkg.Id,
                PhieuGiaoNhanId = handover.Id,
                DonViThucHienId = partner.Id,
                HanhDong = "XUAT_KHO_CHUYEN_GIAO",
                NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = partner.TinhThanh,
                MoTa = $"Tạo phiếu giao {maPhieu} chuyển {pkg.MaDongGoi} tới {receiver.TenDonVi}.",
                ThoiGian = now
            });
        }

        foreach (var tag in tags)
        {
            _db.ChiTietGiaoNhans.Add(new ChiTietGiaoNhan
            {
                PhieuId = handover.Id,
                TemId = tag.Id,
                TrangThai = "CHO_XAC_NHAN"
            });
            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                TemId = tag.Id,
                PhieuGiaoNhanId = handover.Id,
                DonViThucHienId = partner.Id,
                HanhDong = "XUAT_KHO_CHUYEN_GIAO",
                NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = partner.TinhThanh,
                MoTa = $"Tạo phiếu giao {maPhieu} chuyển tem {tag.MaTem} tới {receiver.TenDonVi}.",
                ThoiGian = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Created($"/api/partner/handovers/{handover.Id}", new
        {
            handover.Id,
            handover.MaPhieu,
            handover.TrangThai,
            benGiao = partner.TenDonVi,
            benNhan = receiver.TenDonVi,
            soMuc = packages.Count + tags.Count
        });
    }

    [HttpPatch("handovers/{id:int}/respond")]
    public async Task<IActionResult> RespondHandoverAsync(
        int id,
        [FromBody] RespondHandoverRequest request,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(null, cancellationToken);
        if (error is not null) return error;

        var action = request.HanhDong.Trim().ToUpperInvariant();
        if (action is not ("XAC_NHAN" or "SAI_LECH" or "TRA_LAI"))
        {
            return BadRequest(new { message = "HanhDong phải là XAC_NHAN, SAI_LECH hoặc TRA_LAI." });
        }

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var handover = await _db.PhieuGiaoNhans
            .Include(h => h.BenGiao)
            .Include(h => h.BenNhan)
            .Include(h => h.ChiTiets)
                .ThenInclude(c => c.DongGoi)
            .Include(h => h.ChiTiets)
                .ThenInclude(c => c.Tem)
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (handover is null)
        {
            return NotFound(new { message = "Không tìm thấy phiếu giao nhận." });
        }

        if (!isAdmin && handover.BenNhanId != partner!.Id)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Chỉ bên nhận hàng mới có quyền phản hồi phiếu giao nhận này." });
        }

        if (handover.TrangThai != "CHO_XAC_NHAN")
        {
            return Conflict(new { message = $"Phiếu giao nhận đã ở trạng thái {handover.TrangThai}, không thể xử lý lại." });
        }

        var now = DateTime.UtcNow;
        var targetStatus = action switch
        {
            "XAC_NHAN" => "DA_NHAN",
            "SAI_LECH" => "SAI_LECH",
            _ => "TRA_LAI"
        };

        handover.TrangThai = targetStatus;
        handover.NgayXacNhan = now;
        if (!string.IsNullOrWhiteSpace(request.GhiChu))
        {
            handover.GhiChu = request.GhiChu.Trim();
        }

        var directPkgIds = handover.ChiTiets.Where(c => c.DongGoiId.HasValue).Select(c => c.DongGoiId!.Value).ToList();
        var childPkgs = directPkgIds.Count == 0
            ? new List<DonViDongGoi>()
            : await _db.DonViDongGois.Where(d => d.ChaId.HasValue && directPkgIds.Contains(d.ChaId.Value)).ToListAsync(cancellationToken);

        var allPkgIds = directPkgIds.Concat(childPkgs.Select(c => c.Id)).Distinct().ToList();
        var affectedPkgs = allPkgIds.Count == 0
            ? new List<DonViDongGoi>()
            : await _db.DonViDongGois.Where(d => allPkgIds.Contains(d.Id)).ToListAsync(cancellationToken);

        var directTagIds = handover.ChiTiets.Where(c => c.TemId.HasValue).Select(c => c.TemId!.Value).ToList();
        var affectedTags = await _db.TemXacThucs
            .Where(t => directTagIds.Contains(t.Id) || (t.DongGoiId.HasValue && allPkgIds.Contains(t.DongGoiId.Value)))
            .ToListAsync(cancellationToken);

        foreach (var ct in handover.ChiTiets)
        {
            ct.TrangThai = targetStatus;
            ct.GhiChu = request.GhiChu?.Trim();

            _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
            {
                TemId = ct.TemId,
                DongGoiId = ct.DongGoiId,
                PhieuGiaoNhanId = handover.Id,
                DonViThucHienId = handover.BenNhanId,
                HanhDong = action switch
                {
                    "XAC_NHAN" => "XAC_NHAN_NHAP_KHO",
                    "SAI_LECH" => "BAO_SAI_LECH_GIAO_NHAN",
                    _ => "TRA_LAI_HANG"
                },
                NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = handover.BenNhan.TinhThanh,
                MoTa = $"Phiếu {handover.MaPhieu}: {handover.BenNhan.TenDonVi} phản hồi {targetStatus}. {request.GhiChu}".Trim(),
                ThoiGian = now
            });
        }

        if (action == "XAC_NHAN")
        {
            foreach (var p in affectedPkgs) p.DonViHienTaiId = handover.BenNhanId;
            foreach (var t in affectedTags) t.DonViHienTaiId = handover.BenNhanId;
        }
        else if (action == "TRA_LAI")
        {
            foreach (var p in affectedPkgs) p.DonViHienTaiId = handover.BenGiaoId;
            foreach (var t in affectedTags) t.DonViHienTaiId = handover.BenGiaoId;
        }
        else if (action == "SAI_LECH")
        {
            _db.CanhBaoGianLans.Add(new CanhBaoGianLan
            {
                TemId = affectedTags.FirstOrDefault()?.Id,
                LoId = affectedPkgs.FirstOrDefault()?.LoId ?? affectedTags.FirstOrDefault()?.LoId,
                PhieuGiaoNhanId = handover.Id,
                LoaiCanhBao = "SAI_LECH_GIAO_NHAN",
                MucDo = "CAO",
                MoTa = $"Phiếu giao nhận {handover.MaPhieu} ({handover.BenGiao.TenDonVi} -> {handover.BenNhan.TenDonVi}) báo sai lệch: {request.GhiChu}",
                TrangThai = "MOI",
                ThoiGianPhatHien = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = $"Đã cập nhật phiếu {handover.MaPhieu} sang trạng thái {handover.TrangThai}.",
            handover.Id,
            handover.MaPhieu,
            handover.TrangThai,
            soDongGoiCapNhat = affectedPkgs.Count,
            soTemCapNhat = affectedTags.Count
        });
    }

    [HttpPost("pos/sell")]
    public async Task<IActionResult> PosSellAsync(
        [FromBody] PosSellRequest request,
        [FromQuery] int? doiTacId,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var code = request.MaTem.Trim().ToUpperInvariant();
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var tag = await _db.TemXacThucs
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Include(t => t.BaoHanh)
            .FirstOrDefaultAsync(t => t.MaTem == code, cancellationToken);

        if (tag is null)
        {
            return NotFound(new { message = "Không tìm thấy mã tem." });
        }

        if (!isAdmin && tag.DonViHienTaiId != partner!.Id)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Tem này không thuộc tồn kho hiện tại của đơn vị bạn." });
        }

        if (tag.TrangThai is "BI_KHOA" or "THU_HOI" or "CHUA_KICH_HOAT")
        {
            return BadRequest(new { message = $"Không thể bán tem đang ở trạng thái {tag.TrangThai}." });
        }

        if (tag.TrangThai == "DA_BAN")
        {
            return Conflict(new { message = "Tem này đã được đánh dấu bán POS trước đó." });
        }

        tag.TrangThai = "DA_BAN";
        _db.NhatKyHanhTrinhs.Add(new NhatKyHanhTrinh
        {
            TemId = tag.Id,
            DonViThucHienId = partner?.Id,
            HanhDong = "BAN_POS_CHINH_HANG",
            NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
            DiaDiem = partner?.TinhThanh ?? "POS",
            MoTa = $"Bán lẻ chính hãng tại {(partner?.TenDonVi ?? "Admin POS")}.",
            ThoiGian = now
        });

        BaoHanhDienTu? createdWarranty = null;
        var months = tag.LoSanPham.SanPham.SoThangBaoHanh;
        if (request.KichHoatBaoHanhTaiCuaHang && months > 0 && tag.BaoHanh is null)
        {
            createdWarranty = new BaoHanhDienTu
            {
                TemId = tag.Id,
                HoTenKhach = string.IsNullOrWhiteSpace(request.HoTenKhach) ? null : request.HoTenKhach.Trim(),
                SoDienThoaiMaHoa = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : _privacyService.EncryptPhone(request.SoDienThoai),
                SdtChe = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : _privacyService.MaskPhone(request.SoDienThoai),
                KichHoatTaiCuaHang = true,
                DaiLyKichHoatId = partner?.Id,
                NgayKichHoat = now,
                NgayHetHan = now.AddMonths(months)
            };
            _db.BaoHanhDienTus.Add(createdWarranty);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Ghi nhận bán hàng POS thành công.",
            maTem = tag.MaTem,
            trangThai = tag.TrangThai,
            baoHanhDaKhoiTao = createdWarranty is not null,
            ngayHetHanBaoHanh = createdWarranty?.NgayHetHan
        });
    }

    [HttpPost("vouchers/redeem")]
    public async Task<IActionResult> RedeemCustomerVoucherAsync(
        [FromBody] RedeemVoucherAtPartnerRequest request,
        [FromQuery] int? doiTacId,
        CancellationToken cancellationToken)
    {
        var (partner, _, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var code = request.MaVoucher.Trim().ToUpperInvariant();
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var voucher = await _db.EvoucherKhachHangs
            .Include(v => v.QuaTang)
            .Include(v => v.TaiKhoan)
            .FirstOrDefaultAsync(v => v.MaVoucher == code, cancellationToken);

        if (voucher is null)
        {
            return NotFound(new { message = "Không tìm thấy mã E-Voucher." });
        }

        if (voucher.TrangThai == "DA_DUNG")
        {
            return Conflict(new
            {
                message = "E-Voucher này đã được sử dụng trước đó (mỗi mã chỉ dùng 1 lần).",
                thoiGianSuDung = voucher.ThoiGianSuDung
            });
        }

        if (voucher.TrangThai == "HET_HAN" || voucher.NgayHetHan < now)
        {
            voucher.TrangThai = "HET_HAN";
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return BadRequest(new { message = "E-Voucher đã hết hạn sử dụng.", ngayHetHan = voucher.NgayHetHan });
        }

        voucher.TrangThai = "DA_DUNG";
        voucher.DaiLyXacNhanId = partner?.Id;
        voucher.ThoiGianSuDung = now;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _auditService.WriteAsync(
            User.GetUserId(), User.GetUserRole(), "PARTNER_REDEEM_EVOUCHER", "EVOUCHER_KHACH_HANG", voucher.MaVoucher,
            _privacyService.HashIp(HttpContext.GetClientIp()),
            $"Xác nhận sử dụng E-Voucher {voucher.MaVoucher} ({voucher.QuaTang.TenQua}).",
            cancellationToken);

        return Ok(new
        {
            message = "Xác nhận áp dụng E-Voucher 1 lần thành công.",
            maVoucher = voucher.MaVoucher,
            tenQua = voucher.QuaTang.TenQua,
            giaTriHienThi = voucher.QuaTang.GiaTriHienThi,
            khachHang = voucher.TaiKhoan.HoTen,
            trangThai = voucher.TrangThai,
            thoiGianSuDung = voucher.ThoiGianSuDung
        });
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrdersAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, _, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var query = _db.DonDatMuaChuyenTieps
            .AsNoTracking()
            .Include(o => o.SanPham)
            .Include(o => o.DaiLy)
            .AsQueryable();

        if (partner is not null)
        {
            query = query.Where(o => o.DaiLyId == partner.Id);
        }

        var list = await query.OrderByDescending(o => o.NgayTao)
            .Select(o => new
            {
                o.Id,
                o.MaDon,
                tenSanPham = o.SanPham.TenSanPham,
                tenDaiLy = o.DaiLy.TenDonVi,
                o.HoTenNguoiNhan,
                o.SdtChe,
                o.Sdt4SoCuoi,
                o.DiaChiGiao,
                o.SoLuong,
                o.GhiChu,
                o.TrangThai,
                o.NgayTao
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPatch("orders/{id:int}")]
    public async Task<IActionResult> UpdateOrderAsync(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(null, cancellationToken);
        if (error is not null) return error;

        var status = request.TrangThai.Trim().ToUpperInvariant();
        if (!ValidOrderStatuses.Contains(status))
        {
            return BadRequest(new { message = "Trạng thái đơn không hợp lệ (MOI_CHUYEN, DAI_LY_DA_LIEN_HE, HOAN_TAT, DA_HUY)." });
        }

        var order = await _db.DonDatMuaChuyenTieps.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound(new { message = "Không tìm thấy đơn đặt mua chuyển tiếp." });
        }

        if (!isAdmin && order.DaiLyId != partner!.Id)
        {
            return Forbid();
        }

        order.TrangThai = status;
        if (!string.IsNullOrWhiteSpace(request.GhiChu))
        {
            order.GhiChu = request.GhiChu.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Cập nhật đơn đặt mua thành công.", order.Id, order.MaDon, order.TrangThai });
    }

    [HttpGet("warranty-claims")]
    public async Task<IActionResult> GetWarrantyClaimsAsync([FromQuery] int? doiTacId, CancellationToken cancellationToken)
    {
        var (partner, _, error) = await ResolveContextAsync(doiTacId, cancellationToken);
        if (error is not null) return error;

        var query = _db.YeuCauBaoHanhs
            .AsNoTracking()
            .Include(c => c.BaoHanh)
                .ThenInclude(b => b.Tem)
                    .ThenInclude(t => t.LoSanPham)
                        .ThenInclude(l => l.SanPham)
            .AsQueryable();

        if (partner is not null)
        {
            query = query.Where(c =>
                c.BaoHanh.DaiLyKichHoatId == partner.Id ||
                c.BaoHanh.Tem.LoSanPham.DoanhNghiepId == partner.Id ||
                c.BaoHanh.Tem.DonViHienTaiId == partner.Id);
        }

        var list = await query.OrderByDescending(c => c.NgayTao)
            .Select(c => new
            {
                c.Id,
                c.MaYeuCau,
                maTem = c.BaoHanh.Tem.MaTem,
                tenSanPham = c.BaoHanh.Tem.LoSanPham.SanPham.TenSanPham,
                hoTenKhach = c.BaoHanh.HoTenKhach,
                sdtChe = c.BaoHanh.SdtChe,
                c.MoTaLoi,
                c.DiemBaoHanh,
                c.TrangThai,
                c.GhiChuXuLy,
                c.NgayTao,
                c.NgayCapNhat
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPatch("warranty-claims/{id:int}/status")]
    public async Task<IActionResult> UpdateWarrantyClaimStatusAsync(
        int id,
        [FromBody] UpdateWarrantyClaimStatusRequest request,
        CancellationToken cancellationToken)
    {
        var (partner, isAdmin, error) = await ResolveContextAsync(null, cancellationToken);
        if (error is not null) return error;

        var status = request.TrangThai.Trim().ToUpperInvariant();
        if (!ValidClaimStatuses.Contains(status))
        {
            return BadRequest(new { message = "Trạng thái bảo hành phải là YEU_CAU, DANG_XU_LY, HOAN_THANH hoặc TU_CHOI." });
        }

        var claim = await _db.YeuCauBaoHanhs
            .Include(c => c.BaoHanh)
                .ThenInclude(b => b.Tem)
                    .ThenInclude(t => t.LoSanPham)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (claim is null)
        {
            return NotFound(new { message = "Không tìm thấy phiếu yêu cầu bảo hành." });
        }

        if (!isAdmin &&
            claim.BaoHanh.DaiLyKichHoatId != partner!.Id &&
            claim.BaoHanh.Tem.LoSanPham.DoanhNghiepId != partner.Id &&
            claim.BaoHanh.Tem.DonViHienTaiId != partner.Id)
        {
            return Forbid();
        }

        claim.TrangThai = status;
        claim.GhiChuXuLy = request.GhiChuXuLy?.Trim();
        claim.NgayCapNhat = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Cập nhật tiến độ bảo hành thành công.",
            claim.Id,
            claim.MaYeuCau,
            claim.TrangThai,
            claim.GhiChuXuLy,
            claim.NgayCapNhat
        });
    }
}
