using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using Nexus.SystemManage.Areas.Accountant.ViewModels;

namespace Nexus.SystemManage.Areas.Accountant.Controllers;

[Area("Accountant")]
[Authorize(Roles = "Accountant")]
public class InvoiceController : Controller
{
    private readonly NexusDbContext _context;
    private const decimal ServiceTaxRate = 0.1224m;

    public InvoiceController(NexusDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return RedirectToAction(nameof(InvoiceList));
    }

    [HttpGet]
    public async Task<IActionResult> InvoiceList(InvoiceStatus? status, string? search)
    {
        var query = _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Order)
                .ThenInclude(o => o.Plans)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(i =>
                i.InvoiceNumber.ToLower().Contains(keyword) ||
                (i.Order.OrderNumber != null && i.Order.OrderNumber.ToLower().Contains(keyword)) ||
                (i.Customer.FullName != null && i.Customer.FullName.ToLower().Contains(keyword)));
        }

        var invoices = await query
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();

        ViewBag.SelectedStatus = status;
        ViewBag.SearchKeyword = search;

        return View("~/Areas/Accountant/Views/Components/Invoices.cshtml", invoices);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Order)
                .ThenInclude(o => o.Plans)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null)
        {
            return NotFound();
        }

        ViewBag.PaymentMethods = Enum.GetValues(typeof(PaymentMethod))
            .Cast<PaymentMethod>()
            .Select(m => new SelectListItem
            {
                Value = ((int)m).ToString(),
                Text = m.ToString()
            })
            .ToList();

        var equipment = await _context.Equipment
            .Where(e => e.OrderId == invoice.OrderId)
            .OrderBy(e => e.Name)
            .ToListAsync();

        var viewModel = new InvoiceDetailViewModel
        {
            Invoice = invoice,
            EquipmentItems = equipment,
            PlanPrice = invoice.Order?.Plans?.Price ?? 0m,
            EquipmentTotal = equipment.Sum(e => e.Price),
            SecurityDeposit = invoice.Order?.SecurityDeposit ?? 0m,
            TaxRate = ServiceTaxRate
        };

        return View("~/Areas/Accountant/Views/Components/InvoiceDetails.cshtml", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int id, decimal amount, PaymentMethod paymentMethod, string? referenceNumber, string? notes)
    {
        if (amount <= 0)
        {
            TempData["ErrorMessage"] = "Amount must be greater than 0.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.Id == id);
        if (invoice == null)
        {
            return NotFound();
        }

        if (amount > invoice.OutstandingAmount)
        {
            TempData["ErrorMessage"] = "Amount exceeds outstanding balance.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var paymentNumber = PaymentNumberGenerator.Generate(await _context.Payments.LongCountAsync() + 1);
        var payment = new Payment
        {
            PaymentNumber = paymentNumber,
            InvoiceId = invoice.Id,
            Amount = amount,
            PaymentMethod = paymentMethod,
            ReferenceNumber = referenceNumber ?? string.Empty,
            Notes = notes ?? string.Empty,
            PaymentDate = DateTime.Now,
            CreatedDate = DateTime.Now,
            UpdatedDate = DateTime.Now
        };

        _context.Payments.Add(payment);

        invoice.PaidAmount += amount;
        invoice.OutstandingAmount = Math.Max(0, invoice.TotalAmount - invoice.PaidAmount);
        var isFullyPaid = invoice.OutstandingAmount <= 0.01m;
        invoice.Status = isFullyPaid
            ? InvoiceStatus.Paid
            : (invoice.DueDate < DateTime.Now ? InvoiceStatus.Overdue : InvoiceStatus.Pending);
        if (isFullyPaid)
        {
            invoice.OutstandingAmount = 0;
        }
        invoice.UpdatedDate = DateTime.Now;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Payment has been recorded.";
        if (isFullyPaid)
        {
            TempData["SuccessMessage"] = "Invoice has been fully paid.";
            return RedirectToAction(nameof(InvoiceList));
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}

