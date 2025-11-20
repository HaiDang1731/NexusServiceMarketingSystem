using Nexus.Core.Models;

namespace Nexus.SystemManage.Areas.Accountant.ViewModels;

public class InvoiceDetailViewModel
{
    public Invoice Invoice { get; set; } = null!;
    public IReadOnlyList<Equipment> EquipmentItems { get; set; } = Array.Empty<Equipment>();
    public decimal PlanPrice { get; set; }
    public decimal EquipmentTotal { get; set; }
    public decimal SecurityDeposit { get; set; }
    public decimal TaxRate { get; set; } = 0.1224m;
}


