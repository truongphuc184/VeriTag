using System.Text;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Entities;
using VeriTag.Web.Security;

namespace VeriTag.Web.Data;

public sealed class DemoDataSeeder
{
    public const string DevPassword = "VeriTagDemo@2026!";

    private readonly VeriTagDbContext _db;
    private readonly PasswordHasher _passwordHasher;
    private readonly PinHashService _pinHashService;
    private readonly PrivacyService _privacyService;
    private readonly CodeGeneratorService _codeGenerator;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(
        VeriTagDbContext db,
        PasswordHasher passwordHasher,
        PinHashService pinHashService,
        PrivacyService privacyService,
        CodeGeneratorService codeGenerator,
        IHostEnvironment environment,
        ILogger<DemoDataSeeder> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _pinHashService = pinHashService;
        _privacyService = privacyService;
        _codeGenerator = codeGenerator;
        _environment = environment;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var alreadySeeded = await _db.TaiKhoans.AnyAsync(x => x.Email == "admin@veritag.local", cancellationToken);
        if (alreadySeeded)
        {
            await EnrichExistingDemoProductsAsync(cancellationToken);
            _logger.LogInformation("DemoDataSeeder: dữ liệu demo đã tồn tại, đã đồng bộ đầy đủ thông số sản phẩm chi tiết.");
            await WriteDemoGuideAsync(cancellationToken);
            return;
        }

        var now = DateTime.UtcNow;
        var passwordHash = _passwordHasher.HashPassword(DevPassword);

        // 1. Tài khoản (1 Admin, 5 Đối tác đã duyệt, 1 Đối tác chờ duyệt, 2 Khách hàng)
        var adminAcc = new TaiKhoan
        {
            Email = "admin@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Nguyễn Quản Trị",
            SoDienThoai = "0901000001",
            VaiTro = "ADMIN",
            DangHoatDong = true,
            BatMfa = false,
            NgayTao = now.AddDays(-60),
            NgayCapNhat = now.AddDays(-60)
        };

        var dnsx1Acc = new TaiKhoan
        {
            Email = "dnsx1@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Phạm Văn Hùng",
            SoDienThoai = "0902111222",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-55),
            NgayCapNhat = now.AddDays(-55)
        };

        var dnsx2Acc = new TaiKhoan
        {
            Email = "dnsx2@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Nguyễn Thị Lan Anh",
            SoDienThoai = "0903222333",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-52),
            NgayCapNhat = now.AddDays(-52)
        };

        var npp1Acc = new TaiKhoan
        {
            Email = "npp1@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Đỗ Quốc Bảo",
            SoDienThoai = "0904333444",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-48),
            NgayCapNhat = now.AddDays(-48)
        };

        var dailyHnAcc = new TaiKhoan
        {
            Email = "daily.hn@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Vũ Hoàng Nam",
            SoDienThoai = "0905444555",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-45),
            NgayCapNhat = now.AddDays(-45)
        };

        var dailyHcmAcc = new TaiKhoan
        {
            Email = "daily.hcm@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Lê Ngọc Thảo",
            SoDienThoai = "0906555666",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-44),
            NgayCapNhat = now.AddDays(-44)
        };

        var pendingPartnerAcc = new TaiKhoan
        {
            Email = "doitac.choduyet@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Trịnh Minh Phát",
            SoDienThoai = "0907666777",
            VaiTro = "DOI_TAC",
            DangHoatDong = true,
            NgayTao = now.AddDays(-2),
            NgayCapNhat = now.AddDays(-2)
        };

        var khach1Acc = new TaiKhoan
        {
            Email = "khach1@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Trần Minh Quân",
            SoDienThoai = "0901234099",
            VaiTro = "KHACH_HANG",
            DangHoatDong = true,
            NgayTao = now.AddDays(-30),
            NgayCapNhat = now.AddDays(-30)
        };

        var khach2Acc = new TaiKhoan
        {
            Email = "khach2@veritag.local",
            MatKhauHash = passwordHash,
            HoTen = "Lê Thu Hà",
            SoDienThoai = "0987654321",
            VaiTro = "KHACH_HANG",
            DangHoatDong = true,
            NgayTao = now.AddDays(-18),
            NgayCapNhat = now.AddDays(-18)
        };

        _db.TaiKhoans.AddRange(
            adminAcc, dnsx1Acc, dnsx2Acc, npp1Acc, dailyHnAcc, dailyHcmAcc, pendingPartnerAcc, khach1Acc, khach2Acc);
        await _db.SaveChangesAsync(cancellationToken);

        // 2. Đối tác (5 đã duyệt + 1 chờ duyệt)
        var dnsx1 = new DoiTac
        {
            TaiKhoanId = dnsx1Acc.Id,
            TenDonVi = "Công ty CP Sơn & Nước Giải Khát Việt Xanh",
            LoaiDoiTac = "DOANH_NGHIEP_SX",
            MaSoThue = "0108123456",
            GoiDichVu = "DISTRIBUTION_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Hà Nội",
            DiaChi = "Lô CN4, KCN Quang Minh, Mê Linh, Hà Nội",
            SoDienThoaiLienHe = "02438123456",
            HoSoPhapLy = "/docs/legal/vietxanh-gpkd.pdf",
            NgayTao = now.AddDays(-55),
            NgayDuyet = now.AddDays(-54)
        };

        var dnsx2 = new DoiTac
        {
            TaiKhoanId = dnsx2Acc.Id,
            TenDonVi = "Công ty TNHH Nông Sản & Gia Dụng An Tâm",
            LoaiDoiTac = "DOANH_NGHIEP_SX",
            MaSoThue = "0312654321",
            GoiDichVu = "GROWTH_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "TP. Hồ Chí Minh",
            DiaChi = "Số 28 Đường số 7, KCN Tân Bình, TP. Hồ Chí Minh",
            SoDienThoaiLienHe = "02838654321",
            HoSoPhapLy = "/docs/legal/antam-gpkd.pdf",
            NgayTao = now.AddDays(-52),
            NgayDuyet = now.AddDays(-51)
        };

        var npp1 = new DoiTac
        {
            TaiKhoanId = npp1Acc.Id,
            TenDonVi = "Công ty TNHH Phân Phối Tổng Hợp Bắc Nam",
            LoaiDoiTac = "NHA_PHAN_PHOI",
            MaSoThue = "0109222333",
            GoiDichVu = "DISTRIBUTION_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Hà Nội",
            DiaChi = "Kho trung tâm 15 Ngọc Hồi, Hoàng Mai, Hà Nội",
            SoDienThoaiLienHe = "02439222333",
            HoSoPhapLy = "/docs/legal/bacnam-npp.pdf",
            NgayTao = now.AddDays(-48),
            NgayDuyet = now.AddDays(-47)
        };

        var dailyHn = new DoiTac
        {
            TaiKhoanId = dailyHnAcc.Id,
            TenDonVi = "Cửa hàng Chính Hãng VeriMart Hà Nội",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0109444555",
            GoiDichVu = "BRAND_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = true,
            TinhThanh = "Hà Nội",
            DiaChi = "Số 112 Phố Huế, Hai Bà Trưng, Hà Nội",
            SoDienThoaiLienHe = "02439444555",
            MoTaGiaoHang = "Giao hỏa tốc nội thành Hà Nội trong 2 giờ; miễn phí giao đơn từ 300.000đ; hỗ trợ quét tem VeriTag trước khi thanh toán.",
            HoSoPhapLy = "/docs/legal/verimart-hn.pdf",
            NgayTao = now.AddDays(-45),
            NgayDuyet = now.AddDays(-44)
        };

        var dailyHcm = new DoiTac
        {
            TaiKhoanId = dailyHcmAcc.Id,
            TenDonVi = "Đại lý Chính Hãng Sài Gòn Trust",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0314666777",
            GoiDichVu = "BRAND_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = true,
            TinhThanh = "TP. Hồ Chí Minh",
            DiaChi = "Số 245 Nguyễn Thị Minh Khai, Quận 1, TP. Hồ Chí Minh",
            SoDienThoaiLienHe = "02839666777",
            MoTaGiaoHang = "Giao trong ngày toàn TP.HCM (phí 20.000đ, miễn phí từ 500.000đ); hỗ trợ kích hoạt bảo hành điện tử ngay tại quầy.",
            HoSoPhapLy = "/docs/legal/saigontrust-hcm.pdf",
            NgayTao = now.AddDays(-44),
            NgayDuyet = now.AddDays(-43)
        };

        var pendingPartner = new DoiTac
        {
            TaiKhoanId = pendingPartnerAcc.Id,
            TenDonVi = "Cửa hàng Gia Dụng Minh Phát Đà Nẵng",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0401888999",
            GoiDichVu = "MINI_QR",
            DaDuyet = false,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Đà Nẵng",
            DiaChi = "Số 88 Nguyễn Văn Linh, Hải Châu, Đà Nẵng",
            SoDienThoaiLienHe = "02363888999",
            MoTaGiaoHang = "Giao khu vực Đà Nẵng trong 24 giờ.",
            HoSoPhapLy = "/docs/legal/minhphat-dn-pending.pdf",
            NgayTao = now.AddDays(-2)
        };

        _db.DoiTacs.AddRange(dnsx1, dnsx2, npp1, dailyHn, dailyHcm, pendingPartner);
        await _db.SaveChangesAsync(cancellationToken);

        // 3. Sản phẩm (4 sản phẩm chuẩn kèm thông số chi tiết & ảnh nội bộ)
        var spSon = new SanPham
        {
            DoanhNghiepId = dnsx1.Id,
            MaVachEan13 = "8936012340011",
            TenSanPham = "Sơn nội thất siêu bóng Việt Xanh 18L",
            ThuongHieu = "Việt Xanh Paint",
            XuatXu = "Việt Nam",
            DonViTinh = "Thùng 18L",
            GiaThamKhao = 1_850_000m,
            SoThangBaoHanh = 0,
            DiemThuong = 30,
            MoTa = "Sơn nước nội thất cao cấp ít mùi, chống bám bẩn, đạt tiêu chuẩn QCVN 16:2023/BXD.",
            NgayTao = now.AddDays(-40)
        };
        ApplyRichDemoProductSpecs(spSon);

        var spNuoc = new SanPham
        {
            DoanhNghiepId = dnsx1.Id,
            MaVachEan13 = "8936012340028",
            TenSanPham = "Nước tinh khiết đóng chai Việt Xanh 500ml",
            ThuongHieu = "Việt Xanh Aqua",
            XuatXu = "Việt Nam",
            DonViTinh = "Chai 500ml",
            GiaThamKhao = 10_000m,
            SoThangBaoHanh = 0,
            DiemThuong = 10,
            MoTa = "Nước tinh khiết đóng chai lọc RO 7 cấp, tiệt trùng UV & Ozone, phù hợp dán tem demo thực tế.",
            NgayTao = now.AddDays(-40)
        };
        ApplyRichDemoProductSpecs(spNuoc);

        var spMatOng = new SanPham
        {
            DoanhNghiepId = dnsx2.Id,
            MaVachEan13 = "8936056780035",
            TenSanPham = "Mật ong hoa rừng Tây Nguyên 500ml",
            ThuongHieu = "An Tâm Farm",
            XuatXu = "Đắk Lắk, Việt Nam",
            DonViTinh = "Chai 500ml",
            GiaThamKhao = 280_000m,
            SoThangBaoHanh = 0,
            DiemThuong = 20,
            MoTa = "Mật ong hoa rừng nguyên chất khai thác tự nhiên, kiểm định VSATTP từng lô.",
            NgayTao = now.AddDays(-38)
        };
        ApplyRichDemoProductSpecs(spMatOng);

        var spNoiCom = new SanPham
        {
            DoanhNghiepId = dnsx2.Id,
            MaVachEan13 = "8936056780042",
            TenSanPham = "Nồi cơm điện tử cao tần An Tâm 1,8L",
            ThuongHieu = "An Tâm Home",
            XuatXu = "Việt Nam",
            DonViTinh = "Chiếc",
            GiaThamKhao = 2_490_000m,
            SoThangBaoHanh = 12,
            DiemThuong = 50,
            MoTa = "Nồi cơm điện tử cao tần lòng niêu chống dính 5 lớp, bảo hành điện tử chính hãng 12 tháng qua VeriTag.",
            NgayTao = now.AddDays(-38)
        };
        ApplyRichDemoProductSpecs(spNoiCom);

        _db.SanPhams.AddRange(spSon, spNuoc, spMatOng, spNoiCom);
        await _db.SaveChangesAsync(cancellationToken);

        // 4. 4 Lô sản phẩm (tổng 65 tem >= 60 tem)
        var loNuoc = new LoSanPham
        {
            SanPhamId = spNuoc.Id,
            DoanhNghiepId = dnsx1.Id,
            SoLo = "LO-NUOC-2026-01",
            NgaySanXuat = new DateOnly(2026, 10, 1),
            HanSuDung = new DateOnly(2027, 10, 1),
            SoLuongTem = 20,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô nước tinh khiết 500ml phân phối khu vực Hà Nội.",
            NgayTao = now.AddDays(-35),
            NgayDuyet = now.AddDays(-34)
        };

        var loNoiCom = new LoSanPham
        {
            SanPhamId = spNoiCom.Id,
            DoanhNghiepId = dnsx2.Id,
            SoLo = "LO-NOICOM-2026-01",
            NgaySanXuat = new DateOnly(2026, 9, 15),
            HanSuDung = new DateOnly(2029, 9, 15),
            SoLuongTem = 15,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô nồi cơm điện tử 1,8L có bảo hành điện tử 12 tháng.",
            NgayTao = now.AddDays(-32),
            NgayDuyet = now.AddDays(-31)
        };

        var loSon = new LoSanPham
        {
            SanPhamId = spSon.Id,
            DoanhNghiepId = dnsx1.Id,
            SoLo = "LO-SON-2026-01",
            NgaySanXuat = new DateOnly(2026, 8, 20),
            HanSuDung = new DateOnly(2028, 8, 20),
            SoLuongTem = 15,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô sơn nội thất 18L phân phối miền Bắc.",
            NgayTao = now.AddDays(-30),
            NgayDuyet = now.AddDays(-29)
        };

        var loMatOng = new LoSanPham
        {
            SanPhamId = spMatOng.Id,
            DoanhNghiepId = dnsx2.Id,
            SoLo = "LO-MATONG-2026-01",
            NgaySanXuat = new DateOnly(2026, 7, 10),
            HanSuDung = new DateOnly(2028, 7, 10),
            SoLuongTem = 15,
            TrangThai = "THU_HOI",
            GhiChu = "Lô mật ong thu hồi khẩn cấp do phát hiện độ ẩm vượt ngưỡng bảo quản.",
            NgayTao = now.AddDays(-28),
            NgayDuyet = now.AddDays(-27)
        };

        _db.LoSanPhams.AddRange(loNuoc, loNoiCom, loSon, loMatOng);
        await _db.SaveChangesAsync(cancellationToken);

        // 5. Đóng gói đa cấp (THUNG -> TO)
        var thungNuoc01 = new DonViDongGoi
        {
            LoId = loNuoc.Id,
            MaDongGoi = "THUNG-NUOC-01",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 20,
            GhiChu = "Thùng nước tinh khiết gồm 2 tờ tem (Tờ 1 giao đại lý HN, Tờ 2 tồn kho NPP).",
            NgayTao = now.AddDays(-33)
        };
        var thungNoiCom01 = new DonViDongGoi
        {
            LoId = loNoiCom.Id,
            MaDongGoi = "THUNG-NOICOM-01",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = dailyHn.Id,
            SoLuongTem = 8,
            GhiChu = "Thùng nồi cơm đã giao đến VeriMart Hà Nội.",
            NgayTao = now.AddDays(-30)
        };
        var thungNoiCom02 = new DonViDongGoi
        {
            LoId = loNoiCom.Id,
            MaDongGoi = "THUNG-NOICOM-02",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 7,
            GhiChu = "Thùng nồi cơm đang vận chuyển chờ Đại lý Sài Gòn Trust xác nhận.",
            NgayTao = now.AddDays(-30)
        };
        var thungSon01 = new DonViDongGoi
        {
            LoId = loSon.Id,
            MaDongGoi = "THUNG-SON-01",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 8,
            GhiChu = "Thùng sơn đại lý trả lại kho Nhà phân phối.",
            NgayTao = now.AddDays(-28)
        };
        var thungSon02 = new DonViDongGoi
        {
            LoId = loSon.Id,
            MaDongGoi = "THUNG-SON-02",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = dailyHn.Id,
            SoLuongTem = 7,
            GhiChu = "Thùng sơn có ghi nhận sai lệch số lượng lúc bàn giao.",
            NgayTao = now.AddDays(-28)
        };
        var thungMatOng01 = new DonViDongGoi
        {
            LoId = loMatOng.Id,
            MaDongGoi = "THUNG-MATONG-01",
            LoaiDongGoi = "THUNG",
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 15,
            GhiChu = "Thùng mật ong thuộc lô bị thu hồi khẩn cấp.",
            NgayTao = now.AddDays(-26)
        };

        _db.DonViDongGois.AddRange(thungNuoc01, thungNoiCom01, thungNoiCom02, thungSon01, thungSon02, thungMatOng01);
        await _db.SaveChangesAsync(cancellationToken);

        var toNuoc01A = new DonViDongGoi
        {
            LoId = loNuoc.Id,
            MaDongGoi = "TO-NUOC-01A",
            LoaiDongGoi = "TO",
            ChaId = thungNuoc01.Id,
            DonViHienTaiId = dailyHn.Id,
            SoLuongTem = 10,
            GhiChu = "Tờ 1 — đã phân phối tới Cửa hàng VeriMart Hà Nội.",
            NgayTao = now.AddDays(-33)
        };
        var toNuoc01B = new DonViDongGoi
        {
            LoId = loNuoc.Id,
            MaDongGoi = "TO-NUOC-01B",
            LoaiDongGoi = "TO",
            ChaId = thungNuoc01.Id,
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 10,
            GhiChu = "Tờ 2 — còn tồn ở kho Nhà phân phối Bắc Nam.",
            NgayTao = now.AddDays(-33)
        };
        var toNoiCom01A = new DonViDongGoi
        {
            LoId = loNoiCom.Id,
            MaDongGoi = "TO-NOICOM-01A",
            LoaiDongGoi = "TO",
            ChaId = thungNoiCom01.Id,
            DonViHienTaiId = dailyHn.Id,
            SoLuongTem = 8,
            GhiChu = "Tờ tem Nồi cơm điện tử tại VeriMart Hà Nội.",
            NgayTao = now.AddDays(-30)
        };
        var toMatOng01A = new DonViDongGoi
        {
            LoId = loMatOng.Id,
            MaDongGoi = "TO-MATONG-01A",
            LoaiDongGoi = "TO",
            ChaId = thungMatOng01.Id,
            DonViHienTaiId = npp1.Id,
            SoLuongTem = 15,
            GhiChu = "Tờ tem mật ong thuộc lô thu hồi khẩn cấp.",
            NgayTao = now.AddDays(-26)
        };

        _db.DonViDongGois.AddRange(toNuoc01A, toNuoc01B, toNoiCom01A, toMatOng01A);
        await _db.SaveChangesAsync(cancellationToken);

        // 6. Sinh 65 tem xác thực (gồm đúng 10 tem kịch bản + 55 tem Base32 an toàn ngẫu nhiên)
        var usedTagCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        TemXacThuc BuildTag(
            string maTem,
            string plainPin,
            int loId,
            int? dongGoiId,
            int seri,
            string trangThai,
            int? donViHienTaiId,
            int soLuotQuet = 0,
            DateTime? lanQuetDau = null,
            int soLanPin = 0,
            DateTime? lanPinDau = null,
            string? ghiChuDemo = null)
        {
            usedTagCodes.Add(maTem);
            var (salt, hash) = _pinHashService.HashPin(plainPin);
            return new TemXacThuc
            {
                MaTem = maTem,
                LoId = loId,
                DongGoiId = dongGoiId,
                SoSeriTrongLo = seri,
                CapDoTem = "Nâng cao (QR + Cào)",
                PinSalt = salt,
                PinHash = hash,
                TrangThai = trangThai,
                SoLuotQuet = soLuotQuet,
                LanQuetDauLuc = lanQuetDau,
                SoLanXacThucPin = soLanPin,
                LanXacThucPinDauLuc = lanPinDau,
                DonViHienTaiId = donViHienTaiId,
                GhiChuDemo = ghiChuDemo,
                NgayTao = now.AddDays(-25)
            };
        }

        string NextUniqueRandomTag()
        {
            string code;
            do
            {
                code = _codeGenerator.GenerateTagCode();
            } while (!usedTagCodes.Add(code));
            return code;
        }

        // 10 tem câu chuyện riêng
        var tem01 = BuildTag(
            "VTDEMO0001", "123456", loNuoc.Id, toNuoc01A.Id, 1, "BINH_THUONG", dailyHn.Id,
            soLuotQuet: 0, lanQuetDau: null, soLanPin: 0, lanPinDau: null,
            ghiChuDemo: "Hàng thật chưa ai quét (dùng để dán chai nước thật demo lần đầu).");

        var tem02 = BuildTag(
            "VTDEMO0002", "234567", loNuoc.Id, toNuoc01A.Id, 2, "DA_BAN", dailyHn.Id,
            soLuotQuet: 2, lanQuetDau: now.AddDays(-4), soLanPin: 1, lanPinDau: now.AddDays(-4),
            ghiChuDemo: "Đã bán, quét 2 lần qua 4 cấp chuỗi cung ứng (trạng thái Nghi ngờ).");

        var tem03 = BuildTag(
            "VTDEMO0003", "345678", loNoiCom.Id, toNoiCom01A.Id, 1, "DA_BAN", dailyHn.Id,
            soLuotQuet: 1, lanQuetDau: now.AddDays(-12), soLanPin: 1, lanPinDau: now.AddDays(-12),
            ghiChuDemo: "Đã bán, bảo hành đã có người mua + yêu cầu bảo hành BH-0127 đang xử lý.");

        var tem04 = BuildTag(
            "VTDEMO0004", "456789", loNoiCom.Id, toNoiCom01A.Id, 2, "DA_BAN", dailyHn.Id,
            soLuotQuet: 1, lanQuetDau: now.AddDays(-3), soLanPin: 0, lanPinDau: null,
            ghiChuDemo: "Đã bán, bảo hành chưa có người mua (nhập mã bí mật để khách tự kích hoạt).");

        var tem05 = BuildTag(
            "VTDEMO0005", "567890", loSon.Id, thungSon01.Id, 1, "BINH_THUONG", npp1.Id,
            ghiChuDemo: "Thùng bị trả lại nhà phân phối.");

        var tem06 = BuildTag(
            "VTDEMO0006", "678901", loSon.Id, thungSon02.Id, 2, "BINH_THUONG", dailyHn.Id,
            ghiChuDemo: "Có lần giao hàng báo sai lệch (kèm cảnh báo gian lận).");

        var tem07 = BuildTag(
            "VTDEMO0007", "789012", loNoiCom.Id, thungNoiCom02.Id, 3, "BINH_THUONG", npp1.Id,
            ghiChuDemo: "Thùng đang chờ đại lý xác nhận nhận hàng.");

        var tem08 = BuildTag(
            "VTDEMO0008", "890123", loNuoc.Id, toNuoc01B.Id, 11, "BINH_THUONG", npp1.Id,
            ghiChuDemo: "Tờ 2, còn tồn ở kho nhà phân phối.");

        var tem09 = BuildTag(
            "VTDEMO0009", "901234", loSon.Id, thungSon02.Id, 3, "BI_KHOA", dailyHn.Id,
            soLuotQuet: 3, lanQuetDau: now.AddDays(-6),
            ghiChuDemo: "Tem đã bị Admin khóa (BI_KHOA).");

        var tem10 = BuildTag(
            "VTDEMO0010", "012345", loMatOng.Id, toMatOng01A.Id, 1, "THU_HOI", npp1.Id,
            ghiChuDemo: "Tem thuộc lô bị thu hồi khẩn cấp (THU_HOI).");

        var allTags = new List<TemXacThuc>
        {
            tem01, tem02, tem03, tem04, tem05, tem06, tem07, tem08, tem09, tem10
        };

        // Bổ sung 17 tem cho Lô Nước (seri 3..10 thuộc toNuoc01A, seri 12..20 thuộc toNuoc01B)
        TemXacThuc? extraWaterScannedTag = null;
        for (var s = 3; s <= 10; s++)
        {
            var t = BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loNuoc.Id, toNuoc01A.Id, s,
                s == 3 ? "DA_BAN" : "BINH_THUONG", dailyHn.Id,
                soLuotQuet: s == 3 ? 1 : 0, lanQuetDau: s == 3 ? now.AddDays(-10) : null);
            if (s == 3) extraWaterScannedTag = t;
            allTags.Add(t);
        }
        for (var s = 12; s <= 20; s++)
        {
            allTags.Add(BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loNuoc.Id, toNuoc01B.Id, s, "BINH_THUONG", npp1.Id));
        }

        // Bổ sung 12 tem cho Lô Nồi cơm (seri 4..9 thuộc toNoiCom01A, seri 10..15 thuộc thungNoiCom02)
        for (var s = 4; s <= 9; s++)
        {
            allTags.Add(BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loNoiCom.Id, toNoiCom01A.Id, s, "BINH_THUONG", dailyHn.Id));
        }
        for (var s = 10; s <= 15; s++)
        {
            allTags.Add(BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loNoiCom.Id, thungNoiCom02.Id, s, "BINH_THUONG", npp1.Id));
        }

        // Bổ sung 12 tem cho Lô Sơn (seri 4..10 thuộc thungSon01, seri 11..15 thuộc thungSon02)
        TemXacThuc? extraPaintScannedTag = null;
        for (var s = 4; s <= 10; s++)
        {
            var t = BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loSon.Id, thungSon01.Id, s, "BINH_THUONG", npp1.Id);
            allTags.Add(t);
        }
        for (var s = 11; s <= 15; s++)
        {
            var t = BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loSon.Id, thungSon02.Id, s,
                s == 11 ? "DA_BAN" : "BINH_THUONG", dailyHn.Id,
                soLuotQuet: s == 11 ? 1 : 0, lanQuetDau: s == 11 ? now.AddDays(-8) : null);
            if (s == 11) extraPaintScannedTag = t;
            allTags.Add(t);
        }

        // Bổ sung 14 tem cho Lô Mật ong (thu hồi)
        for (var s = 2; s <= 15; s++)
        {
            allTags.Add(BuildTag(NextUniqueRandomTag(), _codeGenerator.GeneratePin6(), loMatOng.Id, toMatOng01A.Id, s, "THU_HOI", npp1.Id));
        }

        _db.TemXacThucs.AddRange(allTags);
        await _db.SaveChangesAsync(cancellationToken);

        // 7. Phiếu giao nhận & Chi tiết giao nhận (đủ trạng thái DA_NHAN, TRA_LAI, SAI_LECH, CHO_XAC_NHAN)
        var phieuSxToNpp = new PhieuGiaoNhan
        {
            MaPhieu = "PGN-2026-0001",
            BenGiaoId = dnsx1.Id,
            BenNhanId = npp1.Id,
            TrangThai = "DA_NHAN",
            GhiChu = "Xuất kho thùng nước tinh khiết THUNG-NUOC-01 sang NPP Bắc Nam.",
            NgayTao = now.AddDays(-20),
            NgayXacNhan = now.AddDays(-19)
        };
        var phieuNppToDailyHn = new PhieuGiaoNhan
        {
            MaPhieu = "PGN-2026-0002",
            BenGiaoId = npp1.Id,
            BenNhanId = dailyHn.Id,
            TrangThai = "DA_NHAN",
            GhiChu = "Phân phối Tờ 1 (TO-NUOC-01A) cho Cửa hàng VeriMart Hà Nội.",
            NgayTao = now.AddDays(-16),
            NgayXacNhan = now.AddDays(-15)
        };
        var phieuTraLai = new PhieuGiaoNhan
        {
            MaPhieu = "PGN-2026-0003",
            BenGiaoId = dailyHn.Id,
            BenNhanId = npp1.Id,
            TrangThai = "TRA_LAI",
            GhiChu = "Đại lý hoàn trả thùng sơn THUNG-SON-01 do móp vỏ thùng bên ngoài.",
            NgayTao = now.AddDays(-9),
            NgayXacNhan = now.AddDays(-8)
        };
        var phieuSaiLech = new PhieuGiaoNhan
        {
            MaPhieu = "PGN-2026-0004",
            BenGiaoId = npp1.Id,
            BenNhanId = dailyHn.Id,
            TrangThai = "SAI_LECH",
            GhiChu = "Báo sai lệch khi bàn giao THUNG-SON-02: thiếu 1 thùng so với chứng từ.",
            NgayTao = now.AddDays(-7),
            NgayXacNhan = now.AddDays(-6)
        };
        var phieuChoXacNhan = new PhieuGiaoNhan
        {
            MaPhieu = "PGN-2026-0005",
            BenGiaoId = npp1.Id,
            BenNhanId = dailyHcm.Id,
            TrangThai = "CHO_XAC_NHAN",
            GhiChu = "Xuất THUNG-NOICOM-02 gửi Đại lý Sài Gòn Trust, đang chờ xác nhận nhập kho.",
            NgayTao = now.AddDays(-1)
        };

        _db.PhieuGiaoNhans.AddRange(phieuSxToNpp, phieuNppToDailyHn, phieuTraLai, phieuSaiLech, phieuChoXacNhan);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ChiTietGiaoNhans.AddRange(
            new ChiTietGiaoNhan { PhieuId = phieuSxToNpp.Id, DongGoiId = thungNuoc01.Id, TrangThai = "DA_NHAN", GhiChu = "Đủ 20 chai / 2 tờ tem." },
            new ChiTietGiaoNhan { PhieuId = phieuNppToDailyHn.Id, DongGoiId = toNuoc01A.Id, TrangThai = "DA_NHAN", GhiChu = "Đủ 10 tem (gồm VTDEMO0001, VTDEMO0002)." },
            new ChiTietGiaoNhan { PhieuId = phieuTraLai.Id, DongGoiId = thungSon01.Id, TrangThai = "TRA_LAI", GhiChu = "Trả lại kho NPP Bắc Nam (gồm VTDEMO0005)." },
            new ChiTietGiaoNhan { PhieuId = phieuSaiLech.Id, DongGoiId = thungSon02.Id, TrangThai = "SAI_LECH", GhiChu = "Sai lệch bàn giao tại kho nhận (gồm VTDEMO0006)." },
            new ChiTietGiaoNhan { PhieuId = phieuChoXacNhan.Id, DongGoiId = thungNoiCom02.Id, TrangThai = "CHO_XAC_NHAN", GhiChu = "Đang chờ Đại lý Sài Gòn Trust xác nhận (gồm VTDEMO0007)." }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // 8. Nhật ký hành trình (Append-only — 4 cấp cho VTDEMO0002 và các sự kiện chính)
        _db.NhatKyHanhTrinhs.AddRange(
            new NhatKyHanhTrinh
            {
                TemId = tem02.Id, DongGoiId = toNuoc01A.Id, DonViThucHienId = dnsx1.Id,
                HanhDong = "SAN_XUAT_DONG_GOI", NhanXacThuc = "DOANH_NGHIEP_TU_KHAI",
                DiaDiem = "KCN Quang Minh, Hà Nội", MoTa = "Cấp 1: Sản xuất, dán tem và đóng gói lô LO-NUOC-2026-01.",
                ThoiGian = now.AddDays(-22)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem02.Id, DongGoiId = thungNuoc01.Id, PhieuGiaoNhanId = phieuSxToNpp.Id, DonViThucHienId = npp1.Id,
                HanhDong = "NHAP_KHO_NPP", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "Kho Hoàng Mai, Hà Nội", MoTa = "Cấp 2: Nhà phân phối Bắc Nam xác nhận nhập kho.",
                ThoiGian = now.AddDays(-19)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem02.Id, DongGoiId = toNuoc01A.Id, PhieuGiaoNhanId = phieuNppToDailyHn.Id, DonViThucHienId = dailyHn.Id,
                HanhDong = "NHAP_KHO_DAI_LY", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "112 Phố Huế, Hà Nội", MoTa = "Cấp 3: Cửa hàng VeriMart Hà Nội xác nhận nhận hàng chính hãng.",
                ThoiGian = now.AddDays(-15)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem02.Id, DonViThucHienId = dailyHn.Id,
                HanhDong = "BAN_LE_NGUOI_TIEU_DUNG", NhanXacThuc = "HE_THONG_XAC_NHAN",
                DiaDiem = "112 Phố Huế, Hà Nội", MoTa = "Cấp 4: Ghi nhận bán lẻ cho người tiêu dùng và quét xác thực lần đầu.",
                ThoiGian = now.AddDays(-4)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem01.Id, DongGoiId = toNuoc01A.Id, PhieuGiaoNhanId = phieuNppToDailyHn.Id, DonViThucHienId = dailyHn.Id,
                HanhDong = "SAN_SANG_BAN_CHINH_HANG", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "112 Phố Huế, Hà Nội", MoTa = "Tem chính hãng sẵn sàng trên kệ tại VeriMart Hà Nội, chưa có lượt quét.",
                ThoiGian = now.AddDays(-15)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem05.Id, DongGoiId = thungSon01.Id, PhieuGiaoNhanId = phieuTraLai.Id, DonViThucHienId = npp1.Id,
                HanhDong = "TRA_LAI_NHA_PHAN_PHOI", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "Kho Hoàng Mai, Hà Nội", MoTa = "Thùng THUNG-SON-01 được đại lý hoàn trả về kho NPP.",
                ThoiGian = now.AddDays(-8)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem06.Id, DongGoiId = thungSon02.Id, PhieuGiaoNhanId = phieuSaiLech.Id, DonViThucHienId = dailyHn.Id,
                HanhDong = "BAO_SAI_LECH_GIAO_NHAN", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "112 Phố Huế, Hà Nội", MoTa = "Ghi nhận sai lệch số lượng trong phiếu PGN-2026-0004.",
                ThoiGian = now.AddDays(-6)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem07.Id, DongGoiId = thungNoiCom02.Id, PhieuGiaoNhanId = phieuChoXacNhan.Id, DonViThucHienId = npp1.Id,
                HanhDong = "DANG_VAN_CHUYEN_CHO_XAC_NHAN", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN",
                DiaDiem = "Tuyến Hà Nội -> TP. Hồ Chí Minh", MoTa = "Đã xuất kho NPP, chờ Đại lý Sài Gòn Trust xác nhận nhận hàng.",
                ThoiGian = now.AddDays(-1)
            },
            new NhatKyHanhTrinh
            {
                TemId = tem10.Id, DongGoiId = toMatOng01A.Id,
                HanhDong = "THU_HOI_LO_KHAN_CAP", NhanXacThuc = "HE_THONG_XAC_NHAN",
                DiaDiem = "Toàn quốc", MoTa = "Admin ban hành lệnh thu hồi khẩn cấp lô LO-MATONG-2026-01.",
                ThoiGian = now.AddDays(-5)
            }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // 9. Lịch sử quét (IP hash, Device hash, GPS làm tròn 2 chữ số thập phân)
        var ip1Hash = _privacyService.HashIp("113.190.45.12");
        var ip2Hash = _privacyService.HashIp("14.161.22.88");
        var uaMobile1 = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_2 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148";
        var uaMobile2 = "Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 Chrome/131.0 Mobile Safari/537.36";

        _db.LichSuQuets.AddRange(
            new LichSuQuet
            {
                TemId = tem02.Id,
                KhachHangId = khach1Acc.Id,
                IpHash = ip1Hash,
                DeviceHash = _privacyService.ComputeDeviceHash(ip1Hash, uaMobile1),
                ViDoLamTron = _privacyService.RoundGps(21.01234m),
                KinhDoLamTron = _privacyService.RoundGps(105.85129m),
                KhuVuc = "Hai Bà Trưng, Hà Nội",
                UserAgent = uaMobile1,
                KetQuaQuet = "HOP_LE",
                ThoiGian = now.AddDays(-4)
            },
            new LichSuQuet
            {
                TemId = tem02.Id,
                KhachHangId = null,
                IpHash = ip2Hash,
                DeviceHash = _privacyService.ComputeDeviceHash(ip2Hash, uaMobile2),
                ViDoLamTron = _privacyService.RoundGps(10.77689m),
                KinhDoLamTron = _privacyService.RoundGps(106.70098m),
                KhuVuc = "Quận 1, TP. Hồ Chí Minh",
                UserAgent = uaMobile2,
                KetQuaQuet = "NGHI_NGO",
                ThoiGian = now.AddDays(-2)
            },
            new LichSuQuet
            {
                TemId = tem03.Id,
                KhachHangId = khach1Acc.Id,
                IpHash = ip1Hash,
                DeviceHash = _privacyService.ComputeDeviceHash(ip1Hash, uaMobile1),
                ViDoLamTron = _privacyService.RoundGps(21.02851m),
                KinhDoLamTron = _privacyService.RoundGps(105.85416m),
                KhuVuc = "Hoàn Kiếm, Hà Nội",
                UserAgent = uaMobile1,
                KetQuaQuet = "HOP_LE",
                ThoiGian = now.AddDays(-12)
            },
            new LichSuQuet
            {
                TemId = tem04.Id,
                KhachHangId = khach2Acc.Id,
                IpHash = ip2Hash,
                DeviceHash = _privacyService.ComputeDeviceHash(ip2Hash, uaMobile2),
                ViDoLamTron = _privacyService.RoundGps(21.03065m),
                KinhDoLamTron = _privacyService.RoundGps(105.84713m),
                KhuVuc = "Ba Đình, Hà Nội",
                UserAgent = uaMobile2,
                KetQuaQuet = "HOP_LE",
                ThoiGian = now.AddDays(-3)
            }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // 10. Bảo hành điện tử & Yêu cầu bảo hành BH-0127
        var bhTem03 = new BaoHanhDienTu
        {
            TemId = tem03.Id,
            KhachHangId = khach1Acc.Id,
            HoTenKhach = khach1Acc.HoTen,
            SoDienThoaiMaHoa = _privacyService.EncryptPhone(khach1Acc.SoDienThoai),
            SdtChe = _privacyService.MaskPhone(khach1Acc.SoDienThoai),
            KichHoatTaiCuaHang = false,
            DaiLyKichHoatId = dailyHn.Id,
            NgayKichHoat = now.AddDays(-12),
            NgayHetHan = now.AddDays(-12).AddMonths(12)
        };

        // Tem 04: Bảo hành đã kích hoạt mốc cửa hàng nhưng CHƯA có thông tin người mua
        var bhTem04 = new BaoHanhDienTu
        {
            TemId = tem04.Id,
            KhachHangId = null,
            HoTenKhach = null,
            SoDienThoaiMaHoa = null,
            SdtChe = null,
            KichHoatTaiCuaHang = true,
            DaiLyKichHoatId = dailyHn.Id,
            NgayKichHoat = now.AddDays(-3),
            NgayHetHan = now.AddDays(-3).AddMonths(12)
        };

        _db.BaoHanhDienTus.AddRange(bhTem03, bhTem04);
        await _db.SaveChangesAsync(cancellationToken);

        var ycbh0127 = new YeuCauBaoHanh
        {
            MaYeuCau = "BH-0127",
            BaoHanhId = bhTem03.Id,
            TaiKhoanId = khach1Acc.Id,
            MoTaLoi = "Cảm biến giữ ấm báo lỗi E03 sau khi nấu xong.",
            DiemBaoHanh = "Trung tâm Bảo hành An Tâm — 112 Phố Huế, Hà Nội",
            TrangThai = "DANG_XU_LY",
            GhiChuXuLy = "Kỹ thuật viên đã tiếp nhận nồi cơm, đang thay cảm biến nhiệt chính hãng.",
            NgayTao = now.AddDays(-3),
            NgayCapNhat = now.AddDays(-1)
        };
        _db.YeuCauBaoHanhs.Add(ycbh0127);

        // 11. Quà tặng / E-Voucher (4 quà mẫu + E-Voucher VTVDEMO0001 chưa dùng của khach1)
        var quaTheCao10k = new QuaTangVoucher
        {
            TenQua = "Thẻ cào điện thoại 10.000đ",
            LoaiQua = "THE_CAO",
            DiemCanDoi = 10,
            TonKho = 200,
            GiaTriHienThi = "10.000đ",
            HanSuDungNgay = 60,
            MoTa = "Đổi nhanh thẻ nạp điện thoại mệnh giá 10.000đ.",
            DangHoatDong = true,
            NgayTao = now.AddDays(-30)
        };
        var quaVoucher50k = new QuaTangVoucher
        {
            TenQua = "Voucher mua sắm chính hãng 50.000đ",
            LoaiQua = "VOUCHER",
            DiemCanDoi = 50,
            TonKho = 99,
            GiaTriHienThi = "50.000đ",
            HanSuDungNgay = 45,
            MoTa = "Áp dụng giảm trực tiếp 50.000đ tại hệ thống Đại lý Chính Hãng VeriTag.",
            DangHoatDong = true,
            NgayTao = now.AddDays(-30)
        };
        var quaChamSoc80 = new QuaTangVoucher
        {
            TenQua = "Bộ quà chăm sóc khách hàng VeriTag",
            LoaiQua = "SAN_PHAM",
            DiemCanDoi = 80,
            TonKho = 50,
            GiaTriHienThi = "Bộ quà chăm sóc",
            HanSuDungNgay = 60,
            MoTa = "Gồm bình giữ nhiệt và túi vải thân thiện môi trường.",
            DangHoatDong = true,
            NgayTao = now.AddDays(-30)
        };
        var quaEvoucher100k = new QuaTangVoucher
        {
            TenQua = "E-Voucher giảm giá 100.000đ",
            LoaiQua = "VOUCHER",
            DiemCanDoi = 100,
            TonKho = 60,
            GiaTriHienThi = "100.000đ",
            HanSuDungNgay = 60,
            MoTa = "Mã QR E-Voucher dùng 1 lần giảm 100.000đ cho đơn từ 500.000đ.",
            DangHoatDong = true,
            NgayTao = now.AddDays(-30)
        };

        _db.QuaTangVouchers.AddRange(quaTheCao10k, quaVoucher50k, quaChamSoc80, quaEvoucher100k);
        await _db.SaveChangesAsync(cancellationToken);

        // 12. Ví điểm & Lịch sử tích điểm + E-Voucher VTVDEMO0001
        _db.ViDiemKhachHangs.AddRange(
            new ViDiemKhachHang
            {
                TaiKhoanId = khach1Acc.Id,
                DiemHienCo = 145,
                TongDiemDaNhan = 195,
                NgayCapNhat = now.AddDays(-2)
            },
            new ViDiemKhachHang
            {
                TaiKhoanId = khach2Acc.Id,
                DiemHienCo = 30,
                TongDiemDaNhan = 30,
                NgayCapNhat = now.AddDays(-3)
            }
        );

        _db.LichSuTichDiems.AddRange(
            new LichSuTichDiem
            {
                TaiKhoanId = khach1Acc.Id, TemId = tem03.Id, LoaiGiaoDich = "CONG_QUET_TEM",
                SoDiem = 50, MoTa = "Cộng điểm xác thực tem VTDEMO0003 (Nồi cơm điện tử 1,8L).",
                ThoiGian = now.AddDays(-12)
            },
            new LichSuTichDiem
            {
                TaiKhoanId = khach1Acc.Id, TemId = extraWaterScannedTag?.Id, LoaiGiaoDich = "CONG_QUET_TEM",
                SoDiem = 10, MoTa = "Cộng điểm xác thực sản phẩm Nước tinh khiết 500ml.",
                ThoiGian = now.AddDays(-10)
            },
            new LichSuTichDiem
            {
                TaiKhoanId = khach1Acc.Id, TemId = extraPaintScannedTag?.Id, LoaiGiaoDich = "CONG_QUET_TEM",
                SoDiem = 30, MoTa = "Cộng điểm xác thực sản phẩm Sơn nội thất 18L.",
                ThoiGian = now.AddDays(-8)
            },
            new LichSuTichDiem
            {
                TaiKhoanId = khach1Acc.Id, TemId = null, LoaiGiaoDich = "DIEU_CHINH",
                SoDiem = 105, MoTa = "Điểm thưởng thành viên tiên phong chương trình VeriTag.",
                ThoiGian = now.AddDays(-15)
            },
            new LichSuTichDiem
            {
                TaiKhoanId = khach1Acc.Id, TemId = null, LoaiGiaoDich = "DOI_QUA",
                SoDiem = -50, MoTa = "Đổi 50 điểm lấy E-Voucher VTVDEMO0001 (Voucher 50.000đ).",
                ThoiGian = now.AddDays(-2)
            },
            new LichSuTichDiem
            {
                TaiKhoanId = khach2Acc.Id, TemId = null, LoaiGiaoDich = "DIEU_CHINH",
                SoDiem = 30, MoTa = "Điểm chào mừng thành viên mới VeriTag.",
                ThoiGian = now.AddDays(-5)
            }
        );

        _db.EvoucherKhachHangs.Add(new EvoucherKhachHang
        {
            MaVoucher = "VTVDEMO0001",
            TaiKhoanId = khach1Acc.Id,
            QuaTangId = quaVoucher50k.Id,
            TrangThai = "CHUA_DUNG",
            NgayPhatHanh = now.AddDays(-2),
            NgayHetHan = now.AddDays(43)
        });

        // 13. Đơn đặt mua chuyển tiếp & Phản ánh khiếu nại mẫu
        _db.DonDatMuaChuyenTieps.Add(new DonDatMuaChuyenTiep
        {
            MaDon = "DCM-2026-0001",
            SanPhamId = spNoiCom.Id,
            DaiLyId = dailyHn.Id,
            KhachHangId = khach1Acc.Id,
            HoTenNguoiNhan = khach1Acc.HoTen,
            Sdt4SoCuoi = _privacyService.GetPhoneLast4(khach1Acc.SoDienThoai),
            SdtChe = _privacyService.MaskPhone(khach1Acc.SoDienThoai),
            DiaChiGiao = "Số 45 Bà Triệu, Hoàn Kiếm, Hà Nội",
            SoLuong = 1,
            GhiChu = "Giao giờ hành chính, kiểm tra tem VeriTag khi nhận.",
            TrangThai = "MOI_CHUYEN",
            NgayTao = now.AddDays(-1)
        });

        _db.PhanAnhKhieuNais.Add(new PhanAnhKhieuNai
        {
            MaTicket = "TK-1001",
            TemId = tem02.Id,
            TaiKhoanId = khach1Acc.Id,
            LoaiPhanAnh = "NGHI_HANG_GIA",
            TieuDe = "Cảnh báo tem VTDEMO0002 xuất hiện lượt quét lạ tại TP.HCM",
            NoiDung = "Tôi đã mua chai nước tại Hà Nội nhưng thấy lịch sử báo thêm 1 lượt quét khác tỉnh.",
            SdtLienHeChe = _privacyService.MaskPhone(khach1Acc.SoDienThoai),
            TrangThai = "DANG_XAC_MINH",
            NguoiXuLyId = adminAcc.Id,
            NgayTao = now.AddDays(-1),
            NgayCapNhat = now.AddDays(-1)
        });

        // 14. Cảnh báo gian lận, Lệnh khóa/thu hồi & Audit Log
        _db.CanhBaoGianLans.AddRange(
            new CanhBaoGianLan
            {
                TemId = tem02.Id,
                LoId = loNuoc.Id,
                LoaiCanhBao = "NHAN_BAN_TEM",
                MucDo = "CAO",
                MoTa = "Tem VTDEMO0002 đã bán nhưng phát hiện quét lại từ thiết bị và địa phương khác (Hà Nội -> TP.HCM).",
                TrangThai = "MOI",
                ThoiGianPhatHien = now.AddDays(-2)
            },
            new CanhBaoGianLan
            {
                TemId = tem06.Id,
                LoId = loSon.Id,
                PhieuGiaoNhanId = phieuSaiLech.Id,
                LoaiCanhBao = "SAI_LECH_GIAO_NHAN",
                MucDo = "TRUNG_BINH",
                MoTa = "Phiếu giao nhận PGN-2026-0004 báo sai lệch khi bàn giao thùng sơn THUNG-SON-02.",
                TrangThai = "DANG_KIEM_TRA",
                ThoiGianPhatHien = now.AddDays(-6)
            }
        );

        _db.LenhKhoaMoMas.AddRange(
            new LenhKhoaMoMa
            {
                TemId = tem09.Id,
                LoId = loSon.Id,
                HanhDong = "KHOA_TEM",
                LyDo = "Khóa tem VTDEMO0009 do phát hiện dấu hiệu làm giả bao bì ngoài thị trường.",
                AdminId = adminAcc.Id,
                ThoiGian = now.AddDays(-4)
            },
            new LenhKhoaMoMa
            {
                TemId = tem10.Id,
                LoId = loMatOng.Id,
                HanhDong = "THU_HOI_LO",
                LyDo = "Thu hồi khẩn cấp toàn bộ lô LO-MATONG-2026-01 theo thông báo kiểm định chất lượng.",
                AdminId = adminAcc.Id,
                ThoiGian = now.AddDays(-5)
            }
        );

        _db.AuditLogs.AddRange(
            new AuditLog
            {
                TaiKhoanId = adminAcc.Id,
                VaiTro = "ADMIN",
                HanhDong = "SEED_DEMO_DATA",
                DoiTuong = "SYSTEM",
                DoiTuongId = "VeriTagDb",
                IpHash = _privacyService.HashIp("127.0.0.1"),
                ChiTiet = "Khởi tạo dữ liệu demo đầy đủ (9 tài khoản, 6 đối tác, 4 sản phẩm, 4 lô, 65 tem xác thực).",
                ThoiGian = now.AddDays(-1)
            },
            new AuditLog
            {
                TaiKhoanId = adminAcc.Id,
                VaiTro = "ADMIN",
                HanhDong = "KHOA_TEM",
                DoiTuong = "TEM_XAC_THUC",
                DoiTuongId = "VTDEMO0009",
                IpHash = _privacyService.HashIp("127.0.0.1"),
                ChiTiet = "Ban hành lệnh khóa tem VTDEMO0009.",
                ThoiGian = now.AddDays(-4)
            },
            new AuditLog
            {
                TaiKhoanId = adminAcc.Id,
                VaiTro = "ADMIN",
                HanhDong = "THU_HOI_LO",
                DoiTuong = "LO_SAN_PHAM",
                DoiTuongId = "LO-MATONG-2026-01",
                IpHash = _privacyService.HashIp("127.0.0.1"),
                ChiTiet = "Thu hồi khẩn cấp lô mật ong LO-MATONG-2026-01 (gồm tem VTDEMO0010).",
                ThoiGian = now.AddDays(-5)
            }
        );

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("DemoDataSeeder: đã khởi tạo thành công toàn bộ dữ liệu mẫu VeriTag ({TagCount} tem).", allTags.Count);

        await WriteDemoGuideAsync(cancellationToken);
    }

    private async Task EnrichExistingDemoProductsAsync(CancellationToken cancellationToken)
    {
        var demoEans = new[] { "8936012340011", "8936012340028", "8936056780035", "8936056780042" };
        var products = await _db.SanPhams
            .Where(p => demoEans.Contains(p.MaVachEan13))
            .ToListAsync(cancellationToken);

        var changed = false;
        foreach (var p in products)
        {
            var before = (p.DanhMuc, p.QuyCach, p.ThanhPhan, p.HuongDanSuDung, p.BaoQuan, p.TieuChuanApDung, p.SoCongBo, p.NhanBietThatGia, p.AnhUrl, p.ChungNhanUrl);
            ApplyRichDemoProductSpecs(p, onlyIfMissing: true);
            var after = (p.DanhMuc, p.QuyCach, p.ThanhPhan, p.HuongDanSuDung, p.BaoQuan, p.TieuChuanApDung, p.SoCongBo, p.NhanBietThatGia, p.AnhUrl, p.ChungNhanUrl);
            if (!Equals(before, after))
            {
                changed = true;
            }
        }

        if (changed)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private static void ApplyRichDemoProductSpecs(SanPham sp, bool onlyIfMissing = false)
    {
        string Set(string? current, string value, bool forceReplaceOldPath = false)
        {
            if (!onlyIfMissing || string.IsNullOrWhiteSpace(current))
                return value;
            if (forceReplaceOldPath && (current.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase) || current.StartsWith("/docs/", StringComparison.OrdinalIgnoreCase)))
                return value;
            return current;
        }

        switch (sp.MaVachEan13)
        {
            case "8936012340011": // Sơn nội thất 18L
                sp.AnhUrl = Set(sp.AnhUrl, "/images/products/son-18l.svg", forceReplaceOldPath: true);
                sp.ChungNhanUrl = Set(sp.ChungNhanUrl, "/images/certs/giay-chung-nhan-kiem-dinh.svg", forceReplaceOldPath: true);
                sp.DanhMuc = Set(sp.DanhMuc, "Sơn & Vật liệu");
                sp.QuyCach = Set(sp.QuyCach, "Thùng nhựa nguyên sinh 18 lít (≈ 22,5 kg) · Phủ 12–14 m²/lít/lớp");
                sp.ThanhPhan = Set(sp.ThanhPhan, "Nhựa Acrylic tinh khiết gốc nước (45%), bột khoáng mịn Titan Dioxide, phụ gia kháng khuẩn, hàm lượng VOC cực thấp (< 15 g/L), không chì và không thủy ngân.");
                sp.HuongDanSuDung = Set(sp.HuongDanSuDung, "Làm sạch và xử lý chống ẩm bề mặt tường (độ ẩm < 16%). Khuấy đều thùng sơn trước khi thi công; pha loãng tối đa 5–10% nước sạch. Sơn 2 lớp cách nhau 2–3 giờ bằng con lăn hoặc súng phun.");
                sp.BaoQuan = Set(sp.BaoQuan, "Đậy kín nắp thùng ngay sau khi dùng, để nơi khô mát 10–35°C, tránh nắng trực tiếp và xa tầm tay trẻ em.");
                sp.TieuChuanApDung = Set(sp.TieuChuanApDung, "QCVN 16:2023/BXD · ISO 9001:2015 · ISO 14001:2015");
                sp.SoCongBo = Set(sp.SoCongBo, "HQ-VX-2026/018-BXD");
                sp.NhanBietThatGia = Set(sp.NhanBietThatGia,
                    "Nắp thùng có đai niêm phong nhựa đúc liền, chưa bị cạy gãy khớp.\n" +
                    "Logo Việt Xanh Paint in sắc nét, mã lô và NSX phun laser chìm gần miệng thùng.\n" +
                    "Tem chống giả VeriTag dán vắt ngang nắp thùng có lớp nhũ bạc cào lấy PIN 6 số.\n" +
                    "Sơn thật có mùi nhẹ dễ chịu, kết cấu sánh mịn đồng nhất, không vón cục hay tách nước bất thường.");
                break;

            case "8936012340028": // Nước tinh khiết 500ml
                sp.AnhUrl = Set(sp.AnhUrl, "/images/products/nuoc-500ml.svg", forceReplaceOldPath: true);
                sp.ChungNhanUrl = Set(sp.ChungNhanUrl, "/images/certs/giay-chung-nhan-kiem-dinh.svg", forceReplaceOldPath: true);
                sp.DanhMuc = Set(sp.DanhMuc, "Đồ uống");
                sp.QuyCach = Set(sp.QuyCach, "Chai PET nguyên sinh 500ml · Thùng 24 chai");
                sp.ThanhPhan = Set(sp.ThanhPhan, "100% nước tinh khiết khai thác từ nguồn ngầm sâu, lọc thẩm thấu ngược RO 7 cấp và tiệt trùng bằng tia UV & Ozone. TDS < 10 mg/L, pH 6.8–7.4, không chứa tạp chất và kim loại nặng.");
                sp.HuongDanSuDung = Set(sp.HuongDanSuDung, "Dùng uống trực tiếp hằng ngày, ngon hơn khi ướp lạnh ở 8–12°C. Nên sử dụng hết trong vòng 24 giờ sau khi mở nắp để giữ độ tinh khiết tốt nhất.");
                sp.BaoQuan = Set(sp.BaoQuan, "Bảo quản nơi khô ráo, thoáng mát, tránh ánh nắng mặt trời trực tiếp và tránh đặt gần hóa chất có mùi mạnh.");
                sp.TieuChuanApDung = Set(sp.TieuChuanApDung, "ISO 22000:2018 · HACCP · QCVN 6-1:2010/BYT");
                sp.SoCongBo = Set(sp.SoCongBo, "02/VIETXANH-AQUA/2026");
                sp.NhanBietThatGia = Set(sp.NhanBietThatGia,
                    "Vòng khóa nắp chai còn nguyên vẹn, khi vặn mở nghe tiếng tách rõ ràng.\n" +
                    "Ngày sản xuất và Hạn sử dụng in laser sắc nét trên cổ chai, trùng khớp dữ liệu lô trên VeriTag.\n" +
                    "Chai nhựa PET trong suốt, cứng cáp, không có cặn lắng hay mùi nhựa lạ.\n" +
                    "Tem VeriTag trên cổ/thân chai có mã VT... riêng biệt; quét lần đầu hiển thị màu xanh chính hãng.");
                break;

            case "8936056780035": // Mật ong hoa rừng 500ml
                sp.AnhUrl = Set(sp.AnhUrl, "/images/products/mat-ong-500ml.svg", forceReplaceOldPath: true);
                sp.ChungNhanUrl = Set(sp.ChungNhanUrl, "/images/certs/giay-chung-nhan-kiem-dinh.svg", forceReplaceOldPath: true);
                sp.DanhMuc = Set(sp.DanhMuc, "Thực phẩm");
                sp.QuyCach = Set(sp.QuyCach, "Chai thủy tinh thực phẩm 500ml (≈ 680g) · Hộp giấy 1 chai");
                sp.ThanhPhan = Set(sp.ThanhPhan, "100% mật ong hoa rừng tự nhiên thu hoạch tại vùng cao nguyên Đắk Lắk. Không pha đường tinh luyện, không chất bảo quản, độ ẩm tiêu chuẩn < 20%, giàu enzyme và khoáng chất tự nhiên.");
                sp.HuongDanSuDung = Set(sp.HuongDanSuDung, "Pha 1–2 muỗng cà phê mật ong với 150ml nước ấm (40–50°C), có thể kết hợp chanh tươi hoặc gừng uống buổi sáng. Không dùng nước sôi > 70°C để tránh mất enzyme; không dùng cho trẻ dưới 1 tuổi.");
                sp.BaoQuan = Set(sp.BaoQuan, "Đậy kín nắp sau khi sử dụng, để nơi thoáng mát ở nhiệt độ phòng (20–30°C), tránh ánh nắng trực tiếp. Không cần để ngăn mát tủ lạnh để hạn chế kết tinh đường tự nhiên.");
                sp.TieuChuanApDung = Set(sp.TieuChuanApDung, "TCVN 12605:2019 · ISO 22000:2018 · ATTP Quốc gia");
                sp.SoCongBo = Set(sp.SoCongBo, "15/ANTAM-FARM/2026");
                sp.NhanBietThatGia = Set(sp.NhanBietThatGia,
                    "Màng co niêm phong cổ chai thủy tinh in logo An Tâm Farm còn nguyên vẹn.\n" +
                    "Mật ong có màu vàng hổ phách tự nhiên, hương hoa rừng thanh nhẹ, vị ngọt dịu không gắt cổ.\n" +
                    "Khi nhỏ 1 giọt mật vào cốc nước lọc, giọt mật chìm xuống đáy và giữ khối tròn trước khi tan chậm.\n" +
                    "Kiểm tra trạng thái lô trên VeriTag để chắc chắn sản phẩm không thuộc lô cảnh báo thu hồi.");
                break;

            case "8936056780042": // Nồi cơm điện tử 1,8L
                sp.AnhUrl = Set(sp.AnhUrl, "/images/products/noi-com-18l.svg", forceReplaceOldPath: true);
                sp.ChungNhanUrl = Set(sp.ChungNhanUrl, "/images/certs/giay-chung-nhan-kiem-dinh.svg", forceReplaceOldPath: true);
                sp.DanhMuc = Set(sp.DanhMuc, "Điện gia dụng");
                sp.QuyCach = Set(sp.QuyCach, "Dung tích 1,8 lít (4–6 người ăn) · Công suất 1.200W · Điện áp 220V~/50Hz");
                sp.ThanhPhan = Set(sp.ThanhPhan, "Công nghệ nấu cao tần IH 3D, lòng nồi hợp kim nhôm dày 3,2mm phủ chống dính gốm 5 lớp không chứa PFOA, van thoát hơi thông minh tháo rời, bảng điều khiển cảm ứng LED tiếng Việt gồm 10 chế độ nấu.");
                sp.HuongDanSuDung = Set(sp.HuongDanSuDung, "Vo gạo trong tô riêng rồi cho vào lòng nồi, lau khô mặt ngoài đáy nồi trước khi đặt vào mâm từ. Chọn chế độ nấu phù hợp và nhấn Bắt đầu. Vệ sinh van hơi và gioăng nắp sau mỗi 3–5 lần nấu.");
                sp.BaoQuan = Set(sp.BaoQuan, "Đặt nồi trên mặt phẳng khô ráo, cách tường tối thiểu 15cm khi hoạt động. Không nhúng thân nồi vào nước, không dùng búi sắt chà sát lớp chống dính lòng nồi.");
                sp.TieuChuanApDung = Set(sp.TieuChuanApDung, "QCVN 4:2009/BKHCN (Dấu hợp quy CR) · TCVN 5699-2-15 · ISO 9001:2015");
                sp.SoCongBo = Set(sp.SoCongBo, "CR-AT-2026-08914");
                sp.NhanBietThatGia = Set(sp.NhanBietThatGia,
                    "Thân máy có dán dấu hợp quy CR và tem thông số kỹ thuật trùng khớp mã EAN-13 trên vỏ hộp.\n" +
                    "Lòng nồi dày nặng tay, bề mặt phủ chống dính mịn đều, khắc vạch mực nước rõ nét bằng laser.\n" +
                    "Tem bảo hành điện tử VeriTag dán cạnh bảng thông số hỗ trợ kích hoạt bảo hành 12 tháng chính hãng.\n" +
                    "Phụ kiện chuẩn đi kèm gồm muỗng xới cơm, cốc đong, xửng hấp inox và dây nguồn có tem kiểm định.");
                break;
        }
    }

    private async Task WriteDemoGuideAsync(CancellationToken cancellationToken)
    {
        var repoRoot = FindRepoRoot(_environment.ContentRootPath);
        var dbDir = Path.Combine(repoRoot, "database");
        Directory.CreateDirectory(dbDir);
        var targetPath = Path.Combine(dbDir, "demo-accounts-and-pins.md");

        var sb = new StringBuilder();
        sb.AppendLine("# Bảng tra cứu tài khoản & mã tem Demo (Môi trường Development)");
        sb.AppendLine();
        sb.AppendLine($"> **Mật khẩu dùng chung cho tất cả tài khoản demo:** `{DevPassword}`");
        sb.AppendLine("> **Lưu ý bảo mật:** Mã PIN lớp cào KHÔNG lưu bản rõ trong SQL Server (chỉ lưu `pin_salt` + `pin_hash` PBKDF2-SHA256 kèm pepper). File này chỉ phục vụ kiểm thử nội bộ ở môi trường Development.");
        sb.AppendLine();
        sb.AppendLine("## 1. Danh sách tài khoản đăng nhập");
        sb.AppendLine();
        sb.AppendLine("| Email | Vai trò | Loại đối tác / Ghi chú | Trạng thái duyệt |");
        sb.AppendLine("|---|---|---|---|");
        sb.AppendLine("| `admin@veritag.local` | `ADMIN` | Quản trị hệ thống VeriTag | Đang hoạt động |");
        sb.AppendLine("| `dnsx1@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty CP Sơn & Nước Giải Khát Việt Xanh (Hà Nội) | Đã duyệt |");
        sb.AppendLine("| `dnsx2@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty TNHH Nông Sản & Gia Dụng An Tâm (TP.HCM) | Đã duyệt |");
        sb.AppendLine("| `npp1@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Công ty TNHH Phân Phối Tổng Hợp Bắc Nam (Hà Nội) | Đã duyệt |");
        sb.AppendLine("| `daily.hn@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Chính Hãng VeriMart Hà Nội (bán chính hãng) | Đã duyệt |");
        sb.AppendLine("| `daily.hcm@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Chính Hãng Sài Gòn Trust (bán chính hãng) | Đã duyệt |");
        sb.AppendLine("| `doitac.choduyet@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Gia Dụng Minh Phát Đà Nẵng | **Chờ duyệt** |");
        sb.AppendLine("| `khach1@veritag.local` | `KHACH_HANG` | Trần Minh Quân — **145 điểm**, E-Voucher `VTVDEMO0001` (`CHUA_DUNG`), phiếu BH `BH-0127` (`DANG_XU_LY`) | Đang hoạt động |");
        sb.AppendLine("| `khach2@veritag.local` | `KHACH_HANG` | Lê Thu Hà — 30 điểm | Đang hoạt động |");
        sb.AppendLine();
        sb.AppendLine("## 2. 10 Mã tem câu chuyện riêng & Mã PIN lớp cào");
        sb.AppendLine();
        sb.AppendLine("| STT | Mã tem | Mã PIN 6 số | Sản phẩm / Lô | Trạng thái tem | Kịch bản demo |");
        sb.AppendLine("|---|---|---|---|---|---|");
        sb.AppendLine("| 1 | `VTDEMO0001` | `123456` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `BINH_THUONG` | Hàng thật chưa ai quét (dùng để dán chai nước thật demo lần đầu) |");
        sb.AppendLine("| 2 | `VTDEMO0002` | `234567` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `DA_BAN` | Đã bán, quét 2 lần qua 4 cấp chuỗi cung ứng (trạng thái Nghi ngờ + cảnh báo `NHAN_BAN_TEM`) |");
        sb.AppendLine("| 3 | `VTDEMO0003` | `345678` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `DA_BAN` | Đã bán, bảo hành đã có người mua (`khach1`, `090****099`) + yêu cầu bảo hành `BH-0127` đang xử lý |");
        sb.AppendLine("| 4 | `VTDEMO0004` | `456789` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `DA_BAN` | Đã bán, bảo hành **chưa có người mua** (nhập mã bí mật để khách tự kích hoạt) |");
        sb.AppendLine("| 5 | `VTDEMO0005` | `567890` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BINH_THUONG` | Thùng `THUNG-SON-01` bị trả lại nhà phân phối (`PGN-2026-0003`) |");
        sb.AppendLine("| 6 | `VTDEMO0006` | `678901` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BINH_THUONG` | Có lần giao hàng báo sai lệch (`PGN-2026-0004`) kèm cảnh báo gian lận `SAI_LECH_GIAO_NHAN` |");
        sb.AppendLine("| 7 | `VTDEMO0007` | `789012` | Nồi cơm điện tử 1,8L (`LO-NOICOM-2026-01`) | `BINH_THUONG` | Thùng `THUNG-NOICOM-02` đang chờ đại lý Sài Gòn Trust xác nhận nhận hàng (`PGN-2026-0005`) |");
        sb.AppendLine("| 8 | `VTDEMO0008` | `890123` | Nước tinh khiết 500ml (`LO-NUOC-2026-01`) | `BINH_THUONG` | Tờ 2 (`TO-NUOC-01B`), còn tồn ở kho nhà phân phối Bắc Nam |");
        sb.AppendLine("| 9 | `VTDEMO0009` | `901234` | Sơn nội thất 18L (`LO-SON-2026-01`) | `BI_KHOA` | Tem đã bị Admin khóa (`LENH_KHOA_MO_MA`) |");
        sb.AppendLine("| 10 | `VTDEMO0010` | `012345` | Mật ong hoa rừng 500ml (`LO-MATONG-2026-01`) | `THU_HOI` | Tem thuộc lô bị thu hồi khẩn cấp (`THU_HOI`) |");
        sb.AppendLine();
        sb.AppendLine("## 3. Mã E-Voucher & Phiếu nghiệp vụ demo khác");
        sb.AppendLine();
        sb.AppendLine("- **E-Voucher 1 lần:** `VTVDEMO0001` — thuộc `khach1@veritag.local`, quà `Voucher mua sắm chính hãng 50.000đ`, trạng thái `CHUA_DUNG`.");
        sb.AppendLine("- **Phiếu yêu cầu bảo hành:** `BH-0127` — tem `VTDEMO0003`, trạng thái `DANG_XU_LY`.");
        sb.AppendLine("- **Ticket phản ánh:** `TK-1001` — tem `VTDEMO0002`, loại `NGHI_HANG_GIA`, trạng thái `DANG_XAC_MINH`.");
        sb.AppendLine("- **Đơn đặt mua chuyển tiếp:** `DCM-2026-0001` — sản phẩm Nồi cơm điện tử 1,8L tại VeriMart Hà Nội, 4 số cuối SĐT `4099`.");

        await File.WriteAllTextAsync(targetPath, sb.ToString(), new UTF8Encoding(false), cancellationToken);
    }

    private static string FindRepoRoot(string startPath)
    {
        var dir = new DirectoryInfo(startPath);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "VeriTag.sln")) ||
                Directory.Exists(Path.Combine(dir.FullName, "database")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return startPath;
    }
}
