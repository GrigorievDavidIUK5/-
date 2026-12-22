using System.ComponentModel.DataAnnotations;

namespace NetIncident.Models;

public class Role
{
    public int RoleId { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public ICollection<User> Users { get; set; } = new List<User>();
}

public class User
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    [Required, MaxLength(80)] public string Login { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [MaxLength(200)] public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Role? Role { get; set; }
}

public class Subscriber
{
    public int SubscriberId { get; set; }
    public int? UserId { get; set; }
    [Required, MaxLength(160)] public string FullName { get; set; } = "";
    [MaxLength(30)] public string? Phone { get; set; }
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    public int DistrictId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public User? User { get; set; }
    public District? District { get; set; }
}

public class Employee
{
    public int EmployeeId { get; set; }
    public int? UserId { get; set; }
    [Required, MaxLength(160)] public string FullName { get; set; } = "";
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(100)] public string? Position { get; set; }
    public DateOnly? HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    public User? User { get; set; }
    public ICollection<EmployeeDistrict> Districts { get; set; } = new List<EmployeeDistrict>();
    public ICollection<EmployeeSpecialization> Specializations { get; set; } = new List<EmployeeSpecialization>();
}

public class District
{
    public int DistrictId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
}

public class EmployeeDistrict
{
    public int EmployeeDistrictId { get; set; }
    public int EmployeeId { get; set; }
    public int DistrictId { get; set; }
    public bool IsPrimary { get; set; }
    public Employee? Employee { get; set; }
    public District? District { get; set; }
}

public class Specialization
{
    public int SpecializationId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
}

public class EmployeeSpecialization
{
    public int EmployeeSpecializationId { get; set; }
    public int EmployeeId { get; set; }
    public int SpecializationId { get; set; }
    public bool IsPrimary { get; set; }
    public Employee? Employee { get; set; }
    public Specialization? Specialization { get; set; }
}

public class EquipmentType
{
    public int EquipmentTypeId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
}

public class NetworkEquipment
{
    public int EquipmentId { get; set; }
    public int EquipmentTypeId { get; set; }
    public int DistrictId { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(80)] public string? InventoryNumber { get; set; }
    [MaxLength(300)] public string? Address { get; set; }
    [MaxLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public EquipmentType? EquipmentType { get; set; }
    public District? District { get; set; }
}

public class RequestCategory
{
    public int CategoryId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
}

public class Priority
{
    public int PriorityId { get; set; }
    [Required, MaxLength(50)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public int? ResponseTime { get; set; }
}

public class RequestStatus
{
    public int StatusId { get; set; }
    [Required, MaxLength(50)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
}

public class FailureCause
{
    public int CauseId { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
}

public class ServiceRequest
{
    public int RequestId { get; set; }
    public int SubscriberId { get; set; }
    public int CreatedByUserId { get; set; }
    public int CategoryId { get; set; }
    public int PriorityId { get; set; }
    public int StatusId { get; set; }
    public int? CauseId { get; set; }
    public int DistrictId { get; set; }
    [Required, MaxLength(3000)] public string Description { get; set; } = "";
    [Required, MaxLength(30)] public string Source { get; set; } = "Личный кабинет";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
    [MaxLength(2000)] public string? Resolution { get; set; }
    public Subscriber? Subscriber { get; set; }
    public User? CreatedByUser { get; set; }
    public RequestCategory? Category { get; set; }
    public Priority? Priority { get; set; }
    public RequestStatus? Status { get; set; }
    public FailureCause? Cause { get; set; }
    public District? District { get; set; }
    public ICollection<RequestAssignment> Assignments { get; set; } = new List<RequestAssignment>();
    public ICollection<RequestEquipment> EquipmentLinks { get; set; } = new List<RequestEquipment>();
    public ICollection<RequestHistory> History { get; set; } = new List<RequestHistory>();
}

public class RequestAssignment
{
    public int AssignmentId { get; set; }
    public int RequestId { get; set; }
    public int EmployeeId { get; set; }
    public int AssignedByUserId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    [Required, MaxLength(40)] public string AssignmentStatus { get; set; } = "Назначено";
    [MaxLength(2000)] public string? WorkResult { get; set; }
    public ServiceRequest? Request { get; set; }
    public Employee? Employee { get; set; }
    public User? AssignedByUser { get; set; }
}

public class RequestEquipment
{
    public int RequestEquipmentId { get; set; }
    public int RequestId { get; set; }
    public int EquipmentId { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public ServiceRequest? Request { get; set; }
    public NetworkEquipment? Equipment { get; set; }
}

public class RequestHistory
{
    public int HistoryId { get; set; }
    public int RequestId { get; set; }
    public int UserId { get; set; }
    public int? OldStatusId { get; set; }
    public int? NewStatusId { get; set; }
    [Required, MaxLength(2000)] public string ActionDescription { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ServiceRequest? Request { get; set; }
    public User? User { get; set; }
    public RequestStatus? OldStatus { get; set; }
    public RequestStatus? NewStatus { get; set; }
}
