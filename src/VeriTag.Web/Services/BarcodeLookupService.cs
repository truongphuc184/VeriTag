using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VeriTag.Web.Data;
using VeriTag.Web.DTOs;

namespace VeriTag.Web.Services;

public sealed class BarcodeLookupService
{
    public const string BarcodeWarning =
        "Mã vạch 1D (EAN-13/EAN-8) chỉ dùng để tham khảo thông tin sản phẩm, KHÔNG chứng minh hàng thật hay hàng giả vì mã vạch có thể bị sao chép hàng loạt. Hãy quét tem QR VeriTag và nhập mã PIN lớp cào để xác thực chính hãng.";

    private readonly VeriTagDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BarcodeLookupService> _logger;

    public BarcodeLookupService(
        VeriTagDbContext db,
        IHttpClientFactory httpClientFactory,
        ILogger<BarcodeLookupService> logger)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<BarcodeLookupResponse> LookupAsync(string ean, CancellationToken cancellationToken = default)
    {
        var normalized = new string((ean ?? string.Empty).Where(char.IsDigit).ToArray());
        if (normalized.Length is not (8 or 13))
        {
            return new BarcodeLookupResponse(
                Ean: normalized,
                TimThay: false,
                Nguon: "INVALID_FORMAT",
                ChiThamKhao: true,
                CanhBao: "Mã vạch hợp lệ phải gồm 8 số (EAN-8) hoặc 13 số (EAN-13). " + BarcodeWarning,
                TenSanPham: null, ThuongHieu: null, XuatXu: null, DonViTinh: null,
                GiaThamKhao: null, AnhUrl: null, MoTa: null);
        }

        // 1. Ưu tiên tìm trong bảng SAN_PHAM nội bộ
        var internalProduct = await _db.SanPhams
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaVachEan13 == normalized && x.DangHoatDong, cancellationToken);

        if (internalProduct is not null)
        {
            return new BarcodeLookupResponse(
                Ean: normalized,
                TimThay: true,
                Nguon: "VERITAG_INTERNAL",
                ChiThamKhao: true,
                CanhBao: BarcodeWarning,
                TenSanPham: internalProduct.TenSanPham,
                ThuongHieu: internalProduct.ThuongHieu,
                XuatXu: internalProduct.XuatXu,
                DonViTinh: internalProduct.DonViTinh,
                GiaThamKhao: internalProduct.GiaThamKhao,
                AnhUrl: internalProduct.AnhUrl,
                MoTa: internalProduct.MoTa);
        }

        // 2. Fallback gọi Open Food Facts (timeout 4s, catch mọi lỗi mạng, tuyệt đối không trả 500)
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(4));

            var client = _httpClientFactory.CreateClient("OpenFoodFacts");
            using var response = await client.GetAsync($"api/v2/product/{normalized}.json", cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return NotFoundResponse(normalized, "OPEN_FOOD_FACTS");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cts.Token);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cts.Token);
            var root = doc.RootElement;

            if (!root.TryGetProperty("status", out var statusEl) || statusEl.GetInt32() != 1 ||
                !root.TryGetProperty("product", out var prodEl))
            {
                return NotFoundResponse(normalized, "OPEN_FOOD_FACTS");
            }

            string? GetStr(string name) =>
                prodEl.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String
                    ? el.GetString()
                    : null;

            var name = GetStr("product_name_vi") ?? GetStr("product_name") ?? GetStr("generic_name");
            var brands = GetStr("brands");
            var origin = GetStr("origins") ?? GetStr("countries");
            var quantity = GetStr("quantity");
            var image = GetStr("image_front_url") ?? GetStr("image_url");
            var categories = GetStr("categories");

            return new BarcodeLookupResponse(
                Ean: normalized,
                TimThay: !string.IsNullOrWhiteSpace(name),
                Nguon: "OPEN_FOOD_FACTS",
                ChiThamKhao: true,
                CanhBao: BarcodeWarning,
                TenSanPham: name,
                ThuongHieu: brands,
                XuatXu: origin,
                DonViTinh: quantity,
                GiaThamKhao: null,
                AnhUrl: image,
                MoTa: categories);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Open Food Facts lookup failed for EAN {Ean}", normalized);
            return new BarcodeLookupResponse(
                Ean: normalized,
                TimThay: false,
                Nguon: "OPEN_FOOD_FACTS_UNAVAILABLE",
                ChiThamKhao: true,
                CanhBao: "Không tìm thấy trong dữ liệu nội bộ và tạm thời không kết nối được Open Food Facts. " + BarcodeWarning,
                TenSanPham: null, ThuongHieu: null, XuatXu: null, DonViTinh: null,
                GiaThamKhao: null, AnhUrl: null, MoTa: null);
        }
    }

    private static BarcodeLookupResponse NotFoundResponse(string ean, string source) =>
        new(
            Ean: ean,
            TimThay: false,
            Nguon: source,
            ChiThamKhao: true,
            CanhBao: "Không tìm thấy thông tin mã vạch này. " + BarcodeWarning,
            TenSanPham: null, ThuongHieu: null, XuatXu: null, DonViTinh: null,
            GiaThamKhao: null, AnhUrl: null, MoTa: null);
}
