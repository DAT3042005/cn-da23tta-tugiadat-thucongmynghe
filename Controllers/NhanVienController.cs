using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

[Authorize(Roles = "Admin,Employee")]
public sealed class NhanVienController(ApplicationDbContext db) : Controller
{
    public const int MaxFeeReason = 90;

    public async Task<IActionResult> DonHang(string? q, string? status)
    {
        var query = db
            .Orders.Include(x => x.Customer)
                .ThenInclude(x => x.User)
            .Include(x => x.Payment)
            .Include(x => x.Shipment)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            // Tìm theo mã đơn (DH00012 hoặc 12), tên khách hoặc số điện thoại nhận hàng.
            q = q.Trim();
            var digits = q.StartsWith("DH", StringComparison.OrdinalIgnoreCase) ? q[2..] : q;
            var orderId = int.TryParse(digits, out var n) ? n : -1;
            query = query.Where(x =>
                x.Id == orderId
                || x.Customer.User.FullName.Contains(q)
                || x.Shipment!.Phone.Contains(q)
            );
        }
        if (!string.IsNullOrWhiteSpace(status) && OrderWorkflow.All.Contains(status))
            query = query.Where(x => x.Status == status);
        ViewBag.Query = q;
        ViewBag.Status = status;
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> ChiTietDonHang(int id)
    {
        var order = await db
            .Orders.Include(x => x.Customer)
                .ThenInclude(x => x.User)
            .Include(x => x.Staff)
                .ThenInclude(x => x!.User)
            .Include(x => x.Items)
            .Include(x => x.Payment)
                .ThenInclude(x => x!.PaymentMethod)
            .Include(x => x.Shipment)
                .ThenInclude(x => x!.Ward)
                    .ThenInclude(x => x!.Province)
            .FirstOrDefaultAsync(x => x.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatTrangThai(int id, string status)
    {
        if (!OrderWorkflow.All.Contains(status))
            return BadRequest();
        var order = await db
            .Orders.Include(x => x.Shipment)
            .Include(x => x.Payment)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (order is null)
            return NotFound();
        if (OrderWorkflow.BlockReason(order, status) is { } reason)
        {
            TempData["Error"] =
                $"Không thể chuyển đơn từ “{order.Status}” sang “{status}”: {reason.ToLowerInvariant()}.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }
        await MarkHandledByMeAsync(order);
        if (status == OrderWorkflow.Cancelled)
        {
            await XuLyDonHang.CancelAsync(db, order);
            return await SaveOrderAsync(id, "Đã hủy đơn hàng và hoàn lại tồn kho.");
        }

        order.Status = status;
        if (order.Shipment is not null)
        {
            order.Shipment.Status = status;
            // Có thể bỏ qua bước: chuyển thẳng sang Đã giao vẫn ghi ngày gửi.
            if (status is OrderWorkflow.Shipping or OrderWorkflow.Delivered)
                order.Shipment.SentAt ??= DateTime.UtcNow;
            if (status == OrderWorkflow.Delivered)
                order.Shipment.DeliveredAt = DateTime.UtcNow;
        }
        if (
            status == OrderWorkflow.Delivered
            && order.Payment is { PaymentMethodId: PaymentMethod.Cod } payment
            && payment.Status != "Đã thanh toán"
        )
        {
            payment.Status = "Đã thanh toán";
            payment.PaidAt = DateTime.UtcNow;
        }
        return await SaveOrderAsync(id, $"Đã chuyển đơn sang “{status}”.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatVanChuyen(
        int id,
        string? trackingCode,
        decimal? fee,
        string? feeReason
    )
    {
        var shipment = await db
            .Shipments.Include(x => x.Order)
                .ThenInclude(x => x.Payment)
            .Include(x => x.Order)
                .ThenInclude(x => x.Items)
            .FirstOrDefaultAsync(x => x.OrderId == id);
        if (shipment is null)
            return NotFound();
        if (shipment.Order.Status == "Đã hủy")
            return BadRequest("Đơn đã hủy.");
        if (!ModelState.IsValid || fee < 0 || fee > 10_000_000)
            return BadRequest("Phí giao hàng không hợp lệ.");
        // Bước sau "Chờ xác nhận" thì form không gửi phí: giữ nguyên phí cũ.
        var newFee = fee ?? shipment.Fee;
        if (newFee != shipment.Fee)
        {
            feeReason = feeReason?.Trim();
            var error =
                OrderWorkflow.FeeBlockReason(shipment.Order)
                ?? (
                    string.IsNullOrEmpty(feeReason) ? "Vui lòng ghi lý do đổi phí giao hàng."
                    : feeReason.Length > MaxFeeReason
                        ? $"Lý do đổi phí tối đa {MaxFeeReason} ký tự."
                    : null
                );
            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(ChiTietDonHang), new { id });
            }
            // Khách thấy dòng này ở trang theo dõi đơn, khi đơn còn chờ xác nhận nên vẫn tự hủy được.
            var note = OrderNote.WithFee(shipment.Order.Note, shipment.Fee, newFee, feeReason!);
            if (note is null)
            {
                TempData["Error"] = "Ghi chú của đơn này đã dài, không đủ chỗ ghi lý do. Vui lòng viết lý do ngắn hơn.";
                return RedirectToAction(nameof(ChiTietDonHang), new { id });
            }
            shipment.Order.Note = note;
        }

        await MarkHandledByMeAsync(shipment.Order);
        shipment.TrackingCode = string.IsNullOrWhiteSpace(trackingCode)
            ? null
            : trackingCode.Trim();
        shipment.Fee = newFee;
        shipment.Order.Total = shipment.Order.Items.Sum(x => x.UnitPrice * x.Quantity) + newFee;
        if (shipment.Order.Payment is not null)
            shipment.Order.Payment.Amount = shipment.Order.Total;
        return await SaveOrderAsync(id, "Đã cập nhật thông tin giao hàng.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanThanhToan(int id, string? transactionCode)
    {
        var payment = await db
            .Payments.Include(x => x.Order)
            .FirstOrDefaultAsync(x => x.OrderId == id);
        if (payment is null)
            return NotFound();
        if (
            payment.PaymentMethodId == PaymentMethod.Cod
            || payment.Status != "Chờ chuyển khoản"
            || payment.Order.Status == "Đã hủy"
        )
        {
            TempData["Error"] = "Chỉ xác nhận được khoản chuyển khoản đang chờ của đơn chưa hủy.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }
        await MarkHandledByMeAsync(payment.Order);
        payment.Status = "Đã thanh toán";
        payment.TransactionCode = string.IsNullOrWhiteSpace(transactionCode)
            ? null
            : transactionCode.Trim();
        payment.PaidAt = DateTime.UtcNow;
        return await SaveOrderAsync(id, "Đã xác nhận thanh toán.");
    }

    /// <summary>Lưu thay đổi của đơn rồi về trang chi tiết. Đơn vừa bị người khác đổi thì không lưu gì và báo xem lại.</summary>
    private async Task<IActionResult> SaveOrderAsync(int id, string notice)
    {
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = notice;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = XuLyDonHang.ConflictMessage;
        }
        return RedirectToAction(nameof(ChiTietDonHang), new { id });
    }

    /// <summary>Ghi nhân viên đang đăng nhập là người xử lý đơn (quan hệ XU_LY: DON_HANG.MaNV).</summary>
    private async Task MarkHandledByMeAsync(CustomerOrder order)
    {
        var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await HoSoNguoiDung.EnsureStaffAsync(
            db,
            me,
            User.IsInRole("Admin") ? "Quản trị viên" : null
        );
        order.StaffId = me;
        // Luôn ghi lại dòng DON_HANG để trạng thái và tổng tiền được so lại, kể cả khi chỉ đổi GIAO_HANG hoặc THANH_TOAN.
        db.Entry(order).Property(x => x.StaffId).IsModified = true;
    }
}
