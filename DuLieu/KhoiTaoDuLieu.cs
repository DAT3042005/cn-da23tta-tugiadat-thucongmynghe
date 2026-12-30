using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

public static class KhoiTaoDuLieu
{
    private sealed record SeedProduct(
        string Name,
        string Category,
        decimal Price,
        int Stock,
        string Material,
        string Purpose,
        string Desc,
        string Image,
        string? Size = null,
        decimal? Weight = null,
        string Origin = "Việt Nam",
        string? LegacyName = null,
        string? MislabeledName = null,
        string? MismatchedImage = null,
        string? PreviousName = null,
        string? PreviousImage = null
    );

    // Bộ sản phẩm ban đầu: chỉ thêm khi database còn trống.
    private static readonly SeedProduct[] InitialCatalog =
    [
        new(
            "Bình gốm men lam An Nhiên",
            "Gốm sứ",
            485000m,
            12,
            "Gốm Chu Đậu",
            "Trang trí",
            "Bình gốm Chu Đậu miệng loe, vẽ tay hoa sen bằng men lam trên nền men ngà; phù hợp cắm hoa, trang trí phòng khách hoặc làm quà tặng.",
            "/images/catalog/binh-gom-chu-dau.jpg",
            MismatchedImage: "/images/binh-gom.jpg"
        ),
        new(
            "Giỏ tre đan dáng bình Ê Đê",
            "Mây tre đan",
            320000m,
            8,
            "Tre tự nhiên",
            "Quà tặng",
            "Giỏ tre đan tay miệng loe, thân phình, có quai nhỏ hai bên, theo kiểu giỏ của người Ê Đê; dùng cắm hoa khô hoặc trang trí.",
            "/images/catalog/gio-tre-e-de.jpg",
            MislabeledName: "Giỏ mây đan thủ công Mộc",
            MismatchedImage: "/images/gio-may.jpg"
        ),
        new(
            "Đèn lồng tre Hội An",
            "Mây tre đan",
            550000m,
            5,
            "Tre, vải lụa",
            "Trang trí",
            "Đèn lồng khung tre bọc vải nhiều màu, có tua rua, theo kiểu đèn phố cổ Hội An; dùng treo hiên nhà, phòng khách hoặc quán cà phê.",
            "/images/catalog/den-long-hoi-an.jpg",
            MismatchedImage: "/images/den-long.jpg"
        ),
        new(
            "Tượng gỗ hương Bình An",
            "Đồ gỗ",
            890000m,
            4,
            "Gỗ hương",
            "Quà biếu",
            "Tượng gỗ chạm tay hình ông lão râu dài, tận dụng thớ gỗ tự nhiên nên mỗi tượng một dáng riêng.",
            "/images/catalog/tuong-go-kim-bong.jpg",
            MismatchedImage: "/images/tuong-go.jpg"
        ),
        new(
            "Bát gốm men nâu dáng sâu",
            "Gốm sứ",
            420000m,
            15,
            "Gốm men nâu",
            "Tân gia",
            "Bát gốm lòng sâu, men nâu trong, có đường chỉ chạy quanh miệng, theo kiểu bát thời Trần ở đồng bằng sông Hồng; dùng bày bàn ăn hoặc trưng bày.",
            "/images/catalog/bat-gom-men-nau.jpg",
            MislabeledName: "Bộ ly gốm men ngọc",
            MismatchedImage: "/images/bo-ly.jpg",
            PreviousName: "Bộ cốc gốm men mộc",
            PreviousImage: "/images/bo-coc-gom.jpg"
        ),
        new(
            "Tranh thêu Sen Việt",
            "Thêu tay",
            1250000m,
            3,
            "Lụa, chỉ tơ",
            "Quà biếu",
            "Tranh thêu tay hoa sen, lá sen và chim hạc bằng chỉ tơ trên nền lụa, gửi gắm vẻ đẹp thanh nhã Việt Nam.",
            "/images/catalog/tranh-theu-sen.jpg",
            MismatchedImage: "/images/tranh-theu.jpg"
        ),
    ];

    // Bộ sưu tập mở rộng: được thêm cả vào database đã có dữ liệu (chỉ một lần).
    // Ảnh thật lấy từ Wikimedia Commons, nguồn và giấy phép ở wwwroot/images/catalog/credits.json (trang /TrangChu/NguonAnh).
    // MislabeledName: tên từng đặt sai so với ảnh, để đổi cả trong database đã có dữ liệu.
    // MismatchedImage: ảnh từng dùng nhưng không đúng sản phẩm hoặc không rõ nguồn, được thay bằng Image.
    // PreviousName, PreviousImage: tên và ảnh của lần sửa trước, khi sản phẩm đã đổi hơn một lần.
    // LegacyName: tên ở phiên bản trước (khi còn dùng ảnh minh họa SVG) để cập nhật database cũ thay vì thêm trùng.
    private static readonly SeedProduct[] ExtendedCatalog =
    [
        new(
            "Đĩa gốm Chu Đậu vẽ cá",
            "Gốm sứ",
            365000m,
            10,
            "Gốm Chu Đậu",
            "Trang trí",
            "Đĩa gốm vẽ tay bằng men lam trên nền men ngà, giữa là cá bơi trong rong nước, vành vẽ hoa dây, theo kiểu đĩa Chu Đậu thế kỷ 15–16; dùng bày trên giá hoặc treo tường. Ảnh minh họa chụp hiện vật gốc.",
            "/images/catalog/dia-gom-chu-dau.jpg",
            "Ø 30 cm",
            0.9m,
            LegacyName: "Đĩa gốm vẽ sen Bát Tràng",
            MislabeledName: "Đĩa gốm men lam vẽ hoa",
            MismatchedImage: "/images/catalog/dia-gom-sen.jpg",
            PreviousName: "Đĩa sứ men lam sen dây"
        ),
        new(
            "Ấm trà gốm men rạn",
            "Gốm sứ",
            690000m,
            7,
            "Gốm Bát Tràng",
            "Quà biếu",
            "Ấm gốm men trắng rạn, thân múi dưa, vòi ngắn — dáng ấm cổ được làng nghề làm lại hoàn toàn thủ công. Vết rạn hình thành tự nhiên khi nung.",
            "/images/catalog/am-tra-men-ran.jpg",
            "Dung tích 600 ml",
            0.7m
        ),
        new(
            "Bộ hũ gốm men lam có nắp (2 chiếc)",
            "Gốm sứ",
            320000m,
            9,
            "Gốm Bát Tràng",
            "Gia dụng",
            "Hai hũ gốm Bát Tràng có nắp, một dáng cao một dáng tròn, vẽ rồng bằng men lam trên nền men trắng; dùng đựng trà, gia vị hoặc bày trang trí.",
            "/images/catalog/hu-gom-bat-trang.jpg",
            "Cao 14 cm và 10 cm",
            0.7m,
            LegacyName: "Bộ bát gốm men hỏa biến (4 chiếc)",
            MislabeledName: "Bộ bát gốm men hỏa biến (2 chiếc)",
            MismatchedImage: "/images/catalog/bat-men-hoa-bien.jpg"
        ),
        new(
            "Bình gốm hút lộc đắp nổi",
            "Gốm sứ",
            450000m,
            0,
            "Gốm men màu",
            "Trang trí",
            "Bình gốm dáng tròn cổ nhỏ, hoa văn nổi tô men xanh và nâu, kèm đế gỗ; hợp bày phòng khách hoặc bàn làm việc.",
            "/images/catalog/binh-gom-dap-noi.jpg",
            "Cao 28 cm",
            1.8m,
            MislabeledName: "Lọ hoa gốm dáng tỏi",
            MismatchedImage: "/images/catalog/lo-hoa-dang-toi.jpg"
        ),
        new(
            "Khay tre đan tròn",
            "Mây tre đan",
            280000m,
            14,
            "Tre tự nhiên",
            "Gia dụng",
            "Khay tre đan tay thành cao, mặt nan nhỏ khít, theo kiểu đồ đựng cơm của người Mường; dùng bày bánh trái hoặc trang trí.",
            "/images/catalog/khay-tre-muong.jpg",
            "Ø 45 cm",
            0.6m,
            LegacyName: "Khay mây tròn hai quai",
            MislabeledName: "Khay mây đan tròn hoa văn",
            MismatchedImage: "/images/catalog/khay-may.jpg"
        ),
        new(
            "Hộp tre đan sơn bóng",
            "Mây tre đan",
            195000m,
            20,
            "Tre tự nhiên",
            "Quà tặng",
            "Hộp tròn có nắp, nan tre đan khít tạo vân đều rồi phủ sơn bóng, theo kiểu hộp tre Nam Định; dùng đựng trà, bánh kẹo hoặc làm hộp quà.",
            "/images/catalog/hop-tre-nam-dinh.jpg",
            "Ø 25 × cao 9 cm",
            0.3m,
            LegacyName: "Hộp tre đựng trà",
            MislabeledName: "Hộp tre đan đựng trà",
            MismatchedImage: "/images/catalog/hop-tre.jpg"
        ),
        new(
            "Lờ tre đan trang trí",
            "Mây tre đan",
            760000m,
            6,
            "Tre tự nhiên",
            "Trang trí",
            "Lờ bắt cá đan bằng nan tre theo kiểu của người Xinh Mun, thân hình chuông, chóp nhọn, mắt đan thưa; dùng trang trí nhà hàng, quán cà phê hoặc góc sân vườn.",
            "/images/catalog/lo-tre-xinh-mun.jpg",
            "Ø 30 × cao 60 cm",
            0.8m,
            LegacyName: "Chụp đèn mây đan hình chuông",
            MislabeledName: "Chụp đèn tre đan dáng dài",
            MismatchedImage: "/images/catalog/chup-den-may.jpg"
        ),
        new(
            "Giỏ tre đan quai xách (2 chiếc)",
            "Mây tre đan",
            350000m,
            12,
            "Tre tự nhiên",
            "Quà tặng",
            "Đôi giỏ tre đan nhỏ có quai cong và chân đế, theo kiểu giỏ của người Mường; dùng đựng đồ khô, cắm hoa hoặc trang trí.",
            "/images/catalog/gio-tre-muong.jpg",
            "Ø 18 × cao 35 cm",
            0.4m,
            LegacyName: "Túi cói đan tay quai gỗ",
            MislabeledName: "Túi cói đan tay quai vải",
            MismatchedImage: "/images/catalog/tui-coi.jpg"
        ),
        new(
            "Nón lá bài thơ Huế",
            "Nón lá & cói",
            150000m,
            25,
            "Lá nón, tre",
            "Quà tặng",
            "Nón lá mỏng nhẹ, soi lên nắng thấy hình và câu thơ ép giữa hai lớp lá — món quà đậm chất Huế.",
            "/images/catalog/non-la.jpg",
            "Ø 41 cm",
            0.2m
        ),
        new(
            "Chiếu cói dệt hoa văn",
            "Nón lá & cói",
            420000m,
            8,
            "Cói tự nhiên",
            "Gia dụng",
            "Chiếu cói dệt tay trên khung, sợi cói nhuộm màu tạo sọc hoa văn, thoáng mát khi nằm hoặc trải sàn. Ảnh chụp công đoạn dệt chiếu ở Hội An.",
            "/images/catalog/chieu-coi-hoi-an.jpg",
            "90 × 150 cm",
            1.5m,
            LegacyName: "Thảm cói tròn trải sàn",
            MislabeledName: "Thảm cói dệt tay trải sàn",
            MismatchedImage: "/images/catalog/tham-coi.jpg"
        ),
        new(
            "Hộp sơn mài vẽ vàng",
            "Sơn mài",
            980000m,
            5,
            "Sơn ta, vàng thếp",
            "Quà biếu",
            "Hộp sơn mài vuông, nắp vẽ tre trúc và con thuyền bằng vàng thếp trên nền sơn nâu, viền sơn son.",
            "/images/catalog/hop-son-mai.jpg",
            "20 × 20 × 8 cm",
            0.5m,
            LegacyName: "Hộp sơn mài khảm trứng"
        ),
        new(
            "Tranh sơn mài hoa điểu",
            "Sơn mài",
            2450000m,
            2,
            "Sơn khắc",
            "Trang trí",
            "Tranh sơn khắc sáu tấm ghép trên nền nâu đỏ, hoa lá, chim hạc và cây cảnh ánh vàng theo đề tài bốn mùa; hợp phòng khách, phòng trà.",
            "/images/catalog/tranh-son-mai-bon-mua.jpg",
            "40 × 60 cm",
            2.2m,
            LegacyName: "Tranh sơn mài phố cổ",
            MismatchedImage: "/images/catalog/tranh-son-mai.jpg"
        ),
        new(
            "Hộp sơn son thếp vàng",
            "Sơn mài",
            1150000m,
            4,
            "Sơn ta, vàng thếp",
            "Phong thủy",
            "Hộp gỗ tròn hai tầng sơn son, vẽ hoa văn thếp vàng, theo kiểu hộp đựng lễ vật ăn hỏi của Hà Nội xưa.",
            "/images/catalog/hop-son-son.jpg",
            "Ø 30 × cao 15 cm",
            1.0m,
            MislabeledName: "Bình sơn mài đỏ son",
            MismatchedImage: "/images/catalog/binh-son-mai.jpg"
        ),
        new(
            "Bộ đũa gỗ mun khắc hoa văn (10 đôi)",
            "Đồ gỗ",
            260000m,
            30,
            "Gỗ mun",
            "Gia dụng",
            "Đũa gỗ mun sẫm màu, đầu đũa trang trí hoa văn, không sơn phủ hóa chất, an toàn cho bữa ăn.",
            "/images/catalog/dua-go-mun.jpg",
            "Dài 24 cm",
            0.3m
        ),
        new(
            "Hộp gỗ khảm trai",
            "Đồ gỗ",
            640000m,
            6,
            "Gỗ, khảm trai",
            "Quà biếu",
            "Hộp gỗ tròn có nắp, khảm trai hoa lá trên mặt và quanh thân, theo kiểu hộp đựng trầu miền Bắc; dùng đựng trang sức hoặc trà.",
            "/images/catalog/hop-go-kham-trai.jpg",
            "Ø 18 × cao 9 cm",
            0.6m,
            MislabeledName: "Hộp gỗ hương chạm khắc",
            MismatchedImage: "/images/catalog/hop-go-huong.jpg"
        ),
        new(
            "Cá chép gỗ Kim Bồng",
            "Đồ gỗ",
            1350000m,
            3,
            "Gỗ tự nhiên",
            "Phong thủy",
            "Tượng cá chép của làng mộc Kim Bồng (Hội An), thân chạm thủng theo hình vảy, đuôi cong; cá chép tượng trưng cho may mắn và bền chí.",
            "/images/catalog/ca-chep-go-kim-bong.jpg",
            "Dài 40 cm",
            2.0m,
            LegacyName: "Tượng Di Lặc gỗ xoan",
            MislabeledName: "Tượng Phật gỗ chạm tay",
            MismatchedImage: "/images/catalog/tuong-di-lac.jpg"
        ),
        new(
            "Tranh thêu mini chim bói cá",
            "Thêu tay",
            120000m,
            40,
            "Lụa, chỉ tơ",
            "Quà tặng",
            "Tranh thêu nhỏ hình chim bói cá đang bay, thêu tay bằng chỉ tơ nhiều màu trên nền lụa; món quà nhỏ mang dấu ấn thủ công.",
            "/images/catalog/tranh-theu-boi-ca.jpg",
            "30 × 30 cm",
            0.05m,
            LegacyName: "Khăn tay thêu hoa cúc",
            MislabeledName: "Khăn tay thêu viền ren",
            MismatchedImage: "/images/catalog/khan-theu.jpg"
        ),
        new(
            "Gối tựa thêu hoa hồng",
            "Thêu tay",
            390000m,
            11,
            "Vải lanh, ruy băng lụa",
            "Trang trí",
            "Vỏ gối thêu ruy băng hoa hồng nổi xen lá xanh, kèm ruột gối bông mềm.",
            "/images/catalog/goi-theu.jpg",
            "45 × 45 cm",
            0.5m,
            LegacyName: "Gối tựa thêu chim lạc"
        ),
        new(
            "Tranh thêu đôi chim hạc",
            "Thêu tay",
            1850000m,
            2,
            "Lụa, chỉ tơ",
            "Tân gia",
            "Tranh thêu tay đôi chim hạc bên đầm sen, từng mũi chỉ tơ nhỏ tạo nên lông vũ, hoa và lau sậy trên nền lụa.",
            "/images/catalog/tranh-theu-chim-hac.jpg",
            "50 × 40 cm",
            1.3m,
            LegacyName: "Tranh thêu làng quê",
            MislabeledName: "Tranh thêu sông nước",
            MismatchedImage: "/images/catalog/tranh-theu-lang-que.jpg"
        ),
    ];

    // Vai trò và mô tả (VAI_TRO.MoTaVaiTro).
    private static readonly (string Name, string Description)[] RoleSeeds =
    [
        ("Admin", "Quản trị hệ thống"),
        ("Employee", "Xử lý đơn hàng và giao hàng"),
        ("Customer", "Mua sắm trực tuyến"),
    ];

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // Database cũ (bảng tên tiếng Anh) được đổi tên trước; EnsureCreated không đụng tới database đã có bảng.
        if (await db.Database.CanConnectAsync())
            await db.Database.ExecuteSqlRawAsync(LuocDoTiengViet.UpgradeSql());
        await db.Database.EnsureCreatedAsync();
        // Database đã có dữ liệu: thêm bảng/cột còn thiếu theo ERD, bỏ phần ERD không có.
        await NangCapErd.RunAsync(db);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var (name, description) in RoleSeeds)
        {
            var role = await roles.FindByNameAsync(name);
            if (role is null)
                await roles.CreateAsync(new ApplicationRole(name) { Description = description });
            else if (string.IsNullOrWhiteSpace(role.Description))
            {
                role.Description = description;
                await roles.UpdateAsync(role);
            }
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = config["InitialAdmin:Email"];
        var adminPassword = config["InitialAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            throw new InvalidOperationException(
                "Set InitialAdmin:Email and InitialAdmin:Password in local configuration before database seeding."
            );
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                LockoutEnabled = true,
                FullName = "Quản trị viên",
                PhoneNumber = "0900000000",
            };
            var result = await users.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(e => e.Description))
                );
        }
        if (!await users.IsInRoleAsync(admin, "Admin"))
            await users.AddToRoleAsync(admin, "Admin");
        // Quản trị viên cũng là một NHAN_VIEN (để ghi nhận người xử lý đơn).
        await HoSoNguoiDung.EnsureStaffAsync(db, admin.Id, "Quản trị viên");
        await db.SaveChangesAsync();

        await DuLieuDiaChi.SeedAsync(db);
        if (!await db.Categories.AnyAsync())
            await AddProductsAsync(db, InitialCatalog);
        await UpdateLegacyCatalogAsync(db);
        await FixMislabeledProductsAsync(db);
        var extendedNames = ExtendedCatalog
            .SelectMany(x => new[] { x.Name, x.LegacyName, x.MislabeledName })
            .OfType<string>()
            .ToArray();
        if (!await db.Products.AnyAsync(p => extendedNames.Contains(p.Name)))
            await AddProductsAsync(db, ExtendedCatalog);
    }

    /// <summary>
    /// Database đã chạy phiên bản trước có sản phẩm mẫu dùng ảnh SVG (/images/catalog/*.svg).
    /// Đổi sang ảnh thật; sản phẩm nào vẫn giữ nguyên tên mẫu cũ (quản trị chưa sửa) thì cập nhật luôn tên, mô tả, giá, chất liệu.
    /// </summary>
    private static async Task UpdateLegacyCatalogAsync(ApplicationDbContext db)
    {
        var changed = false;
        foreach (var row in ExtendedCatalog)
        {
            var legacyImage = Path.ChangeExtension(row.MismatchedImage ?? row.Image, ".svg");
            var images = await db.ProductImages.Where(i => i.Path == legacyImage).ToListAsync();
            if (images.Count == 0)
                continue;
            foreach (var image in images)
                image.Path = row.Image;
            var ids = images.Select(i => i.ProductId).ToArray();
            var legacyName = row.LegacyName ?? row.MislabeledName ?? row.Name;
            foreach (
                var product in await db
                    .Products.Include(p => p.Materials)
                        .ThenInclude(x => x.Material)
                    .Where(p => ids.Contains(p.Id) && p.Name == legacyName)
                    .ToListAsync()
            )
            {
                product.Price = row.Price;
                await ApplySeedInfoAsync(db, product, row);
            }
            changed = true;
        }
        if (changed)
            await db.SaveChangesAsync();
    }

    /// <summary>
    /// Sửa sản phẩm mẫu có tên và ảnh từng không khớp nhau: đổi tên, ảnh, mô tả, nhóm, chất liệu, kích thước, xuất xứ.
    /// Chỉ sửa khi sản phẩm còn đúng tên và ảnh mẫu cũ; giá, tồn kho và tên trong đơn cũ giữ nguyên.
    /// </summary>
    private static async Task FixMislabeledProductsAsync(ApplicationDbContext db)
    {
        foreach (var row in InitialCatalog.Concat(ExtendedCatalog))
        {
            if (row.MislabeledName is null && row.MismatchedImage is null)
                continue;
            var oldImages = new[] { row.MismatchedImage, row.PreviousImage }.OfType<string>().ToArray();
            var oldNames = new[] { row.MislabeledName, row.PreviousName }.OfType<string>().ToList();
            if (oldImages.Length == 0)
                oldImages = [row.Image]; // chỉ sai tên, ảnh vẫn đúng
            else
                oldNames.Add(row.Name); // tên có thể đã đúng, chỉ còn ảnh cũ
            var product = await db
                .Products.Include(p => p.Images)
                .Include(p => p.Materials)
                    .ThenInclude(x => x.Material)
                .FirstOrDefaultAsync(p =>
                    oldNames.Contains(p.Name) && p.Images.Any(i => oldImages.Contains(i.Path))
                );
            if (product is null)
                continue;
            foreach (var image in product.Images.Where(i => oldImages.Contains(i.Path)))
                image.Path = row.Image;
            await ApplySeedInfoAsync(db, product, row);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Chép thông tin mẫu vào sản phẩm đã có, trừ giá và tồn kho.</summary>
    private static async Task ApplySeedInfoAsync(ApplicationDbContext db, Product product, SeedProduct row)
    {
        product.Name = row.Name;
        product.Description = row.Desc;
        product.Size = row.Size;
        product.Weight = row.Weight;
        product.Origin = row.Origin;
        product.CategoryId = await db
            .Categories.Where(c => c.Name == row.Category)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync() ?? product.CategoryId;
        await SetMaterialAsync(db, product, row.Material);
    }

    private static async Task SetMaterialAsync(ApplicationDbContext db, Product product, string name)
    {
        if (product.Materials.Any(x => x.Material.Name == name))
            return;
        // Local: chất liệu vừa thêm ở vòng trước nhưng chưa lưu.
        var material =
            db.Materials.Local.FirstOrDefault(m => m.Name == name)
            ?? await db.Materials.FirstOrDefaultAsync(m => m.Name == name)
            ?? db.Materials.Add(new Material { Name = name }).Entity;
        product.Materials.Clear();
        product.Materials.Add(new ProductMaterial { Product = product, Material = material });
    }

    private static async Task AddProductsAsync(
        ApplicationDbContext db,
        IReadOnlyList<SeedProduct> rows
    )
    {
        var categories = await EnsureNamedAsync(
            db.Categories,
            rows.Select(x => x.Category),
            name => new ProductCategory { Name = name },
            x => x.Name
        );
        var materials = await EnsureNamedAsync(
            db.Materials,
            rows.Select(x => x.Material),
            name => new Material { Name = name },
            x => x.Name
        );
        var purposes = await EnsureNamedAsync(
            db.Purposes,
            rows.Select(x => x.Purpose),
            name => new UsagePurpose { Name = name },
            x => x.Name
        );
        var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Name == "Làng nghề Mộc Việt");
        if (supplier is null)
        {
            supplier = new Supplier
            {
                Name = "Làng nghề Mộc Việt",
                Email = "langnghe@example.local",
                Phone = "0900000001",
                Address = "Khu làng nghề",
                CountryId = await db
                    .Countries.Where(c => c.IsoCode == "VN")
                    .Select(c => c.Id)
                    .FirstAsync(),
                WardId = await db
                    .Wards.Where(w => w.Name == "Long Châu" && w.Province.Name == "Vĩnh Long")
                    .Select(w => (int?)w.Id)
                    .FirstOrDefaultAsync(),
            };
            db.Suppliers.Add(supplier);
        }
        var existing = (await db.Products.Select(p => p.Name).ToListAsync()).ToHashSet();
        var createdAt = DateTime.UtcNow;
        foreach (var (row, index) in rows.Select((row, index) => (row, index)))
        {
            if (existing.Contains(row.Name))
                continue;
            // Lệch thời gian một chút để sắp xếp "mới nhất" ổn định theo thứ tự khai báo.
            var product = new Product
            {
                Name = row.Name,
                Category = categories[row.Category],
                Price = row.Price,
                Stock = row.Stock,
                Description = row.Desc,
                Status = "Active",
                Origin = row.Origin,
                Size = row.Size,
                Weight = row.Weight,
                CreatedAt = createdAt.AddSeconds(index),
            };
            product.Images.Add(new ProductImage { Path = row.Image, IsPrimary = true });
            product.Materials.Add(new ProductMaterial { Material = materials[row.Material] });
            product.Purposes.Add(new ProductPurpose { Purpose = purposes[row.Purpose] });
            product.Suppliers.Add(new ProductSupplier { Supplier = supplier });
            db.Products.Add(product);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<Dictionary<string, T>> EnsureNamedAsync<T>(
        DbSet<T> set,
        IEnumerable<string> names,
        Func<string, T> create,
        Func<T, string> nameOf
    )
        where T : class
    {
        var map = (await set.ToListAsync())
            .GroupBy(nameOf)
            .ToDictionary(g => g.Key, g => g.First());
        foreach (var name in names.Distinct())
            if (!map.ContainsKey(name))
            {
                var item = create(name);
                set.Add(item);
                map[name] = item;
            }
        return map;
    }
}
