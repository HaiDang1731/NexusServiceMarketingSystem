using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.Web.Controllers;

public class OrderController : Controller
{
    private readonly NexusDbContext _context;
    private readonly ILogger<OrderController> _logger;

    public OrderController(NexusDbContext context, ILogger<OrderController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult TrackOrder()
    {
        return View("~/Views/Components/TrackOrder.cshtml", new OrderLookupInput());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackOrder(OrderLookupInput input)
    {
        if (!EnsureContactProvided(input))
        {
            ModelState.AddModelError(string.Empty, "Vui lòng nhập email hoặc số điện thoại.");
        }

        if (!ModelState.IsValid)
        {
            return View("~/Views/Components/TrackOrder.cshtml", input);
        }

        var order = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
            .Include(o => o.Store)
            .FirstOrDefaultAsync(o => o.OrderNumber == input.OrderNumber);

        if (order == null)
        {
            ModelState.AddModelError(string.Empty, "Không tìm thấy đơn hàng.");
            return View("~/Views/Components/TrackOrder.cshtml", input);
        }

        if (!MatchesContact(order, input))
        {
            ModelState.AddModelError(string.Empty, "Thông tin xác thực không khớp.");
            return View("~/Views/Components/TrackOrder.cshtml", input);
        }

        ViewBag.Order = order;
        return View("~/Views/Components/TrackOrder.cshtml", input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id, string? email, string? phone)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["Error"] = "Không tìm thấy đơn hàng.";
            return RedirectToAction(nameof(TrackOrder));
        }

        var lookup = new OrderLookupInput
        {
            OrderNumber = order.OrderNumber,
            Email = email,
            Phone = phone
        };

        if (!MatchesContact(order, lookup))
        {
            TempData["Error"] = "Thông tin xác thực không khớp.";
            return RedirectToAction(nameof(TrackOrder));
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            TempData["Success"] = "Đơn hàng đã ở trạng thái hủy.";
            return RedirectToAction(nameof(TrackOrder));
        }

        if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
        {
            TempData["Error"] = "Đơn hàng không thể hủy ở trạng thái hiện tại.";
            return RedirectToAction(nameof(TrackOrder));
        }

        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = "Customer requested cancellation";
        order.UpdatedDate = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã hủy đơn hàng theo yêu cầu. Chúng tôi sẽ liên hệ lại để xác nhận.";
        return RedirectToAction(nameof(TrackOrder));
    }

    private static bool EnsureContactProvided(OrderLookupInput input)
    {
        return !string.IsNullOrWhiteSpace(input.Email) || !string.IsNullOrWhiteSpace(input.Phone);
    }

    private static bool MatchesContact(Order order, OrderLookupInput input)
    {
        var emailMatches = !string.IsNullOrWhiteSpace(input.Email)
                           && !string.IsNullOrWhiteSpace(order.Customer.Email)
                           && string.Equals(order.Customer.Email.Trim(), input.Email.Trim(), StringComparison.OrdinalIgnoreCase);

        var phoneMatches = !string.IsNullOrWhiteSpace(input.Phone)
                           && string.Equals(order.Customer.PhoneNumber.Trim(), input.Phone.Trim(), StringComparison.OrdinalIgnoreCase);

        return emailMatches || phoneMatches;
    }
}

