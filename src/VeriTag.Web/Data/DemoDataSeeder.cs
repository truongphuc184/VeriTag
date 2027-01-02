using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Entities;
using VeriTag.Web.Security;

namespace VeriTag.Web.Data;

public sealed class DemoDataSeeder
{
    public const string DevPassword = "VeriTagDemo@2026!";
    private const string SafeBase32Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private readonly VeriTagDbContext _db;
    private readonly PasswordHasher _passwordHasher;
    private readonly PinHashService _pinHashService;
    private readonly PrivacyService _privacyService;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(
        VeriTagDbContext db,
        PasswordHasher passwordHasher,
        PinHashService pinHashService,
        PrivacyService privacyService,
        IHostEnvironment environment,
        ILogger<DemoDataSeeder> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _pinHashService = pinHashService;
        _privacyService = privacyService;
        _environment = environment;
        _logger = logger;
    }

    public static string ComputeDeterministicTagCode(string soLo, int soSeriTrongLo)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"VERITAG:CODE:V2:{soLo.Trim().ToUpperInvariant()}:{soSeriTrongLo}"));
        var chars = new char[8];
        for (var i = 0; i < 8; i++)
        {
            chars[i] = SafeBase32Alphabet[hash[i] % SafeBase32Alphabet.Length];
        }
        return "VT" + new string(chars);
    }

    public static string ComputeDeterministicDemoPin(string soLo, int soSeriTrongLo)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"VERITAG:PIN:V2:{soLo.Trim().ToUpperInvariant()}:{soSeriTrongLo}"));
        var val = BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(0, 4)) % 1_000_000u;
        return val.ToString("D6");
    }

    public static string FormatPinGrouped(string pin6)
    {
        var s = (pin6 ?? string.Empty).Trim();
        return s.Length == 6 ? $"{s[..3]} {s[3..]}" : s;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var alreadySeeded = await _db.LoSanPhams.AnyAsync(x => x.SoLo == "SL2610-01", cancellationToken);
        if (alreadySeeded)
        {
            await EnsureSampleInvoicesAsync(cancellationToken);
            await EnsurePartnerQuotasAsync(cancellationToken);
            _logger.LogInformation("DemoDataSeeder: bộ dữ liệu chuẩn 100 tem (SL2610-01..MQ2611-02) đã tồn tại, bỏ qua chèn trùng.");
            await WriteDemoGuideFromDbAsync(cancellationToken);
            return;
        }

        var now = DateTime.UtcNow;
        var passwordHash = _passwordHasher.HashPassword(DevPassword);

        // =========================================================================
        // 1. TÀI KHOẢN (1 Admin, 7 Đối tác đã duyệt, 1 Đối tác chờ duyệt, 2 Khách hàng)
        // =========================================================================
        TaiKhoan MakeAccount(string email, string hoTen, string? sdt, string vaiTro, int daysAgo) => new()
        {
            Email = email,
            MatKhauHash = passwordHash,
            HoTen = hoTen,
            SoDienThoai = sdt,
            VaiTro = vaiTro,
            DangHoatDong = true,
            BatMfa = false,
            NgayTao = now.AddDays(-daysAgo),
            NgayCapNhat = now.AddDays(-daysAgo)
        };

        var adminAcc = MakeAccount("admin@veritag.local", "Nguyễn Quản Trị", "0901000001", "ADMIN", 60);
        var sonLamAcc = MakeAccount("sonlam@veritag.local", "Hoàng Văn Lâm", "0912111222", "DOI_TAC", 55);
        var minhQuangAcc = MakeAccount("minhquang@veritag.local", "Trần Minh Quang", "0913222333", "DOI_TAC", 54);
        var phuongNamAcc = MakeAccount("phuongnam@veritag.local", "Lê Phương Nam", "0914333444", "DOI_TAC", 50);
        var saoVietAcc = MakeAccount("saoviet@veritag.local", "Đỗ Quốc Việt", "0915444555", "DOI_TAC", 49);
        var tamAnAcc = MakeAccount("taman@veritag.local", "Nguyễn Thị Tâm An", "0916555666", "DOI_TAC", 45);
        var canThoAcc = MakeAccount("cantho@veritag.local", "Võ Minh Tây", "0917666777", "DOI_TAC", 44);
        var hoangLongAcc = MakeAccount("hoanglong@veritag.local", "Phạm Hoàng Long", "0918777888", "DOI_TAC", 43);
        var doiTacMoiAcc = MakeAccount("doitacmoi@veritag.local", "Bùi An Bình", "0919888999", "DOI_TAC", 2);
        var khach1Acc = MakeAccount("khach1@veritag.local", "Trần Minh Quân", "0901234099", "KHACH_HANG", 30);
        var khach2Acc = MakeAccount("khach2@veritag.local", "Lê Thu Hà", "0987654321", "KHACH_HANG", 10);

        _db.TaiKhoans.AddRange(
            adminAcc, sonLamAcc, minhQuangAcc, phuongNamAcc, saoVietAcc,
            tamAnAcc, canThoAcc, hoangLongAcc, doiTacMoiAcc, khach1Acc, khach2Acc);
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 2. ĐỐI TÁC CHUỖI CUNG ỨNG (7 đã duyệt + 1 chờ duyệt)
        // =========================================================================
        var sonLam = new DoiTac
        {
            TaiKhoanId = sonLamAcc.Id,
            TenDonVi = "Công ty CP Nông sản Sơn Lâm",
            LoaiDoiTac = "DOANH_NGHIEP_SX",
            MaSoThue = "5300112233",
            GoiDichVu = "GROWTH_QR",
            HanMucMaQr = 300_000,
            SoMaDaDung = 50,
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Hà Nội",
            DiaChi = "Xưởng Bắc Hà, Lào Cai • VPĐD: Số 42 Duy Tân, Cầu Giấy, Hà Nội",
            SoDienThoaiLienHe = "02438112233",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-55),
            NgayDuyet = now.AddDays(-54)
        };

        var minhQuang = new DoiTac
        {
            TaiKhoanId = minhQuangAcc.Id,
            TenDonVi = "Công ty TNHH Điện gia dụng Minh Quang",
            LoaiDoiTac = "DOANH_NGHIEP_SX",
            MaSoThue = "0106778899",
            GoiDichVu = "DISTRIBUTION_QR",
            HanMucMaQr = 1_000_000,
            SoMaDaDung = 50,
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Hà Nội",
            DiaChi = "Lô CN6, KCN Thăng Long, Đông Anh, Hà Nội",
            SoDienThoaiLienHe = "02438778899",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-54),
            NgayDuyet = now.AddDays(-53)
        };

        var phuongNam = new DoiTac
        {
            TaiKhoanId = phuongNamAcc.Id,
            TenDonVi = "Nhà phân phối Phương Nam",
            LoaiDoiTac = "NHA_PHAN_PHOI",
            MaSoThue = "0315223344",
            GoiDichVu = "DISTRIBUTION_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "TP. Hồ Chí Minh",
            DiaChi = "Kho trung tâm Phương Nam, 188 Kinh Dương Vương, Bình Tân, TP. Hồ Chí Minh",
            SoDienThoaiLienHe = "02838223344",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-50),
            NgayDuyet = now.AddDays(-49)
        };

        var saoViet = new DoiTac
        {
            TaiKhoanId = saoVietAcc.Id,
            TenDonVi = "Nhà phân phối Sao Việt",
            LoaiDoiTac = "NHA_PHAN_PHOI",
            MaSoThue = "0108334455",
            GoiDichVu = "DISTRIBUTION_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Hà Nội",
            DiaChi = "Kho tổng Sao Việt, Số 25 Ngọc Hồi, Hoàng Mai, Hà Nội",
            SoDienThoaiLienHe = "02439334455",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-49),
            NgayDuyet = now.AddDays(-48)
        };

        var tamAn = new DoiTac
        {
            TaiKhoanId = tamAnAcc.Id,
            TenDonVi = "Đại lý Tâm An",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0109445566",
            GoiDichVu = "BRAND_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = true,
            TinhThanh = "Hà Nội",
            DiaChi = "Số 118 Phố Huế, Hai Bà Trưng, Hà Nội",
            SoDienThoaiLienHe = "02439445566",
            MoTaGiaoHang = "Giao nhanh nội thành Hà Nội trong 2 giờ, miễn phí từ 300.000đ; hỗ trợ quét tem VeriTag & kích hoạt bảo hành tại chỗ.",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-45),
            NgayDuyet = now.AddDays(-44)
        };

        var canTho = new DoiTac
        {
            TaiKhoanId = canThoAcc.Id,
            TenDonVi = "Đại lý Miền Tây (Cần Thơ)",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "1801556677",
            GoiDichVu = "BRAND_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = true,
            TinhThanh = "Cần Thơ",
            DiaChi = "Số 76 Đường 30 Tháng 4, Ninh Kiều, Cần Thơ",
            SoDienThoaiLienHe = "02923556677",
            MoTaGiaoHang = "Giao trong ngày khu vực TP. Cần Thơ và các tỉnh ĐBSCL trong 24–48 giờ; kiểm tra tem VeriTag trước khi thanh toán.",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-44),
            NgayDuyet = now.AddDays(-43)
        };

        var hoangLong = new DoiTac
        {
            TaiKhoanId = hoangLongAcc.Id,
            TenDonVi = "Đại lý Hoàng Long",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0109667788",
            GoiDichVu = "BRAND_QR",
            DaDuyet = true,
            ChoPhepBanChinhHang = true,
            TinhThanh = "Hà Nội",
            DiaChi = "Số 268 Nguyễn Trãi, Thanh Xuân, Hà Nội",
            SoDienThoaiLienHe = "02439667788",
            MoTaGiaoHang = "Giao và lắp đặt tận nhà tại Hà Nội trong ngày; hỗ trợ đổi mới 7 ngày và kích hoạt bảo hành điện tử Minh Quang.",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-43),
            NgayDuyet = now.AddDays(-42)
        };

        var doiTacMoi = new DoiTac
        {
            TaiKhoanId = doiTacMoiAcc.Id,
            TenDonVi = "Cửa hàng Chính Hãng An Bình (Chờ duyệt)",
            LoaiDoiTac = "DAI_LY_BAN_LE",
            MaSoThue = "0401778800",
            GoiDichVu = "MINI_QR",
            DaDuyet = false,
            ChoPhepBanChinhHang = false,
            TinhThanh = "Đà Nẵng",
            DiaChi = "Số 64 Lê Duẩn, Hải Châu, Đà Nẵng",
            SoDienThoaiLienHe = "02363778800",
            MoTaGiaoHang = "Giao hàng khu vực Đà Nẵng trong 24 giờ.",
            HoSoPhapLy = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            NgayTao = now.AddDays(-2)
        };

        _db.DoiTacs.AddRange(sonLam, minhQuang, phuongNam, saoViet, tamAn, canTho, hoangLong, doiTacMoi);
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 3. 4 SẢN PHẨM CHI TIẾT (EAN-13 HỢP LỆ, ẢNH SVG NỘI BỘ, CHỨNG NHẬN)
        // =========================================================================
        var spMatOng = new SanPham
        {
            DoanhNghiepId = sonLam.Id,
            MaVachEan13 = "8936102000018",
            TenSanPham = "Mật ong hoa rừng Bắc Hà, chai 500 ml",
            ThuongHieu = "Nông sản Sơn Lâm",
            XuatXu = "Bắc Hà, Lào Cai, Việt Nam",
            DonViTinh = "Chai 500 ml",
            GiaThamKhao = 285_000m,
            SoThangBaoHanh = 0,
            DiemThuong = 15,
            AnhUrl = "/images/products/mat-ong-bac-ha.svg",
            ChungNhanUrl = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            MoTa = "Mật ong hoa rừng nguyên chất khai thác tự nhiên tại cao nguyên Bắc Hà, kiểm định độ ẩm và chỉ tiêu ATTP theo từng lô.",
            DanhMuc = "Thực phẩm & Đặc sản",
            QuyCach = "Chai thủy tinh thực phẩm 500 ml (≈ 680 g) · Thùng 6 chai",
            ThanhPhan = "100% mật ong hoa rừng tự nhiên vùng cao Bắc Hà (hoa bạc hà, hoa xuyến chi, hoa rừng nhiệt đới). Không pha đường, không chất bảo quản, thủy phần < 20%.",
            HuongDanSuDung = "Pha 1–2 muỗng cà phê mật ong với 150 ml nước ấm (40–50°C), có thể kết hợp chanh hoặc gừng uống buổi sáng. Không dùng nước sôi > 70°C; không dùng cho trẻ dưới 1 tuổi.",
            BaoQuan = "Đậy kín nắp sau khi dùng, để nơi khô thoáng ở nhiệt độ phòng (20–30°C), tránh nắng trực tiếp; không cần cất tủ lạnh.",
            TieuChuanApDung = "TCVN 12605:2019 · ISO 22000:2018 · OCOP 4 sao Lào Cai",
            SoCongBo = "01/SONLAM-BH/2026",
            NhanBietThatGia =
                "Màng co niêm phong cổ chai thủy tinh in chữ Nông sản Sơn Lâm còn nguyên vẹn.\n" +
                "Nhãn chai in sắc nét, số lô SL2610-01 và NSX/HSD trùng khớp thông tin trả về trên VeriTag.\n" +
                "Mật có màu vàng hổ phách sánh mịn, mùi thơm hoa rừng dịu nhẹ, không tách lớp nước.\n" +
                "Tem chống giả VeriTag có lớp phủ cào PIN 6 số, quét lần đầu hiển thị trạng thái chính hãng.",
            NgayTao = now.AddDays(-40)
        };

        var spTra = new SanPham
        {
            DoanhNghiepId = sonLam.Id,
            MaVachEan13 = "8936102000025",
            TenSanPham = "Trà shan tuyết cổ thụ, hộp 200 g",
            ThuongHieu = "Nông sản Sơn Lâm",
            XuatXu = "Bắc Hà, Lào Cai, Việt Nam",
            DonViTinh = "Hộp 200 g",
            GiaThamKhao = 320_000m,
            SoThangBaoHanh = 0,
            DiemThuong = 15,
            AnhUrl = "/images/products/tra-shan-tuyet.svg",
            ChungNhanUrl = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            MoTa = "Búp trà shan tuyết 1 tôm 2 lá thu hái từ cây chè cổ thụ trên độ cao > 1.400 m, sao thủ công giữ nguyên lớp tuyết trắng tự nhiên.",
            DanhMuc = "Đồ uống & Trà",
            QuyCach = "Hộp thiếc nắp kín 200 g (2 túi hút chân không × 100 g) · Tờ 10 hộp",
            ThanhPhan = "100% búp non trà shan tuyết cổ thụ hữu cơ tự nhiên. Không hương liệu tổng hợp, không phẩm màu, không chất bảo quản.",
            HuongDanSuDung = "Cho 5–8 g trà vào ấm sứ/đất nung, tráng nhanh bằng nước nóng 85–90°C rồi hãm 150 ml nước trong 30–45 giây. Có thể pha 5–7 nước liên tiếp.",
            BaoQuan = "Kéo khóa zip hoặc đóng kín nắp hộp thiếc ngay sau khi lấy trà, bảo quản nơi khô ráo, tránh ẩm và tránh gần thực phẩm có mùi mạnh.",
            TieuChuanApDung = "ISO 22000:2018 · VietGAP Hữu cơ · TCVN 9740:2013",
            SoCongBo = "02/SONLAM-TS/2026",
            NhanBietThatGia =
                "Hộp thiếc phủ sơn nhám chống xước, dán tem niêm phong nắp hộp cùng tem QR VeriTag độc bản.\n" +
                "Cánh trà khô xoăn chắc, phủ lớp lông tuyết trắng mịn tự nhiên, không vụn nát.\n" +
                "Nước trà pha có màu vàng mật ong trong sáng, hương cốm núi rừng và hậu ngọt sâu.\n" +
                "Mã vạch EAN-13 8936102000025 và số lô TS2610-02 in chìm dưới đáy hộp.",
            NgayTao = now.AddDays(-40)
        };

        var spNoiCom = new SanPham
        {
            DoanhNghiepId = minhQuang.Id,
            MaVachEan13 = "8936205000014",
            TenSanPham = "Nồi cơm điện tử 1,8 lít MQ-18",
            ThuongHieu = "Điện gia dụng Minh Quang",
            XuatXu = "Hà Nội, Việt Nam",
            DonViTinh = "Chiếc",
            GiaThamKhao = 2_490_000m,
            SoThangBaoHanh = 12,
            DiemThuong = 30,
            AnhUrl = "/images/products/noi-com-mq18.svg",
            ChungNhanUrl = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            MoTa = "Nồi cơm điện tử cao tần 1,8 lít cho gia đình 4–6 người, lòng niêu chống dính 5 lớp, bảo hành điện tử chính hãng 12 tháng qua VeriTag.",
            DanhMuc = "Điện gia dụng",
            QuyCach = "Dung tích 1,8 lít · Công suất 1.200W · Điện áp 220V~/50Hz · Trọng lượng 4,6 kg",
            ThanhPhan = "Công nghệ gia nhiệt cao tần 3D, lòng nồi hợp kim nhôm dày 3,2 mm phủ chống dính gốm 5 lớp không PFOA, van thoát hơi tháo rời, bảng điều khiển LED tiếng Việt 10 chế độ nấu.",
            HuongDanSuDung = "Vo gạo ở tô riêng, lau khô mặt ngoài đáy lòng nồi trước khi đặt vào thân nồi. Chọn chế độ nấu và nhấn Bắt đầu. Vệ sinh van hơi và gioăng nắp định kỳ mỗi tuần.",
            BaoQuan = "Đặt nồi trên mặt phẳng khô ráo, cách tường tối thiểu 15 cm khi nấu. Không nhúng thân máy vào nước; không dùng vật sắc nhọn cọ lòng nồi.",
            TieuChuanApDung = "QCVN 4:2009/BKHCN (Dấu hợp quy CR) · TCVN 5699-2-15 · ISO 9001:2015",
            SoCongBo = "CR-MQ-2026-01812",
            NhanBietThatGia =
                "Thân nồi dán dấu hợp quy CR và tem thông số điện áp khớp mã vạch 8936205000014 trên vỏ hộp.\n" +
                "Lòng nồi dày cầm chắc tay, khắc laser thang mực nước sắc nét không bong tróc.\n" +
                "Tem bảo hành điện tử VeriTag (lô MQ2610-01) dán bên hông thân nồi, hỗ trợ kích hoạt bảo hành 12 tháng.\n" +
                "Phụ kiện chuẩn đi kèm: muỗng xới, cốc đong, xửng hấp inox và dây nguồn có chứng nhận kiểm định.",
            NgayTao = now.AddDays(-38)
        };

        var spQuat = new SanPham
        {
            DoanhNghiepId = minhQuang.Id,
            MaVachEan13 = "8936205000021",
            TenSanPham = "Quạt đứng điều khiển từ xa MQ-F5",
            ThuongHieu = "Điện gia dụng Minh Quang",
            XuatXu = "Hà Nội, Việt Nam",
            DonViTinh = "Chiếc",
            GiaThamKhao = 1_590_000m,
            SoThangBaoHanh = 24,
            DiemThuong = 30,
            AnhUrl = "/images/products/quat-dung-mqf5.svg",
            ChungNhanUrl = "/images/certs/giay-chung-nhan-kiem-dinh.svg",
            MoTa = "Quạt đứng 5 cánh động cơ bạc đạn vận hành êm ái, có điều khiển từ xa và chế độ gió tự nhiên, bảo hành điện tử chính hãng 24 tháng.",
            DanhMuc = "Điện gia dụng",
            QuyCach = "Sải cánh 40 cm (5 cánh) · Công suất 55W · 220V~/50Hz · Chiều cao 110–132 cm",
            ThanhPhan = "Động cơ dây đồng nguyên chất 100% có cầu chì chống quá nhiệt, 5 cánh nhựa ABS cân bằng động, lồng quạt nan dày an toàn cho trẻ em, remote hồng ngoại phạm vi 8 m, hẹn giờ đến 8 tiếng.",
            HuongDanSuDung = "Lắp chân đế chắc chắn trước khi cắm điện 220V. Điều chỉnh 3 tốc độ gió, đảo chiều và hẹn giờ trực tiếp trên thân quạt hoặc bằng remote đi kèm.",
            BaoQuan = "Đặt quạt nơi khô ráo, rút phích cắm trước khi tháo lồng và cánh quạt vệ sinh. Không để nước thấm vào hộp động cơ và bảng mạch điều khiển.",
            TieuChuanApDung = "QCVN 4:2009/BKHCN (Dấu hợp quy CR) · TCVN 7826:2015 (Nhãn năng lượng 5 sao) · ISO 9001:2015",
            SoCongBo = "CR-MQ-2026-05224",
            NhanBietThatGia =
                "Động cơ và thân quạt in nổi thương hiệu Minh Quang MQ-F5, có nhãn năng lượng 5 sao và dấu CR.\n" +
                "Quạt chạy êm, không rung lắc hay phát tiếng ù ở tốc độ cao, chân đế đúc nặng chắc chắn.\n" +
                "Tem chống giả & bảo hành điện tử VeriTag (lô MQ2611-02) dán sau bầu quạt, kích hoạt bảo hành 24 tháng.\n" +
                "Đi kèm remote chính hãng Minh Quang có in mã model MQ-F5 sắc nét.",
            NgayTao = now.AddDays(-35)
        };

        _db.SanPhams.AddRange(spMatOng, spTra, spNoiCom, spQuat);
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 4. 4 LÔ HÀNG (Tổng đúng 100 tem: 30 + 20 + 30 + 20)
        // =========================================================================
        var lo1 = new LoSanPham
        {
            SanPhamId = spMatOng.Id,
            DoanhNghiepId = sonLam.Id,
            SoLo = "SL2610-01",
            NgaySanXuat = new DateOnly(2026, 10, 21),
            HanSuDung = new DateOnly(2028, 10, 21),
            SoLuongTem = 30,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô Mật ong hoa rừng Bắc Hà 500 ml phân phối đa cấp (30 tem).",
            NgayTao = now.AddDays(-30),
            NgayDuyet = now.AddDays(-29)
        };

        var lo2 = new LoSanPham
        {
            SanPhamId = spTra.Id,
            DoanhNghiepId = sonLam.Id,
            SoLo = "TS2610-02",
            NgaySanXuat = new DateOnly(2026, 10, 13),
            HanSuDung = new DateOnly(2028, 4, 13),
            SoLuongTem = 20,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô Trà shan tuyết cổ thụ 200 g chia 2 Tờ × 10 tem (20 tem).",
            NgayTao = now.AddDays(-28),
            NgayDuyet = now.AddDays(-27)
        };

        var lo3 = new LoSanPham
        {
            SanPhamId = spNoiCom.Id,
            DoanhNghiepId = minhQuang.Id,
            SoLo = "MQ2610-01",
            NgaySanXuat = new DateOnly(2026, 10, 28),
            HanSuDung = new DateOnly(2029, 10, 28),
            SoLuongTem = 30,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô Nồi cơm điện tử 1,8 lít MQ-18 bảo hành điện tử 12 tháng (30 tem).",
            NgayTao = now.AddDays(-26),
            NgayDuyet = now.AddDays(-25)
        };

        var lo4 = new LoSanPham
        {
            SanPhamId = spQuat.Id,
            DoanhNghiepId = minhQuang.Id,
            SoLo = "MQ2611-02",
            NgaySanXuat = new DateOnly(2026, 11, 22),
            HanSuDung = new DateOnly(2030, 11, 22),
            SoLuongTem = 20,
            TrangThai = "DA_KICH_HOAT",
            GhiChu = "Lô Quạt đứng điều khiển từ xa MQ-F5 bảo hành điện tử 24 tháng (20 tem).",
            NgayTao = now.AddDays(-20),
            NgayDuyet = now.AddDays(-19)
        };

        _db.LoSanPhams.AddRange(lo1, lo2, lo3, lo4);
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 5. ĐÓNG GÓI ĐA CẤP (THÙNG / TỜ)
        // =========================================================================
        // Lô 1 (SL2610-01): 3 Thùng
        var thungSl1 = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "THUNG-SL2610-01-1", LoaiDongGoi = "THUNG", DonViHienTaiId = tamAn.Id, SoLuongTem = 6, GhiChu = "Thùng 1 giao qua 4 cấp về Đại lý Tâm An (#1..#6).", NgayTao = now.AddDays(-28) };
        var thungSlRet = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "THUNG-SL2610-01-2", LoaiDongGoi = "THUNG", DonViHienTaiId = phuongNam.Id, SoLuongTem = 6, GhiChu = "Thùng 2 bị trả lại Nhà phân phối Phương Nam (#7..#12).", NgayTao = now.AddDays(-28) };
        var thungSlCt = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "THUNG-SL2610-01-3", LoaiDongGoi = "THUNG", DonViHienTaiId = canTho.Id, SoLuongTem = 10, GhiChu = "Thùng 3 giao Đại lý Miền Tây Cần Thơ có báo sai lệch (#13..#22).", NgayTao = now.AddDays(-28) };
        var thungSlKho = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "THUNG-SL2610-01-4", LoaiDongGoi = "THUNG", DonViHienTaiId = phuongNam.Id, SoLuongTem = 8, GhiChu = "Thùng 4 tồn kho Nhà phân phối Phương Nam (#23..#30).", NgayTao = now.AddDays(-28) };

        // Lô 3 (MQ2610-01): 3 Thùng
        var thungMq1 = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "THUNG-MQ2610-01-1", LoaiDongGoi = "THUNG", DonViHienTaiId = tamAn.Id, SoLuongTem = 5, GhiChu = "Thùng 1 tại Đại lý Tâm An (#1..#5).", NgayTao = now.AddDays(-24) };
        var thungMqWait = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "THUNG-MQ2610-01-2", LoaiDongGoi = "THUNG", DonViHienTaiId = minhQuang.Id, SoLuongTem = 10, GhiChu = "Thùng 2 đang chờ Nhà phân phối Sao Việt xác nhận (#6..#15).", NgayTao = now.AddDays(-24) };
        var thungMqHl = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "THUNG-MQ2610-01-3", LoaiDongGoi = "THUNG", DonViHienTaiId = hoangLong.Id, SoLuongTem = 15, GhiChu = "Thùng 3 tại Đại lý Hoàng Long (#16..#30).", NgayTao = now.AddDays(-24) };

        _db.DonViDongGois.AddRange(thungSl1, thungSlRet, thungSlCt, thungSlKho, thungMq1, thungMqWait, thungMqHl);
        await _db.SaveChangesAsync(cancellationToken);

        // Các Tờ (Lô 1 Tờ con, Lô 2 chia 2 Tờ x 10, Lô 3 Tờ con, Lô 4 chia 2 Tờ x 10)
        var toSl1 = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "TO-SL2610-01-1", LoaiDongGoi = "TO", ChaId = thungSl1.Id, DonViHienTaiId = tamAn.Id, SoLuongTem = 6, GhiChu = "Tờ 1 của Thùng 1 (#1..#6).", NgayTao = now.AddDays(-28) };
        var toSl2 = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "TO-SL2610-01-2", LoaiDongGoi = "TO", ChaId = thungSlRet.Id, DonViHienTaiId = phuongNam.Id, SoLuongTem = 6, GhiChu = "Tờ 2 thuộc Thùng trả lại (#7..#12).", NgayTao = now.AddDays(-28) };
        var toSl3 = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "TO-SL2610-01-3", LoaiDongGoi = "TO", ChaId = thungSlCt.Id, DonViHienTaiId = canTho.Id, SoLuongTem = 10, GhiChu = "Tờ 3 tại Đại lý Cần Thơ (#13..#22).", NgayTao = now.AddDays(-28) };
        var toSl4 = new DonViDongGoi { LoId = lo1.Id, MaDongGoi = "TO-SL2610-01-4", LoaiDongGoi = "TO", ChaId = thungSlKho.Id, DonViHienTaiId = phuongNam.Id, SoLuongTem = 8, GhiChu = "Tờ 4 tồn kho Phương Nam (#23..#30).", NgayTao = now.AddDays(-28) };

        var toTs1 = new DonViDongGoi { LoId = lo2.Id, MaDongGoi = "TO-TS2610-02-1", LoaiDongGoi = "TO", DonViHienTaiId = tamAn.Id, SoLuongTem = 10, GhiChu = "Tờ 1 giao nhận theo Tờ tới Đại lý Tâm An (#1..#10).", NgayTao = now.AddDays(-26) };
        var toTs2 = new DonViDongGoi { LoId = lo2.Id, MaDongGoi = "TO-TS2610-02-2", LoaiDongGoi = "TO", DonViHienTaiId = phuongNam.Id, SoLuongTem = 10, GhiChu = "Tờ 2 còn tồn ở kho Nhà phân phối Phương Nam (#11..#20).", NgayTao = now.AddDays(-26) };

        var toMq1 = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "TO-MQ2610-01-1", LoaiDongGoi = "TO", ChaId = thungMq1.Id, DonViHienTaiId = tamAn.Id, SoLuongTem = 5, GhiChu = "Tờ 1 Nồi cơm tại Tâm An (#1..#5).", NgayTao = now.AddDays(-24) };
        var toMq2 = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "TO-MQ2610-01-2", LoaiDongGoi = "TO", ChaId = thungMqWait.Id, DonViHienTaiId = minhQuang.Id, SoLuongTem = 10, GhiChu = "Tờ 2 thuộc Thùng chờ Sao Việt xác nhận (#6..#15).", NgayTao = now.AddDays(-24) };
        var toMq3 = new DonViDongGoi { LoId = lo3.Id, MaDongGoi = "TO-MQ2610-01-3", LoaiDongGoi = "TO", ChaId = thungMqHl.Id, DonViHienTaiId = hoangLong.Id, SoLuongTem = 15, GhiChu = "Tờ 3 Nồi cơm tại Đại lý Hoàng Long (#16..#30).", NgayTao = now.AddDays(-24) };

        var toQ1 = new DonViDongGoi { LoId = lo4.Id, MaDongGoi = "TO-MQ2611-02-1", LoaiDongGoi = "TO", DonViHienTaiId = hoangLong.Id, SoLuongTem = 10, GhiChu = "Tờ 1 Quạt MQ-F5 tại Đại lý Hoàng Long (#1..#10).", NgayTao = now.AddDays(-18) };
        var toQ2 = new DonViDongGoi { LoId = lo4.Id, MaDongGoi = "TO-MQ2611-02-2", LoaiDongGoi = "TO", DonViHienTaiId = phuongNam.Id, SoLuongTem = 10, GhiChu = "Tờ 2 Quạt MQ-F5 tồn kho NPP Phương Nam (#11..#20).", NgayTao = now.AddDays(-18) };

        _db.DonViDongGois.AddRange(toSl1, toSl2, toSl3, toSl4, toTs1, toTs2, toMq1, toMq2, toMq3, toQ1, toQ2);
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 6. SINH ĐÚNG 100 TEM VT... (GỒM 20 TEM CÂU CHUYỆN RIÊNG)
        // =========================================================================
        var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tagMap = new Dictionary<(string SoLo, int Seri), TemXacThuc>();
        var allTags = new List<TemXacThuc>(100);

        TemXacThuc AddStamp(
            LoSanPham lo,
            int seri,
            int dongGoiId,
            int donViHienTaiId,
            string trangThai = "BINH_THUONG",
            int soLuotQuet = 0,
            DateTime? lanQuetDau = null,
            int soLanPin = 0,
            DateTime? lanPinDau = null,
            string? ghiChuDemo = null)
        {
            var maTem = ComputeDeterministicTagCode(lo.SoLo, seri);
            if (!usedCodes.Add(maTem))
            {
                throw new InvalidOperationException($"Trùng mã tem deterministic {maTem} cho {lo.SoLo} #{seri}");
            }

            var pin6 = ComputeDeterministicDemoPin(lo.SoLo, seri);
            var (salt, hash) = _pinHashService.HashPin(pin6);

            var tag = new TemXacThuc
            {
                MaTem = maTem,
                LoId = lo.Id,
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
                NgayTao = now.AddDays(-18)
            };

            allTags.Add(tag);
            tagMap[(lo.SoLo, seri)] = tag;
            return tag;
        }

        // --- Lô 1: SL2610-01 (30 tem) ---
        for (var s = 1; s <= 30; s++)
        {
            var pkgId = s <= 6 ? toSl1.Id : (s <= 12 ? toSl2.Id : (s <= 22 ? toSl3.Id : toSl4.Id));
            var ownerId = s <= 6 ? tamAn.Id : (s <= 12 ? phuongNam.Id : (s <= 22 ? canTho.Id : phuongNam.Id));

            switch (s)
            {
                case 1:
                    AddStamp(lo1, s, pkgId, tamAn.Id, "DA_BAN", 2, now.AddDays(-5), 1, now.AddDays(-5),
                        "Đã bán tại Đại lý Tâm An, đã quét 2 lần qua đủ 4 cấp (Sơn Lâm → Phương Nam → Sao Việt → Tâm An).");
                    break;
                case 2:
                    AddStamp(lo1, s, pkgId, tamAn.Id, "DA_BAN", 1, now.AddDays(-4), 1, now.AddDays(-4),
                        "Đã bán tại Đại lý Tâm An, đã quét 1 lần hợp lệ.");
                    break;
                case 3:
                    AddStamp(lo1, s, pkgId, tamAn.Id, "DA_BAN", 0, null, 0, null,
                        "Đã bán tại Đại lý Tâm An, chưa ai quét (dùng thử quét lần đầu & dán chai demo).");
                    break;
                case 4:
                    AddStamp(lo1, s, pkgId, tamAn.Id, "BINH_THUONG", 0, null, 0, null,
                        "Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách).");
                    break;
                case 7:
                    AddStamp(lo1, s, pkgId, phuongNam.Id, "BINH_THUONG", 0, null, 0, null,
                        "Thuộc Thùng bị trả lại Nhà phân phối Phương Nam (phiếu TRA_LAI).");
                    break;
                case 19:
                    AddStamp(lo1, s, pkgId, canTho.Id, "DA_BAN", 1, now.AddDays(-3), 0, null,
                        "Bán ở Đại lý Miền Tây (Cần Thơ), có lần giao hàng báo sai lệch (kèm cảnh báo gian lận).");
                    break;
                case 25:
                    AddStamp(lo1, s, pkgId, phuongNam.Id, "BINH_THUONG", 0, null, 0, null,
                        "Còn tồn ở kho Nhà phân phối Phương Nam.");
                    break;
                case 29:
                    AddStamp(lo1, s, pkgId, phuongNam.Id, "BI_KHOA", 2, now.AddDays(-6), 0, null,
                        "Tem đã bị Quản trị viên khóa (BI_KHOA kèm LENH_KHOA_MO_MA).");
                    break;
                case 30:
                    AddStamp(lo1, s, pkgId, phuongNam.Id, "THU_HOI", 0, null, 0, null,
                        "Tem mô phỏng trạng thái thu hồi (THU_HOI) để kiểm thử cảnh báo đỏ.");
                    break;
                default:
                    AddStamp(lo1, s, pkgId, ownerId);
                    break;
            }
        }

        // --- Lô 2: TS2610-02 (20 tem, 2 Tờ × 10) ---
        for (var s = 1; s <= 20; s++)
        {
            var pkgId = s <= 10 ? toTs1.Id : toTs2.Id;
            var ownerId = s <= 10 ? tamAn.Id : phuongNam.Id;

            switch (s)
            {
                case 1:
                    AddStamp(lo2, s, pkgId, tamAn.Id, "DA_BAN", 2, now.AddDays(-4), 1, now.AddDays(-4),
                        "Đã bán, đã quét 2 lần, giao nhận theo Tờ (Tờ 1 — TO-TS2610-02-1).");
                    break;
                case 2:
                    AddStamp(lo2, s, pkgId, tamAn.Id, "DA_BAN", 0, null, 0, null,
                        "Đã bán tại Đại lý Tâm An, chưa ai quét.");
                    break;
                case 11:
                    AddStamp(lo2, s, pkgId, phuongNam.Id, "BINH_THUONG", 0, null, 0, null,
                        "Thuộc Tờ 2 (TO-TS2610-02-2), còn tồn ở kho Nhà phân phối Phương Nam.");
                    break;
                default:
                    AddStamp(lo2, s, pkgId, ownerId);
                    break;
            }
        }

        // --- Lô 3: MQ2610-01 (30 tem) ---
        for (var s = 1; s <= 30; s++)
        {
            var pkgId = s <= 5 ? toMq1.Id : (s <= 15 ? toMq2.Id : toMq3.Id);
            var ownerId = s <= 5 ? tamAn.Id : (s <= 15 ? minhQuang.Id : hoangLong.Id);

            switch (s)
            {
                case 1:
                    AddStamp(lo3, s, pkgId, tamAn.Id, "DA_BAN", 1, now.AddDays(-10), 1, now.AddDays(-10),
                        "Đã bán, bảo hành 12 tháng đã có tên người mua (kích hoạt tại cửa hàng, 090****099) + phiếu BH-0127 đang xử lý.");
                    break;
                case 2:
                    AddStamp(lo3, s, pkgId, tamAn.Id, "DA_BAN", 1, now.AddDays(-3), 0, null,
                        "Đã bán, bảo hành chưa có người mua (nhập mã bí mật 6 số để khách tự kích hoạt).");
                    break;
                case 3:
                    AddStamp(lo3, s, pkgId, tamAn.Id, "DA_BAN", 1, now.AddDays(-7), 1, now.AddDays(-7),
                        "Đã bán, đã kích hoạt bảo hành điện tử 12 tháng.");
                    break;
                case 4:
                    AddStamp(lo3, s, pkgId, tamAn.Id, "BINH_THUONG", 0, null, 0, null,
                        "Quản trị viên đã tra cứu & xác minh nội bộ (ghi AUDIT_LOG, 0 lượt quét khách).");
                    break;
                case 6:
                    AddStamp(lo3, s, pkgId, minhQuang.Id, "BINH_THUONG", 0, null, 0, null,
                        "Thuộc Thùng đang chờ Nhà phân phối Sao Việt xác nhận (CHO_XAC_NHAN).");
                    break;
                case 16:
                    AddStamp(lo3, s, pkgId, hoangLong.Id, "DA_BAN", 1, now.AddDays(-6), 1, now.AddDays(-6),
                        "Đã bán tại Đại lý Hoàng Long, người mua đã tự kích hoạt bảo hành điện tử.");
                    break;
                default:
                    AddStamp(lo3, s, pkgId, ownerId);
                    break;
            }
        }

        // --- Lô 4: MQ2611-02 (20 tem, 2 Tờ × 10) ---
        for (var s = 1; s <= 20; s++)
        {
            var pkgId = s <= 10 ? toQ1.Id : toQ2.Id;
            var ownerId = s <= 10 ? hoangLong.Id : phuongNam.Id;

            switch (s)
            {
                case 1:
                    AddStamp(lo4, s, pkgId, hoangLong.Id, "DA_BAN", 1, now.AddDays(-5), 1, now.AddDays(-5),
                        "Đã bán tại Đại lý Hoàng Long, đã kích hoạt bảo hành điện tử 24 tháng.");
                    break;
                case 11:
                    AddStamp(lo4, s, pkgId, phuongNam.Id, "BINH_THUONG", 0, null, 0, null,
                        "Thuộc Tờ 2 (TO-MQ2611-02-2), còn tồn ở kho Nhà phân phối Phương Nam.");
                    break;
                default:
                    AddStamp(lo4, s, pkgId, ownerId);
                    break;
            }
        }

        _db.TemXacThucs.AddRange(allTags);
        await _db.SaveChangesAsync(cancellationToken);

        var sl1 = tagMap[("SL2610-01", 1)];
        var sl2 = tagMap[("SL2610-01", 2)];
        var sl3 = tagMap[("SL2610-01", 3)];
        var sl4 = tagMap[("SL2610-01", 4)];
        var sl7 = tagMap[("SL2610-01", 7)];
        var sl19 = tagMap[("SL2610-01", 19)];
        var sl29 = tagMap[("SL2610-01", 29)];
        var sl30 = tagMap[("SL2610-01", 30)];

        var ts1 = tagMap[("TS2610-02", 1)];
        var mq1 = tagMap[("MQ2610-01", 1)];
        var mq2 = tagMap[("MQ2610-01", 2)];
        var mq3 = tagMap[("MQ2610-01", 3)];
        var mq4 = tagMap[("MQ2610-01", 4)];
        var mq6 = tagMap[("MQ2610-01", 6)];
        var mq16 = tagMap[("MQ2610-01", 16)];
        var q1 = tagMap[("MQ2611-02", 1)];

        // =========================================================================
        // 7. PHIẾU GIAO NHẬN & CHI TIẾT GIAO NHẬN ĐA CẤP
        // =========================================================================
        var pgnSl1 = new PhieuGiaoNhan { MaPhieu = "PGN-SL-0001", BenGiaoId = sonLam.Id, BenNhanId = phuongNam.Id, TrangThai = "DA_NHAN", GhiChu = "Sơn Lâm giao THUNG-SL2610-01-1 sang NPP Phương Nam.", NgayTao = now.AddDays(-24), NgayXacNhan = now.AddDays(-23) };
        var pgnSl2 = new PhieuGiaoNhan { MaPhieu = "PGN-SL-0002", BenGiaoId = phuongNam.Id, BenNhanId = saoViet.Id, TrangThai = "DA_NHAN", GhiChu = "NPP Phương Nam điều chuyển THUNG-SL2610-01-1 ra NPP Sao Việt.", NgayTao = now.AddDays(-21), NgayXacNhan = now.AddDays(-20) };
        var pgnSl3 = new PhieuGiaoNhan { MaPhieu = "PGN-SL-0003", BenGiaoId = saoViet.Id, BenNhanId = tamAn.Id, TrangThai = "DA_NHAN", GhiChu = "NPP Sao Việt giao THUNG-SL2610-01-1 tới Đại lý Tâm An.", NgayTao = now.AddDays(-17), NgayXacNhan = now.AddDays(-16) };
        var pgnTraLai = new PhieuGiaoNhan { MaPhieu = "PGN-SL-0004", BenGiaoId = tamAn.Id, BenNhanId = phuongNam.Id, TrangThai = "TRA_LAI", GhiChu = "Trả lại THUNG-SL2610-01-2 (chứa số 7) về kho NPP Phương Nam do móp thùng carton.", NgayTao = now.AddDays(-11), NgayXacNhan = now.AddDays(-10) };
        var pgnSaiLech = new PhieuGiaoNhan { MaPhieu = "PGN-SL-0005", BenGiaoId = phuongNam.Id, BenNhanId = canTho.Id, TrangThai = "SAI_LECH", GhiChu = "Báo sai lệch số lượng khi giao THUNG-SL2610-01-3 (chứa số 19) tới Đại lý Miền Tây Cần Thơ.", NgayTao = now.AddDays(-9), NgayXacNhan = now.AddDays(-8) };
        var pgnTraTo = new PhieuGiaoNhan { MaPhieu = "PGN-TS-0001", BenGiaoId = phuongNam.Id, BenNhanId = tamAn.Id, TrangThai = "DA_NHAN", GhiChu = "Giao nhận theo Tờ TO-TS2610-02-1 (Trà shan tuyết) tới Đại lý Tâm An.", NgayTao = now.AddDays(-14), NgayXacNhan = now.AddDays(-13) };
        var pgnChoXacNhan = new PhieuGiaoNhan { MaPhieu = "PGN-MQ-0001", BenGiaoId = minhQuang.Id, BenNhanId = saoViet.Id, TrangThai = "CHO_XAC_NHAN", GhiChu = "Xuất THUNG-MQ2610-01-2 (chứa số 6) chờ NPP Sao Việt xác nhận nhập kho.", NgayTao = now.AddDays(-1) };

        _db.PhieuGiaoNhans.AddRange(pgnSl1, pgnSl2, pgnSl3, pgnTraLai, pgnSaiLech, pgnTraTo, pgnChoXacNhan);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ChiTietGiaoNhans.AddRange(
            new ChiTietGiaoNhan { PhieuId = pgnSl1.Id, DongGoiId = thungSl1.Id, TrangThai = "DA_NHAN", GhiChu = "Đủ 6 chai." },
            new ChiTietGiaoNhan { PhieuId = pgnSl2.Id, DongGoiId = thungSl1.Id, TrangThai = "DA_NHAN", GhiChu = "Đủ 6 chai." },
            new ChiTietGiaoNhan { PhieuId = pgnSl3.Id, DongGoiId = thungSl1.Id, TrangThai = "DA_NHAN", GhiChu = "Đủ 6 chai (#1..#6)." },
            new ChiTietGiaoNhan { PhieuId = pgnTraLai.Id, DongGoiId = thungSlRet.Id, TrangThai = "TRA_LAI", GhiChu = "Hoàn trả về kho NPP Phương Nam (#7..#12)." },
            new ChiTietGiaoNhan { PhieuId = pgnSaiLech.Id, DongGoiId = thungSlCt.Id, TrangThai = "SAI_LECH", GhiChu = "Thiếu 1 chai khi kiểm đếm tại Cần Thơ (#13..#22)." },
            new ChiTietGiaoNhan { PhieuId = pgnTraTo.Id, DongGoiId = toTs1.Id, TrangThai = "DA_NHAN", GhiChu = "Nhận đủ Tờ 1 (10 hộp trà)." },
            new ChiTietGiaoNhan { PhieuId = pgnChoXacNhan.Id, DongGoiId = thungMqWait.Id, TrangThai = "CHO_XAC_NHAN", GhiChu = "Đang vận chuyển tới NPP Sao Việt (#6..#15)." }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 8. NHẬT KÝ HÀNH TRÌNH (APPEND-ONLY — ĐỦ 4 CẤP CHO SL2610-01 #1 VÀ CÁC MỐC CHÍNH)
        // =========================================================================
        _db.NhatKyHanhTrinhs.AddRange(
            new NhatKyHanhTrinh { DongGoiId = thungSl1.Id, DonViThucHienId = sonLam.Id, HanhDong = "SAN_XUAT_DONG_GOI", NhanXacThuc = "DOANH_NGHIEP_TU_KHAI", DiaDiem = "Bắc Hà, Lào Cai", MoTa = "Cấp 1: Công ty CP Nông sản Sơn Lâm đóng gói lô SL2610-01 vào THUNG-SL2610-01-1.", ThoiGian = now.AddDays(-25) },
            new NhatKyHanhTrinh { DongGoiId = thungSl1.Id, PhieuGiaoNhanId = pgnSl1.Id, DonViThucHienId = phuongNam.Id, HanhDong = "NHAP_KHO_NPP_PHUONG_NAM", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "Bình Tân, TP. Hồ Chí Minh", MoTa = "Cấp 2: Nhà phân phối Phương Nam xác nhận nhập kho PGN-SL-0001.", ThoiGian = now.AddDays(-23) },
            new NhatKyHanhTrinh { DongGoiId = thungSl1.Id, PhieuGiaoNhanId = pgnSl2.Id, DonViThucHienId = saoViet.Id, HanhDong = "NHAP_KHO_NPP_SAO_VIET", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "Hoàng Mai, Hà Nội", MoTa = "Cấp 3: Nhà phân phối Sao Việt xác nhận nhập kho PGN-SL-0002.", ThoiGian = now.AddDays(-20) },
            new NhatKyHanhTrinh { DongGoiId = thungSl1.Id, PhieuGiaoNhanId = pgnSl3.Id, DonViThucHienId = tamAn.Id, HanhDong = "NHAP_KHO_DAI_LY_TAM_AN", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Cấp 4: Đại lý Tâm An xác nhận nhận hàng chính hãng PGN-SL-0003.", ThoiGian = now.AddDays(-16) },
            new NhatKyHanhTrinh { TemId = sl1.Id, DonViThucHienId = tamAn.Id, HanhDong = "BAN_POS_CHINH_HANG", NhanXacThuc = "HE_THONG_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Bán lẻ tại Đại lý Tâm An (SL2610-01 #1).", ThoiGian = now.AddDays(-5) },
            new NhatKyHanhTrinh { TemId = sl2.Id, DonViThucHienId = tamAn.Id, HanhDong = "BAN_POS_CHINH_HANG", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Bán lẻ tại Đại lý Tâm An (SL2610-01 #2).", ThoiGian = now.AddDays(-4) },
            new NhatKyHanhTrinh { TemId = sl3.Id, DonViThucHienId = tamAn.Id, HanhDong = "BAN_POS_CHINH_HANG", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Đã bán tại Đại lý Tâm An, chờ người mua quét lần đầu (SL2610-01 #3).", ThoiGian = now.AddDays(-2) },
            new NhatKyHanhTrinh { DongGoiId = thungSlRet.Id, PhieuGiaoNhanId = pgnTraLai.Id, DonViThucHienId = phuongNam.Id, HanhDong = "TRA_LAI_NHA_PHAN_PHOI", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "Kho Phương Nam, TP.HCM", MoTa = "Thùng THUNG-SL2610-01-2 (chứa số 7) hoàn trả về kho NPP Phương Nam.", ThoiGian = now.AddDays(-10) },
            new NhatKyHanhTrinh { DongGoiId = thungSlCt.Id, PhieuGiaoNhanId = pgnSaiLech.Id, DonViThucHienId = canTho.Id, HanhDong = "BAO_SAI_LECH_GIAO_NHAN", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "Ninh Kiều, Cần Thơ", MoTa = "Đại lý Miền Tây (Cần Thơ) báo sai lệch phiếu PGN-SL-0005.", ThoiGian = now.AddDays(-8) },
            new NhatKyHanhTrinh { TemId = sl30.Id, HanhDong = "THU_HOI_KHAN_CAP", NhanXacThuc = "HE_THONG_XAC_NHAN", DiaDiem = "Toàn quốc", MoTa = "Mô phỏng lệnh thu hồi tem SL2610-01 #30 để kiểm thử cảnh báo đỏ.", ThoiGian = now.AddDays(-4) },
            new NhatKyHanhTrinh { DongGoiId = toTs1.Id, PhieuGiaoNhanId = pgnTraTo.Id, DonViThucHienId = tamAn.Id, HanhDong = "NHAP_KHO_THEO_TO", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Giao nhận theo Tờ TO-TS2610-02-1 (Trà shan tuyết) tới Đại lý Tâm An.", ThoiGian = now.AddDays(-13) },
            new NhatKyHanhTrinh { DongGoiId = thungMqWait.Id, PhieuGiaoNhanId = pgnChoXacNhan.Id, DonViThucHienId = minhQuang.Id, HanhDong = "XUAT_KHO_CHO_XAC_NHAN", NhanXacThuc = "DOANH_NGHIEP_TU_KHAI", DiaDiem = "Đông Anh, Hà Nội", MoTa = "Minh Quang xuất THUNG-MQ2610-01-2 (chứa số 6) chờ NPP Sao Việt xác nhận.", ThoiGian = now.AddDays(-1) },
            new NhatKyHanhTrinh { TemId = mq1.Id, DonViThucHienId = tamAn.Id, HanhDong = "BAN_POS_VA_BAO_HANH", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "118 Phố Huế, Hà Nội", MoTa = "Bán Nồi cơm MQ-18 #1 và kích hoạt bảo hành 12 tháng tại cửa hàng.", ThoiGian = now.AddDays(-10) },
            new NhatKyHanhTrinh { TemId = q1.Id, DonViThucHienId = hoangLong.Id, HanhDong = "BAN_POS_VA_BAO_HANH", NhanXacThuc = "DOI_TAC_CHUOI_XAC_NHAN", DiaDiem = "268 Nguyễn Trãi, Hà Nội", MoTa = "Bán Quạt đứng MQ-F5 #1 tại Đại lý Hoàng Long và kích hoạt bảo hành 24 tháng.", ThoiGian = now.AddDays(-5) }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 9. LỊCH SỬ QUÉT (IP HASH, DEVICE HASH, GPS LÀM TRÒN 2 CHỮ SỐ)
        // =========================================================================
        var ipHn = _privacyService.HashIp("113.190.45.12");
        var ipHcm = _privacyService.HashIp("14.161.22.88");
        var ipCt = _privacyService.HashIp("118.69.31.44");
        var uaIos = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_2 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148";
        var uaAnd = "Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 Chrome/131.0 Mobile Safari/537.36";

        _db.LichSuQuets.AddRange(
            // SL2610-01 #1: 2 lần quét (2 thiết bị khác nhau)
            new LichSuQuet { TemId = sl1.Id, KhachHangId = khach1Acc.Id, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(21.0123m), KinhDoLamTron = _privacyService.RoundGps(105.8513m), KhuVuc = "Hai Bà Trưng, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-5) },
            new LichSuQuet { TemId = sl1.Id, KhachHangId = null, IpHash = ipHcm, DeviceHash = _privacyService.ComputeDeviceHash(ipHcm, uaAnd), ViDoLamTron = _privacyService.RoundGps(10.7769m), KinhDoLamTron = _privacyService.RoundGps(106.7010m), KhuVuc = "Quận 1, TP. Hồ Chí Minh", UserAgent = uaAnd, KetQuaQuet = "NGHI_NGO", ThoiGian = now.AddDays(-3) },
            // SL2610-01 #2: 1 lần quét
            new LichSuQuet { TemId = sl2.Id, KhachHangId = khach1Acc.Id, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(21.0285m), KinhDoLamTron = _privacyService.RoundGps(105.8542m), KhuVuc = "Hoàn Kiếm, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-4) },
            // SL2610-01 #19: 1 lần quét tại Cần Thơ
            new LichSuQuet { TemId = sl19.Id, KhachHangId = null, IpHash = ipCt, DeviceHash = _privacyService.ComputeDeviceHash(ipCt, uaAnd), ViDoLamTron = _privacyService.RoundGps(10.0452m), KinhDoLamTron = _privacyService.RoundGps(105.7469m), KhuVuc = "Ninh Kiều, Cần Thơ", UserAgent = uaAnd, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-3) },
            // TS2610-02 #1: 2 lần quét
            new LichSuQuet { TemId = ts1.Id, KhachHangId = khach1Acc.Id, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(21.0165m), KinhDoLamTron = _privacyService.RoundGps(105.8491m), KhuVuc = "Hai Bà Trưng, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-4) },
            new LichSuQuet { TemId = ts1.Id, KhachHangId = null, IpHash = ipHcm, DeviceHash = _privacyService.ComputeDeviceHash(ipHcm, uaAnd), ViDoLamTron = _privacyService.RoundGps(10.7812m), KinhDoLamTron = _privacyService.RoundGps(106.6951m), KhuVuc = "Quận 3, TP. Hồ Chí Minh", UserAgent = uaAnd, KetQuaQuet = "NGHI_NGO", ThoiGian = now.AddDays(-2) },
            // MQ2610-01 #1, #2, #3, #16 & MQ2611-02 #1
            new LichSuQuet { TemId = mq1.Id, KhachHangId = khach1Acc.Id, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(21.0285m), KinhDoLamTron = _privacyService.RoundGps(105.8542m), KhuVuc = "Hoàn Kiếm, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-10) },
            new LichSuQuet { TemId = mq2.Id, KhachHangId = null, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaAnd), ViDoLamTron = _privacyService.RoundGps(21.0121m), KinhDoLamTron = _privacyService.RoundGps(105.8511m), KhuVuc = "Hai Bà Trưng, Hà Nội", UserAgent = uaAnd, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-3) },
            new LichSuQuet { TemId = mq3.Id, KhachHangId = null, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(21.0333m), KinhDoLamTron = _privacyService.RoundGps(105.8141m), KhuVuc = "Ba Đình, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-7) },
            new LichSuQuet { TemId = mq16.Id, KhachHangId = null, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaAnd), ViDoLamTron = _privacyService.RoundGps(20.9951m), KinhDoLamTron = _privacyService.RoundGps(105.8091m), KhuVuc = "Thanh Xuân, Hà Nội", UserAgent = uaAnd, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-6) },
            new LichSuQuet { TemId = q1.Id, KhachHangId = null, IpHash = ipHn, DeviceHash = _privacyService.ComputeDeviceHash(ipHn, uaIos), ViDoLamTron = _privacyService.RoundGps(20.9960m), KinhDoLamTron = _privacyService.RoundGps(105.8102m), KhuVuc = "Thanh Xuân, Hà Nội", UserAgent = uaIos, KetQuaQuet = "HOP_LE", ThoiGian = now.AddDays(-5) }
        );
        await _db.SaveChangesAsync(cancellationToken);

        // =========================================================================
        // 10. BẢO HÀNH ĐIỆN TỬ & YÊU CẦU BẢO HÀNH BH-0127
        // =========================================================================
        var bhMq1 = new BaoHanhDienTu
        {
            TemId = mq1.Id,
            KhachHangId = khach1Acc.Id,
            HoTenKhach = khach1Acc.HoTen,
            SoDienThoaiMaHoa = _privacyService.EncryptPhone(khach1Acc.SoDienThoai),
            SdtChe = _privacyService.MaskPhone(khach1Acc.SoDienThoai),
            KichHoatTaiCuaHang = true,
            DaiLyKichHoatId = tamAn.Id,
            NgayKichHoat = now.AddDays(-10),
            NgayHetHan = now.AddDays(-10).AddMonths(12)
        };

        var bhMq2 = new BaoHanhDienTu
        {
            TemId = mq2.Id,
            KhachHangId = null,
            HoTenKhach = null,
            SoDienThoaiMaHoa = null,
            SdtChe = null,
            KichHoatTaiCuaHang = true,
            DaiLyKichHoatId = tamAn.Id,
            NgayKichHoat = now.AddDays(-3),
            NgayHetHan = now.AddDays(-3).AddMonths(12)
        };

        var bhMq3 = new BaoHanhDienTu
        {
            TemId = mq3.Id,
            KhachHangId = null,
            HoTenKhach = "Nguyễn Hoàng Anh",
            SoDienThoaiMaHoa = _privacyService.EncryptPhone("0912345888"),
            SdtChe = _privacyService.MaskPhone("0912345888"),
            KichHoatTaiCuaHang = true,
            DaiLyKichHoatId = tamAn.Id,
            NgayKichHoat = now.AddDays(-7),
            NgayHetHan = now.AddDays(-7).AddMonths(12)
        };

        var bhMq16 = new BaoHanhDienTu
        {
            TemId = mq16.Id,
            KhachHangId = null,
            HoTenKhach = "Lê Thị Mai",
            SoDienThoaiMaHoa = _privacyService.EncryptPhone("0978111556"),
            SdtChe = _privacyService.MaskPhone("0978111556"),
            KichHoatTaiCuaHang = false,
            DaiLyKichHoatId = hoangLong.Id,
            NgayKichHoat = now.AddDays(-6),
            NgayHetHan = now.AddDays(-6).AddMonths(12)
        };

        var bhQ1 = new BaoHanhDienTu
        {
            TemId = q1.Id,
            KhachHangId = null,
            HoTenKhach = "Phạm Văn Dũng",
            SoDienThoaiMaHoa = _privacyService.EncryptPhone("0934567221"),
            SdtChe = _privacyService.MaskPhone("0934567221"),
            KichHoatTaiCuaHang = true,
            DaiLyKichHoatId = hoangLong.Id,
            NgayKichHoat = now.AddDays(-5),
            NgayHetHan = now.AddDays(-5).AddMonths(24)
        };

        _db.BaoHanhDienTus.AddRange(bhMq1, bhMq2, bhMq3, bhMq16, bhQ1);
        await _db.SaveChangesAsync(cancellationToken);

        _db.YeuCauBaoHanhs.Add(new YeuCauBaoHanh
        {
            MaYeuCau = "BH-0127",
            BaoHanhId = bhMq1.Id,
            TaiKhoanId = khach1Acc.Id,
            MoTaLoi = "Cảm biến giữ ấm trên Nồi cơm MQ-18 báo lỗi E03 sau khi nấu.",
            DiemBaoHanh = "Trung tâm Bảo hành Minh Quang — 118 Phố Huế, Hà Nội",
            TrangThai = "DANG_XU_LY",
            GhiChuXuLy = "Kỹ thuật viên đã tiếp nhận nồi cơm và đang thay cảm biến nhiệt chính hãng.",
            NgayTao = now.AddDays(-3),
            NgayCapNhat = now.AddDays(-1)
        });

        // =========================================================================
        // 11. 4 QUÀ TẶNG / E-VOUCHER, VÍ ĐIỂM (khach1 = 145đ, khach2 = 0đ), VTVDEMO0001
        // =========================================================================
        var qua10k = new QuaTangVoucher { TenQua = "Thẻ cào điện thoại 10.000đ", LoaiQua = "THE_CAO", DiemCanDoi = 10, TonKho = 200, GiaTriHienThi = "10.000đ", HanSuDungNgay = 60, MoTa = "Đổi nhanh thẻ nạp điện thoại mệnh giá 10.000đ.", DangHoatDong = true, NgayTao = now.AddDays(-30) };
        var qua50k = new QuaTangVoucher { TenQua = "Voucher mua sắm chính hãng 50.000đ", LoaiQua = "VOUCHER", DiemCanDoi = 50, TonKho = 99, GiaTriHienThi = "50.000đ", HanSuDungNgay = 45, MoTa = "Giảm trực tiếp 50.000đ tại các Đại lý Chính Hãng VeriTag.", DangHoatDong = true, NgayTao = now.AddDays(-30) };
        var qua80 = new QuaTangVoucher { TenQua = "Quà chăm sóc khách hàng VeriTag", LoaiQua = "SAN_PHAM", DiemCanDoi = 80, TonKho = 50, GiaTriHienThi = "Bộ quà chăm sóc", HanSuDungNgay = 60, MoTa = "Bộ bình giữ nhiệt và túi vải thân thiện môi trường.", DangHoatDong = true, NgayTao = now.AddDays(-30) };
        var qua100k = new QuaTangVoucher { TenQua = "E-Voucher giảm giá 100.000đ", LoaiQua = "VOUCHER", DiemCanDoi = 100, TonKho = 60, GiaTriHienThi = "100.000đ", HanSuDungNgay = 60, MoTa = "Mã QR E-Voucher dùng 1 lần giảm 100.000đ cho đơn từ 500.000đ.", DangHoatDong = true, NgayTao = now.AddDays(-30) };

        _db.QuaTangVouchers.AddRange(qua10k, qua50k, qua80, qua100k);
        await _db.SaveChangesAsync(cancellationToken);

        _db.ViDiemKhachHangs.AddRange(
            new ViDiemKhachHang { TaiKhoanId = khach1Acc.Id, DiemHienCo = 145, TongDiemDaNhan = 195, NgayCapNhat = now.AddDays(-2) },
            new ViDiemKhachHang { TaiKhoanId = khach2Acc.Id, DiemHienCo = 0, TongDiemDaNhan = 0, NgayCapNhat = now.AddDays(-10) }
        );

        _db.LichSuTichDiems.AddRange(
            new LichSuTichDiem { TaiKhoanId = khach1Acc.Id, TemId = mq1.Id, LoaiGiaoDich = "CONG_QUET_TEM", SoDiem = 30, MoTa = $"Cộng điểm xác thực tem {mq1.MaTem} (Nồi cơm MQ-18).", ThoiGian = now.AddDays(-10) },
            new LichSuTichDiem { TaiKhoanId = khach1Acc.Id, TemId = sl2.Id, LoaiGiaoDich = "CONG_QUET_TEM", SoDiem = 15, MoTa = $"Cộng điểm xác thực tem {sl2.MaTem} (Mật ong Bắc Hà).", ThoiGian = now.AddDays(-4) },
            new LichSuTichDiem { TaiKhoanId = khach1Acc.Id, TemId = ts1.Id, LoaiGiaoDich = "CONG_QUET_TEM", SoDiem = 15, MoTa = $"Cộng điểm xác thực tem {ts1.MaTem} (Trà shan tuyết).", ThoiGian = now.AddDays(-4) },
            new LichSuTichDiem { TaiKhoanId = khach1Acc.Id, TemId = null, LoaiGiaoDich = "DIEU_CHINH", SoDiem = 135, MoTa = "Điểm thưởng thành viên tiên phong chương trình VeriTag.", ThoiGian = now.AddDays(-15) },
            new LichSuTichDiem { TaiKhoanId = khach1Acc.Id, TemId = null, LoaiGiaoDich = "DOI_QUA", SoDiem = -50, MoTa = "Đổi 50 điểm lấy E-Voucher VTVDEMO0001 (Voucher 50.000đ).", ThoiGian = now.AddDays(-2) }
        );

        _db.EvoucherKhachHangs.Add(new EvoucherKhachHang
        {
            MaVoucher = "VTVDEMO0001",
            TaiKhoanId = khach1Acc.Id,
            QuaTangId = qua50k.Id,
            TrangThai = "CHUA_DUNG",
            NgayPhatHanh = now.AddDays(-2),
            NgayHetHan = now.AddDays(43)
        });

        // =========================================================================
        // 12. ĐƠN CHUYỂN TIẾP, KHIẾU NẠI, CẢNH BÁO, LỆNH KHÓA/THU HỒI & AUDIT LOG
        // =========================================================================
        _db.DonDatMuaChuyenTieps.Add(new DonDatMuaChuyenTiep
        {
            MaDon = "DCM-2026-0001",
            SanPhamId = spNoiCom.Id,
            DaiLyId = tamAn.Id,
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
            TemId = sl1.Id,
            TaiKhoanId = khach1Acc.Id,
            LoaiPhanAnh = "NGHI_HANG_GIA",
            TieuDe = $"Cảnh báo tem {sl1.MaTem} (Mật ong Bắc Hà #1) xuất hiện lượt quét lạ tại TP.HCM",
            NoiDung = "Tôi mua chai mật ong tại Đại lý Tâm An Hà Nội nhưng thấy có thêm lượt quét khác tỉnh.",
            SdtLienHeChe = _privacyService.MaskPhone(khach1Acc.SoDienThoai),
            TrangThai = "DANG_XAC_MINH",
            NguoiXuLyId = adminAcc.Id,
            NgayTao = now.AddDays(-1),
            NgayCapNhat = now.AddDays(-1)
        });

        _db.CanhBaoGianLans.AddRange(
            new CanhBaoGianLan { TemId = sl1.Id, LoId = lo1.Id, LoaiCanhBao = "NHAN_BAN_TEM", MucDo = "CAO", MoTa = $"Tem {sl1.MaTem} (SL2610-01 #1) đã bán tại Hà Nội nhưng xuất hiện lượt quét thứ 2 tại TP.HCM.", TrangThai = "MOI", ThoiGianPhatHien = now.AddDays(-3) },
            new CanhBaoGianLan { TemId = sl19.Id, LoId = lo1.Id, PhieuGiaoNhanId = pgnSaiLech.Id, LoaiCanhBao = "SAI_LECH_GIAO_NHAN", MucDo = "TRUNG_BINH", MoTa = $"Phiếu giao nhận PGN-SL-0005 tới Đại lý Cần Thơ báo sai lệch số lượng (chứa tem {sl19.MaTem}).", TrangThai = "DANG_KIEM_TRA", ThoiGianPhatHien = now.AddDays(-8) },
            new CanhBaoGianLan { TemId = ts1.Id, LoId = lo2.Id, LoaiCanhBao = "NHAN_BAN_TEM", MucDo = "TRUNG_BINH", MoTa = $"Tem {ts1.MaTem} (TS2610-02 #1) đã quét 2 lần trên 2 thiết bị khác nhau.", TrangThai = "MOI", ThoiGianPhatHien = now.AddDays(-2) }
        );

        _db.LenhKhoaMoMas.AddRange(
            new LenhKhoaMoMa { TemId = sl29.Id, LoId = lo1.Id, HanhDong = "KHOA_TEM", LyDo = $"Khóa tem {sl29.MaTem} (SL2610-01 #29) do phát hiện dấu hiệu giả mạo bao bì.", AdminId = adminAcc.Id, ThoiGian = now.AddDays(-5) },
            new LenhKhoaMoMa { TemId = sl30.Id, LoId = lo1.Id, HanhDong = "THU_HOI_LO", LyDo = $"Đánh dấu thu hồi mẫu tem {sl30.MaTem} (SL2610-01 #30) phục vụ kiểm thử cảnh báo đỏ.", AdminId = adminAcc.Id, ThoiGian = now.AddDays(-4) }
        );

        var localIpHash = _privacyService.HashIp("127.0.0.1");
        _db.AuditLogs.AddRange(
            new AuditLog { TaiKhoanId = adminAcc.Id, VaiTro = "ADMIN", HanhDong = "SEED_DEMO_DATA", DoiTuong = "SYSTEM", DoiTuongId = "VeriTagDb", IpHash = localIpHash, ChiTiet = "Khởi tạo bộ CSDL chuẩn 100 tem · 4 sản phẩm · 4 lô · 20 tem câu chuyện.", ThoiGian = now.AddDays(-1) },
            new AuditLog { TaiKhoanId = adminAcc.Id, VaiTro = "ADMIN", HanhDong = "VIEW_ADMIN_LOOKUP", DoiTuong = "TEM_XAC_THUC", DoiTuongId = sl4.MaTem, IpHash = localIpHash, ChiTiet = $"Quản trị viên tra cứu & xác minh nội bộ SL2610-01 #4 ({sl4.MaTem}, không cộng lượt quét khách).", ThoiGian = now.AddDays(-3) },
            new AuditLog { TaiKhoanId = adminAcc.Id, VaiTro = "ADMIN", HanhDong = "VIEW_ADMIN_LOOKUP", DoiTuong = "TEM_XAC_THUC", DoiTuongId = mq4.MaTem, IpHash = localIpHash, ChiTiet = $"Quản trị viên tra cứu & xác minh nội bộ MQ2610-01 #4 ({mq4.MaTem}, không cộng lượt quét khách).", ThoiGian = now.AddDays(-2) },
            new AuditLog { TaiKhoanId = adminAcc.Id, VaiTro = "ADMIN", HanhDong = "KHOA_TEM", DoiTuong = "TEM_XAC_THUC", DoiTuongId = sl29.MaTem, IpHash = localIpHash, ChiTiet = $"Khóa tem SL2610-01 #29 ({sl29.MaTem}).", ThoiGian = now.AddDays(-5) }
        );

        await _db.SaveChangesAsync(cancellationToken);
        await EnsureSampleInvoicesAsync(cancellationToken);
        await EnsurePartnerQuotasAsync(cancellationToken);
        _logger.LogInformation("DemoDataSeeder: đã khởi tạo thành công bộ CSDL chuẩn 100 tem (4 sản phẩm, 4 lô, 20 tem câu chuyện).");

        await WriteDemoGuideFromDbAsync(cancellationToken);
    }

    private async Task EnsureSampleInvoicesAsync(CancellationToken cancellationToken)
    {
        if (await _db.HoaDonDichVus.AnyAsync(cancellationToken))
        {
            return;
        }

        var sonLam = await _db.DoiTacs.Include(d => d.TaiKhoan)
            .FirstOrDefaultAsync(d => d.TaiKhoan != null && d.TaiKhoan.Email == "sonlam@veritag.local", cancellationToken);
        var minhQuang = await _db.DoiTacs.Include(d => d.TaiKhoan)
            .FirstOrDefaultAsync(d => d.TaiKhoan != null && d.TaiKhoan.Email == "minhquang@veritag.local", cancellationToken);

        var now = DateTime.UtcNow;
        var list = new List<HoaDonDichVu>();

        if (sonLam is not null)
        {
            list.Add(new HoaDonDichVu
            {
                MaHoaDon = "HD-VT-2026-0001",
                KyHieuHoaDon = "1C26TVT",
                SoHoaDon = "0000001",
                TaiKhoanId = sonLam.TaiKhoanId,
                DoiTacId = sonLam.Id,
                GoiDichVu = "GROWTH_QR",
                TenGoiHienThi = "Gói GROWTH QR — 300.000 mã QR chống giả + Bảo hành 3 bước & E-Voucher",
                SoLuongMa = 300_000,
                KemInTem = false,
                DonGiaMa = 40m,
                TamTinh = 12_000_000m,
                ThueSuatVat = 10,
                TienThueVat = 1_200_000m,
                TongThanhToan = 13_200_000m,
                TenDonViMua = sonLam.TenDonVi,
                MaSoThueMua = sonLam.MaSoThue,
                DiaChiMua = sonLam.DiaChi,
                EmailNhanHoaDon = sonLam.TaiKhoan!.Email,
                SdtLienHe = sonLam.SoDienThoaiLienHe,
                PhuongThucThanhToan = "CHUYEN_KHOAN",
                TrangThaiThanhToan = "DA_THANH_TOAN",
                DaXuatHoaDon = true,
                NgayThanhToan = now.AddDays(-20),
                NgayXuatHoaDon = now.AddDays(-20),
                GhiChu = "Thanh toán chuyển khoản kích hoạt gói GROWTH QR năm 2026.",
                NgayTao = now.AddDays(-20)
            });
        }

        if (minhQuang is not null)
        {
            list.Add(new HoaDonDichVu
            {
                MaHoaDon = "HD-VT-2026-0002",
                KyHieuHoaDon = "1C26TVT",
                SoHoaDon = "0000002",
                TaiKhoanId = minhQuang.TaiKhoanId,
                DoiTacId = minhQuang.Id,
                GoiDichVu = "DISTRIBUTION_QR",
                TenGoiHienThi = "Gói DISTRIBUTION QR — 1.000.000 mã QR + Quản trị phân phối đa cấp",
                SoLuongMa = 1_000_000,
                KemInTem = false,
                DonGiaMa = 30m,
                TamTinh = 30_000_000m,
                ThueSuatVat = 10,
                TienThueVat = 3_000_000m,
                TongThanhToan = 33_000_000m,
                TenDonViMua = minhQuang.TenDonVi,
                MaSoThueMua = minhQuang.MaSoThue,
                DiaChiMua = minhQuang.DiaChi,
                EmailNhanHoaDon = minhQuang.TaiKhoan!.Email,
                SdtLienHe = minhQuang.SoDienThoaiLienHe,
                PhuongThucThanhToan = "CHUYEN_KHOAN",
                TrangThaiThanhToan = "DA_THANH_TOAN",
                DaXuatHoaDon = true,
                NgayThanhToan = now.AddDays(-14),
                NgayXuatHoaDon = now.AddDays(-14),
                GhiChu = "Hợp đồng gói DISTRIBUTION QR kèm bảo hành điện tử gia dụng.",
                NgayTao = now.AddDays(-14)
            });
        }

        if (list.Count > 0)
        {
            _db.HoaDonDichVus.AddRange(list);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task EnsurePartnerQuotasAsync(CancellationToken cancellationToken)
    {
        var partners = await _db.DoiTacs
            .Where(d => d.HanMucMaQr == 0 && d.SoMaDaDung == 0)
            .ToListAsync(cancellationToken);

        if (partners.Count == 0)
        {
            return;
        }

        var paidByPartner = await _db.HoaDonDichVus
            .AsNoTracking()
            .Where(h => h.DoiTacId != null && h.TrangThaiThanhToan == "DA_THANH_TOAN")
            .GroupBy(h => h.DoiTacId!.Value)
            .Select(g => new { DoiTacId = g.Key, TotalPurchased = g.Sum(x => x.SoLuongMa) })
            .ToDictionaryAsync(x => x.DoiTacId, x => x.TotalPurchased, cancellationToken);

        var issuedByPartner = await _db.TemXacThucs
            .AsNoTracking()
            .GroupBy(t => t.LoSanPham.DoanhNghiepId)
            .Select(g => new { DoiTacId = g.Key, TotalIssued = g.Count() })
            .ToDictionaryAsync(x => x.DoiTacId, x => x.TotalIssued, cancellationToken);

        var changed = false;
        foreach (var partner in partners)
        {
            var purchased = paidByPartner.GetValueOrDefault(partner.Id, 0);
            var issued = issuedByPartner.GetValueOrDefault(partner.Id, 0);
            if (purchased > 0 || issued > 0)
            {
                partner.HanMucMaQr = Math.Max(purchased, issued);
                partner.SoMaDaDung = issued;
                changed = true;
            }
        }

        if (changed)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task WriteDemoGuideFromDbAsync(CancellationToken cancellationToken)
    {
        var tags = await _db.TemXacThucs
            .AsNoTracking()
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.SanPham)
            .Include(t => t.LoSanPham)
                .ThenInclude(l => l.DoanhNghiep)
            .OrderBy(t => t.LoId)
            .ThenBy(t => t.SoSeriTrongLo)
            .ToListAsync(cancellationToken);

        var repoRoot = FindRepoRoot(_environment.ContentRootPath);
        var dbDir = Path.Combine(repoRoot, "database");
        Directory.CreateDirectory(dbDir);
        var targetPath = Path.Combine(dbDir, "demo-accounts-and-pins.md");

        var sb = new StringBuilder();
        sb.AppendLine("# Bảng tra cứu tài khoản & 100 mã tem Demo VeriTag (Môi trường Development)");
        sb.AppendLine();
        sb.AppendLine($"> **Mật khẩu dùng chung cho tất cả tài khoản demo:** `{DevPassword}`");
        sb.AppendLine("> **Lưu ý bảo mật:** Mã PIN lớp cào KHÔNG lưu bản rõ trong SQL Server (chỉ lưu `pin_salt` + `pin_hash` PBKDF2-SHA256 kèm pepper). File này chỉ phục vụ kiểm thử nội bộ ở môi trường Development.");
        sb.AppendLine();
        sb.AppendLine("## 1. Danh sách tài khoản đăng nhập (11 tài khoản · 8 đối tác)");
        sb.AppendLine();
        sb.AppendLine("| Email | Vai trò | Loại đối tác / Ghi chú | Trạng thái |");
        sb.AppendLine("|---|---|---|---|");
        sb.AppendLine("| `admin@veritag.local` | `ADMIN` | Quản trị viên trung tâm (`/admin.html`) | Hoạt động |");
        sb.AppendLine("| `sonlam@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty CP Nông sản Sơn Lâm (`GROWTH_QR`, Lào Cai / Hà Nội) | Đã duyệt |");
        sb.AppendLine("| `minhquang@veritag.local` | `DOI_TAC` | `DOANH_NGHIEP_SX` — Công ty TNHH Điện gia dụng Minh Quang (`DISTRIBUTION_QR`, Hà Nội) | Đã duyệt |");
        sb.AppendLine("| `phuongnam@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Nhà phân phối Phương Nam (TP.HCM) | Đã duyệt |");
        sb.AppendLine("| `saoviet@veritag.local` | `DOI_TAC` | `NHA_PHAN_PHOI` — Nhà phân phối Sao Việt (Hà Nội) | Đã duyệt |");
        sb.AppendLine("| `taman@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Tâm An (Hà Nội · Bán chính hãng) | Đã duyệt |");
        sb.AppendLine("| `cantho@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Miền Tây (Cần Thơ · Bán chính hãng) | Đã duyệt |");
        sb.AppendLine("| `hoanglong@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Đại lý Hoàng Long (Hà Nội · Bán chính hãng) | Đã duyệt |");
        sb.AppendLine("| `doitacmoi@veritag.local` | `DOI_TAC` | `DAI_LY_BAN_LE` — Cửa hàng Chính Hãng An Bình (Đà Nẵng) | **Chờ duyệt** |");
        sb.AppendLine("| `khach1@veritag.local` | `KHACH_HANG` | Trần Minh Quân — **145 điểm**, E-Voucher `VTVDEMO0001` (`CHUA_DUNG`), phiếu BH `BH-0127` (`DANG_XU_LY`) | Hoạt động |");
        sb.AppendLine("| `khach2@veritag.local` | `KHACH_HANG` | Lê Thu Hà — **0 điểm** (test tích điểm mới) | Hoạt động |");
        sb.AppendLine();

        var stories = tags.Where(t => !string.IsNullOrWhiteSpace(t.GhiChuDemo)).ToList();
        sb.AppendLine($"## 2. Danh sách {stories.Count} tem có câu chuyện riêng");
        sb.AppendLine();
        sb.AppendLine("| STT | Mã tem | Sản phẩm | Lô | Số | Mã bí mật (Dev) | Trạng thái | Điểm nổi bật / Kịch bản |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");
        var idx = 1;
        foreach (var t in stories)
        {
            var pin = FormatPinGrouped(ComputeDeterministicDemoPin(t.LoSanPham.SoLo, t.SoSeriTrongLo));
            sb.AppendLine($"| {idx++} | `{t.MaTem}` | {t.LoSanPham.SanPham.TenSanPham} | `{t.LoSanPham.SoLo}` | #{t.SoSeriTrongLo} | `{pin}` | `{t.TrangThai}` | {t.GhiChuDemo} |");
        }
        sb.AppendLine();

        sb.AppendLine($"## 3. Toàn bộ {tags.Count} mã tem & PIN theo 4 lô hàng");
        sb.AppendLine();
        foreach (var grp in tags.GroupBy(t => t.LoSanPham.SoLo))
        {
            var first = grp.First().LoSanPham;
            sb.AppendLine($"### Lô `{first.SoLo}` — {first.SanPham.TenSanPham} ({grp.Count()} tem · NSX {first.NgaySanXuat:dd/MM/yyyy} · HSD {first.HanSuDung:dd/MM/yyyy})");
            sb.AppendLine();
            sb.AppendLine("| Số | Mã tem | Mã bí mật | Trạng thái | Lượt quét | Ghi chú câu chuyện |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var t in grp)
            {
                var pin = FormatPinGrouped(ComputeDeterministicDemoPin(first.SoLo, t.SoSeriTrongLo));
                var note = string.IsNullOrWhiteSpace(t.GhiChuDemo) ? "Hàng chuẩn sẵn sàng quét lần đầu" : $"**★ {t.GhiChuDemo}**";
                sb.AppendLine($"| #{t.SoSeriTrongLo} | `{t.MaTem}` | `{pin}` | `{t.TrangThai}` | {t.SoLuotQuet} | {note} |");
            }
            sb.AppendLine();
        }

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
