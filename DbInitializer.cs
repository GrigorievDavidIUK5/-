using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NetIncident.Models;

namespace NetIncident.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, string contentRoot, bool applySchema)
    {
        using IServiceScope scope = services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (applySchema)
        {
            string schemaPath = Path.Combine(contentRoot, "db", "initial_schema.sql");
            if (!File.Exists(schemaPath)) schemaPath = Path.Combine(AppContext.BaseDirectory, "db", "initial_schema.sql");
            if (!File.Exists(schemaPath))
                throw new FileNotFoundException("Не найден SQL-файл создания базы данных.", schemaPath);

            string schema = await File.ReadAllTextAsync(schemaPath);
            await db.Database.OpenConnectionAsync();
            try
            {
                await using (Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await db.Database.BeginTransactionAsync())
                {
                    foreach (string statement in schema.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (!string.IsNullOrWhiteSpace(statement))
                            await db.Database.ExecuteSqlRawAsync(statement);
                    }
                    await transaction.CommitAsync();
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        await SeedCatalogsAsync(db);
        await SeedUsersAndDemoDataAsync(db);
    }

    private static async Task SeedCatalogsAsync(AppDbContext db)
    {
        string[] roleNames =
        {
            "Администратор", "Абонент", "Оператор технической поддержки", "Диспетчер", "Технический специалист"
        };
        foreach (string name in roleNames)
        {
            if (!await db.Roles.AnyAsync(x => x.Name == name))
                db.Roles.Add(new Role { Name = name, Description = RoleDescription(name) });
        }

        string[] districts = { "Центральный", "Северный", "Южный" };
        foreach (string name in districts)
            if (!await db.Districts.AnyAsync(x => x.Name == name)) db.Districts.Add(new District { Name = name });

        string[] categories =
        {
            "Нет доступа к интернету", "Низкая скорость", "Нестабильное соединение", "Проблема с сетевым оборудованием"
        };
        foreach (string name in categories)
            if (!await db.RequestCategories.AnyAsync(x => x.Name == name)) db.RequestCategories.Add(new RequestCategory { Name = name });

        (string Name, int Minutes)[] priorities =
        {
            ("Низкий", 1440), ("Обычный", 480), ("Высокий", 120), ("Критический", 60)
        };
        foreach ((string name, int minutes) in priorities)
            if (!await db.Priorities.AnyAsync(x => x.Name == name))
                db.Priorities.Add(new Priority { Name = name, ResponseTime = minutes });

        string[] statuses = { "Новое", "На обработке", "Назначено", "В работе", "Закрыто" };
        foreach (string name in statuses)
            if (!await db.RequestStatuses.AnyAsync(x => x.Name == name)) db.RequestStatuses.Add(new RequestStatus { Name = name });

        string[] types = { "Коммутатор", "Маршрутизатор", "Распределительный узел", "Оптический терминал" };
        foreach (string name in types)
            if (!await db.EquipmentTypes.AnyAsync(x => x.Name == name)) db.EquipmentTypes.Add(new EquipmentType { Name = name });

        string[] specs = { "Линии связи", "Сетевое оборудование", "Оптические сети", "Абонентское подключение" };
        foreach (string name in specs)
            if (!await db.Specializations.AnyAsync(x => x.Name == name)) db.Specializations.Add(new Specialization { Name = name });

        string[] causes =
        {
            "Повреждение кабеля", "Неисправность сетевого оборудования", "Проблема на стороне абонента",
            "Отключение электропитания", "Причина не установлена"
        };
        foreach (string name in causes)
            if (!await db.FailureCauses.AnyAsync(x => x.Name == name)) db.FailureCauses.Add(new FailureCause { Name = name });

        await db.SaveChangesAsync();
    }

    private static async Task SeedUsersAndDemoDataAsync(AppDbContext db)
    {
        await GetOrCreateUserAsync(db, "admin", "Администратор",
            Environment.GetEnvironmentVariable("NETINCIDENT_ADMIN_PASSWORD") ?? "Admin123!", "admin@netincident.local");
        User operatorUser = await GetOrCreateUserAsync(db, "operator", "Оператор технической поддержки", "Operator123!", "operator@netincident.local");
        User dispatcher = await GetOrCreateUserAsync(db, "dispatcher", "Диспетчер", "Dispatcher123!", "dispatcher@netincident.local");
        User technician = await GetOrCreateUserAsync(db, "technician", "Технический специалист", "Technician123!", "technician@netincident.local");
        User subscriberUser = await GetOrCreateUserAsync(db, "subscriber", "Абонент", "Subscriber123!", "subscriber@netincident.local");

        District central = await db.Districts.FirstAsync(x => x.Name == "Центральный");
        if (!await db.Subscribers.AnyAsync(x => x.UserId == subscriberUser.UserId))
        {
            db.Subscribers.Add(new Subscriber
            {
                UserId = subscriberUser.UserId,
                FullName = "Демонстрационный абонент",
                Phone = "+7 900 000-00-01",
                Address = "ул. Примерная, д. 1",
                DistrictId = central.DistrictId
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Employees.AnyAsync(x => x.UserId == technician.UserId))
        {
            Employee employee = new()
            {
                UserId = technician.UserId,
                FullName = "Демонстрационный специалист",
                Phone = "+7 900 000-00-02",
                Position = "Технический специалист",
                HireDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
                IsActive = true
            };
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            Specialization spec = await db.Specializations.FirstAsync(x => x.Name == "Сетевое оборудование");
            db.EmployeeDistricts.Add(new EmployeeDistrict { EmployeeId = employee.EmployeeId, DistrictId = central.DistrictId, IsPrimary = true });
            db.EmployeeSpecializations.Add(new EmployeeSpecialization { EmployeeId = employee.EmployeeId, SpecializationId = spec.SpecializationId, IsPrimary = true });
            await db.SaveChangesAsync();
        }

        if (!await db.NetworkEquipment.AnyAsync())
        {
            EquipmentType type = await db.EquipmentTypes.FirstAsync(x => x.Name == "Коммутатор");
            db.NetworkEquipment.Add(new NetworkEquipment
            {
                EquipmentTypeId = type.EquipmentTypeId,
                DistrictId = central.DistrictId,
                Name = "Коммутатор ЦУ-01",
                InventoryNumber = "DEMO-SW-001",
                Address = "Центральный район, узел связи № 1",
                Description = "Демонстрационная запись оборудования провайдера",
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Requests.AnyAsync())
        {
            Subscriber subscriber = await db.Subscribers.FirstAsync(x => x.UserId == subscriberUser.UserId);
            RequestCategory category = await db.RequestCategories.FirstAsync();
            Priority priority = await db.Priorities.FirstAsync(x => x.Name == "Обычный");
            RequestStatus status = await db.RequestStatuses.FirstAsync(x => x.Name == "Новое");
            ServiceRequest request = new()
            {
                SubscriberId = subscriber.SubscriberId,
                CreatedByUserId = subscriberUser.UserId,
                CategoryId = category.CategoryId,
                PriorityId = priority.PriorityId,
                StatusId = status.StatusId,
                DistrictId = subscriber.DistrictId,
                Description = "Демонстрационное обращение: периодически пропадает доступ к интернету.",
                Source = "Личный кабинет",
                CreatedAt = DateTime.UtcNow
            };
            db.Requests.Add(request);
            await db.SaveChangesAsync();
            db.RequestHistory.Add(new RequestHistory
            {
                RequestId = request.RequestId,
                UserId = subscriberUser.UserId,
                NewStatusId = status.StatusId,
                ActionDescription = "Обращение создано при первоначальном заполнении демонстрационной базы."
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<User> GetOrCreateUserAsync(AppDbContext db, string login, string roleName, string password, string email)
    {
        User? existing = await db.Users.FirstOrDefaultAsync(x => x.Login == login);
        if (existing != null) return existing;

        Role role = await db.Roles.FirstAsync(x => x.Name == roleName);
        User user = new()
        {
            Login = login,
            RoleId = role.RoleId,
            Email = email,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        PasswordHasher<User> hasher = new();
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static string RoleDescription(string roleName) => roleName switch
    {
        "Администратор" => "Управление пользователями, ролями и справочниками",
        "Абонент" => "Создание и просмотр собственных обращений",
        "Оператор технической поддержки" => "Приём и регистрация обращений абонентов",
        "Диспетчер" => "Назначение специалистов и контроль обработки обращений",
        "Технический специалист" => "Диагностика, устранение неисправностей и фиксация результата",
        _ => "Роль пользователя системы"
    };
}
