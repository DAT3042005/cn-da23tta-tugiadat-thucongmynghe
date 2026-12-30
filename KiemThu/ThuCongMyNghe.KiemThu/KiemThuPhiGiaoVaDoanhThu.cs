using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>Đổi phí giao, nhân viên đã nghỉ và doanh thu theo ngày thu tiền.</summary>
[Collection("app")]
public sealed class KiemThuPhiGiaoVaDoanhThu(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }

    private async Task<(HttpClient Customer, int OrderId)> NewOrderAsync()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Tranh thêu mini chim bói cá")); // 120.000₫, phí giao 30.000₫
        return (customer, await customer.CheckoutAsync());
    }

    private static async Task<string> SetStatusAsync(HttpClient staff, int id, string status) =>
        await staff.FollowAsync(await staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{id}", "/NhanVien/CapNhatTrangThai", new { id, status }));

    private static async Task<string> SetShippingAsync(HttpClient staff, int id, object fields) =>
        await staff.FollowAsync(await staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{id}", "/NhanVien/CapNhatVanChuyen", fields));

    private Task<CustomerOrder> OrderAsync(int id) =>
        app.WithDbAsync(db => db.Orders.AsNoTracking().Include(o => o.Shipment).Include(o => o.Payment).SingleAsync(o => o.Id == id));

    private async Task<(string Id, string Email)> NewEmployeeAsync(HttpClient admin)
    {
        var email = $"nv{Guid.NewGuid():N}"[..14] + "@test.local";
        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/TaoNguoiDung", new { FullName = "Nhân Viên Thử", Email = email, Phone = "0911111111", Password = AppFactory.Password, Role = "Employee" });
        return (await app.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync()), email);
    }

    private static async Task<string> SetWorkStatusAsync(HttpClient admin, string userId, string workStatus) =>
        await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/SuaNhanVien", new { userId, position = "Nhân viên bán hàng", workStatus }));

    private Task<string> WorkStatusAsync(string userId) =>
        app.WithDbAsync(db => db.Staff.Where(s => s.UserId == userId).Select(s => s.WorkStatus).SingleAsync());

    private async Task<string> TryLoginAsync(string email) =>
        await (await app.NewClient().PostFormAsync("/TaiKhoan/DangNhap", "/TaiKhoan/DangNhap", new { Email = email, Password = AppFactory.Password })).Content.ReadAsStringAsync();

    [Fact]
    public async Task Changing_fee_needs_a_reason_and_customer_sees_it()
    {
        var (customer, id) = await NewOrderAsync();
        var staff = await AdminAsync();

        Assert.Contains("Vui lòng ghi lý do", await SetShippingAsync(staff, id, new { id, fee = 45000, feeReason = "  " }));
        Assert.Contains("tối đa 90 ký tự", await SetShippingAsync(staff, id, new { id, fee = 45000, feeReason = new string('a', 91) }));
        Assert.Equal(150_000m, (await OrderAsync(id)).Total);

        await SetShippingAsync(staff, id, new { id, fee = 45000, feeReason = "Hàng dễ vỡ, cần đóng thùng gỗ" });
        var order = await OrderAsync(id);
        Assert.Equal(45_000m, order.Shipment!.Fee);
        Assert.Equal(165_000m, order.Total);
        Assert.Equal(165_000m, order.Payment!.Amount);
        var page = await customer.GetStringAsync($"/GioHang/ChiTietDonHang/{id}");
        Assert.Contains("Cửa hàng đã đổi phí giao", page);
        Assert.Contains("Hàng dễ vỡ, cần đóng thùng gỗ", page);
        Assert.Contains("Hủy đơn hàng", page); // khách không đồng ý thì vẫn hủy được
    }

    [Fact]
    public async Task Fee_is_fixed_after_order_is_confirmed_but_tracking_code_can_change()
    {
        var (_, id) = await NewOrderAsync();
        var staff = await AdminAsync();
        await SetStatusAsync(staff, id, "Đang giao");

        Assert.Contains("Chỉ đổi được phí giao khi đơn còn chờ xác nhận", await SetShippingAsync(staff, id, new { id, trackingCode = "VN-1", fee = 99000, feeReason = "Đường xa" }));
        var order = await OrderAsync(id);
        Assert.Equal(30_000m, order.Shipment!.Fee);
        Assert.Null(order.Shipment.TrackingCode);

        // Form ở bước này không gửi phí, chỉ gửi mã vận đơn.
        var html = await staff.GetStringAsync($"/NhanVien/ChiTietDonHang/{id}");
        Assert.DoesNotContain("name=\"fee\"", html);
        Assert.Contains("Đã cập nhật thông tin giao hàng", await SetShippingAsync(staff, id, new { id, trackingCode = "VN-1" }));
        order = await OrderAsync(id);
        Assert.Equal("VN-1", order.Shipment!.TrackingCode);
        Assert.Equal(30_000m, order.Shipment.Fee);
        Assert.Null(order.Note);
        Assert.Equal(150_000m, order.Total);
    }

    [Fact]
    public async Task Resigned_employee_is_locked_until_back_to_work()
    {
        var admin = await AdminAsync();
        var (userId, email) = await NewEmployeeAsync(admin);

        Assert.Contains("khóa tài khoản " + email, await SetWorkStatusAsync(admin, userId, "Đã nghỉ"));
        Assert.Contains("đang bị khóa", await TryLoginAsync(email));
        // Mở khóa bằng tay không được khi vẫn ghi là đã nghỉ.
        Assert.Contains("Nhân viên này đã nghỉ", await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId })));
        Assert.Contains("đang bị khóa", await TryLoginAsync(email));

        Assert.Contains("mở khóa tài khoản " + email, await SetWorkStatusAsync(admin, userId, "Đang làm việc"));
        await app.NewClient().LoginAsync(email, AppFactory.Password);
    }

    [Fact]
    public async Task Handling_an_order_does_not_change_work_status()
    {
        var admin = await AdminAsync();
        var (userId, email) = await NewEmployeeAsync(admin);
        await SetWorkStatusAsync(admin, userId, "Tạm nghỉ");
        var employee = app.NewClient();
        await employee.LoginAsync(email, AppFactory.Password);
        var (_, id) = await NewOrderAsync();
        Assert.Contains("Đã chuyển đơn sang", await SetStatusAsync(employee, id, "Đang chuẩn bị"));
        Assert.Equal("Tạm nghỉ", await WorkStatusAsync(userId));
    }

    [Fact]
    public async Task Role_changes_keep_work_status_in_step()
    {
        var admin = await AdminAsync();
        var (userId, _) = await NewEmployeeAsync(admin);
        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/DatVaiTro", new { userId, role = "Customer" });
        Assert.Equal("Đã nghỉ", await WorkStatusAsync(userId));
        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/DatVaiTro", new { userId, role = "Employee" });
        Assert.Equal("Đang làm việc", await WorkStatusAsync(userId));

        var adminId = await app.WithDbAsync(db => db.Users.Where(u => u.Email == AppFactory.AdminEmail).Select(u => u.Id).SingleAsync());
        Assert.Contains("Không thể tự chuyển mình sang đã nghỉ", await SetWorkStatusAsync(admin, adminId, "Đã nghỉ"));
    }

    [Fact]
    public async Task Upgrade_locks_employees_who_already_resigned()
    {
        var admin = await AdminAsync();
        var (userId, email) = await NewEmployeeAsync(admin);
        // Dữ liệu của phiên bản trước: ghi đã nghỉ nhưng tài khoản còn mở.
        await app.WithDbAsync(db => db.Staff.Where(s => s.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(x => x.WorkStatus, "Đã nghỉ")));
        await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());
        Assert.Contains("đang bị khóa", await TryLoginAsync(email));
    }

    [Fact]
    public async Task Revenue_belongs_to_the_period_the_money_was_received()
    {
        var (_, id) = await NewOrderAsync();
        var admin = await AdminAsync();
        await SetStatusAsync(admin, id, "Đã giao");
        // Đặt 31/12/2030, thu tiền 01/01/2031 lúc 0 giờ 30 (giờ máy chủ), tức vẫn là ngày 31/12 theo UTC ở Việt Nam.
        var ordered = new DateTime(2030, 12, 31, 9, 0, 0, DateTimeKind.Local).ToUniversalTime();
        var paid = new DateTime(2031, 1, 1, 0, 30, 0, DateTimeKind.Local).ToUniversalTime();
        await app.WithDbAsync(db => db.Orders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.CreatedAt, ordered)));
        await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.PaidAt, paid)));

        var december = Stats(await admin.GetStringAsync("/QuanTri/BaoCao?year=2030&month=12"));
        Assert.Equal("1", december["Đơn đặt trong kỳ"]);
        Assert.Equal("0", december["Đơn thu tiền trong kỳ"]);
        Assert.Equal("0₫", december["Doanh thu đã thanh toán"]);

        var january = Stats(await admin.GetStringAsync("/QuanTri/BaoCao?year=2031&month=1"));
        Assert.Equal("0", january["Đơn đặt trong kỳ"]);
        Assert.Equal("1", january["Đơn thu tiền trong kỳ"]);
        Assert.Equal("150.000₫", january["Doanh thu đã thanh toán"]);
        Assert.Equal("120.000₫", january["Trong đó tiền hàng"]);
        Assert.Equal("30.000₫", january["Trong đó phí giao"]);
    }

    // Các ô số liệu của trang báo cáo; đổi dấu phẩy vì dấu ngăn cách hàng nghìn tùy máy.
    private static Dictionary<string, string> Stats(string html) =>
        System.Text.RegularExpressions.Regex.Matches(html, @"<span>([^<]+)</span>\s*<b>([^<]+)</b>")
            .ToDictionary(m => m.Groups[1].Value.Trim(), m => m.Groups[2].Value.Trim().Replace(",", "."));
}
