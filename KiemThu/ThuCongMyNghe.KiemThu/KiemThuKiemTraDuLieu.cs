using System.Net;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>Sửa sản phẩm khi tồn kho vừa đổi, danh mục nhập sai và giỏ hàng bị giảm số lượng.</summary>
[Collection("app")]
public sealed class KiemThuKiemTraDuLieu(AppFactory app)
{
    private const string ProductForm = "form[action='/QuanTri/LuuSanPham']";

    private async Task<HttpClient> AdminAsync()
    {
        var client = app.NewClient();
        await client.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        return client;
    }

    private static string Unique(string prefix) => prefix + " " + Guid.NewGuid().ToString("N")[..6];

    private Task<int> NewProductAsync(string name, int stock) =>
        app.WithDbAsync(async db =>
        {
            var p = new Product
            {
                Name = name,
                CategoryId = await db.Categories.Select(c => c.Id).FirstAsync(),
                Price = 50000,
                Stock = stock,
                Description = "Sản phẩm kiểm thử",
            };
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return p.Id;
        });

    private Task SetStockAsync(int id, int stock) =>
        app.WithDbAsync(db => db.Products.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, stock)));

    // Sản phẩm đã có đơn không xóa được, nên ẩn đi để không lẫn vào các ca kiểm thử trang cửa hàng.
    private Task HideAsync(params int[] ids) =>
        app.WithDbAsync(db => db.Products.Where(p => ids.Contains(p.Id)).ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, "Hidden")));

    [Fact]
    public async Task Saving_an_outdated_product_form_does_not_overwrite_stock()
    {
        var id = await NewProductAsync(Unique("Khay cũ"), 10);
        var admin = await AdminAsync();
        var form = FormTrinhDuyet.Parse(await admin.GetStringAsync($"/QuanTri/SanPham/{id}"), ProductForm).Set("Price", "65000");

        // Khách mua 3 cái trong lúc quản trị đang mở form.
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(id, 3);
        await customer.CheckoutAsync();

        var response = await form.SubmitAsync(admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("vừa được thay đổi trong lúc bạn đang sửa", page);
        Assert.Equal(7, await app.StockAsync(id));

        // Form trả về giữ giá mới, hiện đúng tồn kho và lưu lại được.
        var retry = FormTrinhDuyet.Parse(page, ProductForm);
        Assert.Equal("7", retry.Get("Stock"));
        Assert.Equal("65000", retry.Get("Price"));
        Assert.Contains("Đã lưu sản phẩm", await admin.FollowAsync(await retry.SubmitAsync(admin)));
        Assert.Equal(7, await app.StockAsync(id));
        Assert.Equal(65000m, await app.WithDbAsync(db => db.Products.Where(p => p.Id == id).Select(p => p.Price).SingleAsync()));
        await HideAsync(id);
    }

    [Theory]
    [InlineData("material", "/QuanTri/ChatLieu")]
    [InlineData("purpose", "/QuanTri/MucDichSuDung")]
    public async Task Lookup_rejects_duplicate_and_too_long_names(string type, string pageUrl)
    {
        var admin = await AdminAsync();
        string first = Unique("Mục A"), second = Unique("Mục B");
        async Task<string> Post(string action, object fields) =>
            await admin.FollowAsync(await admin.PostFormAsync(pageUrl, "/QuanTri/" + action, fields));

        Assert.Contains("flash-success", await Post("ThemDanhMuc", new { type, name = first }));
        Assert.Contains("flash-success", await Post("ThemDanhMuc", new { type, name = second }));
        Assert.Contains("đã tồn tại", await Post("ThemDanhMuc", new { type, name = first }));
        Assert.Contains("Tên tối đa 100 ký tự", await Post("ThemDanhMuc", new { type, name = new string('a', 101) }));
        Assert.Contains("Mô tả tối đa 255 ký tự", await Post("ThemDanhMuc", new { type, name = Unique("Mục C"), description = new string('a', 256) }));

        var id = await app.WithDbAsync(db =>
            type == "material"
                ? db.Materials.Where(x => x.Name == second).Select(x => x.Id).SingleAsync()
                : db.Purposes.Where(x => x.Name == second).Select(x => x.Id).SingleAsync());
        Assert.Contains("đã tồn tại", await Post("SuaDanhMuc", new { type, id, name = first }));
        // Giữ nguyên tên, chỉ sửa mô tả thì vẫn lưu được.
        Assert.Contains("flash-success", await Post("SuaDanhMuc", new { type, id, name = second, description = "Mô tả mới" }));
    }

    [Fact]
    public async Task Category_cannot_be_renamed_to_an_existing_name()
    {
        var admin = await AdminAsync();
        var id = await app.WithDbAsync(db => db.Categories.Where(c => c.Name == "Đồ gỗ").Select(c => c.Id).SingleAsync());
        var page = await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NhomSanPham", "/QuanTri/SuaNhomSanPham", new { id, name = "Gốm sứ" }));
        Assert.Contains("đã tồn tại", page);
        Assert.Equal("Đồ gỗ", await app.WithDbAsync(db => db.Categories.Where(c => c.Id == id).Select(c => c.Name).SingleAsync()));
    }

    [Fact]
    public async Task Supplier_rejects_bad_email_phone_length_and_duplicate_name()
    {
        var admin = await AdminAsync();
        var countryId = await app.WithDbAsync(db => db.Countries.Where(c => c.IsoCode == "VN").Select(c => c.Id).SingleAsync());
        var name = Unique("NCC");
        async Task<string> Add(object fields) =>
            await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NhaCungCap", "/QuanTri/ThemNhaCungCap", fields));

        Assert.Contains("Email chưa đúng định dạng", await Add(new { Name = name, CountryId = countryId, Email = "khong-phai-email" }));
        Assert.Contains("Số điện thoại chưa hợp lệ", await Add(new { Name = name, CountryId = countryId, Phone = "abc" }));
        Assert.Contains("Tên nhà cung cấp tối đa 100 ký tự", await Add(new { Name = new string('a', 101), CountryId = countryId }));
        Assert.Contains("Địa chỉ tối đa 255 ký tự", await Add(new { Name = name, CountryId = countryId, Address = new string('a', 256) }));
        Assert.False(await app.WithDbAsync(db => db.Suppliers.AnyAsync(s => s.Name == name)));

        Assert.Contains("Đã thêm nhà cung cấp", await Add(new { Name = name, CountryId = countryId, Email = "ncc@test.local", Phone = "0912345678" }));
        Assert.Contains("đã tồn tại", await Add(new { Name = name, CountryId = countryId }));
    }

    [Fact]
    public async Task Cart_tells_customer_when_quantity_is_reduced_or_item_is_gone()
    {
        string lowName = Unique("Giỏ tre"), goneName = Unique("Giỏ mây");
        int low = await NewProductAsync(lowName, 5), gone = await NewProductAsync(goneName, 5);
        var client = app.NewClient();

        // Thêm quá tồn kho: báo ngay.
        var added = await client.FollowAsync(await client.PostFormAsync("/", "/GioHang/Them", new { id = low, qty = 9 }));
        Assert.Contains("chỉ còn 5 sản phẩm", added);
        await client.AddToCartAsync(gone, 1);

        // Tồn kho giảm sau khi đã thêm vào giỏ: báo một lần, lần xem sau không lặp lại.
        await SetStockAsync(low, 2);
        await SetStockAsync(gone, 0);
        var cart = await client.GetStringAsync("/GioHang");
        Assert.Contains("đã giảm từ 5 xuống 2", cart);
        Assert.Contains($"“{goneName}” đã hết hàng", cart);
        Assert.Contains($"name=\"qty[{low}]\" value=\"2\"", cart);
        Assert.DoesNotContain("đã giảm từ", await client.GetStringAsync("/GioHang"));
        await HideAsync(low, gone);
    }

    [Fact]
    public async Task Checkout_asks_again_when_stock_dropped_instead_of_ordering_less()
    {
        var id = await NewProductAsync(Unique("Đèn tre"), 4);
        var customer = app.NewClient();
        var email = await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(id, 4);
        var form = FormTrinhDuyet.Parse(await customer.GetStringAsync("/GioHang/DatHang"), "form.checkout-form")
            .Set("Customer.WardId", (await customer.FirstWardIdAsync()).ToString())
            .Set("Customer.Address", "12 Lê Lợi");
        await SetStockAsync(id, 1);

        var response = await form.SubmitAsync(customer);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("đã giảm từ 4 xuống 1", await response.Content.ReadAsStringAsync());
        Assert.False(await app.WithDbAsync(db => db.Orders.AnyAsync(o => o.Customer.User.Email == email)));
        Assert.Equal(1, await app.StockAsync(id));

        // Khách xem lại rồi xác nhận thì đặt được.
        Assert.Equal(HttpStatusCode.Redirect, (await form.SubmitAsync(customer)).StatusCode);
        Assert.Equal(0, await app.StockAsync(id));
        await HideAsync(id);
    }
}
