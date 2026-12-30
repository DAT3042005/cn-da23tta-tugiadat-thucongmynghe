# HƯỚNG DẪN ÔN TẬP — WEBSITE MỘC VIỆT (ASP.NET Core MVC)

> **Cách đọc file này trong VS Code:** bấm `Ctrl + Shift + V` để xem dạng đẹp. Các chữ màu xanh dẫn tới file code, bấm vào là mở đúng file, đúng dòng.
>
> **Nếu chỉ còn ít thời gian, đọc theo thứ tự:** Phần 1 → Phần 2 → Phần 9 (luồng đặt hàng) → Phần 12 (câu hỏi cô hay hỏi). Các phần còn lại đọc khi cần tra cứu.

---

## MỤC LỤC

1. [Website này là gì, làm bằng gì](#1-website-này-là-gì-làm-bằng-gì)
2. [Mô hình MVC — hiểu cái này là hiểu 70% bài](#2-mô-hình-mvc--hiểu-cái-này-là-hiểu-70-bài)
3. [Các thư mục và file](#3-các-thư-mục-và-file)
4. [Program.cs — nơi chương trình bắt đầu](#4-programcs--nơi-chương-trình-bắt-đầu)
5. [Models — các lớp dữ liệu](#5-models--các-lớp-dữ-liệu)
6. [Database — EF Core, DbContext, tên bảng tiếng Việt](#6-database--ef-core-dbcontext-tên-bảng-tiếng-việt)
7. [Controllers — từng chức năng làm gì](#7-controllers--từng-chức-năng-làm-gì)
8. [Views — giao diện Razor](#8-views--giao-diện-razor)
9. [Luồng nghiệp vụ quan trọng (đặt hàng, trạng thái đơn, đăng nhập)](#9-luồng-nghiệp-vụ-quan-trọng)
10. [Bảo mật](#10-bảo-mật)
11. [Kiểm thử (tests)](#11-kiểm-thử-tests)
12. [CÂU HỎI CÔ CÓ THỂ HỎI + CÂU TRẢ LỜI MẪU](#12-câu-hỏi-cô-có-thể-hỏi--câu-trả-lời-mẫu)
13. [Từ điển thuật ngữ](#13-từ-điển-thuật-ngữ)
14. [Cách chạy và demo](#14-cách-chạy-và-demo)

---

## 1. Website này là gì, làm bằng gì

**Mộc Việt** là website bán đồ thủ công mỹ nghệ (gốm sứ, mây tre đan, đồ gỗ, sơn mài, thêu tay, nón lá & cói).

Có **3 loại người dùng (vai trò)**:

| Vai trò | Tên trong code | Làm được gì |
|---|---|---|
| Khách hàng | `Customer` | Xem, tìm, lọc sản phẩm; giỏ hàng; đặt hàng (trả tiền khi nhận); xem/hủy đơn, mua lại đơn cũ; sửa hồ sơ |
| Nhân viên | `Employee` | Xem và xử lý đơn hàng (đổi trạng thái, mã vận đơn, phí giao), in phiếu đơn |
| Quản trị | `Admin` | Mọi thứ của nhân viên + quản lý sản phẩm, nhóm, chất liệu, mục đích, nhà cung cấp, tỉnh/thành – phường/xã, quốc gia, phương thức thanh toán, tài khoản, thống kê doanh thu |

**Công nghệ sử dụng:**

| Công nghệ | Dùng để làm gì | Nói ngắn gọn khi bị hỏi |
|---|---|---|
| **C#** | Ngôn ngữ lập trình | Ngôn ngữ của Microsoft, chạy trên .NET |
| **.NET 8** | Nền tảng chạy chương trình | |
| **ASP.NET Core MVC** | Framework làm web theo mô hình MVC | "Bộ khung" giúp viết web: nhận request, gọi controller, trả HTML |
| **Razor** (file `.cshtml`) | Viết giao diện: HTML trộn với C# | Dùng `@` để chèn dữ liệu C# vào HTML |
| **SQL Server** | Hệ quản trị cơ sở dữ liệu | Lưu sản phẩm, đơn hàng, tài khoản… |
| **Entity Framework Core (EF Core)** | ORM: làm việc với database bằng code C# thay vì viết SQL tay | Viết `db.Products.Where(...)`, EF tự dịch ra câu SQL `SELECT ... WHERE ...` |
| **ASP.NET Core Identity** | Thư viện quản lý tài khoản: đăng ký, đăng nhập, băm mật khẩu, vai trò, khóa tài khoản | Không tự viết phần mật khẩu mà dùng thư viện chuẩn, an toàn |
| **HTML / CSS / JavaScript** | Giao diện trên trình duyệt | |
| **xUnit** | Viết test tự động | 93 ca test kiểm tra các chức năng |

---

## 2. Mô hình MVC — hiểu cái này là hiểu 70% bài

MVC = **M**odel – **V**iew – **C**ontroller. Chia code thành 3 phần, mỗi phần một việc:

| Phần | Là gì | Ví dụ trong bài | Ví von nhà hàng |
|---|---|---|---|
| **Model** | Lớp mô tả dữ liệu | `Product` (sản phẩm), `CustomerOrder` (đơn hàng) | Nguyên liệu, món ăn |
| **View** | Giao diện hiển thị cho người dùng | `Views/CuaHang/Index.cshtml` (trang chủ) | Cái đĩa trình bày món ăn |
| **Controller** | Nhận yêu cầu, xử lý, lấy dữ liệu, chọn View để trả về | `CuaHangController` | Người phục vụ + đầu bếp |

### Một yêu cầu (request) đi như thế nào?

Ví dụ: khách mở địa chỉ `/CuaHang/SanPham/5` (xem sản phẩm số 5).

```
1. Trình duyệt gửi yêu cầu  GET /CuaHang/SanPham/5
          │
2. ASP.NET đọc URL theo mẫu "{controller}/{action}/{id}"
   → controller = CuaHang, action = SanPham, id = 5
          │
3. Gọi hàm  CuaHangController.SanPham(int id = 5)
          │
4. Controller hỏi database qua EF Core:
   db.Products.Where(p => p.Id == 5)...      ──►  SQL Server
          │                                        (SELECT ... FROM SAN_PHAM WHERE MaSP = 5)
5. Nhận được đối tượng Product (C#)        ◄──
          │
6. return View(model)  → gửi dữ liệu sang file Views/CuaHang/SanPham.cshtml
          │
7. Razor chạy, thay @p.Name, @p.Price... thành chữ thật → ra HTML hoàn chỉnh
          │
8. Server gửi HTML về trình duyệt → khách thấy trang sản phẩm
```

**Quy tắc đặt tên URL** (cấu hình ở [Program.cs:86](Program.cs#L86)):

```
{controller=CuaHang}/{action=Index}/{id?}
```

- `/` → `CuaHang/Index` (vì mặc định controller là CuaHang, action là Index) → trang chủ
- `/GioHang` → `GioHangController.Index` → giỏ hàng
- `/QuanTri/DanhSachSanPham` → `QuanTriController.DanhSachSanPham` → danh sách sản phẩm quản trị
- `/CuaHang/SanPham/5` → `CuaHangController.SanPham(5)`

### GET và POST

| | GET | POST |
|---|---|---|
| Dùng khi | **Xem** dữ liệu | **Gửi/thay đổi** dữ liệu (thêm, sửa, xóa, đăng nhập, đặt hàng) |
| Dữ liệu nằm ở | Trên URL: `/?q=bình&sort=price_asc` | Trong thân request (không thấy trên URL) |
| Trong code | Hàm bình thường | Có `[HttpPost]` phía trên |
| Ví dụ | Trang chủ, lọc sản phẩm, xem đơn | Thêm vào giỏ, đặt hàng, lưu sản phẩm |

Sau một POST thành công, controller luôn **chuyển hướng (redirect)** sang một trang GET. Kỹ thuật này gọi là **Post/Redirect/Get (PRG)**: nhờ nó, khi người dùng bấm F5 thì trình duyệt không gửi lại form (không bị đặt hàng 2 lần).

---

## 3. Các thư mục và file

```
THUCONGMYNGHE/
├── Program.cs                  ← Điểm bắt đầu: cấu hình và khởi động web
├── appsettings.json            ← Cấu hình: chuỗi kết nối SQL Server, tài khoản admin ban đầu
├── ThuCongMyNghe.csproj        ← File dự án: .NET 8, các thư viện dùng (EF Core, Identity)
│
├── Models/
│   └── ThucThe.cs              ← TẤT CẢ các lớp dữ liệu (Product, Order...) và lớp form nhập liệu
│
├── DuLieu/                     ← Mọi thứ liên quan database
│   ├── ApplicationDbContext.cs ← "Cầu nối" giữa C# và SQL Server
│   ├── LuocDoTiengViet.cs      ← Đổi tên bảng/cột sang tiếng Việt theo ERD
│   ├── KhoiTaoDuLieu.cs        ← Tạo database + dữ liệu mẫu lần đầu chạy
│   ├── NangCapErd.cs           ← Nâng cấp database cũ cho khớp ERD mới (T-SQL viết tay)
│   ├── DuLieuDiaChi.cs         ← Dữ liệu 34 tỉnh/thành, phường/xã mẫu, quốc gia
│   ├── HoSoNguoiDung.cs        ← Tạo dòng KHACH_HANG / NHAN_VIEN cho tài khoản khi cần
│   ├── XuLyDonHang.cs          ← Quy tắc hủy đơn và chuyển trạng thái đơn
│   └── ThongBaoLoiTiengViet.cs ← Dịch thông báo lỗi tài khoản sang tiếng Việt
│
├── Controllers/                ← Xử lý yêu cầu
│   ├── CuaHangController.cs    ← Trang chủ, chi tiết sản phẩm
│   ├── GioHangController.cs    ← Giỏ hàng, đặt hàng, đơn hàng của khách
│   ├── TaiKhoanController.cs   ← Đăng nhập, đăng ký, hồ sơ, đổi mật khẩu
│   ├── NhanVienController.cs   ← Nhân viên xử lý đơn
│   ├── QuanTriController.cs    ← Quản trị: sản phẩm, danh mục, địa chỉ, tài khoản, thống kê
│   └── TrangChuController.cs   ← Trang lỗi, trang ghi nguồn ảnh
│
├── Views/                      ← Giao diện (.cshtml); mỗi thư mục ứng với 1 controller
│   ├── Shared/_Layout.cshtml   ← Khung chung: header, menu, footer cho mọi trang
│   ├── _ViewImports.cshtml     ← Khai báo dùng chung (using, tag helper)
│   ├── _ViewStart.cshtml       ← Chỉ định mọi trang dùng _Layout
│   ├── CuaHang/  GioHang/  TaiKhoan/  NhanVien/  QuanTri/  TrangChu/
│
├── wwwroot/                    ← File tĩnh gửi thẳng cho trình duyệt
│   ├── css/                    ← Giao diện: giaodien.css, quantri.css, quanly.css, thuvienanh.css
│   ├── js/ungdung.js           ← JavaScript nhỏ
│   └── images/                 ← Ảnh sản phẩm; images/products/ chứa ảnh admin tải lên
│
├── CoSoDuLieu/LuocDo.sql       ← Script SQL tham khảo theo ERD (không bắt buộc chạy)
└── KiemThu/                    ← Test tự động (xUnit)
```

---

## 4. Program.cs — nơi chương trình bắt đầu

File: [Program.cs](Program.cs). Khi chạy `dotnet run`, máy chạy file này **từ trên xuống dưới**. Nó có 2 nửa:

### Nửa 1: Đăng ký dịch vụ (`builder.Services...`)

"Dịch vụ" là những thứ chương trình cần dùng. Đăng ký ở đây rồi controller nào cần thì **tự được đưa vào** (gọi là **Dependency Injection** — xem phần 13).

| Dòng | Code | Ý nghĩa |
|---|---|---|
| [7–24](Program.cs#L7) | `AddControllersWithViews(...)` | Bật MVC. Phần bên trong đổi thông báo lỗi dữ liệu (ví dụ gõ chữ vào ô số) sang tiếng Việt |
| [27–31](Program.cs#L27) | `WebEncoderOptions` | Giữ nguyên chữ tiếng Việt có dấu trong HTML (không biến thành `&#x1EA1;`) |
| [32–36](Program.cs#L32) | `AddDbContext<ApplicationDbContext>(... UseSqlServer(...))` | Kết nối SQL Server. Chuỗi kết nối lấy từ `appsettings.json` → `ConnectionStrings:DefaultConnection` |
| [37–52](Program.cs#L37) | `AddIdentity<ApplicationUser, ApplicationRole>(...)` | Bật hệ thống tài khoản. Quy định mật khẩu: **ít nhất 8 ký tự, có số, chữ hoa, chữ thường, ký tự đặc biệt**. Email không được trùng. **Sai mật khẩu 5 lần → khóa 15 phút** |
| [53–60](Program.cs#L53) | `ConfigureApplicationCookie` | Cookie đăng nhập: chưa đăng nhập thì chuyển tới `/TaiKhoan/DangNhap`; không đủ quyền thì tới `/TaiKhoan/KhongCoQuyen`. `HttpOnly` = JavaScript không đọc được cookie (chống đánh cắp) |
| [65–72](Program.cs#L65) | `AddDistributedMemoryCache`, `AddSession` | Bật **Session**: bộ nhớ tạm phía server cho từng người. **Giỏ hàng được lưu trong Session**. Hết hạn sau 2 giờ không hoạt động; tắt web chạy lại thì giỏ cũng mất |

### Nửa 2: Pipeline xử lý request (`app.Use...`)

Mỗi request đi qua lần lượt các "trạm" theo đúng thứ tự:

```
UseExceptionHandler / UseHsts  → trang báo lỗi chung, yêu cầu HTTPS (chỉ khi không ở chế độ Development)
UseHttpsRedirection            → http:// tự chuyển sang https://
UseStaticFiles                 → nếu là file css/js/ảnh trong wwwroot thì trả luôn
UseRouting                     → xác định controller/action nào xử lý
UseSession                     → nạp giỏ hàng (session)
UseAuthentication              → đọc cookie: "người này là ai?"
UseAuthorization               → kiểm tra: "người này có được vào trang này không?"
MapControllerRoute             → gọi đúng hàm trong controller
```

**Vì sao thứ tự quan trọng?** Phải biết "là ai" (Authentication) trước rồi mới kiểm tra "được phép không" (Authorization).

[Dòng 87](Program.cs#L87): `KhoiTaoDuLieu.InitializeAsync(...)` → tạo database và dữ liệu mẫu trước khi web chạy (xem phần 6.4).

---

## 5. Models — các lớp dữ liệu

File: [Models/ThucThe.cs](Models/ThucThe.cs). Mỗi lớp thực thể (class) = **một bảng** trong database. Mỗi thuộc tính (property) = **một cột**.

### 5.1. Đọc hiểu một lớp

```csharp
public sealed class Product                       // → bảng SAN_PHAM
{
    public int Id { get; set; }                   // → cột MaSP, khóa chính (tên "Id" được EF tự hiểu là khóa chính, tự tăng)
    public int CategoryId { get; set; }           // → cột MaNhom, khóa ngoại tới NHOM_SAN_PHAM
    public ProductCategory Category { get; set; } // → "navigation property": đi từ sản phẩm sang nhóm của nó (không phải cột)
    [Required, StringLength(150)]                 // → bắt buộc nhập, tối đa 150 ký tự (NOT NULL, nvarchar(150))
    public string Name { get; set; } = "";        // → cột TenSP
    [Range(0, 999999999)] public decimal Price    // → giá trị phải từ 0 tới 999.999.999
    ...
    public ICollection<ProductImage> Images       // → 1 sản phẩm có NHIỀU ảnh (quan hệ 1–n)
}
```

- `[Required]`, `[StringLength]`, `[Range]` là **Data Annotations** (chú thích dữ liệu). Chúng dùng cho 2 việc: (1) EF Core tạo ràng buộc cột trong database, (2) MVC kiểm tra dữ liệu người dùng nhập vào form.
- `{ get; set; }` = thuộc tính đọc được, ghi được.
- `string?` (có dấu `?`) = được phép rỗng (NULL). `string` không có `?` = bắt buộc.
- `sealed` = không cho lớp khác kế thừa (chỉ là thói quen code chặt chẽ, không ảnh hưởng chức năng).

### 5.2. Các lớp thực thể (lưu vào database)

| Lớp C# | Bảng (ERD) | Mô tả | Dòng |
|---|---|---|---|
| `ApplicationUser` | NGUOI_DUNG | Tài khoản. Kế thừa `IdentityUser` (đã có sẵn Email, PasswordHash, PhoneNumber…), thêm `FullName`, `AccountStatus`, `CreatedAt` | [7](Models/ThucThe.cs#L7) |
| `ApplicationRole` | VAI_TRO | Vai trò. Kế thừa `IdentityRole`, thêm `Description` (mô tả) | [29](Models/ThucThe.cs#L29) |
| `CustomerProfile` | KHACH_HANG | Thông tin riêng của khách: ngày sinh, giới tính, ngày đăng ký. Khóa chính `MaND` cũng là khóa ngoại tới NGUOI_DUNG | [41](Models/ThucThe.cs#L41) |
| `StaffProfile` | NHAN_VIEN | Thông tin riêng của nhân viên: chức vụ, ngày vào làm, trạng thái làm việc. Khóa giống KHACH_HANG | [54](Models/ThucThe.cs#L54) |
| `Province` | TINH_THANH | Tỉnh/thành | [69](Models/ThucThe.cs#L69) |
| `Ward` | PHUONG_XA | Phường/xã, thuộc một tỉnh/thành | [84](Models/ThucThe.cs#L84) |
| `Country` | QUOC_GIA | Quốc gia của nhà cung cấp | [100](Models/ThucThe.cs#L100) |
| `PaymentMethod` | PHUONG_THUC_TT | Phương thức thanh toán: 1 = COD, 2 = chuyển khoản (chỉ còn ở đơn cũ) | [112](Models/ThucThe.cs#L112) |
| `ProductCategory` | NHOM_SAN_PHAM | Nhóm sản phẩm (Gốm sứ, Đồ gỗ…) | [139](Models/ThucThe.cs#L139) |
| `Supplier` | NHA_CUNG_CAP | Nhà cung cấp, gắn với quốc gia và phường/xã | [151](Models/ThucThe.cs#L151) |
| `Material` | CHAT_LIEU | Chất liệu (Gỗ hương, Tre…) | [180](Models/ThucThe.cs#L180) |
| `UsagePurpose` | MUC_DICH | Mục đích (Quà tặng, Trang trí…) | [192](Models/ThucThe.cs#L192) |
| `Product` | SAN_PHAM | Sản phẩm | [204](Models/ThucThe.cs#L204) |
| `ProductImage` | HINH_ANH | Ảnh sản phẩm (`IsPrimary` = ảnh chính) | [267](Models/ThucThe.cs#L267) |
| `ProductMaterial` | LAM_TU | Bảng nối sản phẩm ↔ chất liệu (nhiều–nhiều) | [279](Models/ThucThe.cs#L279) |
| `ProductPurpose` | PHU_HOP | Bảng nối sản phẩm ↔ mục đích | [287](Models/ThucThe.cs#L287) |
| `ProductSupplier` | CUNG_CAP | Bảng nối sản phẩm ↔ nhà cung cấp | [295](Models/ThucThe.cs#L295) |
| `CustomerOrder` | DON_HANG | Đơn hàng. `CustomerId` = khách đặt, `StaffId` = nhân viên xử lý gần nhất (có thể trống). `DisplayCode` = mã hiển thị (vd `DH00012`), tạo từ `Id`, **không phải cột** | [303](Models/ThucThe.cs#L303) |
| `OrderItem` | CHI_TIET_DON_HANG | Từng dòng trong đơn: sản phẩm, số lượng, **tên và đơn giá tại lúc mua** | [335](Models/ThucThe.cs#L335) |
| `Payment` | THANH_TOAN | Thanh toán của đơn (1 đơn – 1 thanh toán) | [349](Models/ThucThe.cs#L349) |
| `Shipment` | GIAO_HANG | Giao hàng: người nhận, SĐT, số nhà, phường/xã, phí, mã vận đơn | [369](Models/ThucThe.cs#L369) |

**Vì sao `OrderItem` lưu cả `ProductName` và `UnitPrice`?** Vì giá và tên sản phẩm có thể thay đổi sau này. Đơn hàng cũ phải giữ đúng giá **tại thời điểm mua**, giống hóa đơn giấy.

**Vì sao `Price`, `Stock`, `Status` của `Product` có `[ConcurrencyCheck]`?** Đây là cơ chế chống **2 người sửa cùng lúc** (concurrency). Khi ghi, EF thêm điều kiện `WHERE SoLuongTon = giá trị lúc đọc`. Nếu 2 người cùng đặt mua món cuối cùng, người lưu sau không khớp điều kiện nên bị báo lỗi, tồn kho không bị âm. Cách này dùng chính các cột của ERD, không cần thêm cột phiên bản.

**`CustomerOrder` có `[ConcurrencyCheck]` ở `Status` và `Total`, `Payment` có ở `Status`.** Nếu khách bấm hủy đúng lúc nhân viên xác nhận đơn, chỉ người lưu trước thành công. Người lưu sau thấy thông báo xem lại đơn, và dữ liệu không bị ghi đè.

### 5.3. Các lớp "Input" (dữ liệu form, KHÔNG lưu database)

Chúng chỉ dùng để nhận dữ liệu người dùng gõ vào form và kiểm tra hợp lệ. Thông báo lỗi tiếng Việt được viết sẵn ở `ErrorMessage`:

| Lớp | Form | Dòng |
|---|---|---|
| `LoginInput` | Đăng nhập | [569](Models/ThucThe.cs#L569) |
| `RegisterInput` | Đăng ký (có `[Compare]` kiểm tra nhập lại mật khẩu khớp) | [586](Models/ThucThe.cs#L586) |
| `ProfileInput` | Sửa hồ sơ (họ tên, SĐT, ngày sinh, giới tính) | [627](Models/ThucThe.cs#L627) |
| `ChangePasswordInput` | Đổi mật khẩu | [507](Models/ThucThe.cs#L507) |
| `CustomerInput` | Thông tin giao hàng khi đặt (có chọn tỉnh/thành, phường/xã) | [400](Models/ThucThe.cs#L400) |
| `ProductInput` | Form thêm/sửa sản phẩm của admin (có cả file ảnh `IFormFile` và mã kiểm tra `Fingerprint`) | [434](Models/ThucThe.cs#L434) |
| `CreateUserInput` | Admin tạo tài khoản | [527](Models/ThucThe.cs#L527) |
| `SupplierInput` | Form nhà cung cấp (nằm ở cuối file controller) | [1308](Controllers/QuanTriController.cs#L1308) |

**Vì sao tách lớp Input riêng mà không dùng thẳng lớp `Product`?** Để người dùng chỉ gửi được đúng các trường cho phép. Nếu dùng thẳng lớp thực thể, kẻ xấu có thể gửi thêm trường ẩn (ví dụ `Stock=99999`). Lỗi này gọi là **over-posting**.

### 5.4. Lớp phụ

- `CartItem` ([260](Models/ThucThe.cs#L260)): một dòng trong giỏ hàng (sản phẩm + số lượng + thành tiền). Không lưu database.
- `ShopRules` ([498](Models/ThucThe.cs#L498)): quy tắc phí ship. **Đơn từ 1.000.000₫ miễn phí giao hàng, dưới mức đó phí 30.000₫.**
- `InputRules` ([562](Models/ThucThe.cs#L562)): mẫu kiểm tra số điện thoại (biểu thức chính quy – Regex) dùng chung cho mọi form.
- `AddressText` ([128](Models/ThucThe.cs#L128)): ghép số nhà + phường/xã + tỉnh/thành thành địa chỉ đầy đủ để hiển thị.

---

## 6. Database — EF Core, DbContext, tên bảng tiếng Việt

### 6.1. EF Core là gì? (rất hay bị hỏi)

**ORM** (Object-Relational Mapping) = công cụ "phiên dịch" giữa **đối tượng C#** và **bảng SQL**. Thay vì viết SQL tay:

```sql
SELECT TOP 9 * FROM SAN_PHAM WHERE TrangThaiSP = N'Active' AND GiaBan <= 500000 ORDER BY GiaBan
```

ta viết C#:

```csharp
db.Products.Where(p => p.Status == "Active" && p.Price <= 500000).OrderBy(p => p.Price).Take(9).ToListAsync();
```

EF Core tự dịch ra câu SQL ở trên. Cách viết `Where`, `OrderBy`, `Select`… này gọi là **LINQ**.

**Lợi ích:** code gọn; kiểm tra lỗi ngay lúc biên dịch; **tự chống SQL Injection** (vì EF luôn dùng tham số, không ghép chuỗi).

### 6.2. ApplicationDbContext — "cầu nối" với database

File: [DuLieu/ApplicationDbContext.cs](DuLieu/ApplicationDbContext.cs)

```csharp
public sealed class ApplicationDbContext(...) : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Product> Products => Set<Product>();   // db.Products ≈ bảng SAN_PHAM
    public DbSet<CustomerOrder> Orders => ...;           // db.Orders   ≈ bảng DON_HANG
    ...
```

- Kế thừa `IdentityDbContext` → tự có các bảng tài khoản, vai trò của Identity.
- Mỗi `DbSet<T>` = một bảng. Controller viết `db.Products...` là đang làm việc với bảng sản phẩm.
- Hàm `OnModelCreating` cấu hình thêm những gì Data Annotations không nói được:
  - `HasPrecision(18, 2)`: kiểu tiền `decimal(18,2)` (18 chữ số, 2 số lẻ).
  - `HasKey(x => new { x.ProductId, x.MaterialId })`: **khóa chính kép** cho bảng nối.
  - `CustomerProfile` và `StaffProfile`: khóa chính `MaND` **đồng thời là khóa ngoại** tới NGUOI_DUNG (`HasOne(...).WithOne(...)`, quan hệ 1–1).
  - `HasIndex(x => x.OrderId).IsUnique()` trên thanh toán và giao hàng: **mỗi đơn chỉ có một** thanh toán, một lần giao.
  - `OnDelete(DeleteBehavior.Restrict)`: **không cho xóa** sản phẩm đã nằm trong đơn hàng (giữ lịch sử); tương tự với tỉnh/thành còn phường/xã, quốc gia còn nhà cung cấp.
  - `OnDelete(DeleteBehavior.Cascade)`: xóa tài khoản thì **xóa luôn** dòng KHACH_HANG / NHAN_VIEN của nó.
  - `HasData(...)`: tạo sẵn 2 phương thức thanh toán với mã cố định.
  - Cuối cùng gọi `LuocDoTiengViet.Apply(b)` để đổi tên bảng/cột sang tiếng Việt.

### 6.3. LuocDoTiengViet — tên bảng tiếng Việt theo ERD

File: [DuLieu/LuocDoTiengViet.cs](DuLieu/LuocDoTiengViet.cs)

Trong C#, lớp vẫn tên tiếng Anh (`Product`, `Price`), nhưng trong SQL Server bảng/cột tên tiếng Việt (`SAN_PHAM`, `GiaBan`). File này chứa bảng ánh xạ:

```csharp
Map<Product>("Products", "SAN_PHAM", ("Id", "MaSP"), ("Name", "TenSP"), ("Price", "GiaBan"), ...)
//   lớp C#    tên cũ     tên mới      thuộc tính → cột
```

- Hàm `Apply`: báo cho EF Core dùng tên mới (`ToTable`, `HasColumnName`).
- Hàm `UpgradeSql`: sinh câu lệnh `sp_rename` để đổi tên database cũ (đã tạo bằng tên tiếng Anh) sang tiếng Việt **mà không mất dữ liệu**.

**Nếu cô hỏi "sao code tiếng Anh mà database tiếng Việt?":** "Em đặt tên lớp theo quy ước tiếng Anh của C#, còn tên bảng/cột trong database em ánh xạ sang tiếng Việt cho khớp ERD bằng Fluent API (`ToTable`, `HasColumnName`) trong `OnModelCreating`."

**Bảng đối chiếu đầy đủ:**

| Bảng | Cột |
|---|---|
| NGUOI_DUNG | MaND, HoTen, Email, TenDangNhap, MatKhauHash, SDT, TrangThaiTK, NgayTaoTK, KhoaDen (+ các cột kỹ thuật của Identity) |
| VAI_TRO | MaVaiTro, TenVaiTro, MoTaVaiTro |
| NGUOI_DUNG_VAI_TRO | MaND, MaVaiTro |
| KHACH_HANG | MaND, NgaySinh, GioiTinh, NgayDangKy |
| NHAN_VIEN | MaND, ChucVu, NgayVaoLam, TrangThaiLV |
| TINH_THANH | MaTinh, TenTinh, LoaiDonViTinh |
| PHUONG_XA | MaPhuong, MaTinh, TenPhuong, LoaiDonViPhuong |
| QUOC_GIA | MaQG, TenQG, MaISO |
| NHOM_SAN_PHAM | MaNhom, TenNhom, MoTaNhom |
| CHAT_LIEU | MaChatLieu, TenChatLieu, MoTaChatLieu |
| MUC_DICH | MaMucDich, TenMucDich, MoTaMucDich |
| NHA_CUNG_CAP | MaNCC, TenNCC, SDTNCC, EmailNCC, DiaChiNCC, GhiChuNCC, MaQG, MaPhuong |
| SAN_PHAM | MaSP, MaNhom, TenSP, MoTaSP, GiaBan, SoLuongTon, KichThuoc, TrongLuong, XuatXu, TrangThaiSP, NgayTaoSP |
| HINH_ANH | MaHinh, MaSP, DuongDan, LaAnhChinh, ThuTu |
| LAM_TU / PHU_HOP / CUNG_CAP | (MaSP, MaChatLieu) / (MaSP, MaMucDich) / (MaSP, MaNCC) |
| DON_HANG | MaDH, MaND, MaNV, NgayDat, TongTien, TrangThaiDH, GhiChuDH |
| CHI_TIET_DON_HANG | MaCTDH, MaDH, MaSP, TenSP, SoLuong, DonGia |
| PHUONG_THUC_TT | MaPT, TenPT, MoTaPT |
| THANH_TOAN | MaTT, MaDH, MaPT, SoTien, TrangThaiTT, NgayTT, MaGiaoDich |
| GIAO_HANG | MaGiao, MaDH, MaPhuong, TenNguoiNhan, SDTNhan, DiaChiGiao, PhiVanChuyen, MaVanDon, TrangThaiGiao, NgayGui, NgayNhan |

Tổng cộng **22 bảng nghiệp vụ**. Identity tạo thêm 4 bảng phụ mà bài không dùng trực tiếp: NGUOI_DUNG_QUYEN, VAI_TRO_QUYEN, NGUOI_DUNG_DANG_NHAP, NGUOI_DUNG_TOKEN.

### 6.4. KhoiTaoDuLieu — tự tạo database và dữ liệu mẫu

File: [DuLieu/KhoiTaoDuLieu.cs](DuLieu/KhoiTaoDuLieu.cs). Chạy mỗi lần web khởi động:

1. Nếu database cũ dùng tên tiếng Anh → đổi tên sang tiếng Việt (`LuocDoTiengViet.UpgradeSql`).
2. `EnsureCreatedAsync()`: **chưa có database thì tạo** toàn bộ bảng theo model. Có rồi thì bỏ qua.
3. `NangCapErd.RunAsync` ([NangCapErd.cs:275](DuLieu/NangCapErd.cs#L275)): sửa database của phiên bản trước cho khớp ERD bằng T-SQL. Thêm bảng/cột còn thiếu, đổi phương thức thanh toán từ cột chữ sang khóa ngoại, bỏ những phần ERD không có. Tất cả nằm trong một transaction.
4. Tạo 3 vai trò `Admin`, `Employee`, `Customer` nếu chưa có.
5. Tạo tài khoản admin từ `appsettings.json` (`InitialAdmin:Email` / `Password`) nếu chưa có, kèm dòng NHAN_VIEN.
6. Thêm quốc gia, 34 tỉnh/thành và vài phường/xã mẫu mỗi tỉnh (`DuLieuDiaChi.SeedAsync`).
7. Thêm 25 sản phẩm mẫu thuộc 6 nhóm (6 sản phẩm ban đầu + 19 sản phẩm mở rộng) nếu chưa có. Sản phẩm mẫu nào từng có tên và ảnh không khớp, hoặc ảnh không rõ nguồn, thì được sửa lại tên, ảnh, mô tả, nhóm, chất liệu (`FixMislabeledProductsAsync`); quản trị đã tự đổi tên hoặc ảnh thì giữ nguyên.

Chạy lại nhiều lần **không bị nhân đôi dữ liệu**, vì bước nào cũng kiểm tra "đã có chưa" trước khi thêm. Tính chất này gọi là **idempotent**.

**Vì sao không dùng Migration?** Dự án dùng `EnsureCreated` cho đơn giản: chỉ cần chạy là có database, không phải gõ lệnh migration. Nhược điểm: `EnsureCreated` không tự cập nhật bảng khi model thay đổi, nên phần nâng cấp được viết tay bằng T-SQL trong `NangCapErd.cs`.

### 6.5. Dữ liệu lấy về và ghi xuống thế nào

**Đọc:**
```csharp
var product = await db.Products
    .AsNoTracking()                  // chỉ đọc để hiển thị → nhanh hơn
    .Include(p => p.Images)          // lấy kèm ảnh (JOIN bảng HINH_ANH)
    .FirstOrDefaultAsync(p => p.Id == id);   // lấy 1 dòng, không có thì null
```

**Ghi:**
```csharp
db.Orders.Add(order);                // đánh dấu "sẽ thêm"
product.Stock -= 1;                  // sửa thuộc tính → EF tự nhận biết "đã thay đổi"
await db.SaveChangesAsync();         // LÚC NÀY mới thật sự chạy INSERT / UPDATE xuống SQL Server
```

**`async` / `await` là gì?** Khi chờ database trả lời, server không đứng im mà đi phục vụ người khác. Nhờ vậy web chịu được nhiều người dùng cùng lúc hơn.

---

## 7. Controllers — từng chức năng làm gì

**Mẫu chung của một controller:**

```csharp
public sealed class GioHangController(ApplicationDbContext db, ...) : Controller   // db được "tiêm" vào tự động
{
    public async Task<IActionResult> Index() { ... return View(items); }           // trả về trang HTML
    [HttpPost, ValidateAntiForgeryToken]                                            // chỉ nhận POST, kiểm tra token chống giả mạo
    public async Task<IActionResult> Them(...) { ... return RedirectToAction(...); } // xử lý xong thì chuyển trang
}
```

**Các kiểu trả về thường gặp:**

| Lệnh | Nghĩa |
|---|---|
| `View(model)` | Hiển thị file `.cshtml` cùng tên action, kèm dữ liệu |
| `RedirectToAction("Index")` | Chuyển trình duyệt sang trang khác |
| `NotFound()` | Lỗi 404 – không tìm thấy |
| `BadRequest()` | Lỗi 400 – dữ liệu gửi lên sai |
| `Challenge()` | Bắt đăng nhập |

**Cách truyền thông tin sang View:**

| Cách | Dùng khi |
|---|---|
| `View(model)` + `@model` trong view | Dữ liệu chính của trang (cách chuẩn nhất) |
| `ViewBag.Xxx = ...` | Vài dữ liệu phụ (danh sách cho ô chọn, từ khóa tìm kiếm…) |
| `TempData["Notice"] = "..."` | Thông báo **sống qua 1 lần chuyển trang** (vd "Đặt hàng thành công!") — hiển thị ở `_Layout` |

**Kiểm tra quyền:**

| Thuộc tính | Nghĩa |
|---|---|
| `[Authorize]` | Phải đăng nhập |
| `[Authorize(Roles = "Admin")]` | Phải là Admin |
| `[Authorize(Roles = "Admin,Employee")]` | Admin **hoặc** nhân viên |
| `[AllowAnonymous]` | Ai cũng vào được |

---

### 7.1. CuaHangController — cửa hàng

File: [Controllers/CuaHangController.cs](Controllers/CuaHangController.cs)

**`Index` — Trang chủ: tìm kiếm, lọc, sắp xếp, phân trang** ([dòng 22](Controllers/CuaHangController.cs#L22))

1. Tham số (`q`, `category`, `minPrice`, `sort`, `page`…) **tự lấy từ URL** (gọi là **Model Binding**). Ví dụ `/?category=Gốm sứ&sort=price_asc&page=2`.
2. Bắt đầu với "sản phẩm đang bán": `db.Products.Where(p => p.Status == "Active")`.
3. Người dùng chọn bộ lọc nào thì **nối thêm** `Where` đó: tìm theo tên/mô tả, nhóm, chất liệu, mục đích, khoảng giá, còn hàng. Đến đây **chưa chạy SQL**; EF chỉ đang "ghép" câu truy vấn.
4. Sắp xếp bằng `switch`: mới nhất / giá tăng / giá giảm / tên A–Z.
5. `CountAsync()` đếm tổng số sản phẩm → tính tổng số trang (9 sản phẩm/trang). `Math.Clamp` giữ số trang trong khoảng hợp lệ (gõ `page=999` thì về trang cuối).
6. `Skip((page-1)*9).Take(9)` → **phân trang**: bỏ qua các trang trước, lấy 9 cái.
7. Gói tất cả vào `ShopIndexViewModel` → `return View(model)`.

**`SanPham(id)` — Chi tiết sản phẩm** ([dòng 104](Controllers/CuaHangController.cs#L104))

- Lấy sản phẩm kèm nhóm, ảnh, chất liệu, mục đích. Không có hoặc đang ẩn → 404.
- Lấy tối đa 4 **sản phẩm liên quan** (cùng nhóm, ưu tiên còn hàng).
- Gói vào `ProductDetailViewModel` → `return View(...)`.

---

### 7.2. GioHangController — giỏ hàng và đơn hàng của khách

File: [Controllers/GioHangController.cs](Controllers/GioHangController.cs)

**Giỏ hàng lưu ở đâu?** Trong **Session** (bộ nhớ phía server), không lưu database. Giỏ là một `Dictionary<int, int>` (mã sản phẩm → số lượng), được chuyển thành chuỗi JSON để cất vào session:

```csharp
private Dictionary<int, int> Cart => ... JsonSerializer.Deserialize(...)   // đọc giỏ
private void SaveCart(...) => HttpContext.Session.SetString("cart", JsonSerializer.Serialize(cart));  // lưu giỏ
```

Nhờ vậy **chưa đăng nhập vẫn thêm được vào giỏ**; chỉ lúc đặt hàng mới bắt đăng nhập.

| Action | Làm gì | Dòng |
|---|---|---|
| `Index` | Xem giỏ. `LoadCartAsync` ([34](Controllers/GioHangController.cs#L34)) đọc lại giá và tồn kho **mới nhất từ database** (giỏ chỉ lưu mã và số lượng). Món thiếu hàng bị giảm số lượng, món hết hàng hoặc ngừng bán bị bỏ ra, và trang báo cho khách biết | [72](Controllers/GioHangController.cs#L72) |
| `Them` | Thêm vào giỏ. Không vượt tồn kho, tối đa 20 cái/món | [82](Controllers/GioHangController.cs#L82) |
| `CapNhat` | Sửa số lượng; nhập 0 = xóa | [108](Controllers/GioHangController.cs#L108) |
| `Xoa` / `XoaHet` | Xóa 1 món / xóa hết | [131](Controllers/GioHangController.cs#L131) |
| `DatHang` (GET) | Trang điền thông tin giao hàng; điền sẵn tên, SĐT từ tài khoản và **địa chỉ của lần giao hàng gần nhất** | [151](Controllers/GioHangController.cs#L151) |
| **`DatHang` (POST)** | **ĐẶT HÀNG** — xem kỹ ở [phần 9.1](#91-đặt-hàng--quan-trọng-nhất) | [182](Controllers/GioHangController.cs#L182) |
| `DonHang` | Danh sách đơn của tôi, lọc theo trạng thái | [320](Controllers/GioHangController.cs#L320) |
| `ChiTietDonHang` | Chi tiết 1 đơn (chỉ xem được **đơn của chính mình**, đơn người khác → 404) | [338](Controllers/GioHangController.cs#L338) |
| `HuyDon` | Khách tự hủy — chỉ khi đơn còn "Chờ xác nhận" và chưa thanh toán. Nhân viên vừa xử lý đơn đúng lúc đó thì báo khách xem lại | [363](Controllers/GioHangController.cs#L363) |
| `DatLai` | Mua lại: bỏ các món của đơn cũ vào giỏ (chỉ món còn bán, còn hàng) | [394](Controllers/GioHangController.cs#L394) |

---

### 7.3. TaiKhoanController — tài khoản

File: [Controllers/TaiKhoanController.cs](Controllers/TaiKhoanController.cs). Hai dịch vụ của Identity được tiêm vào:
- `UserManager` (`users`): tạo / sửa / tìm tài khoản, đổi mật khẩu, gán vai trò.
- `SignInManager` (`signIn`): đăng nhập, đăng xuất (tạo / xóa cookie).

| Action | Làm gì | Dòng |
|---|---|---|
| `DangNhap` (POST) | `PasswordSignInAsync(email, mật khẩu, false, true)`; tham số cuối `true` = **bật khóa khi sai nhiều lần**. Thành công → về trang trước đó (`returnUrl`) | [25](Controllers/TaiKhoanController.cs#L25) |
| `DangKy` (POST) | Kiểm tra form → `users.CreateAsync(user, password)` (**tự băm mật khẩu**) → gán vai trò `Customer` → tạo dòng KHACH_HANG → đăng nhập luôn | [57](Controllers/TaiKhoanController.cs#L57) |
| `DangXuat` | Xóa cookie đăng nhập. Là POST để trang lạ không đăng xuất mình được | [88](Controllers/TaiKhoanController.cs#L88) |
| `HoSo` | Xem/sửa họ tên, SĐT (bảng NGUOI_DUNG) và ngày sinh, giới tính (bảng KHACH_HANG) | [98](Controllers/TaiKhoanController.cs#L98) |
| `DoiMatKhau` | `ChangePasswordAsync` (phải đúng mật khẩu cũ) → `RefreshSignInAsync` làm mới cookie | [156](Controllers/TaiKhoanController.cs#L156) |
| `RedirectToLocal` | Chỉ cho chuyển về **địa chỉ nội bộ** (`Url.IsLocalUrl`) → chống **Open Redirect** (kẻ xấu gửi link đăng nhập rồi đẩy nạn nhân sang web lừa đảo) | [178](Controllers/TaiKhoanController.cs#L178) |

**`ModelState.IsValid`** là gì? Sau khi Model Binding đổ dữ liệu form vào lớp Input, MVC kiểm tra các `[Required]`, `[Range]`, `[EmailAddress]`… Có lỗi thì `IsValid = false` → trả lại form kèm thông báo lỗi.

---

### 7.4. NhanVienController — nhân viên xử lý đơn

File: [Controllers/NhanVienController.cs](Controllers/NhanVienController.cs). Có `[Authorize(Roles = "Admin,Employee")]`.

| Action | Làm gì | Dòng |
|---|---|---|
| `DonHang` | Danh sách mọi đơn; tìm theo mã đơn (`DH00012` hoặc `12`) / tên khách / SĐT; lọc trạng thái | [15](Controllers/NhanVienController.cs#L15) |
| `ChiTietDonHang` | Chi tiết đơn (in phiếu được) | [42](Controllers/NhanVienController.cs#L42) |
| `CapNhatTrangThai` | Đổi trạng thái đơn theo quy tắc của `OrderWorkflow` (phần 9.2). Giao thành công thì ghi ngày nhận; đơn COD tự chuyển "Đã thanh toán" | [60](Controllers/NhanVienController.cs#L60) |
| `CapNhatVanChuyen` | Nhập mã vận đơn, sửa phí ship → **tính lại tổng tiền**. **Chỉ đổi phí được khi đơn còn "Chờ xác nhận"** và chưa thu tiền, bắt buộc ghi lý do (ghi thêm vào `GhiChuDH` bằng lớp `OrderNote`), khách thấy lý do ở trang theo dõi đơn | [107](Controllers/NhanVienController.cs#L107) |
| `XacNhanThanhToan` | Xác nhận đã nhận chuyển khoản (cho các đơn cũ dùng chuyển khoản; hiện tại khi đặt hàng chỉ còn COD) | [166](Controllers/NhanVienController.cs#L166) |

Mỗi lần cập nhật đơn, `MarkHandledByMeAsync` ([207](Controllers/NhanVienController.cs#L207)) ghi mã người đang đăng nhập vào `DON_HANG.MaNV`, nên biết ai xử lý đơn gần nhất. Hàm này cũng buộc EF ghi lại dòng `DON_HANG`, nhờ đó trạng thái và tổng tiền luôn được so lại, kể cả khi chỉ đổi mã vận đơn.

Ba action cập nhật đều lưu qua `SaveOrderAsync` ([dòng 192](Controllers/NhanVienController.cs#L192)): đơn vừa bị người khác đổi thì không lưu gì và hiện `XuLyDonHang.ConflictMessage`.

---

### 7.5. QuanTriController — quản trị

File: [Controllers/QuanTriController.cs](Controllers/QuanTriController.cs). Có `[Authorize(Roles = "Admin")]` → **chỉ Admin vào được**.

**Bảng điều khiển** — `Index` ([23](Controllers/QuanTriController.cs#L23)): đếm số sản phẩm, đơn, đơn chờ xử lý, doanh thu (chỉ tính đơn **đã thanh toán và không bị hủy**), số khách, số nhân viên, sản phẩm sắp hết hàng (tồn < 5), 8 đơn mới nhất.

**Quản lý sản phẩm:**

| Action | Làm gì | Dòng |
|---|---|---|
| `DanhSachSanPham` | Danh sách; lọc theo tên, trạng thái, nhóm, sắp hết hàng | [56](Controllers/QuanTriController.cs#L56) |
| `SanPham(id)` | Form thêm (id rỗng) hoặc sửa | [80](Controllers/QuanTriController.cs#L80) |
| **`LuuSanPham`** | Lưu sản phẩm, xem chi tiết bên dưới | [118](Controllers/QuanTriController.cs#L118) |
| `XoaSanPham` | Sản phẩm **đã có trong đơn hàng → chỉ ẩn**, không xóa (giữ lịch sử đơn). Chưa ai mua → xóa thật, xóa cả file ảnh đã tải lên | [259](Controllers/QuanTriController.cs#L259) |
| `DoiTrangThaiSanPham` | Ẩn ↔ hiện | [284](Controllers/QuanTriController.cs#L284) |
| `DatAnhChinh` / `XoaAnh` | Chọn ảnh chính / xóa ảnh (xóa ảnh chính thì ảnh kế tiếp thành ảnh chính) | [297](Controllers/QuanTriController.cs#L297) |

**`LuuSanPham` làm gì, theo thứ tự:**
1. Kiểm tra nhóm sản phẩm có tồn tại.
2. Kiểm tra ảnh tải lên: **≤ 5 MB**, đuôi `.jpg/.jpeg/.png/.webp`, **và đọc 12 byte đầu của file** xem có đúng là ảnh thật không (`IsImageAsync` — [dòng 1283](Controllers/QuanTriController.cs#L1283)). Kỹ thuật này gọi là kiểm tra "magic number": file JPG luôn bắt đầu bằng `FF D8 FF`, PNG bắt đầu bằng `89 50 4E 47…`. Nhờ vậy, đổi tên file `virus.exe` thành `virus.jpg` vẫn bị chặn.
3. Chất liệu được gõ tự do, cách nhau bằng dấu phẩy ("Tre, vải lụa"), tối đa 10 chất liệu. `ParseMaterialNames` tách chuỗi, bỏ trùng; `ResolveMaterialsAsync` dùng lại chất liệu đã có hoặc tạo mới.
4. Lưu file ảnh vào `wwwroot/images/products/` với **tên ngẫu nhiên GUID** (không dùng tên gốc → tránh trùng tên và tránh tên file độc hại).
5. Gán dữ liệu từ form vào `Product`, cập nhật các liên kết chất liệu / mục đích / nhà cung cấp.
6. `SaveChangesAsync()`.

**Chống ghi đè tồn kho:** form gửi kèm `Fingerprint` (ô ẩn), là mã kiểm tra nội dung sản phẩm lúc mở trang, tính bằng code chứ không lưu trong database. Khi lưu, nếu mã tính lại đã khác thì có đơn hàng mới hoặc người khác vừa sửa. Chương trình không lưu, hiện số tồn mới nhất và yêu cầu kiểm tra lại (`ReportProductConflict` — [dòng 245](Controllers/QuanTriController.cs#L245)).

**Danh mục phụ:** Thêm / sửa / xóa. Quy tắc chung: **đang được dùng thì không cho xóa**; tên trùng hoặc quá dài thì không lưu và báo lý do.

| Action | Quản lý gì | Dòng |
|---|---|---|
| `NhomSanPham` | Nhóm sản phẩm | [339](Controllers/QuanTriController.cs#L339) |
| `ChatLieu` / `MucDichSuDung` | Chất liệu / mục đích sử dụng (dùng chung `ThemDanhMuc`, `SuaDanhMuc`, `XoaDanhMuc`) | [401](Controllers/QuanTriController.cs#L401) |
| `NhaCungCap` | Nhà cung cấp, kèm quốc gia và phường/xã | [526](Controllers/QuanTriController.cs#L526) |
| `TinhThanh` | Tỉnh/thành và phường/xã | [626](Controllers/QuanTriController.cs#L626) |
| `QuocGia` | Quốc gia | [775](Controllers/QuanTriController.cs#L775) |
| `PhuongThucThanhToan` | Chỉ **sửa** tên và mô tả, không thêm/xóa vì mã được dùng cố định trong code | [843](Controllers/QuanTriController.cs#L843) |

**Tài khoản:**

| Action | Làm gì | Dòng |
|---|---|---|
| `NguoiDung` | Danh sách, tìm, lọc theo vai trò | [902](Controllers/QuanTriController.cs#L902) |
| `TaoNguoiDung` | Tạo tài khoản nhân viên / khách / admin | [937](Controllers/QuanTriController.cs#L937) |
| `DatVaiTro` | Đổi vai trò. **Admin không thể tự gỡ quyền admin của mình** (tránh mất quyền quản trị). `UpdateSecurityStampAsync` làm phiên đăng nhập cũ của người đó hết hiệu lực ở lần Identity kiểm tra cookie kế tiếp (web đặt 1 phút một lần trong `Program.cs`, mặc định của Identity là 30 phút), nên họ phải đăng nhập lại để nhận quyền mới | [978](Controllers/QuanTriController.cs#L978) |
| `KhoaTaiKhoan` | Khóa / mở khóa. Khóa = đặt `LockoutEnd` = vô hạn và ghi `TrangThaiTK` = "Đã khóa". **Không tự khóa chính mình** | [1014](Controllers/QuanTriController.cs#L1014) |
| `SuaNhanVien` | Sửa chức vụ, trạng thái làm việc của nhân viên. Chọn "Đã nghỉ" thì **khóa luôn tài khoản**, đổi lại "Đang làm việc" thì mở khóa | [1066](Controllers/QuanTriController.cs#L1066) |

Khi tạo tài khoản hoặc đổi vai trò, `ApplyProfilesAsync` ([1110](Controllers/QuanTriController.cs#L1110)) tạo dòng KHACH_HANG hoặc NHAN_VIEN tương ứng. Nhân viên bị chuyển thành khách thì ghi "Đã nghỉ", không xóa dòng, để giữ lịch sử xử lý đơn.

**Thống kê** — `BaoCao` ([1127](Controllers/QuanTriController.cs#L1127)):
- Chọn **năm / quý / tháng** → tính ngày bắt đầu, ngày kết thúc.
- Thời gian lưu trong DB theo **giờ UTC** (giờ quốc tế), nên phải đổi mốc đầu kỳ, cuối kỳ sang UTC trước khi so sánh.
- Chọn cả quý và tháng thì lấy theo **tháng**.
- Doanh thu = tổng tiền các đơn **đã thanh toán, không bị hủy**, tính theo **ngày thu tiền** (`NgayTT`), tách riêng tiền hàng và phí giao. Đơn đặt 31/12 mà thu tiền 05/01 thì thuộc tháng 1, nên doanh thu tháng 12 đã in không bị đổi.
- **Top 10 sản phẩm bán chạy**: `GroupBy` theo sản phẩm, `Sum` số lượng và doanh số, sắp xếp giảm dần. Bảng này tính **mọi đơn chưa hủy** và không gồm phí giao, nên tổng của nó không nhất thiết bằng doanh thu.
- Đếm số đơn theo từng trạng thái.
- **Biểu đồ cột**: gọi stored procedure `usp_DoanhThuTheoKy`. Xem năm hoặc quý thì mỗi cột là một tháng, xem tháng thì mỗi cột là một ngày. Cột vẽ bằng HTML và CSS, không dùng thư viện. Danh sách đơn thu tiền đọc view `vw_DonThuTien`.

---

### 7.6. TrangChuController

File: [Controllers/TrangChuController.cs](Controllers/TrangChuController.cs)
- `Loi`: trang báo lỗi chung.
- `NguonAnh` (liên kết ở chân trang): đọc file `credits.json` → hiển thị tác giả, giấy phép và liên kết gốc của các ảnh sản phẩm đang dùng cùng ảnh lớn ở trang chủ. Ảnh lấy từ Wikimedia Commons, giấy phép CC BY bắt buộc ghi nguồn tác giả.

---

### 7.7. XuLyDonHang / OrderWorkflow — quy tắc đơn hàng

File: [DuLieu/XuLyDonHang.cs](DuLieu/XuLyDonHang.cs)

- `CancelAsync`: hủy đơn = **cộng trả lại tồn kho** + đổi trạng thái đơn, giao hàng, thanh toán thành "Đã hủy". Dùng chung cho khách hủy và nhân viên hủy (viết một chỗ, dùng hai nơi).
- `OrderWorkflow`: các trạng thái và **luật chuyển trạng thái**, xem [phần 9.2](#92-trạng-thái-đơn-hàng).

### 7.8. ThongBaoLoiTiengViet

File: [DuLieu/ThongBaoLoiTiengViet.cs](DuLieu/ThongBaoLoiTiengViet.cs). Identity mặc định báo lỗi tiếng Anh ("Passwords must have at least one digit"). Lớp này **ghi đè (override)** từng hàm để trả về tiếng Việt. Được đăng ký ở `Program.cs` bằng `.AddErrorDescriber<...>()`.

---

## 8. Views — giao diện Razor

### 8.1. Cú pháp Razor cơ bản

File `.cshtml` = HTML + C#. Dấu `@` chuyển sang C#:

```cshtml
@model ShopIndexViewModel                          @* khai báo kiểu dữ liệu trang nhận từ controller *@

<span>@Model.TotalCount sản phẩm</span>             @* in giá trị ra HTML *@

@foreach (var p in Model.Products) {               @* vòng lặp: mỗi sản phẩm 1 thẻ *@
    <article class="product-card">
        <a asp-action="SanPham" asp-route-id="@p.Id">@p.Name</a>
        <strong>@p.Price.ToString("N0")₫</strong>   @* N0 = định dạng 485,000 *@
    </article>
}

@if (Model.Products.Count == 0) { <div>Không tìm thấy sản phẩm</div> }
```

**Razor tự mã hóa HTML (HTML encoding).** Nếu ai đó đặt tên `<script>alert(1)</script>` thì trang chỉ hiện ra đúng dòng chữ đó, không chạy script. Nhờ vậy **chống được tấn công XSS**.

### 8.2. Tag Helper — thuộc tính `asp-...`

| Tag helper | Ý nghĩa |
|---|---|
| `asp-controller="GioHang" asp-action="Them"` | Tự sinh đường dẫn `/GioHang/Them` |
| `asp-route-id="@p.Id"` | Thêm tham số → `/CuaHang/SanPham/5` |
| `asp-for="Email"` | Nối ô nhập với thuộc tính `Email` của model: tự đặt `name`, `value`, kiểu ô (email/password) |
| `asp-validation-summary="All"` | Chỗ hiện danh sách lỗi của form |
| `asp-append-version="true"` | Thêm mã phiên bản vào file css/js để trình duyệt không dùng bản cũ trong bộ nhớ đệm |
| `<form method="post">` có `asp-action` | **Tự chèn token chống giả mạo** (`__RequestVerificationToken`) |

### 8.3. Layout và các file đặc biệt

- [Views/Shared/_Layout.cshtml](Views/Shared/_Layout.cshtml): **khung chung** của mọi trang (thanh thông báo, header, menu, số lượng giỏ hàng, footer). Nội dung riêng từng trang được chèn vào chỗ `@RenderBody()`. Menu đổi theo vai trò: `User.IsInRole("Admin")` thì hiện "Quản trị", là nhân viên thì hiện "Xử lý đơn". Nơi đây cũng hiển thị `TempData["Notice"]` (xanh) và `TempData["Error"]` (đỏ).
- [Views/_ViewStart.cshtml](Views/_ViewStart.cshtml): `Layout = "_Layout"` → mọi trang dùng layout trên.
- [Views/_ViewImports.cshtml](Views/_ViewImports.cshtml): các `using` và bật tag helper cho mọi view.

### 8.4. Danh sách trang

| Thư mục | File → Trang |
|---|---|
| `CuaHang/` | `Index` trang chủ + lọc; `SanPham` chi tiết sản phẩm |
| `GioHang/` | `Index` giỏ; `DatHang` đặt hàng; `DonHang` đơn của tôi; `ChiTietDonHang` chi tiết đơn |
| `TaiKhoan/` | `DangNhap`, `DangKy`, `HoSo`, `DoiMatKhau`, `KhongCoQuyen` (không đủ quyền) |
| `NhanVien/` | `DonHang`, `ChiTietDonHang` |
| `QuanTri/` | `Index` (dashboard), `DanhSachSanPham`, `SanPham` (form), `NhomSanPham`, `ChatLieu`, `MucDichSuDung`, `NhaCungCap`, `TinhThanh`, `QuocGia`, `PhuongThucThanhToan`, `NguoiDung`, `BaoCao` |
| `TrangChu/` | `Loi`, `NguonAnh` |

### 8.5. JavaScript — [wwwroot/js/ungdung.js](wwwroot/js/ungdung.js)

File này lo các việc phụ, website vẫn dùng được khi tắt JavaScript:
1. Bấm nút gửi form → nút đổi thành "Đang xử lý…" và bị vô hiệu hóa → **chống bấm 2 lần** (đặt hàng 2 lần).
2. Nhân viên chọn "Đã hủy" → **hỏi lại** trước khi lưu.
3. Trang chi tiết: bấm ảnh nhỏ → đổi ảnh lớn.
4. Bấm nút Back của trình duyệt → trả nút về trạng thái bình thường.
5. Nút **Hiện / Ẩn** mật khẩu ở mọi ô mật khẩu.

Hai trang có thêm đoạn script riêng ở cuối file: [DatHang.cshtml](Views/GioHang/DatHang.cshtml#L102) (chọn tỉnh/thành thì chỉ hiện phường/xã của tỉnh đó) và form sản phẩm [SanPham.cshtml](Views/QuanTri/SanPham.cshtml#L157).

---

## 9. Luồng nghiệp vụ quan trọng

### 9.1. Đặt hàng — QUAN TRỌNG NHẤT

[GioHangController.DatHang (POST) — dòng 182](Controllers/GioHangController.cs#L182)

```
Khách bấm "Xác nhận đặt hàng"
 │
 ├─ 1. Kiểm tra: phương thức thanh toán = COD, phường/xã có thật, form hợp lệ (tên, SĐT, địa chỉ)
 │      Đọc lại giỏ: giỏ rỗng → về trang giỏ hàng
 │                   món vừa bị giảm số lượng / hết hàng → báo khách xem lại, CHƯA đặt
 │
 ├─ 2. BẮT ĐẦU TRANSACTION  (BeginTransactionAsync)
 │
 ├─ 3. Đọc lại sản phẩm từ database → còn đủ hàng không? còn đang bán không?
 │      └─ Không đủ → Rollback (hủy transaction), báo "Có sản phẩm vừa hết hàng"
 │
 ├─ 4. Tài khoản chưa có dòng KHACH_HANG (vd nhân viên mua hàng) → tạo dòng này
 │
 ├─ 5. Tính tiền: tạm tính = Σ (giá × số lượng);  phí ship = 0 nếu ≥ 1.000.000₫, ngược lại 30.000₫
 │
 ├─ 6. Tạo đơn hàng (CustomerOrder), trạng thái "Chờ xác nhận":
 │      - Mỗi món: TRỪ TỒN KHO, tạo OrderItem lưu tên + giá lúc mua
 │      - Tạo Payment (COD, "Thanh toán khi nhận hàng")
 │      - Tạo Shipment (người nhận, SĐT, số nhà, phường/xã, phí, "Chờ lấy hàng")
 │
 ├─ 7. SaveChangesAsync()  →  INSERT vào DON_HANG, CHI_TIET_DON_HANG, THANH_TOAN, GIAO_HANG; UPDATE SAN_PHAM
 │      └─ Lỗi (vd người khác vừa mua mất) → Rollback, báo "Chưa lưu được đơn hàng. Vui lòng thử lại."
 │
 ├─ 8. COMMIT TRANSACTION  → mọi thay đổi chính thức có hiệu lực
 │
 └─ 9. Xóa giỏ hàng, chuyển sang trang chi tiết đơn + thông báo "Đặt hàng thành công!"
```

**Mã đơn ở đâu ra?** SQL Server tự tăng `MaDH` khi lưu. Mã khách thấy (`DH00012`) chỉ là `MaDH` viết thêm "DH" và đủ 5 chữ số, không lưu thành cột riêng.

**Transaction là gì, vì sao cần?** Transaction = gom nhiều thao tác thành **một khối: hoặc thành công hết, hoặc không có gì xảy ra** (tính *Atomicity* trong ACID). Nếu đang trừ tồn kho mà lỗi giữa chừng, nó tự **hoàn tác** (rollback), tránh cảnh "đã trừ hàng mà không có đơn".

**Vì sao đọc lại giá từ database mà không lấy giá trong giỏ/form?** Vì dữ liệu gửi từ trình duyệt **có thể bị sửa**. Giá luôn lấy từ database (server) mới đáng tin.

### 9.2. Trạng thái đơn hàng

```
 Chờ xác nhận ──► Đang chuẩn bị ──► Đang giao ──► Đã giao
      │                 │               │
      └────────┬────────┴───────────────┘
               ▼
            Đã hủy   (hoàn lại tồn kho)
```

Luật (trong `OrderWorkflow.BlockReason` — [XuLyDonHang.cs:65](DuLieu/XuLyDonHang.cs#L65)):
- **Không quay lui** (đang giao → chờ xác nhận: không được).
- Được **nhảy bước** (chờ xác nhận → đã giao).
- Đơn "Đã giao" hoặc "Đã hủy" thì **không đổi được nữa**.
- Đơn **đã thanh toán thì không hủy** được (phải hoàn tiền trước).
- Đơn chuyển khoản cũ phải **xác nhận đã nhận tiền** rồi mới đi tiếp được.
- Khi chuyển sang "Đã giao": ghi ngày nhận; **đơn COD tự chuyển thành "Đã thanh toán"** (vì shipper đã thu tiền).

**Khách tự hủy:** chỉ khi đơn còn "Chờ xác nhận" **và** chưa thanh toán (`CanCustomerCancel` — [dòng 359](Controllers/GioHangController.cs#L359)).

### 9.3. Đăng ký → đăng nhập

Đăng ký → Identity **băm mật khẩu** rồi lưu vào `MatKhauHash` (không lưu mật khẩu gốc) → gán vai trò Customer → tạo dòng KHACH_HANG → tạo cookie đăng nhập. Những lần sau, mỗi request gửi kèm cookie, server đọc cookie biết người đó là ai và có vai trò gì.

---

## 10. Bảo mật

Đây là phần cô rất hay hỏi "em bảo mật thế nào?". Bài có đủ các lớp sau:

| Mối nguy | Cách chống trong bài | Ở đâu |
|---|---|---|
| Lộ mật khẩu | Identity **băm mật khẩu** (PBKDF2 + salt), không lưu mật khẩu gốc | Identity |
| Đoán mật khẩu (brute force) | Sai 5 lần → khóa 15 phút; mật khẩu mạnh bắt buộc | `Program.cs` |
| **CSRF** (trang lạ gửi form giả mạo thay mình) | `[ValidateAntiForgeryToken]` trên mọi POST + token ẩn trong form | Mọi controller |
| **SQL Injection** | EF Core luôn dùng truy vấn có tham số | Toàn bộ |
| **XSS** (chèn mã JavaScript độc) | Razor tự mã hóa HTML khi in `@...` | Views |
| Vào trang không đủ quyền | `[Authorize]`, `[Authorize(Roles=...)]` | Controllers |
| Xem đơn của người khác | Luôn lọc `o.CustomerId == id` (id của người đang đăng nhập) | `GioHangController.ChiTietDonHang` |
| **Over-posting** (gửi thêm trường lạ) | Dùng lớp Input riêng | `Models` |
| **Open Redirect** | `Url.IsLocalUrl(returnUrl)` | `TaiKhoanController` |
| Tải file độc hại | Giới hạn 5 MB, kiểm tra đuôi **và** magic bytes, đổi tên GUID | `QuanTriController` |
| Xóa nhầm file ngoài thư mục ảnh | `DeleteUploadedFile` kiểm tra đường dẫn phải nằm trong `images/products` | `QuanTriController` |
| Sửa giá phía trình duyệt | Giá luôn đọc lại từ database khi đặt hàng | `GioHangController` |
| 2 người mua món cuối cùng cùng lúc | Transaction + `[ConcurrencyCheck]` trên tồn kho | `DatHang` |
| Khách hủy đơn đúng lúc nhân viên xử lý | So lại trạng thái đơn lúc ghi: chỉ người lưu trước thành công | `HuyDon`, `NhanVienController.SaveOrderAsync` |
| Lưu form sản phẩm cũ đè lên tồn kho mới | So mã kiểm tra `Fingerprint` lúc mở form với database | `LuuSanPham` |
| Đánh cắp cookie bằng JS | Cookie `HttpOnly` | `Program.cs` |
| Admin tự khóa / tự gỡ quyền mình | Chặn trong `DatVaiTro`, `KhoaTaiKhoan` | `QuanTriController` |

---

## 11. Kiểm thử (tests)

Thư mục [KiemThu/ThuCongMyNghe.KiemThu](KiemThu/ThuCongMyNghe.KiemThu) — **93 ca test tự động** viết bằng xUnit.

- Mỗi lần chạy, bộ test **tạo một database tạm riêng** (`ThuCongMyNghe_Test_xxxx`), chạy web thật trong bộ nhớ (`WebApplicationFactory`), gửi request như trình duyệt thật, rồi kiểm tra kết quả. Chạy xong thì **xóa database tạm**, không đụng dữ liệu thật.
- Kiểm tra: phân trang, lọc, sắp xếp, giỏ hàng, đặt hàng trừ tồn kho, hủy đơn hoàn kho, phân quyền, khóa tài khoản, tải ảnh, địa chỉ, chống ghi đè tồn kho, đặt hàng và xử lý đơn đồng thời, nâng cấp database cũ…
- **Chưa kiểm tra**: tốc độ khi đông người truy cập, hiển thị trên từng trình duyệt.
- Chạy: `dotnet test KiemThu/ThuCongMyNghe.KiemThu`

| File test | Kiểm tra | Số ca |
|---|---|---|
| `KiemThuCuaHang.cs` | Trang chủ, lọc, sắp xếp, phân trang, dữ liệu mẫu, nâng cấp database | 16 |
| `KiemThuDangKy.cs` | Đăng ký, thông báo lỗi tiếng Việt | 8 |
| `KiemThuTaiKhoanVaQuanTri.cs` | Tài khoản, quyền admin, báo cáo | 12 |
| `KiemThuGioHangVaDonHang.cs` | Giỏ hàng, đặt hàng, tồn kho | 10 |
| `KiemThuQuyTrinhDonHang.cs` | Luật chuyển trạng thái đơn | 5 |
| `KiemThuNhanVienVaErd.cs` | Nhân viên xử lý đơn, địa chỉ, hồ sơ khách/nhân viên | 9 |
| `KiemThuFormSanPham.cs` | Form sản phẩm, ảnh | 3 |
| `KiemThuFormTrinhDuyet.cs` | Lưu lại form sản phẩm giống trình duyệt | 2 |
| `KiemThuRaSoatForm.cs` | Nhấn Enter trong form không bấm nhầm nút xóa | 3 |
| `KiemThuKiemTraDuLieu.cs` | Form sản phẩm cũ không đè tồn kho, tên danh mục trùng/quá dài, giỏ hàng báo thay đổi | 7 |
| `KiemThuDongThoi.cs` | Hai khách mua món cuối, sáu khách đặt cùng lúc, khách hủy lúc nhân viên xử lý hoặc xác nhận chuyển khoản | 7 |
| `KiemThuPhiGiaoVaDoanhThu.cs` | Đổi phí giao phải có lý do và đúng lúc, khóa nhân viên đã nghỉ, doanh thu theo ngày thu tiền | 7 |
| `KiemThuTheoErd.cs` | Cột trong database so với ERD, lọc theo nhà cung cấp, ghi chú đơn, biểu đồ doanh thu | 4 |

Hai file còn lại là phần hỗ trợ, không chứa ca test: `HaTangKiemThu.cs` (tạo và xóa database tạm), `FormTrinhDuyet.cs` (gửi form giống trình duyệt).

---

## 12. CÂU HỎI CÔ CÓ THỂ HỎI + CÂU TRẢ LỜI MẪU

> Học thuộc **ý chính**, không cần thuộc từng chữ. Trả lời bằng lời của mình và chỉ vào code khi nói.

**1. Em làm web bằng công nghệ gì? Mô hình gì?**
> ASP.NET Core MVC trên .NET 8, ngôn ngữ C#. Cơ sở dữ liệu SQL Server, truy cập bằng Entity Framework Core. Tài khoản và phân quyền dùng ASP.NET Core Identity. Giao diện viết bằng Razor (.cshtml) kết hợp HTML, CSS và một ít JavaScript.

**2. MVC là gì? Chỉ cô xem M, V, C trong bài.**
> Model là dữ liệu — trong `Models/ThucThe.cs`, ví dụ `Product`. View là giao diện — trong `Views`, ví dụ `Views/CuaHang/Index.cshtml`. Controller nhận yêu cầu, xử lý và chọn View — ví dụ `CuaHangController`. Khi vào trang chủ, `CuaHangController.Index` lấy sản phẩm từ database rồi `return View(model)`, Razor dựng ra HTML gửi về trình duyệt.

**3. Dữ liệu lấy từ database lên web như thế nào?**
> Controller dùng `ApplicationDbContext` viết truy vấn LINQ, ví dụ `db.Products.Where(...).ToListAsync()`. EF Core dịch thành câu SQL gửi xuống SQL Server, nhận kết quả về thành đối tượng C#. Controller đưa đối tượng sang View qua `return View(model)`, View dùng `@Model...` để in ra HTML.

**4. Lưu dữ liệu xuống database như thế nào?**
> Người dùng gửi form bằng POST. Model Binding đổ dữ liệu vào lớp Input, `ModelState.IsValid` kiểm tra hợp lệ. Sau đó em tạo hoặc sửa đối tượng, gọi `db.Add(...)` hoặc gán thuộc tính, rồi `SaveChangesAsync()` thì EF sinh lệnh INSERT/UPDATE. Lưu xong em redirect (mẫu Post-Redirect-Get) để F5 không gửi lại form.

**5. Chuỗi kết nối database nằm ở đâu?**
> Trong `appsettings.json`, mục `ConnectionStrings:DefaultConnection`: `Server=.\SQLEXPRESS;Database=ThuCongMyNghe;Trusted_Connection=True;...`. `Program.cs` đọc nó ở `AddDbContext(... UseSqlServer(...))`.

**6. Database được tạo thế nào? Em có chạy script SQL không?**
> Không cần. Lần chạy đầu, `KhoiTaoDuLieu` gọi `EnsureCreatedAsync()` để EF Core tự tạo toàn bộ bảng theo các lớp Model, rồi thêm vai trò, tài khoản admin, tỉnh/thành và 25 sản phẩm mẫu. File `CoSoDuLieu/LuocDo.sql` chỉ là bản tham khảo theo ERD.

**7. Sao tên lớp tiếng Anh mà bảng trong SQL lại tiếng Việt?**
> Em đặt tên lớp theo quy ước C#, rồi dùng Fluent API `ToTable` và `HasColumnName` trong `OnModelCreating` (file `LuocDoTiengViet.cs`) để ánh xạ sang tên bảng/cột tiếng Việt cho khớp ERD. Ví dụ lớp `Product` ↔ bảng `SAN_PHAM`, thuộc tính `Price` ↔ cột `GiaBan`.

**8. Quan hệ giữa các bảng? Nhiều–nhiều làm thế nào?**
> Một–nhiều: một nhóm có nhiều sản phẩm (`SAN_PHAM.MaNhom` là khóa ngoại), một đơn có nhiều chi tiết, một sản phẩm có nhiều ảnh, một tỉnh có nhiều phường/xã. Một–một: một đơn có một thanh toán và một giao hàng; một tài khoản có tối đa một dòng khách hàng và một dòng nhân viên. Nhiều–nhiều: sản phẩm–chất liệu, sản phẩm–mục đích, sản phẩm–nhà cung cấp, mỗi quan hệ dùng một bảng nối (`LAM_TU`, `PHU_HOP`, `CUNG_CAP`) có khóa chính kép.

**9. Giỏ hàng lưu ở đâu? Sao không lưu database?**
> Lưu trong Session phía server dưới dạng JSON (mã sản phẩm → số lượng). Ưu điểm: khách chưa đăng nhập vẫn dùng được giỏ, và không tạo dữ liệu rác trong database. Khi đặt hàng mới lưu chính thức thành đơn trong database.

**10. Trình bày quy trình đặt hàng.**
> (Kể theo sơ đồ ở mục 9.1.) Điểm quan trọng: dùng **transaction**; **đọc lại tồn kho và giá** từ database; **trừ tồn kho**; lưu đơn giá tại thời điểm mua; tính phí ship; lưu đơn, chi tiết, thanh toán, giao hàng; commit; xóa giỏ.

**11. Transaction là gì? Dùng ở đâu?**
> Là nhóm thao tác thực hiện trọn vẹn hoặc không thực hiện gì. Em dùng ở chức năng đặt hàng: trừ kho và tạo đơn phải cùng thành công; lỗi giữa chừng thì rollback để không bị trừ kho mà không có đơn.

**12. Nếu hai người cùng mua món cuối cùng?**
> Khi đặt, em kiểm tra lại tồn kho trong transaction. Thêm vào đó, cột tồn kho đánh dấu `[ConcurrencyCheck]` giúp EF phát hiện số tồn đã bị người khác đổi trước, nên người lưu sau bị báo lỗi chứ không làm tồn kho âm. Em có test cho việc này: hai khách cùng đặt món cuối thì đúng một đơn được tạo, tồn kho về 0 (`KiemThuDongThoi.cs`).
>
> Đơn hàng cũng được so lại trạng thái và tổng tiền lúc ghi, nên khách hủy đúng lúc nhân viên xác nhận thì chỉ một bên thành công, kho không bị hoàn sai.

**13. Phân quyền làm thế nào?**
> Dùng ASP.NET Core Identity với 3 vai trò Admin, Employee, Customer. Trên controller em đặt `[Authorize(Roles = "Admin")]` cho `QuanTriController` và `[Authorize(Roles = "Admin,Employee")]` cho `NhanVienController`. Người không đủ quyền bị chuyển sang trang `/TaiKhoan/KhongCoQuyen`. Menu trong `_Layout` cũng hiện theo `User.IsInRole(...)`.

**14. Mật khẩu lưu thế nào? Có xem được mật khẩu người dùng không?**
> Không xem được. Identity băm mật khẩu (thuật toán PBKDF2 có salt) và chỉ lưu chuỗi băm vào cột `MatKhauHash`. Khi đăng nhập, hệ thống băm mật khẩu vừa nhập rồi so sánh với chuỗi băm đã lưu.

**15. Chống tấn công thế nào?**
> (Xem bảng phần 10.) Nêu 4 ý chính: CSRF dùng `[ValidateAntiForgeryToken]`; SQL Injection được EF Core tham số hóa; XSS được Razor mã hóa HTML; phân quyền bằng `[Authorize]`. Nếu còn thời gian thì nói thêm: khóa tài khoản sau 5 lần sai, kiểm tra file ảnh tải lên.

**16. Kiểm tra dữ liệu nhập (validation) thế nào?**
> Dùng Data Annotations trên lớp Input: `[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[RegularExpression]` cho số điện thoại, `[Compare]` cho nhập lại mật khẩu. Controller kiểm tra `ModelState.IsValid`; sai thì trả lại form kèm thông báo lỗi tiếng Việt. Kiểm tra luôn được làm ở server, nên tắt JavaScript cũng không lách được.

**17. Phân trang làm thế nào?**
> Đếm tổng số sản phẩm bằng `CountAsync`, tính số trang = làm tròn lên (tổng / 9). Lấy dữ liệu trang hiện tại bằng `Skip((page - 1) * 9).Take(9)`. EF dịch thành `OFFSET ... FETCH` trong SQL, nên chỉ lấy đúng 9 dòng cần thiết.

**18. Tìm kiếm / lọc làm thế nào?**
> Bắt đầu từ truy vấn sản phẩm đang bán; người dùng chọn điều kiện nào thì nối thêm `.Where(...)` đó: tên chứa từ khóa (`Contains` → `LIKE`), theo nhóm, chất liệu, mục đích, khoảng giá, còn hàng. Các tham số nằm trên URL (form GET) nên có thể copy link gửi người khác.

**19. Xóa sản phẩm đã có người mua thì sao?**
> Không xóa thật mà chỉ ẩn (Status = Hidden) để giữ lịch sử đơn hàng. Khóa ngoại cũng được đặt `Restrict` để database không cho xóa. Sản phẩm chưa ai mua thì xóa thật, kèm file ảnh.

**20. Thống kê doanh thu tính thế nào?**
> Lọc đơn theo khoảng thời gian năm/quý/tháng, chỉ cộng tiền các đơn đã thanh toán và không bị hủy. Kỳ xét theo ngày thu tiền (`NgayTT`), không theo ngày đặt, để doanh thu đã in không bị đổi về sau. Top sản phẩm bán chạy: `GroupBy` theo sản phẩm, `Sum` số lượng và doanh số trên các đơn chưa hủy, sắp giảm dần, lấy 10. Hai số này tính khác nhau nên không nhất thiết bằng nhau.

**21. Dependency Injection là gì? Trong bài ở đâu?**
> Là cơ chế framework tự tạo và đưa đối tượng cần thiết vào class, class không phải tự `new`. Ví dụ `class CuaHangController(ApplicationDbContext db)`: ASP.NET thấy controller cần `db` thì tự tạo và truyền vào. Các dịch vụ được đăng ký trong `Program.cs` (`AddDbContext`, `AddIdentity`, `AddSession`).

**22. `async`/`await` để làm gì?**
> Để khi chờ database, luồng xử lý được giải phóng phục vụ request khác, giúp web chịu tải tốt hơn. Các hàm truy vấn đều có hậu tố `Async` (`ToListAsync`, `SaveChangesAsync`).

**23. `Include` để làm gì?**
> Để lấy kèm dữ liệu bảng liên quan (EF dịch thành JOIN). Ví dụ `db.Products.Include(p => p.Images)` lấy sản phẩm cùng ảnh của nó. Không `Include` thì `p.Images` sẽ rỗng.

**24. `AsNoTracking` để làm gì?**
> Báo EF rằng dữ liệu chỉ để đọc và hiển thị, không cần theo dõi thay đổi, nên chạy nhanh hơn và tốn ít bộ nhớ hơn. Dữ liệu cần sửa rồi lưu thì không dùng.

**25. `TempData` khác `ViewBag` thế nào?**
> `ViewBag` chỉ sống trong 1 request (controller → view). `TempData` sống qua 1 lần chuyển trang (redirect), nên dùng cho thông báo kiểu "Đã lưu thành công" sau khi POST rồi redirect.

**26. Bài em khác ERD ở đâu?** *(trả lời thành thật)*
> Các thực thể trong ERD đều có bảng tương ứng, kể cả `KHACH_HANG`, `NHAN_VIEN`, `TINH_THANH`, `PHUONG_XA`, `QUOC_GIA`, `PHUONG_THUC_TT`. Khi cài đặt em có điều chỉnh vài chỗ:
> - Chất liệu và nhà cung cấp là **nhiều–nhiều** (ERD là một), vì một sản phẩm có thể làm từ nhiều chất liệu và nhập từ nhiều nơi.
> - Vai trò dùng bảng nối `NGUOI_DUNG_VAI_TRO` do Identity quy định, nhưng chương trình chỉ gán một vai trò.
> - Mỗi đơn chỉ có **một** thanh toán và **một** lần giao (ERD cho phép nhiều), vì cửa hàng chưa chia đơn.
> - Một tài khoản có thể vừa là khách vừa là nhân viên, để nhân viên cũng mua hàng được.
> - `MaND`, `MaVaiTro` là chuỗi do Identity sinh, không phải số nguyên.
> - Chi tiết đơn có thêm `TenSP` để giữ tên lúc mua; vài cột chữ dài hơn ERD.
>
> (Báo cáo có bảng này: Bảng 3-3.1.)

**27. Hướng phát triển?**
> Kết nối cổng thanh toán (môi trường thử nghiệm trước), gửi email khi đơn đổi trạng thái và lấy lại mật khẩu, nạp đủ danh sách phường/xã, kết nối đơn vị vận chuyển, đưa web lên máy chủ có HTTPS, lưu giỏ hàng vào database, dùng Migration để quản lý thay đổi database.

**28. Stored procedure và view dùng ở đâu?**
> Ở báo cáo doanh thu. View `vw_DonThuTien` chọn các đơn đã thu tiền và chưa hủy. Stored procedure `usp_DoanhThuTheoKy` đọc view đó rồi cộng doanh thu theo ngày hoặc theo tháng để vẽ biểu đồ. Cả hai được tạo trong `NangCapErd.cs` khi web khởi động. Các phần khác em dùng LINQ qua EF Core vì truy vấn nằm cùng code C#, được kiểm tra lúc biên dịch và tự truyền tham số.

**29. Sao chỉ có thanh toán khi nhận hàng?**
> Cửa hàng mẫu hiện chỉ nhận COD, chưa có cổng thanh toán. Bảng `PHUONG_THUC_TT` vẫn giữ dòng chuyển khoản để hiển thị các đơn cũ, và sau này muốn thêm phương thức khác thì đã có sẵn bảng.

---

## 13. Từ điển thuật ngữ

| Thuật ngữ | Giải thích dễ hiểu |
|---|---|
| **Request / Response** | Yêu cầu trình duyệt gửi lên / kết quả server trả về |
| **Action** | Một hàm public trong controller, ứng với một URL |
| **Routing** | Quy tắc ghép URL → controller/action |
| **Model Binding** | ASP.NET tự lấy dữ liệu từ URL/form đổ vào tham số hàm hoặc lớp Input |
| **ModelState** | Kết quả kiểm tra hợp lệ của dữ liệu vừa binding |
| **ViewModel** | Lớp gom đủ dữ liệu cho một trang (vd `ShopIndexViewModel` gồm sản phẩm + danh mục + bộ lọc + phân trang) |
| **Entity** | Lớp ứng với một bảng trong database |
| **ORM** | Công cụ ánh xạ đối tượng ↔ bảng (EF Core) |
| **DbContext** | Đối tượng đại diện cho database trong code |
| **DbSet** | Đại diện một bảng (`db.Products`) |
| **LINQ** | Cú pháp truy vấn trong C# (`Where`, `OrderBy`, `Select`, `GroupBy`…) |
| **Lambda** `p => p.Price > 0` | Hàm viết gọn: "với mỗi p, trả về điều kiện p.Price > 0" |
| **Navigation property** | Thuộc tính đi sang đối tượng liên quan (`product.Category`) |
| **Fluent API** | Cấu hình model bằng code trong `OnModelCreating` (`HasKey`, `ToTable`…) |
| **Data Annotations** | Cấu hình/kiểm tra bằng thuộc tính `[Required]`, `[Range]`… |
| **Dependency Injection (DI)** | Framework tự tạo và "tiêm" đối tượng cần dùng vào class |
| **Middleware / Pipeline** | Chuỗi các bước xử lý mỗi request (`UseRouting`, `UseAuthentication`…) |
| **Session** | Bộ nhớ tạm phía server riêng cho từng người dùng (giữ giỏ hàng) |
| **Cookie** | Mẩu dữ liệu trình duyệt giữ và gửi kèm mỗi request (giữ trạng thái đăng nhập) |
| **Authentication** | Xác thực: "bạn là ai?" |
| **Authorization** | Phân quyền: "bạn được làm gì?" |
| **Identity** | Thư viện tài khoản của ASP.NET Core |
| **Hash (băm)** | Biến mật khẩu thành chuỗi không đảo ngược được |
| **CSRF / Anti-forgery token** | Tấn công giả mạo form / mã bí mật trong form để chống |
| **XSS** | Chèn mã JavaScript độc vào trang |
| **SQL Injection** | Chèn câu lệnh SQL độc qua ô nhập |
| **Transaction** | Nhóm thao tác "được ăn cả, ngã về không" |
| **Rollback / Commit** | Hủy bỏ / xác nhận transaction |
| **Concurrency** | Nhiều người thao tác cùng lúc trên cùng dữ liệu |
| **PRG (Post/Redirect/Get)** | Sau POST thì redirect sang GET để tránh gửi lại form |
| **Seed data** | Dữ liệu mẫu nạp sẵn |
| **GUID** | Mã ngẫu nhiên 32 ký tự, gần như không bao giờ trùng |
| **UTC** | Giờ quốc tế; giờ Việt Nam = UTC + 7 |
| **Razor** | Cú pháp HTML + C# trong file `.cshtml` |
| **Tag Helper** | Thuộc tính `asp-...` giúp sinh HTML/đường dẫn |
| **Layout** | Khung trang dùng chung |
| **Partial view** | Mảnh giao diện tái sử dụng (bài này không dùng, phần chung đặt trong `_Layout.cshtml`) |

---

## 14. Cách chạy và demo

**Chạy:**
1. Mở SQL Server (SQLEXPRESS phải đang chạy).
2. Mở terminal ở thư mục dự án → gõ `dotnet run`.
3. Mở địa chỉ `localhost` in ra trong terminal (dòng `Now listening on: ...`).

**Tài khoản admin:** email và mật khẩu ở mục `InitialAdmin` trong `appsettings.json` (tệp này chỉ có trên máy, không đưa lên GitHub). Nếu đã đổi mật khẩu trên website thì dùng mật khẩu mới.

**Kịch bản demo gợi ý (khoảng 5 phút):**
1. Trang chủ → sang trang 2 → lọc theo nhóm "Gốm sứ", sắp xếp giá tăng dần.
2. Xem chi tiết 1 sản phẩm → thêm vào giỏ.
3. Giỏ hàng → sửa số lượng → Đặt hàng → bị bắt đăng nhập → **Đăng ký** tài khoản mới → chọn tỉnh/thành, phường/xã, nhập số nhà → đặt hàng thành công.
4. Mở SSMS → `SELECT * FROM DON_HANG` → thấy đơn vừa đặt; `SELECT TenSP, SoLuongTon FROM SAN_PHAM` → thấy tồn kho đã giảm.
5. Đăng xuất → đăng nhập **admin** → Quản trị → bảng điều khiển → xử lý đơn: chuyển "Đang chuẩn bị" → "Đang giao" → "Đã giao". Chỉ cho cô thấy các bước trước bị khóa kèm lý do.
6. Admin → Thống kê → xem doanh thu và top sản phẩm, bấm "In / Lưu PDF".
7. Admin → thêm sản phẩm mới có ảnh → ra trang chủ thấy sản phẩm.
8. Đăng nhập lại tài khoản khách → vào đơn → thấy trạng thái "Đã giao" → bấm "Mua lại".

**Câu SQL hay dùng khi cô bảo mở database:**
```sql
USE ThuCongMyNghe;
SELECT * FROM SAN_PHAM;
SELECT * FROM DON_HANG ORDER BY NgayDat DESC;
SELECT dh.MaDH, nd.HoTen, dh.TongTien, dh.TrangThaiDH
FROM DON_HANG dh JOIN NGUOI_DUNG nd ON dh.MaND = nd.MaND;
-- Địa chỉ giao đầy đủ của từng đơn
SELECT g.MaDH, g.TenNguoiNhan, g.DiaChiGiao, p.TenPhuong, t.TenTinh
FROM GIAO_HANG g LEFT JOIN PHUONG_XA p ON p.MaPhuong = g.MaPhuong LEFT JOIN TINH_THANH t ON t.MaTinh = p.MaTinh;
SELECT ct.TenSP, ct.SoLuong, ct.DonGia FROM CHI_TIET_DON_HANG ct WHERE ct.MaDH = 1;
SELECT nd.Email, vt.TenVaiTro FROM NGUOI_DUNG nd
JOIN NGUOI_DUNG_VAI_TRO x ON x.MaND = nd.MaND JOIN VAI_TRO vt ON vt.MaVaiTro = x.MaVaiTro;
```

> **Mẹo khi bị hỏi câu không biết:** đừng im lặng. Nói "Phần này em dùng [tên thư viện] hỗ trợ, cụ thể là…" rồi mở đúng file code ra chỉ. Cô thường đánh giá cao việc em **biết code của mình nằm ở đâu và chạy theo luồng nào**.

Chúc bạn bảo vệ tốt! 🍀
