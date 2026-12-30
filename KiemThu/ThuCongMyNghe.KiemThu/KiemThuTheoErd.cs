using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>Cột trong cơ sở dữ liệu so với ERD, lọc theo nhà cung cấp, ghi chú đơn và biểu đồ doanh thu.</summary>
[Collection("app")]
public sealed class KiemThuTheoErd(AppFactory app)
{
    // Cột theo ERD, thêm khóa ngoại sinh từ các quan hệ. Phần khác ERD được ghi riêng ở KnownExtras.
    private static readonly Dictionary<string, string> Erd = new()
    {
        ["KHACH_HANG"] = "MaND NgaySinh GioiTinh NgayDangKy",
        ["NHAN_VIEN"] = "MaND ChucVu NgayVaoLam TrangThaiLV",
        ["DON_HANG"] = "MaDH NgayDat TongTien TrangThaiDH GhiChuDH MaND MaNV",
        ["CHI_TIET_DON_HANG"] = "MaCTDH SoLuong DonGia MaDH MaSP",
        ["GIAO_HANG"] = "MaGiao TenNguoiNhan SDTNhan DiaChiGiao PhiVanChuyen MaVanDon TrangThaiGiao NgayGui NgayNhan MaDH MaPhuong",
        ["THANH_TOAN"] = "MaTT SoTien TrangThaiTT NgayTT MaGiaoDich MaDH MaPT",
        ["PHUONG_THUC_TT"] = "MaPT TenPT MoTaPT",
        ["TINH_THANH"] = "MaTinh TenTinh LoaiDonViTinh",
        ["PHUONG_XA"] = "MaPhuong TenPhuong LoaiDonViPhuong MaTinh",
        ["QUOC_GIA"] = "MaQG TenQG MaISO",
        ["NHA_CUNG_CAP"] = "MaNCC TenNCC SDTNCC EmailNCC DiaChiNCC GhiChuNCC MaQG MaPhuong",
        ["NHOM_SAN_PHAM"] = "MaNhom TenNhom MoTaNhom",
        ["CHAT_LIEU"] = "MaChatLieu TenChatLieu MoTaChatLieu",
        ["MUC_DICH"] = "MaMucDich TenMucDich MoTaMucDich",
        ["SAN_PHAM"] = "MaSP TenSP MoTaSP GiaBan SoLuongTon KichThuoc TrongLuong XuatXu TrangThaiSP NgayTaoSP MaNhom",
        ["HINH_ANH"] = "MaHinh DuongDan LaAnhChinh ThuTu MaSP",
        ["LAM_TU"] = "MaSP MaChatLieu",
        ["PHU_HOP"] = "MaSP MaMucDich",
        ["CUNG_CAP"] = "MaSP MaNCC",
    };
    private static readonly string[] KnownExtras = ["CHI_TIET_DON_HANG.TenSP"];

    [Fact]
    public async Task Tables_have_only_the_columns_of_the_erd()
    {
        var actual = await app.WithDbAsync(db => db.Database.SqlQueryRaw<string>("SELECT t.name + '.' + c.name AS Value FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id").ToListAsync());
        var expected = Erd.SelectMany(t => t.Value.Split(' ').Select(c => $"{t.Key}.{c}")).Concat(KnownExtras).Order();
        Assert.Equal(expected, actual.Where(x => Erd.ContainsKey(x.Split('.')[0])).Order());
        // Không có bảng nghiệp vụ nào ngoài ERD; các bảng còn lại do Identity tạo.
        Assert.All(actual.Select(x => x.Split('.')[0]).Distinct().Where(t => !Erd.ContainsKey(t)), t => Assert.Matches("^(NGUOI_DUNG|VAI_TRO)", t));
    }

    [Fact]
    public async Task Shop_filters_by_supplier_and_keeps_other_filters()
    {
        var name = "Xưởng " + Guid.NewGuid().ToString("N")[..6];
        var (mine, other) = await app.WithDbAsync(async db =>
        {
            var products = await db.Products.Where(p => p.Status == "Active").OrderBy(p => p.Id).Take(2).ToListAsync();
            var supplier = new Supplier { Name = name, CountryId = await db.Countries.Select(c => c.Id).FirstAsync() };
            db.ProductSuppliers.Add(new ProductSupplier { ProductId = products[0].Id, Supplier = supplier });
            await db.SaveChangesAsync();
            return (products[0], products[1]);
        });
        var client = app.NewClient();
        var html = await client.GetStringAsync("/CuaHang?sort=name&supplier=" + Uri.EscapeDataString(name));
        Assert.Contains($"/CuaHang/SanPham/{mine.Id}\"", html);
        Assert.DoesNotContain($"/CuaHang/SanPham/{other.Id}\"", html);
        Assert.Contains("<span>1 sản phẩm</span>", html);
        Assert.Contains($"name=\"supplier\" value=\"{name}\"", html); // form sắp xếp vẫn giữ nhà cung cấp
        Assert.Contains("<span>0 sản phẩm</span>", await client.GetStringAsync("/CuaHang?minPrice=99999999&supplier=" + Uri.EscapeDataString(name)));
        Assert.Contains("<span>0 sản phẩm</span>", await client.GetStringAsync("/CuaHang?supplier=khong-co"));
    }

    [Fact]
    public void Order_note_keeps_customer_text_and_only_the_latest_fee_change()
    {
        var note = OrderNote.WithFee("Gọi trước khi giao", 30000, 45000, "Đường xa");
        note = OrderNote.WithFee(note, 45000, 60000, "Đóng thùng gỗ");
        Assert.Equal("Gọi trước khi giao", OrderNote.Customer(note));
        Assert.EndsWith("Lý do: Đóng thùng gỗ", OrderNote.Fee(note));
        Assert.DoesNotContain("Đường xa", note);
        Assert.Null(OrderNote.Customer(OrderNote.WithFee(null, 0, 30000, "a")));
        // Lời nhắn và lý do dài nhất vẫn vừa cột 255 ký tự; ghi chú cũ quá dài thì báo để không cắt mất chữ của khách.
        Assert.NotNull(OrderNote.WithFee(new string('a', OrderNote.MaxCustomerNote), 10_000_000, 9_999_999, new string('b', Controllers.NhanVienController.MaxFeeReason)));
        Assert.Null(OrderNote.WithFee(new string('a', 255), 0, 30000, "a"));
    }

    [Fact]
    public async Task Revenue_chart_groups_by_month_or_day()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Tranh thêu mini chim bói cá")); // 120.000₫ + 30.000₫ phí giao
        var id = await customer.CheckoutAsync();
        var admin = app.NewClient();
        await admin.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        await admin.PostFormAsync($"/NhanVien/ChiTietDonHang/{id}", "/NhanVien/CapNhatTrangThai", new { id, status = "Đã giao" });
        // 0 giờ 30 ngày 01/03 giờ địa phương: theo UTC ở Việt Nam vẫn là tháng 2.
        var paid = new DateTime(2041, 3, 1, 0, 30, 0, DateTimeKind.Local).ToUniversalTime();
        await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.PaidAt, paid)));

        var quarter = await admin.GetStringAsync("/QuanTri/BaoCao?year=2041&quarter=1");
        Assert.Equal(3, quarter.Split("class=\"chart-col\"").Length - 1);
        Assert.Matches(@"<td>Tháng 3/2041</td>\s*<td>1</td>\s*<td>120[.,]000₫</td>\s*<td>30[.,]000₫</td>\s*<td>150[.,]000₫</td>", quarter);
        Assert.Contains("height:75%", quarter); // 150.000 trên trục 200.000

        var month = await admin.GetStringAsync("/QuanTri/BaoCao?year=2041&month=3");
        Assert.Equal(31, month.Split("class=\"chart-col\"").Length - 1);
        Assert.Contains("<td>Ngày 01/03/2041</td>", month);
        Assert.Contains("Chưa có đơn nào thu tiền", await admin.GetStringAsync("/QuanTri/BaoCao?year=2041&month=2"));
    }
}
