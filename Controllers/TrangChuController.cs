using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;

namespace ThuCongMyNghe.Controllers;

public sealed class TrangChuController(IWebHostEnvironment env, ApplicationDbContext db) : Controller
{
    /// <summary>Ảnh lớn đầu trang chủ, cũng dùng cho sản phẩm chưa có ảnh.</summary>
    public const string AnhTrangChu = "/images/catalog/trang-chu-gom-bat-trang.jpg";

    [Route("TrangChu/Loi")]
    public IActionResult Loi() => View();

    /// <summary>Ghi nguồn và giấy phép ảnh sản phẩm và ảnh trang chủ lấy từ Wikimedia Commons (bắt buộc với giấy phép CC BY / CC BY-SA).</summary>
    public async Task<IActionResult> NguonAnh()
    {
        // Chỉ liệt kê ảnh đang được sử dụng.
        const string folder = "/images/catalog/";
        var used = await db
            .ProductImages.Where(i => i.Path.StartsWith(folder))
            .Select(i => i.Path)
            .Distinct()
            .ToListAsync();
        used.Add(AnhTrangChu);
        var path = Path.Combine(env.WebRootPath, "images", "catalog", "credits.json");
        var credits = System.IO.File.Exists(path)
            ? JsonSerializer
                .Deserialize<Dictionary<string, ImageCredit>>(
                    System.IO.File.ReadAllText(path),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                )!
                .Values.Where(x => used.Contains(folder + x.File))
                .OrderBy(x => x.File)
                .ToList()
            : [];
        return View(credits);
    }
}

public sealed record ImageCredit(
    string File,
    string Title,
    string Author,
    string License,
    string? LicenseUrl,
    string Source
);
