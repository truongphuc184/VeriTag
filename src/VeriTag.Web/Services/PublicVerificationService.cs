using System.Data;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.DTOs;
using VeriTag.Web.Entities;
using VeriTag.Web.Security;

namespace VeriTag.Web.Services;

public sealed class PublicVerificationService
{
    private readonly VeriTagDbContext _db;
    private readonly PinHashService _pinHashService;
    private readonly PinThrottleService _pinThrottleService;
    private readonly PrivacyService _privacyService;
    private readonly TokenService _tokenService;

    public PublicVerificationService(
        VeriTagDbContext db,
        PinHashService pinHashService,
        PinThrottleService pinThrottleService,
        PrivacyService privacyService,
        TokenService tokenService)
    {
        _db = db;
        _pinHashService = pinHashService;
        _pinThrottleService = pinThrottleService;
        _privacyService = privacyService;
        _tokenService = tokenService;
    }

    public async Task<ScanResultResponse> ScanAsync(
        string maTem,
        decimal? viDo,
        decimal? kinhDo,
        string? khuVuc,
        string? tinh,
        string clientIp,
        string? userAgent,
        int? khachHangId,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = (maTem ?? string.Empty).Trim().ToUpperInvariant();
        var tag = await _db.TemXacThucs
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
                    .ThenInclude(p => p.DoanhNghiep)
            .FirstOrDefaultAsync(t => t.MaTem == normalizedCode, cancellationToken);

        if (tag is null)
        {
            return new ScanResultResponse(
                MaTem: normalizedCode,
                TrangThaiXacThuc: "KHONG_TON_TAI",
                ThongBao: "Mã tem không tồn tại trên hệ thống VeriTag. Cảnh giác nguy cơ hàng giả.",
                TrangThaiTem: null,
                SoSeriTrongLo: null,
                CapDoTem: null,
                SoLuotQuet: 0,
                LuotQuetThuMay: 0,
                SoThietBiUocTinh: 0,
                LanQuetDauLuc: null,
                KhuVucUocTinh: khuVuc,
                SanPham: null,
                Lo: null,
                DiemBanChinhHang: Array.Empty<ScanSellerDto>());
        }

        var now = DateTime.UtcNow;
        var ipHash = _privacyService.HashIp(clientIp);
        var deviceHash = _privacyService.ComputeDeviceHash(ipHash, userAgent);
        var roundedLat = _privacyService.RoundGps(viDo);
        var roundedLng = _privacyService.RoundGps(kinhDo);
        var estimatedArea = string.IsNullOrWhiteSpace(khuVuc) ? (string.IsNullOrWhiteSpace(tinh) ? null : tinh.Trim()) : khuVuc.Trim();

        string classification;
        string message;
        string scanResultCode;
        int scanNumber;
        int estimatedDevices;

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        tag.SoLuotQuet += 1;
        tag.LanQuetDauLuc ??= now;
        scanNumber = tag.SoLuotQuet;

        if (tag.TrangThai == "THU_HOI" || tag.LoSanPham.TrangThai == "THU_HOI")
        {
            classification = "THU_HOI";
            scanResultCode = "THU_HOI";
            message = "CẢNH BÁO KHẨN: Sản phẩm thuộc lô đã bị thu hồi. Không sử dụng và liên hệ nhà sản xuất/điểm bán.";
        }
        else if (tag.TrangThai == "BI_KHOA")
        {
            classification = "BI_KHOA";
            scanResultCode = "BI_KHOA";
            message = "CẢNH BÁO: Mã tem này đã bị quản trị viên khóa do phát hiện dấu hiệu bất thường.";
        }
        else if (tag.TrangThai == "CHUA_KICH_HOAT")
        {
            classification = "CHUA_KICH_HOAT";
            scanResultCode = "CHUA_KICH_HOAT";
            message = "Mã tem tồn tại nhưng chưa được kích hoạt phát hành chính thức.";
        }
        else if (scanNumber == 1)
        {
            classification = "CHINH_HANG_LAN_DAU";
            scanResultCode = "HOP_LE";
            message = "Sản phẩm chính hãng được quét lần đầu tiên. Hãy cào lớp phủ và nhập mã bí mật 6 số để xác thực mức cao nhất.";
        }
        else
        {
            classification = "NGHI_NGO_QUET_LAP";
            scanResultCode = "NGHI_NGO";
            message = $"Tem đã được quét nhiều lần (lượt thứ {scanNumber}). Vui lòng kiểm tra số thiết bị ước tính và nhập mã PIN lớp cào để đối chiếu.";
        }

        _db.LichSuQuets.Add(new LichSuQuet
        {
            TemId = tag.Id,
            KhachHangId = khachHangId,
            IpHash = ipHash,
            DeviceHash = deviceHash,
            ViDoLamTron = roundedLat,
            KinhDoLamTron = roundedLng,
            KhuVuc = estimatedArea,
            UserAgent = userAgent?.Length > 500 ? userAgent[..500] : userAgent,
            KetQuaQuet = scanResultCode,
            ThoiGian = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        estimatedDevices = await _db.LichSuQuets
            .Where(s => s.TemId == tag.Id)
            .Select(s => s.DeviceHash)
            .Distinct()
            .CountAsync(cancellationToken);

        if (classification == "NGHI_NGO_QUET_LAP" && (estimatedDevices >= 2 || scanNumber >= 3))
        {
            var hasOpenAlert = await _db.CanhBaoGianLans.AnyAsync(
                a => a.TemId == tag.Id && a.LoaiCanhBao == "NHAN_BAN_TEM" && a.TrangThai == "MOI",
                cancellationToken);

            if (!hasOpenAlert)
            {
                _db.CanhBaoGianLans.Add(new CanhBaoGianLan
                {
                    TemId = tag.Id,
                    LoId = tag.LoId,
                    LoaiCanhBao = "NHAN_BAN_TEM",
                    MucDo = estimatedDevices >= 3 ? "NGHIEM_TRONG" : "CAO",
                    MoTa = $"Tem {tag.MaTem} bị quét lặp {scanNumber} lần trên khoảng {estimatedDevices} thiết bị khác nhau.",
                    TrangThai = "MOI",
                    ThoiGianPhatHien = now
                });
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        await tx.CommitAsync(cancellationToken);

        var sp = tag.LoSanPham.SanPham;
        var provinceHint = !string.IsNullOrWhiteSpace(tinh) ? tinh.Trim() : estimatedArea;
        var approvedSellers = await _db.DoiTacs
            .AsNoTracking()
            .Where(d => d.DaDuyet && d.ChoPhepBanChinhHang)
            .ToListAsync(cancellationToken);

        var sellerDtos = approvedSellers
            .Select(s =>
            {
                var sameProvince = !string.IsNullOrWhiteSpace(provinceHint) &&
                    (provinceHint.Contains(s.TinhThanh, StringComparison.OrdinalIgnoreCase) ||
                     s.TinhThanh.Contains(provinceHint, StringComparison.OrdinalIgnoreCase));
                return new ScanSellerDto(
                    DoiTacId: s.Id,
                    TenDonVi: s.TenDonVi,
                    TinhThanh: s.TinhThanh,
                    DiaChi: s.DiaChi,
                    SoDienThoaiLienHe: s.SoDienThoaiLienHe,
                    MoTaGiaoHang: s.MoTaGiaoHang,
                    CungTinh: sameProvince,
                    GiaThamKhao: sp.GiaThamKhao,
                    DonViTinh: sp.DonViTinh);
            })
            .OrderByDescending(s => s.CungTinh)
            .ThenBy(s => s.TenDonVi)
            .ToList();

        return new ScanResultResponse(
            MaTem: tag.MaTem,
            TrangThaiXacThuc: classification,
            ThongBao: message,
            TrangThaiTem: tag.TrangThai,
            SoSeriTrongLo: tag.SoSeriTrongLo,
            CapDoTem: tag.CapDoTem,
            SoLuotQuet: tag.SoLuotQuet,
            LuotQuetThuMay: scanNumber,
            SoThietBiUocTinh: estimatedDevices,
            LanQuetDauLuc: tag.LanQuetDauLuc,
            KhuVucUocTinh: estimatedArea,
            SanPham: new ScanProductDto(
                sp.Id, sp.TenSanPham, sp.ThuongHieu, sp.XuatXu, sp.DonViTinh,
                sp.MaVachEan13, sp.GiaThamKhao, sp.SoThangBaoHanh, sp.DiemThuong,
                sp.AnhUrl, sp.MoTa, sp.ChungNhanUrl,
                sp.DanhMuc, sp.QuyCach, sp.ThanhPhan, sp.HuongDanSuDung,
                sp.BaoQuan, sp.TieuChuanApDung, sp.SoCongBo, sp.NhanBietThatGia,
                sp.DoanhNghiep.TenDonVi, sp.DoanhNghiep.MaSoThue,
                sp.DoanhNghiep.DiaChi, sp.DoanhNghiep.TinhThanh),
            Lo: new ScanBatchDto(
                tag.LoSanPham.Id, tag.LoSanPham.SoLo,
                tag.LoSanPham.NgaySanXuat, tag.LoSanPham.HanSuDung, tag.LoSanPham.TrangThai),
            DiemBanChinhHang: sellerDtos);
    }

    public async Task<(int StatusCode, object Body)> VerifyPinAsync(
        string maTem,
        string pin,
        string clientIp,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = (maTem ?? string.Empty).Trim().ToUpperInvariant();
        var tag = await _db.TemXacThucs
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Include(t => t.DongGoi)
            .Include(t => t.BaoHanh)
                .ThenInclude(b => b!.YeuCauBaoHanhs)
            .FirstOrDefaultAsync(t => t.MaTem == normalizedCode, cancellationToken);

        if (tag is null)
        {
            return (StatusCodes.Status404NotFound, new { message = "Không tìm thấy mã tem." });
        }

        if (tag.TrangThai == "BI_KHOA" || tag.TrangThai == "THU_HOI" || tag.LoSanPham.TrangThai == "THU_HOI")
        {
            return (StatusCodes.Status400BadRequest, new
            {
                message = "Tem đang bị khóa hoặc thuộc lô đã thu hồi, không thể xác thực PIN.",
                trangThai = tag.TrangThai
            });
        }

        var ipHash = _privacyService.HashIp(clientIp);
        var (isLocked, lockedUntil) = await _pinThrottleService.CheckLockAsync(tag.Id, ipHash, cancellationToken);
        if (isLocked)
        {
            return (StatusCodes.Status429TooManyRequests, new
            {
                message = "Bạn đã nhập sai mã PIN quá 5 lần trong 24 giờ. Vui lòng thử lại sau.",
                biKhoaDen = lockedUntil
            });
        }

        var isValid = _pinHashService.VerifyPin(pin, tag.PinSalt, tag.PinHash);
        if (!isValid)
        {
            var (lockedNow, attempts) = await _pinThrottleService.RecordFailedAttemptAsync(tag.Id, tag.MaTem, ipHash, cancellationToken);
            if (lockedNow)
            {
                return (StatusCodes.Status429TooManyRequests, new
                {
                    message = "Nhập sai mã PIN quá 5 lần trong 24 giờ. Chức năng xác thực PIN đã bị tạm khóa.",
                    soLanSai = attempts
                });
            }

            return (StatusCodes.Status400BadRequest, new
            {
                message = "Mã bí mật 6 số không chính xác.",
                soLanSai = attempts,
                soLanConLai = Math.Max(0, PinThrottleService.MaxWrongAttemptsPer24Hours - attempts)
            });
        }

        await _pinThrottleService.ResetAttemptsAsync(tag.Id, ipHash, cancellationToken);

        var now = DateTime.UtcNow;
        bool isFirstPin;

        await using (var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken))
        {
            isFirstPin = tag.SoLanXacThucPin == 0;
            tag.SoLanXacThucPin += 1;
            tag.LanXacThucPinDauLuc ??= now;
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        // Thu thập hành trình ở cả cấp Tem, Tờ (DongGoiId) và Thùng cha (ChaId)
        var packageIds = new List<int>();
        if (tag.DongGoiId.HasValue)
        {
            packageIds.Add(tag.DongGoiId.Value);
            if (tag.DongGoi?.ChaId.HasValue == true)
            {
                packageIds.Add(tag.DongGoi.ChaId.Value);
            }
        }

        var journey = await _db.NhatKyHanhTrinhs
            .AsNoTracking()
            .Include(n => n.DonViThucHien)
            .Where(n => n.TemId == tag.Id || (n.TemId == null && n.DongGoiId.HasValue && packageIds.Contains(n.DongGoiId.Value)))
            .OrderBy(n => n.ThoiGian)
            .Select(n => new JourneyItemDto(
                n.Id,
                n.HanhDong,
                n.NhanXacThuc,
                n.DonViThucHien != null ? n.DonViThucHien.TenDonVi : null,
                n.DiaDiem,
                n.MoTa,
                n.ThoiGian))
            .ToListAsync(cancellationToken);

        var sp = tag.LoSanPham.SanPham;
        var bh = tag.BaoHanh;
        var latestClaim = bh?.YeuCauBaoHanhs.OrderByDescending(c => c.NgayTao).FirstOrDefault();
        var warrantyInfo = new WarrantyPublicInfoDto(
            HoTroBaoHanh: sp.SoThangBaoHanh > 0,
            SoThangBaoHanh: sp.SoThangBaoHanh,
            DaKichHoat: bh is not null,
            ChoKhachTuKichHoat: sp.SoThangBaoHanh > 0 && (bh is null || string.IsNullOrWhiteSpace(bh.HoTenKhach)),
            HoTenKhach: bh?.HoTenKhach,
            SdtChe: bh?.SdtChe,
            NgayKichHoat: bh?.NgayKichHoat,
            NgayHetHan: bh?.NgayHetHan,
            MaYeuCauGanNhat: latestClaim?.MaYeuCau,
            TrangThaiYeuCauGanNhat: latestClaim?.TrangThai);

        var recentScans = await _db.LichSuQuets
            .AsNoTracking()
            .Where(s => s.TemId == tag.Id)
            .OrderByDescending(s => s.ThoiGian)
            .Take(10)
            .Select(s => new ScanHistoryBriefItemDto(s.KhuVuc, s.ViDoLamTron, s.KinhDoLamTron, s.KetQuaQuet, s.ThoiGian))
            .ToListAsync(cancellationToken);

        var distinctDevices = await _db.LichSuQuets
            .Where(s => s.TemId == tag.Id)
            .Select(s => s.DeviceHash)
            .Distinct()
            .CountAsync(cancellationToken);

        var verificationToken = _tokenService.CreateVerificationToken(tag.Id, tag.MaTem, expiryMinutes: 15);

        var response = new VerifyPinResponse(
            HopLe: true,
            MaTem: tag.MaTem,
            LaLanDauNhapPin: isFirstPin,
            SoLanXacThucPin: tag.SoLanXacThucPin,
            LanNhapPinDauLuc: tag.LanXacThucPinDauLuc,
            VerificationToken: verificationToken,
            TokenHetHanPhut: 15,
            HanhTrinh: journey,
            BaoHanh: warrantyInfo,
            ThongKeQuet: new ScanHistorySummaryDto(
                TongLuotQuet: tag.SoLuotQuet,
                SoThietBiUocTinh: distinctDevices,
                LanQuetDauLuc: tag.LanQuetDauLuc,
                QuetGanNhat: recentScans));

        return (StatusCodes.Status200OK, response);
    }
}
