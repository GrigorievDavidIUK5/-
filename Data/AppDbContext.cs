using Microsoft.EntityFrameworkCore;
using NetIncident.Models;

namespace NetIncident.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<EmployeeDistrict> EmployeeDistricts => Set<EmployeeDistrict>();
    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<EmployeeSpecialization> EmployeeSpecializations => Set<EmployeeSpecialization>();
    public DbSet<EquipmentType> EquipmentTypes => Set<EquipmentType>();
    public DbSet<NetworkEquipment> NetworkEquipment => Set<NetworkEquipment>();
    public DbSet<RequestCategory> RequestCategories => Set<RequestCategory>();
    public DbSet<Priority> Priorities => Set<Priority>();
    public DbSet<RequestStatus> RequestStatuses => Set<RequestStatus>();
    public DbSet<FailureCause> FailureCauses => Set<FailureCause>();
    public DbSet<ServiceRequest> Requests => Set<ServiceRequest>();
    public DbSet<RequestAssignment> RequestAssignments => Set<RequestAssignment>();
    public DbSet<RequestEquipment> RequestEquipment => Set<RequestEquipment>();
    public DbSet<RequestHistory> RequestHistory => Set<RequestHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Явные имена таблиц и ключей исключают неоднозначность соглашений EF Core.
        modelBuilder.Entity<Role>().ToTable("Roles").HasKey(x => x.RoleId);
        modelBuilder.Entity<User>().ToTable("Users").HasKey(x => x.UserId);
        modelBuilder.Entity<Subscriber>().ToTable("Subscribers").HasKey(x => x.SubscriberId);
        modelBuilder.Entity<Employee>().ToTable("Employees").HasKey(x => x.EmployeeId);
        modelBuilder.Entity<District>().ToTable("Districts").HasKey(x => x.DistrictId);
        modelBuilder.Entity<EmployeeDistrict>().ToTable("EmployeeDistricts").HasKey(x => x.EmployeeDistrictId);
        modelBuilder.Entity<Specialization>().ToTable("Specializations").HasKey(x => x.SpecializationId);
        modelBuilder.Entity<EmployeeSpecialization>().ToTable("EmployeeSpecializations").HasKey(x => x.EmployeeSpecializationId);
        modelBuilder.Entity<EquipmentType>().ToTable("EquipmentTypes").HasKey(x => x.EquipmentTypeId);
        modelBuilder.Entity<NetworkEquipment>().ToTable("NetworkEquipment").HasKey(x => x.EquipmentId);
        modelBuilder.Entity<RequestCategory>().ToTable("RequestCategories").HasKey(x => x.CategoryId);
        modelBuilder.Entity<Priority>().ToTable("Priorities").HasKey(x => x.PriorityId);
        modelBuilder.Entity<RequestStatus>().ToTable("RequestStatuses").HasKey(x => x.StatusId);
        modelBuilder.Entity<FailureCause>().ToTable("FailureCauses").HasKey(x => x.CauseId);
        modelBuilder.Entity<ServiceRequest>().ToTable("Requests").HasKey(x => x.RequestId);
        modelBuilder.Entity<RequestAssignment>().ToTable("RequestAssignments").HasKey(x => x.AssignmentId);
        modelBuilder.Entity<RequestEquipment>().ToTable("RequestEquipment").HasKey(x => x.RequestEquipmentId);
        modelBuilder.Entity<RequestHistory>().ToTable("RequestHistory").HasKey(x => x.HistoryId);

        modelBuilder.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.Login).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
        modelBuilder.Entity<Subscriber>().HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");
        modelBuilder.Entity<Employee>().HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");
        modelBuilder.Entity<District>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Specialization>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<EquipmentType>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<RequestCategory>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Priority>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<RequestStatus>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<FailureCause>().HasIndex(x => x.Name).IsUnique();

        modelBuilder.Entity<User>().HasOne(x => x.Role).WithMany(x => x.Users)
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Subscriber>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Subscriber>().HasOne(x => x.District).WithMany()
            .HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Employee>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<EmployeeDistrict>().HasOne(x => x.Employee).WithMany(x => x.Districts)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<EmployeeDistrict>().HasOne(x => x.District).WithMany()
            .HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeDistrict>().HasIndex(x => new { x.EmployeeId, x.DistrictId }).IsUnique();
        modelBuilder.Entity<EmployeeDistrict>().HasIndex(x => x.EmployeeId).IsUnique()
            .HasFilter("\"IsPrimary\" = TRUE");

        modelBuilder.Entity<EmployeeSpecialization>().HasOne(x => x.Employee).WithMany(x => x.Specializations)
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<EmployeeSpecialization>().HasOne(x => x.Specialization).WithMany()
            .HasForeignKey(x => x.SpecializationId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeSpecialization>().HasIndex(x => new { x.EmployeeId, x.SpecializationId }).IsUnique();
        modelBuilder.Entity<EmployeeSpecialization>().HasIndex(x => x.EmployeeId).IsUnique()
            .HasFilter("\"IsPrimary\" = TRUE");

        modelBuilder.Entity<NetworkEquipment>().HasOne(x => x.EquipmentType).WithMany()
            .HasForeignKey(x => x.EquipmentTypeId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<NetworkEquipment>().HasOne(x => x.District).WithMany()
            .HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<NetworkEquipment>().HasIndex(x => x.InventoryNumber).IsUnique()
            .HasFilter("\"InventoryNumber\" IS NOT NULL");

        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Subscriber).WithMany()
            .HasForeignKey(x => x.SubscriberId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.CreatedByUser).WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Category).WithMany()
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Priority).WithMany()
            .HasForeignKey(x => x.PriorityId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Status).WithMany()
            .HasForeignKey(x => x.StatusId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Cause).WithMany()
            .HasForeignKey(x => x.CauseId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.District).WithMany()
            .HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasIndex(x => new { x.StatusId, x.CreatedAt });
        modelBuilder.Entity<ServiceRequest>().HasIndex(x => new { x.SubscriberId, x.CreatedAt });

        modelBuilder.Entity<RequestAssignment>().HasOne(x => x.Request).WithMany(x => x.Assignments)
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RequestAssignment>().HasOne(x => x.Employee).WithMany()
            .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestAssignment>().HasOne(x => x.AssignedByUser).WithMany()
            .HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestAssignment>().HasIndex(x => new { x.RequestId, x.EmployeeId })
            .IsUnique().HasFilter("\"CompletedAt\" IS NULL");

        modelBuilder.Entity<RequestEquipment>().HasOne(x => x.Request).WithMany(x => x.EquipmentLinks)
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RequestEquipment>().HasOne(x => x.Equipment).WithMany()
            .HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestEquipment>().HasIndex(x => new { x.RequestId, x.EquipmentId }).IsUnique();

        modelBuilder.Entity<RequestHistory>().HasOne(x => x.Request).WithMany(x => x.History)
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RequestHistory>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestHistory>().HasOne(x => x.OldStatus).WithMany()
            .HasForeignKey(x => x.OldStatusId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<RequestHistory>().HasOne(x => x.NewStatus).WithMany()
            .HasForeignKey(x => x.NewStatusId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ServiceRequest>().Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<ServiceRequest>().Property(x => x.ClosedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<User>().Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<Subscriber>().Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<RequestAssignment>().Property(x => x.AssignedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<RequestAssignment>().Property(x => x.StartedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<RequestAssignment>().Property(x => x.CompletedAt).HasColumnType("timestamp with time zone");
        modelBuilder.Entity<RequestHistory>().Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
    }
}
