using System.Diagnostics;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>
/// Hai người thao tác cùng lúc trên cùng một sản phẩm hoặc cùng một đơn.
/// Kiểm thử giữ khóa dòng dữ liệu để cả hai yêu cầu đều đọc xong dữ liệu cũ rồi mới được ghi,
/// nên tình huống tranh chấp luôn xảy ra chứ không phụ thuộc may rủi.
/// </summary>
[Collection("app")]
public sealed class KiemThuDongThoi(AppFactory app)
{
    private const string Changed = "vừa được người khác thay đổi";

    /// <summary>Gửi lần lượt hai yêu cầu khi dòng dữ liệu đang bị khóa, rồi mở khóa. Yêu cầu gửi trước được ghi trước.</summary>
    private async Task<(HttpResponseMessage First, HttpResponseMessage Second)> RaceAsync(string table, string key, int id, Func<Task<HttpResponseMessage>> first, Func<Task<HttpResponseMessage>> second)
    {
        var (a, b) = await app.WithDbAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            // UPDLOCK: người khác vẫn đọc được dòng này nhưng phải chờ nếu muốn ghi.
#pragma warning disable EF1002 // tên bảng và cột là hằng số trong file này
            await db.Database.ExecuteSqlRawAsync($"DECLARE @x int; SELECT @x = {key} FROM {table} WITH (UPDLOCK, ROWLOCK) WHERE {key} = {{0}}", id);
#pragma warning restore EF1002
            var firstTask = first();
            await WaitForBlockedAsync(db, 1, firstTask);
            var secondTask = second();
            await WaitForBlockedAsync(db, 2, firstTask, secondTask);
            await transaction.CommitAsync();
            return (firstTask, secondTask);
        });
        return (await a, await b);
    }

    private static async Task WaitForBlockedAsync(DbContext db, int count, params Task[] requests)
    {
        var clock = Stopwatch.StartNew();
        while (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.dm_exec_requests WHERE database_id = DB_ID() AND blocking_session_id <> 0").SingleAsync() < count)
        {
            foreach (var request in requests.Where(r => r.IsCompleted))
            {
                await request; // có lỗi thì hiện đúng lỗi đó
                Assert.Fail("Yêu cầu đã xong mà không ghi vào dòng đang bị khóa");
            }
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(15), $"Không thấy đủ {count} yêu cầu chờ ghi");
            await Task.Delay(20);
        }
    }

    private Task SetStockAsync(int productId, int stock) =>
        app.WithDbAsync(db => db.Products.Where(p => p.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, stock)));

    private async Task<HttpClient> CustomerWithCartAsync(int productId, int qty = 1)
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        await client.AddToCartAsync(productId, qty);
        return client;
    }

    private async Task<HttpClient> AdminAsync()
    {
        var client = app.NewClient();
        await client.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        return client;
    }

    private static async Task<HttpResponseMessage> PlaceOrderAsync(HttpClient client) =>
        await client.PostFormAsync("/GioHang/DatHang", "/GioHang/DatHang", new
        {
            Customer__Name = "Người Nhận",
            Customer__Phone = "0912345678",
            Customer__WardId = await client.FirstWardIdAsync(),
            Customer__Address = "12 Lê Lợi",
            Customer__PaymentMethodId = 1
        });

    private static Task<HttpResponseMessage> CustomerCancelAsync(HttpClient client, int orderId) =>
        client.PostFormAsync($"/GioHang/ChiTietDonHang/{orderId}", $"/GioHang/HuyDon/{orderId}");

    private static Task<HttpResponseMessage> StaffSetStatusAsync(HttpClient staff, int orderId, string status) =>
        staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/CapNhatTrangThai", new { id = orderId, status });

    private static Task<HttpResponseMessage> StaffSetTrackingAsync(HttpClient staff, int orderId, string code) =>
        staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/CapNhatVanChuyen", new { id = orderId, trackingCode = code, fee = 30000 });

    private Task<string> OrderStatusAsync(int orderId) =>
        app.WithDbAsync(db => db.Orders.Where(o => o.Id == orderId).Select(o => o.Status).SingleAsync());

    [Fact]
    public async Task Two_customers_buying_the_last_item_only_one_succeeds()
    {
        var product = await app.ProductIdAsync("Tranh thêu mini chim bói cá");
        var original = await app.StockAsync(product);
        try
        {
            await SetStockAsync(product, 1);
            var ordersBefore = await app.WithDbAsync(db => db.OrderItems.CountAsync(i => i.ProductId == product));
            var one = await CustomerWithCartAsync(product);
            var two = await CustomerWithCartAsync(product);

            var (first, second) = await RaceAsync("SAN_PHAM", "MaSP", product, () => PlaceOrderAsync(one), () => PlaceOrderAsync(two));

            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.Contains("Chưa lưu được đơn hàng", await second.Content.ReadAsStringAsync());
            Assert.Equal(0, await app.StockAsync(product));
            Assert.Equal(ordersBefore + 1, await app.WithDbAsync(db => db.OrderItems.CountAsync(i => i.ProductId == product)));
        }
        finally { await SetStockAsync(product, original); }
    }

    [Fact]
    public async Task Many_customers_ordering_at_once_never_oversell()
    {
        var product = await app.ProductIdAsync("Tranh thêu mini chim bói cá");
        var original = await app.StockAsync(product);
        try
        {
            await SetStockAsync(product, 3);
            var clients = new List<HttpClient>();
            for (var i = 0; i < 6; i++) clients.Add(await CustomerWithCartAsync(product));

            // Không giữ khóa: sáu yêu cầu chạy song song tự nhiên, có thể có đơn phải thử lại.
            var responses = await Task.WhenAll(clients.Select(PlaceOrderAsync));

            var placed = responses.Count(r => r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains("ChiTietDonHang"));
            Assert.InRange(placed, 1, 3);
            Assert.Equal(3 - placed, await app.StockAsync(product));
        }
        finally { await SetStockAsync(product, original); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Customer_cancel_and_staff_confirm_at_once_only_first_wins(bool cancelFirst)
    {
        var product = await app.ProductIdAsync("Hộp tre đan sơn bóng");
        var stock = await app.StockAsync(product);
        var customer = await CustomerWithCartAsync(product, 2);
        var orderId = await customer.CheckoutAsync();
        var staff = await AdminAsync();
        Func<Task<HttpResponseMessage>> cancel = () => CustomerCancelAsync(customer, orderId), confirm = () => StaffSetStatusAsync(staff, orderId, "Đang chuẩn bị");

        var (first, second) = await RaceAsync("DON_HANG", "MaDH", orderId, cancelFirst ? cancel : confirm, cancelFirst ? confirm : cancel);

        var (winner, loser) = cancelFirst ? (customer, staff) : (staff, customer);
        Assert.Contains(cancelFirst ? "Đã hủy đơn hàng" : "Đã chuyển đơn sang", await winner.FollowAsync(first));
        Assert.Contains(Changed, await loser.FollowAsync(second));
        // Đơn hủy thì kho được hoàn, đơn còn xử lý thì kho vẫn bị trừ; không được lẫn lộn hai kết quả.
        Assert.Equal(cancelFirst ? "Đã hủy" : "Đang chuẩn bị", await OrderStatusAsync(orderId));
        Assert.Equal(cancelFirst ? stock : stock - 2, await app.StockAsync(product));
    }

    [Fact]
    public async Task Customer_and_staff_cancel_at_once_restores_stock_once()
    {
        var product = await app.ProductIdAsync("Hộp tre đan sơn bóng");
        var stock = await app.StockAsync(product);
        var customer = await CustomerWithCartAsync(product, 2);
        var orderId = await customer.CheckoutAsync();
        var staff = await AdminAsync();

        // Hủy đơn ghi cả SAN_PHAM và DON_HANG nên khóa dòng sản phẩm là đủ để cả hai cùng chờ.
        var (first, second) = await RaceAsync("SAN_PHAM", "MaSP", product, () => CustomerCancelAsync(customer, orderId), () => StaffSetStatusAsync(staff, orderId, "Đã hủy"));

        Assert.Contains("Đã hủy đơn hàng", await customer.FollowAsync(first));
        Assert.Contains(Changed, await staff.FollowAsync(second));
        Assert.Equal("Đã hủy", await OrderStatusAsync(orderId));
        Assert.Equal(stock, await app.StockAsync(product));
    }

    [Fact]
    public async Task Customer_cannot_cancel_when_transfer_is_confirmed_at_the_same_time()
    {
        var customer = await CustomerWithCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await customer.CheckoutAsync();
        // Đơn chuyển khoản cũ, đang chờ nhận tiền.
        await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == orderId).ExecuteUpdateAsync(s => s.SetProperty(p => p.PaymentMethodId, 2).SetProperty(p => p.Status, "Chờ chuyển khoản")));
        var staff = await AdminAsync();

        var (_, second) = await RaceAsync("DON_HANG", "MaDH", orderId, () => staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/XacNhanThanhToan", new { id = orderId, transactionCode = "FT1" }), () => CustomerCancelAsync(customer, orderId));

        Assert.Contains(Changed, await customer.FollowAsync(second));
        Assert.Equal("Chờ xác nhận", await OrderStatusAsync(orderId));
        Assert.Equal("Đã thanh toán", await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == orderId).Select(p => p.Status).SingleAsync()));
    }

    [Fact]
    public async Task Shipping_update_does_not_overwrite_order_cancelled_at_the_same_time()
    {
        var customer = await CustomerWithCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await customer.CheckoutAsync();
        var staff = await AdminAsync();
        // Lần đầu đã ghi tên nhân viên; lần sau chỉ đổi mã vận đơn, đơn hàng vẫn phải được kiểm tra phiên bản.
        await StaffSetTrackingAsync(staff, orderId, "VN-CU");

        var (first, second) = await RaceAsync("DON_HANG", "MaDH", orderId, () => CustomerCancelAsync(customer, orderId), () => StaffSetTrackingAsync(staff, orderId, "VN-MOI"));

        Assert.Contains("Đã hủy đơn hàng", await customer.FollowAsync(first));
        Assert.Contains(Changed, await staff.FollowAsync(second));
        var shipment = await app.WithDbAsync(db => db.Shipments.SingleAsync(s => s.OrderId == orderId));
        Assert.Equal("Đã hủy", shipment.Status);
        Assert.Equal("VN-CU", shipment.TrackingCode);
    }
}
