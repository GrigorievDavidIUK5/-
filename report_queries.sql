-- Примеры отчётных SQL-запросов для PostgreSQL 18. Только чтение.

-- 1. Количество обращений по статусам.
SELECT s."Name" AS status, COUNT(*) AS requests_count
FROM "Requests" r
JOIN "RequestStatuses" s ON s."StatusId" = r."StatusId"
GROUP BY s."Name"
ORDER BY requests_count DESC;

-- 2. Количество обращений по приоритетам.
SELECT p."Name" AS priority, COUNT(*) AS requests_count
FROM "Requests" r
JOIN "Priorities" p ON p."PriorityId" = r."PriorityId"
GROUP BY p."Name"
ORDER BY requests_count DESC;

-- 3. Открытые обращения по районам.
SELECT d."Name" AS district, COUNT(*) AS open_requests
FROM "Requests" r
JOIN "Districts" d ON d."DistrictId" = r."DistrictId"
JOIN "RequestStatuses" s ON s."StatusId" = r."StatusId"
WHERE s."Name" <> 'Закрыто'
GROUP BY d."Name"
ORDER BY open_requests DESC;

-- 4. Число активных назначений по техническим специалистам.
SELECT e."FullName", COUNT(*) AS active_assignments
FROM "RequestAssignments" a
JOIN "Employees" e ON e."EmployeeId" = a."EmployeeId"
WHERE a."CompletedAt" IS NULL
GROUP BY e."EmployeeId", e."FullName"
ORDER BY active_assignments DESC, e."FullName";

-- 5. Среднее время от регистрации до закрытия (для закрытых обращений).
SELECT AVG(r."ClosedAt" - r."CreatedAt") AS average_resolution_time
FROM "Requests" r
JOIN "RequestStatuses" s ON s."StatusId" = r."StatusId"
WHERE s."Name" = 'Закрыто' AND r."ClosedAt" IS NOT NULL;

-- 6. Хронология действий одного обращения (замените номер обращения).
SELECT h."CreatedAt", u."Login", h."ActionDescription",
       old_s."Name" AS old_status, new_s."Name" AS new_status
FROM "RequestHistory" h
JOIN "Users" u ON u."UserId" = h."UserId"
LEFT JOIN "RequestStatuses" old_s ON old_s."StatusId" = h."OldStatusId"
LEFT JOIN "RequestStatuses" new_s ON new_s."StatusId" = h."NewStatusId"
WHERE h."RequestId" = 1
ORDER BY h."CreatedAt";
