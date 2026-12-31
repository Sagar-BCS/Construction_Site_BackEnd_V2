/*
Post-Deployment Script Template (SQL Server 2012 / Sql110 Compatible)
--------------------------------------------------------------------------------------
Seeds clean V2 navigation items into [dbo].[MenuItems] and default shift presets into
[dbo].[WorkSchedulePresets] using SQL 2012-safe MERGE statements.
Deferred Task/Work Board routes are intentionally omitted until CP-DEFERRED.0.
--------------------------------------------------------------------------------------
*/

MERGE [dbo].[MenuItems] AS [target]
USING (VALUES
    (N'Dashboard',         N'/dashboard',    N'layout-dashboard', N'SuperAdmin,Admin,Manager,Supervisor,Employee',  1, N'Daily Ops',         1),
    (N'Attendance',        N'/attendance',   N'calendar-check',   N'SuperAdmin,Admin,Manager,Supervisor,Employee',  2, N'Daily Ops',         1),
    (N'Sites',             N'/sites',        N'building-2',       N'SuperAdmin,Admin,Manager',                      3, N'Management',        1),
    (N'Users',             N'/users',        N'users',            N'SuperAdmin,Admin',                              4, N'Management',        1),
    (N'Workers',           N'/workers',      N'hard-hat',         N'SuperAdmin,Admin,Manager,Supervisor',           5, N'Management',        1),
    (N'Contractors',       N'/contractors',  N'briefcase',        N'SuperAdmin,Admin,Manager,Supervisor',           6, N'Management',        1),
    (N'Stocks',            N'/stocks',       N'package',          N'SuperAdmin,Admin,Manager,Supervisor',           7, N'Management',        1),
    (N'Machinery',         N'/machinery',    N'tractor',          N'SuperAdmin,Admin,Manager,Supervisor',           8, N'Equipment',         1),
    (N'Machinery Reports', N'/reports',      N'bar-chart-3',      N'SuperAdmin,Admin,Manager',                      9, N'Finance & Reports', 1),
    (N'Expenses',          N'/expenses',     N'receipt',          N'SuperAdmin,Admin,Manager,Supervisor,Employee', 10, N'Finance & Reports', 1),
    (N'Salary Slips',      N'/salary-slips', N'file-text',        N'SuperAdmin,Admin,Manager,Supervisor,Employee', 11, N'Finance & Reports', 1),
    (N'Settings',          N'/settings',     N'settings',         N'SuperAdmin,Admin,Manager,Supervisor,Employee', 12, N'System',            1)
) AS [source] ([Title], [Route], [Icon], [Roles], [DisplayOrder], [GroupName], [IsActive])
ON [target].[Route] = [source].[Route]
WHEN MATCHED THEN
    UPDATE SET
        [target].[Title]        = [source].[Title],
        [target].[Icon]         = [source].[Icon],
        [target].[Roles]        = [source].[Roles],
        [target].[DisplayOrder] = [source].[DisplayOrder],
        [target].[GroupName]    = [source].[GroupName],
        [target].[IsActive]     = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Title], [Route], [Icon], [Roles], [DisplayOrder], [GroupName], [IsActive])
    VALUES ([source].[Title], [source].[Route], [source].[Icon], [source].[Roles], [source].[DisplayOrder], [source].[GroupName], [source].[IsActive]);
GO

MERGE [dbo].[WorkSchedulePresets] AS [target]
USING (VALUES
    (N'Whole Day', CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), 1, 1),
    (N'Morning',   CAST('08:00:00' AS TIME(0)), CAST('12:00:00' AS TIME(0)), 1, 2),
    (N'Afternoon', CAST('13:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), 1, 3),
    (N'Evening',   CAST('17:00:00' AS TIME(0)), CAST('21:00:00' AS TIME(0)), 1, 4)
) AS [source] ([Label], [StartTime], [EndTime], [IsDefault], [DisplayOrder])
ON [target].[Label] = [source].[Label]
   AND [target].[UserId] IS NULL
   AND [target].[SiteId] IS NULL
   AND [target].[IsDefault] = 1
WHEN MATCHED THEN
    UPDATE SET
        [target].[StartTime]    = [source].[StartTime],
        [target].[EndTime]      = [source].[EndTime],
        [target].[DisplayOrder] = [source].[DisplayOrder]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Label], [StartTime], [EndTime], [UserId], [SiteId], [IsDefault], [DisplayOrder])
    VALUES ([source].[Label], [source].[StartTime], [source].[EndTime], NULL, NULL, [source].[IsDefault], [source].[DisplayOrder]);
GO

MERGE [dbo].[UserDetails] AS [target]
USING (VALUES
    (N'USR-DEV-SUPERADMIN', N'Super Admin',     N'9999999901', N'superadmin@gmail.com', N'SuperAdmin', N'Active', N'v2.KlcQhgV1QoCdZlKKoxGddq9JCw1jK47KgDNhfwj/xfEB0ynjxzXyfjK8KsCdnWDo'),
    (N'USR-DEV-ADMIN',      N'Site Admin',      N'9999999902', N'admin@gmail.com',      N'Admin',      N'Active', N'v2.T+oXTt+0Dscpzupl1Mz8BgkvkOCJqgrZ5OF4OvvCwDyOJ+RJX+Eiynvjs7yJ6uhW'),
    (N'USR-DEV-MANAGER',    N'Site Manager',    N'9999999903', N'manager@gmail.com',    N'Manager',    N'Active', N'v2.UqLtatqXFy+PfxwrFKRwZA1jy6jBHSrECoT3gJEbNfx7KbaJJ1VagqxuzO7oJETq'),
    (N'USR-DEV-SUPERVISOR', N'Site Supervisor', N'9999999904', N'sup@gmail.com',        N'Supervisor', N'Active', N'v2.ysFVcW9HYcbUMM2EpXM0edbXClk982rSxmwVv1GROO6VsSkZieQ52ghqGwCdHOjN'),
    (N'USR-DEV-EMPLOYEE',   N'Site Employee',   N'9999999905', N'emp@gmail.com',        N'Employee',   N'Active', N'v2.bQ6c2jnupBd4rLHMCl63qv7fLYLJmrAY9HjeysTBxzGjtvVCGVRQrqMfk1mtTsNj')
) AS [source] ([Id], [FullName], [ContactNumber], [Email], [Role], [Status], [Password])
ON [target].[Email] = [source].[Email]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [FullName], [ContactNumber], [Email], [Role], [Status], [Password])
    VALUES ([source].[Id], [source].[FullName], [source].[ContactNumber], [source].[Email], [source].[Role], [source].[Status], [source].[Password]);
GO

IF '$(SeedDummyData)' = '1'
BEGIN
:r .\Seed.DummyData.sql
END
GO
