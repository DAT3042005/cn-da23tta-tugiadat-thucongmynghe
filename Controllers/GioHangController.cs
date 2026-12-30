using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class GioHangController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    IConfiguration config
) : Controller
{
    private const string CartKey = "cart";
    private const int MaxPerItem = 20;
    private Dictionary<int, int> Cart =>
        HttpContext.Session.GetString(CartKey) is { } json
            ? JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? []
            : [];

    private void SaveCart(Dictionary<int, int> cart) =>
        HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));

    private void ClearCart() => HttpContext.Session.Remove(CartKey);

    /// <summary>
    /// Đọc giỏ theo giá và tồn kho mới nhất. Món hết hàng hoặc ngừng bán bị bỏ khỏi giỏ, món vượt tồn kho bị giảm số lượng;
    /// mỗi thay đổi có một câu trong Changes để báo cho khách.
    /// </summary>
    private async Task<(List<CartItem> Items, List<string> Changes)> LoadCartAsync()
    {
        var cart = Cart;
        var ids = cart.Keys.ToArray();
        // AsNoTracking: lúc đặt hàng, sản phẩm được đọc lại từ CSDL trong transaction chứ không lấy bản đã đọc ở đây.
        var products = await db
            .Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Include(p => p.Category)
            .Include(p => p.Images)
            .OrderBy(p => p.Id)
            .ToListAsync();
        var items = new List<CartItem>();
        var changes = new List<string>();
        foreach (var p in products)
        {
            var wanted = cart[p.Id];
            if (wanted < 1)
                continue;
            if (p.Status != "Active")
                changes.Add($"“{p.Name}” đã ngừng bán nên được bỏ khỏi giỏ.");
            else if (p.Stock < 1)
                changes.Add($"“{p.Name}” đã hết hàng nên được bỏ khỏi giỏ.");
            else
            {
                if (wanted > p.Stock)
                    changes.Add(
                        $"“{p.Name}” chỉ còn {p.Stock} sản phẩm, số lượng trong giỏ đã giảm từ {wanted} xuống {p.Stock}."
                    );
                items.Add(new CartItem { Product = p, Quantity = Math.Min(wanted, p.Stock) });
            }
        }
        return (items, changes);
    }

    private void SaveCart(IEnumerable<CartItem> items) =>
        SaveCart(items.ToDictionary(x => x.Product.Id, x => x.Quantity));

    public async Task<IActionResult> Index()
    {
        var (items, changes) = await LoadCartAsync();
        if (changes.Count > 0)
            SaveCart(items); // lưu lại để chỉ báo một lần
        ViewBag.CartChanges = changes;
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(int id, int qty = 1, string? returnUrl = null)
    {
        var p = await db.Products.FindAsync(id);
        if (p is not null && p.Status == "Active" && p.Stock > 0)
        {
            var cart = Cart;
            var limit = Math.Min(p.Stock, MaxPerItem);
            var wanted = (long)cart.GetValueOrDefault(id) + Math.Max(qty, 1);
            cart[id] = (int)Math.Min(limit, wanted);
            SaveCart(cart);
            if (wanted <= limit)
                TempData["Notice"] = $"Đã thêm “{p.Name}” vào giỏ hàng.";
            else
                TempData["Notice"] =
                    p.Stock < MaxPerItem
                        ? $"“{p.Name}” chỉ còn {p.Stock} sản phẩm nên giỏ hàng chỉ giữ {limit}."
                        : $"Mỗi sản phẩm được mua tối đa {MaxPerItem} cái nên giỏ hàng chỉ giữ {limit} “{p.Name}”.";
        }
        else
            TempData["Error"] = "Sản phẩm hiện không còn hàng.";
        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(Dictionary<int, int> qty)
    {
        var cart = Cart;
        var overMax = false;
        foreach (var (id, amount) in qty)
        {
            if (amount < 1)
                cart.Remove(id);
            else if (await db.Products.FindAsync(id) is { Status: "Active" } p)
            {
                // Vượt tồn kho thì trang giỏ hàng (Index) sẽ giảm số lượng và báo cho khách.
                cart[id] = Math.Min(amount, MaxPerItem);
                overMax |= amount > MaxPerItem && p.Stock >= MaxPerItem;
            }
        }
        SaveCart(cart);
        TempData["Notice"] = overMax
            ? $"Đã cập nhật giỏ hàng. Mỗi sản phẩm được mua tối đa {MaxPerItem} cái."
            : "Đã cập nhật giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Xoa(int id)
    {
        var cart = Cart;
        if (cart.Remove(id))
        {
            SaveCart(cart);
            TempData["Notice"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XoaHet()
    {
        ClearCart();
        TempData["Notice"] = "Đã xóa toàn bộ giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> DatHang()
    {
        var (items, changes) = await LoadCartAsync();
        if (items.Count == 0)
            return RedirectToAction(nameof(Index));
        ReportCartChanges(items, changes);
        var user = await users.GetUserAsync(User);
        // Điền sẵn địa chỉ của lần giao hàng gần nhất (nếu có).
        var last = await db
            .Shipments.AsNoTracking()
            .Where(s => s.Order.CustomerId == user!.Id && s.WardId != null)
            .OrderByDescending(s => s.Order.CreatedAt)
            .Select(s => new
            {
                s.Address,
                s.WardId,
                s.Ward!.ProvinceId,
            })
            .FirstOrDefaultAsync();
        var customer = new CustomerInput
        {
            Name = user?.FullName ?? "",
            Phone = user?.PhoneNumber ?? "",
            Address = last?.Address ?? "",
            WardId = last?.WardId,
            ProvinceId = last?.ProvinceId,
        };
        return View(await CheckoutModelAsync(items, customer));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(CustomerInput customer)
    {
        // Đơn mới chỉ nhận thanh toán khi nhận hàng (COD).
        if (customer.PaymentMethodId != PaymentMethod.Cod)
            ModelState.AddModelError(
                nameof(customer.PaymentMethodId),
                "Phương thức thanh toán không hợp lệ."
            );
        var ward = customer.WardId is null
            ? null
            : await db
                .Wards.Include(w => w.Province)
                .FirstOrDefaultAsync(w => w.Id == customer.WardId);
        if (customer.WardId is not null && ward is null)
            ModelState.AddModelError(nameof(customer.WardId), "Phường/xã không hợp lệ.");
        if (ward is not null)
            customer.ProvinceId = ward.ProvinceId;
        var (items, changes) = await LoadCartAsync();
        if (items.Count == 0)
            return RedirectToAction(nameof(Index));
        // Số lượng vừa bị giảm thì cho khách xem lại, không tự đặt đơn khác với trang khách đang thấy.
        ReportCartChanges(items, changes);
        if (!ModelState.IsValid)
            return View(await CheckoutModelAsync(items, customer));
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var ids = items.Select(x => x.Product.Id).ToArray();
            var products = await db
                .Products.Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);
            if (
                items.Any(i =>
                    !products.TryGetValue(i.Product.Id, out var current)
                    || current.Stock < i.Quantity
                    || current.Status != "Active"
                )
            )
            {
                await transaction.RollbackAsync();
                (items, changes) = await LoadCartAsync();
                if (items.Count == 0)
                    return RedirectToAction(nameof(Index));
                ModelState.AddModelError(
                    "",
                    "Có sản phẩm vừa hết hàng. Vui lòng kiểm tra lại đơn hàng."
                );
                ReportCartChanges(items, changes);
                return View(await CheckoutModelAsync(items, customer));
            }
            // Người đặt hàng phải là một KHACH_HANG (quan hệ DAT trong ERD).
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await HoSoNguoiDung.EnsureCustomerAsync(db, userId);
            var subtotal = items.Sum(i => products[i.Product.Id].Price * i.Quantity);
            var fee = ShopRules.ShippingFee(subtotal);
            var order = new CustomerOrder
            {
                CustomerId = userId,
                Total = subtotal + fee,
                // Gộp về một dòng, vì dòng thứ hai của GhiChuDH dành cho lý do đổi phí giao.
                Note = string.IsNullOrWhiteSpace(customer.Note)
                    ? null
                    : string.Join(' ', customer.Note.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
            };
            foreach (var item in items)
            {
                var product = products[item.Product.Id];
                product.Stock -= item.Quantity;
                order.Items.Add(
                    new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                    }
                );
            }
            order.Payment = new Payment
            {
                PaymentMethodId = PaymentMethod.Cod,
                Status = "Thanh toán khi nhận hàng",
                Amount = order.Total,
            };
            order.Shipment = new Shipment
            {
                Recipient = customer.Name.Trim(),
                Phone = customer.Phone.Trim(),
                Address = customer.Address.Trim(),
                WardId = ward!.Id,
                Fee = fee,
                Status = "Chờ lấy hàng",
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            ClearCart();
            TempData["Notice"] = "Đặt hàng thành công! Cảm ơn bạn đã ủng hộ Mộc Việt.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id = order.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "Chưa lưu được đơn hàng. Vui lòng thử lại.");
            return View(await CheckoutModelAsync(items, customer));
        }
    }

    /// <summary>Lưu giỏ đã điều chỉnh và hiện từng thay đổi trên trang đặt hàng.</summary>
    private void ReportCartChanges(List<CartItem> items, List<string> changes)
    {
        if (changes.Count == 0)
            return;
        SaveCart(items);
        foreach (var change in changes)
            ModelState.AddModelError("", change);
    }

    /// <summary>Gói dữ liệu cho trang đặt hàng: giỏ hàng, tỉnh/thành kèm phường/xã, phương thức thanh toán.</summary>
    private async Task<CheckoutViewModel> CheckoutModelAsync(
        IReadOnlyList<CartItem> items,
        CustomerInput customer
    ) =>
        new(items, customer)
        {
            Provinces = await db
                .Provinces.AsNoTracking()
                .Include(p => p.Wards)
                .Where(p => p.Wards.Any())
                .OrderBy(p => p.Name)
                .ToListAsync(),
            PaymentMethods = await db
                .PaymentMethods.AsNoTracking()
                .Where(m => m.Id == PaymentMethod.Cod)
                .ToListAsync(),
        };

    [Authorize]
    public async Task<IActionResult> DonHang(string? status)
    {
        var id = users.GetUserId(User);
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == id);
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);
        ViewBag.Status = status;
        return View(
            await query
                .Include(o => o.Items)
                .Include(o => o.Payment)
                .Include(o => o.Shipment)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync()
        );
    }

    [Authorize]
    public async Task<IActionResult> ChiTietDonHang(int id)
    {
        // Chỉ xem được đơn của chính mình.
        var userId = users.GetUserId(User);
        var order = await db
            .Orders.AsNoTracking()
            .Where(o => o.Id == id && o.CustomerId == userId)
            .Include(o => o.Items)
            .Include(o => o.Payment)
                .ThenInclude(p => p!.PaymentMethod)
            .Include(o => o.Shipment)
                .ThenInclude(s => s!.Ward)
                    .ThenInclude(w => w!.Province)
            .FirstOrDefaultAsync();
        if (order is null)
            return NotFound();
        ViewBag.BankTransferInfo =
            (config["BankTransfer:Info"] ?? "Tài khoản demo") + " · Nội dung: " + order.DisplayCode;
        return View(order);
    }

    public static bool CanCustomerCancel(CustomerOrder order) =>
        order.Status == "Chờ xác nhận" && order.Payment?.Status != "Đã thanh toán";

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyDon(int id)
    {
        var userId = users.GetUserId(User);
        var order = await db
            .Orders.Include(o => o.Items)
            .Include(o => o.Payment)
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == userId);
        if (order is null)
            return NotFound();
        if (!CanCustomerCancel(order))
        {
            TempData["Error"] =
                "Đơn hàng đã được xử lý hoặc đã thanh toán nên không thể tự hủy. Vui lòng liên hệ cửa hàng.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }
        await XuLyDonHang.CancelAsync(db, order);
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã hủy đơn hàng.";
        }
        catch (DbUpdateConcurrencyException)
        {
            // Nhân viên vừa xử lý đơn này: không lưu gì, để khách xem lại trạng thái mới.
            TempData["Error"] = XuLyDonHang.ConflictMessage;
        }
        return RedirectToAction(nameof(ChiTietDonHang), new { id });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLai(int id)
    {
        var userId = users.GetUserId(User);
        var items = await db
            .OrderItems.AsNoTracking()
            .Where(i => i.OrderId == id && i.Order.CustomerId == userId)
            .Select(i => new { i.ProductId, i.Quantity })
            .ToListAsync();
        if (items.Count == 0)
            return NotFound();
        var ids = items.Select(i => i.ProductId).ToArray();
        var products = await db
            .Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.Status == "Active" && p.Stock > 0)
            .ToDictionaryAsync(p => p.Id);
        var cart = Cart;
        var added = 0;
        var reduced = false;
        foreach (var item in items)
            if (products.TryGetValue(item.ProductId, out var p))
            {
                var wanted = cart.GetValueOrDefault(p.Id) + item.Quantity;
                cart[p.Id] = Math.Min(Math.Min(p.Stock, MaxPerItem), wanted);
                reduced |= cart[p.Id] < wanted;
                added++;
            }
        SaveCart(cart);
        if (added == 0)
            TempData["Error"] = "Các sản phẩm trong đơn này hiện không còn bán.";
        else
            TempData["Notice"] =
                (
                    added < items.Count
                        ? "Đã thêm vào giỏ các sản phẩm còn hàng; một số sản phẩm đã ngừng bán hoặc hết hàng."
                        : "Đã thêm lại các sản phẩm vào giỏ hàng."
                )
                + (
                    reduced
                        ? $" Có sản phẩm bị giảm số lượng vì không đủ hàng hoặc quá {MaxPerItem} cái."
                        : ""
                );
        return RedirectToAction(nameof(Index));
    }
}

public sealed record CheckoutViewModel(IReadOnlyList<CartItem> Items, CustomerInput Customer)
{
    public IReadOnlyList<Province> Provinces { get; init; } = [];
    public IReadOnlyList<PaymentMethod> PaymentMethods { get; init; } = [];
    public decimal Subtotal => Items.Sum(x => x.LineTotal);
    public decimal ShippingFee => ShopRules.ShippingFee(Subtotal);
    public decimal Total => Subtotal + ShippingFee;
}
