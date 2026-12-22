using System.ComponentModel.DataAnnotations;
using NetIncident.Models;

namespace NetIncident.ViewModels;

public sealed class LoginViewModel
{
    [Required, StringLength(80)] public string Login { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
}

public sealed class RequestFormViewModel
{
    public int? SubscriberId { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required] public int PriorityId { get; set; }
    [Required, StringLength(3000, MinimumLength = 5)] public string Description { get; set; } = "";
    public string Source { get; set; } = "Телефон";
}

public sealed class RequestEditViewModel
{
    public int RequestId { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required] public int PriorityId { get; set; }
    [Required, StringLength(3000, MinimumLength = 5)] public string Description { get; set; } = "";
    public List<RequestCategory> Categories { get; set; } = new();
    public List<Priority> Priorities { get; set; } = new();
}

public sealed class RequestIndexViewModel
{
    public List<ServiceRequest> Requests { get; set; } = new();
    public List<RequestStatus> Statuses { get; set; } = new();
    public List<Priority> Priorities { get; set; } = new();
    public string? Search { get; set; }
    public int? StatusId { get; set; }
    public int? PriorityId { get; set; }
}

public sealed class UserFormViewModel
{
    public int? UserId { get; set; }
    [Required, StringLength(80, MinimumLength = 3)] public string Login { get; set; } = "";
    [EmailAddress, StringLength(200)] public string? Email { get; set; }
    [Required] public int RoleId { get; set; }
    [DataType(DataType.Password)] public string? Password { get; set; }
    public bool IsActive { get; set; } = true;
    public int? SubscriberId { get; set; }
    public int? EmployeeId { get; set; }
    public List<Role> Roles { get; set; } = new();
    public List<Subscriber> UnlinkedSubscribers { get; set; } = new();
    public List<Employee> UnlinkedEmployees { get; set; } = new();
}

public sealed class SubscriberFormViewModel
{
    public int? SubscriberId { get; set; }
    public int? UserId { get; set; }
    [Required, StringLength(160)] public string FullName { get; set; } = "";
    [Phone, StringLength(30)] public string? Phone { get; set; }
    [Required, StringLength(300)] public string Address { get; set; } = "";
    [Required] public int DistrictId { get; set; }
    public List<District> Districts { get; set; } = new();
    public List<User> SubscriberUsers { get; set; } = new();
}

public sealed class EmployeeFormViewModel
{
    public int? EmployeeId { get; set; }
    public int? UserId { get; set; }
    [Required, StringLength(160)] public string FullName { get; set; } = "";
    [Phone, StringLength(30)] public string? Phone { get; set; }
    [StringLength(100)] public string? Position { get; set; }
    public DateOnly? HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    public int[] DistrictIds { get; set; } = Array.Empty<int>();
    public int? PrimaryDistrictId { get; set; }
    public int[] SpecializationIds { get; set; } = Array.Empty<int>();
    public int? PrimarySpecializationId { get; set; }
    public List<District> Districts { get; set; } = new();
    public List<Specialization> Specializations { get; set; } = new();
    public List<User> TechnicalUsers { get; set; } = new();
}

public sealed class EquipmentFormViewModel
{
    public int? EquipmentId { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(80)] public string? InventoryNumber { get; set; }
    [StringLength(300)] public string? Address { get; set; }
    [StringLength(1000)] public string? Description { get; set; }
    [Required] public int EquipmentTypeId { get; set; }
    [Required] public int DistrictId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<EquipmentType> Types { get; set; } = new();
    public List<District> Districts { get; set; } = new();
}

public sealed class CatalogItemViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(300)] public string? Description { get; set; }
    [Range(1, 1000000)] public int? ResponseTime { get; set; }
    public string Catalog { get; set; } = "";
    public string CatalogTitle { get; set; } = "";
}

public sealed class CatalogIndexViewModel
{
    public string Catalog { get; set; } = "";
    public string Title { get; set; } = "";
    public List<CatalogItemViewModel> Items { get; set; } = new();
}

public sealed class ReportViewModel
{
    public int TotalRequests { get; set; }
    public int OpenRequests { get; set; }
    public int ClosedRequests { get; set; }
    public int ActiveEmployees { get; set; }
    public List<ReportRow> ByStatus { get; set; } = new();
    public List<ReportRow> ByPriority { get; set; } = new();
    public List<ReportRow> ByCategory { get; set; } = new();
    public List<ReportRow> ByDistrict { get; set; } = new();
}

public sealed class ReportRow
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}
