using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nexus.Core.Models;

/// <summary>
/// Hồ sơ kỹ thuật viên, mở rộng thông tin từ ApplicationUser để phục vụ quản lý phân công.
/// </summary>
public class TechnicianProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    [StringLength(100)]
    public string Title { get; set; } = "Kỹ thuật viên";

    [StringLength(300)]
    public string CoverageArea { get; set; } = string.Empty;

    [StringLength(500)]
    public string SkillSet { get; set; } = string.Empty;

    [StringLength(500)]
    public string Certifications { get; set; } = string.Empty;

    public TechnicianLevel Level { get; set; } = TechnicianLevel.FieldEngineer;

    public TechnicianStatus Status { get; set; } = TechnicianStatus.Available;

    public bool IsOnCall { get; set; } = true;

    [Range(1, 20)]
    public int DailyCapacity { get; set; } = 5;

    public int? PrimaryStoreId { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal AverageRating { get; set; } = 0m;

    public int TotalCompletedTasks { get; set; }

    public DateTime LastAssignedDate { get; set; } = DateTime.Now;

    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;

    // Navigation
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Store? PrimaryStore { get; set; }
    public virtual ICollection<TechnicianTask> Tasks { get; set; } = new List<TechnicianTask>();
}

/// <summary>
/// Công việc/phiếu giao cho kỹ thuật viên trong từng giai đoạn (khảo sát, lắp đặt, bảo trì,...)
/// </summary>
public class TechnicianTask
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }

    [Required]
    public int TechnicianProfileId { get; set; }

    public TechnicianTaskType TaskType { get; set; } = TechnicianTaskType.Installation;

    public TechnicianTaskStatus Status { get; set; } = TechnicianTaskStatus.Pending;

    public TechnicianTaskPriority Priority { get; set; } = TechnicianTaskPriority.Normal;

    public DateTime ScheduledStart { get; set; } = DateTime.Now;

    public DateTime? ScheduledEnd { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    [StringLength(300)]
    public string Location { get; set; } = string.Empty;

    [StringLength(100)]
    public string CustomerContact { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;

    [StringLength(500)]
    public string RequiredEquipment { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;

    // Navigation
    public virtual TechnicianProfile Technician { get; set; } = null!;
    public virtual Order Order { get; set; } = null!;
}

public enum TechnicianLevel
{
    FieldEngineer = 1,
    SeniorEngineer = 2,
    TeamLead = 3,
    Supervisor = 4
}

public enum TechnicianStatus
{
    Available = 1,
    Busy = 2,
    OnLeave = 3,
    OffDuty = 4,
    Suspended = 5
}

public enum TechnicianTaskType
{
    FeasibilitySurvey = 1,
    Installation = 2,
    Maintenance = 3,
    Repair = 4,
    Deactivation = 5
}

public enum TechnicianTaskStatus
{
    Pending = 1,
    Scheduled = 2,
    InProgress = 3,
    Completed = 4,
    Failed = 5,
    Cancelled = 6
}

public enum TechnicianTaskPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Critical = 4
}

