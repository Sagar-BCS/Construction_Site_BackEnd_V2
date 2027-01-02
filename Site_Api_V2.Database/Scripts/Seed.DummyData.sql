/*
SQL Server 2012 (Sql110) Compatible Dummy Data Seed Script
--------------------------------------------------------------------------------------
Executed via Script.PostDeployment.sql when SQLCMD variable $(SeedDummyData) = '1'.
Single-batch idempotent MERGE statements using natural-key lookups and relative dates.
Skips MenuItems and Logs (runtime/system-only).
--------------------------------------------------------------------------------------
*/

DECLARE @Today DATE = CAST(SYSUTCDATETIME() AS DATE);
DECLARE @Now DATETIME2(7) = SYSUTCDATETIME();

-- 1. dbo.UserDetails (15 new rows + 5 existing USR-DEV-* = 20 total; password = pass1234)
MERGE [dbo].[UserDetails] AS [target]
USING (VALUES
    (N'USR-ATT-TEST-1', N'att-test-emp-1 (Rohan Kulkarni)', N'Male',   N'9810000101', N'att-test-emp-1@gmail.com', N'Employee',   N'Active', N'v2.9F5WdTjJ+eF93tdg8fd66K/ezUDPs0NkknoOnTi3YXlQvEJiMOgK6qnRh3LCcqVi'),
    (N'USR-ATT-TEST-2', N'att-test-emp-2 (Neha Deshmukh)',  N'Female', N'9810000102', N'att-test-emp-2@gmail.com', N'Employee',   N'Active', N'v2.17f861M1JdvbnYXfgRJ8KCLAM+DB8KsJQGI+Ry9qmhTbT/ND393/7lxJS1s8yFFV'),
    (N'USR-MGR-01',     N'Vikram Joshi',                    N'Male',   N'9810000201', N'mgr-01@gmail.com',         N'Manager',    N'Active', N'v2.VmCMRA5/2QFhsxqEdcR08RTS1CWCVX8CyJUwh36ESNBCv+LzJ+5cEWjCstLxiUyH'),
    (N'USR-MGR-02',     N'Ananya Nair',                     N'Female', N'9810000202', N'mgr-02@gmail.com',         N'Manager',    N'Active', N'v2.TlgOFz3/cAyAAJAarDGrYVHUa8s+wBviYV6PG+jEqxSIZfNFFf8rvH1ykF8RQdFt'),
    (N'USR-MGR-03',     N'Suresh Menon',                    N'Male',   N'9810000203', N'mgr-03@gmail.com',         N'Manager',    N'Active', N'v2.KQ3dlJwBViKeWtlrBvK8COeaju4VFd77nRsB7OZjkeUiDVKAREcbhhq40nXS+Ext'),
    (N'USR-SUP-01',     N'Manoj Patil',                     N'Male',   N'9810000301', N'sup-01@gmail.com',         N'Supervisor', N'Active', N'v2.XnPbBf8M9+R/J2cR6hk+4W+U6bvq+mMDy3xB5yPxpdT63P/LAQMCtajwvmfuQevh'),
    (N'USR-SUP-02',     N'Deepak Verma',                    N'Male',   N'9810000302', N'sup-02@gmail.com',         N'Supervisor', N'Active', N'v2.htevFZFRWpeklLbKO7upLXZBa3DVur2kqXSj+9YuzhMgO27pnjE4Nok15jVc6xO4'),
    (N'USR-SUP-03',     N'Kiran Rao',                       N'Male',   N'9810000303', N'sup-03@gmail.com',         N'Supervisor', N'Active', N'v2.kzj3yYaIuRawKXclf+PXQ594C8X/eOVSxMIqVBjbQw3lCfYuBj13VOGlXKKstGDA'),
    (N'USR-SUP-04',     N'Prakash Shinde',                  N'Male',   N'9810000304', N'sup-04@gmail.com',         N'Supervisor', N'Active', N'v2.u9r1InO0RYGcz0+A0q+5AaKJBn43uOmvWfmCmSbtFYd0wDDj+il6zvzvAz+ZalR5'),
    (N'USR-EMP-01',     N'Amit Tiwari',                     N'Male',   N'9810000401', N'emp-01@gmail.com',         N'Employee',   N'Active', N'v2.9LPjUD5/fKtSk574OROjBqPRNoKUeabnGQQcgKi/mBwTCrWOkjEqqFS+zgCUcXiQ'),
    (N'USR-EMP-02',     N'Pooja Sawant',                    N'Female', N'9810000402', N'emp-02@gmail.com',         N'Employee',   N'Active', N'v2.frl/qVyequKzjlANUNRB/nnBUwq8J0u+jb7HGK+GRLEJ3SkoX5xF5U+NFaRkOz2I'),
    (N'USR-EMP-03',     N'Rahul More',                      N'Male',   N'9810000403', N'emp-03@gmail.com',         N'Employee',   N'Active', N'v2.9fEyLQjkPsDVy83R0zHZ7goPvjCTN9XrwakoYAEHMsTmE3UlqYd000c4zNqvVt4F'),
    (N'USR-EMP-04',     N'Sneha Iyer',                      N'Female', N'9810000404', N'emp-04@gmail.com',         N'Employee',   N'Active', N'v2.9EH7Rn9QdJNOke/WgKypOZGwQNnxaVYHEMvURJKwFNQuu1yCRFQtogriPF7T5Gzg'),
    (N'USR-EMP-05',     N'Nikhil Pawar',                    N'Male',   N'9810000405', N'emp-05@gmail.com',         N'Employee',   N'Active', N'v2.yt/4JMogY6EQgoL3AGCH21LJJxx8kFHuEAyRL6wqmOM0wSwjFtnFfCRz3D/oU1c4'),
    (N'USR-EMP-06',     N'Divya Shetty',                    N'Female', N'9810000406', N'emp-06@gmail.com',         N'Employee',   N'Active', N'v2.ZVYnt5vmeoovbEQFm5GJeP0PdNf1E7RCk1cKytcn0pFbvybaJp6LuO1lLitBWX9+')
) AS [source] ([Id], [FullName], [Gender], [ContactNumber], [Email], [Role], [Status], [Password])
ON [target].[Email] = [source].[Email]
WHEN MATCHED THEN
    UPDATE SET
        [target].[FullName]      = [source].[FullName],
        [target].[Gender]        = [source].[Gender],
        [target].[ContactNumber] = [source].[ContactNumber],
        [target].[Role]          = [source].[Role],
        [target].[Status]        = [source].[Status]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [FullName], [Gender], [ContactNumber], [Email], [Role], [Status], [Password], [CreatedBy])
    VALUES ([source].[Id], [source].[FullName], [source].[Gender], [source].[ContactNumber], [source].[Email], [source].[Role], [source].[Status], [source].[Password], N'USR-DEV-SUPERADMIN');

-- 2. dbo.ConstructionSites (14 rows: [SITE-01]..[SITE-14], 12 Active + 2 Inactive)
MERGE [dbo].[ConstructionSites] AS [target]
USING (VALUES
    (N'[SITE-01] Skyline Residency',    N'Andheri West, Mumbai',     N'https://www.google.com/maps/@19.136300,72.827700,16z', CAST(19.136300 AS DECIMAL(9,6)), CAST(72.827700 AS DECIMAL(9,6)), N'Podium slab rebar & concreting [SUP: Site Supervisor]',     N'USR-DEV-SUPERVISOR', 1),
    (N'[SITE-02] Metro Corridor P4',    N'Kothrud, Pune',            N'https://www.google.com/maps/@18.507400,73.807700,16z', CAST(18.507400 AS DECIMAL(9,6)), CAST(73.807700 AS DECIMAL(9,6)), N'Pier cap formwork & curing [SUP: Manoj Patil]',            N'USR-SUP-01',         1),
    (N'[SITE-03] Emerald IT Park',      N'Hinjewadi Phase 2, Pune',  N'https://www.google.com/maps/@18.591300,73.738900,16z', CAST(18.591300 AS DECIMAL(9,6)), CAST(73.738900 AS DECIMAL(9,6)), N'MEP riser & conduit rough-in [SUP: Deepak Verma]',         N'USR-SUP-02',         1),
    (N'[SITE-04] Harbour Logistics Hub',N'Nhava Sheva, Navi Mumbai', N'https://www.google.com/maps/@18.952200,72.948600,16z', CAST(18.952200 AS DECIMAL(9,6)), CAST(72.948600 AS DECIMAL(9,6)), N'Warehouse grade slab & joints [SUP: Kiran Rao]',           N'USR-SUP-03',         1),
    (N'[SITE-05] Crest Commercial',     N'BKC Annex, Mumbai',        N'https://www.google.com/maps/@19.065300,72.868200,16z', CAST(19.065300 AS DECIMAL(9,6)), CAST(72.868200 AS DECIMAL(9,6)), N'Facade glazing brackets & plaster [SUP: Prakash Shinde]',    N'USR-SUP-04',         1),
    (N'[SITE-06] Greenfield Villas',    N'Baner, Pune',              N'https://www.google.com/maps/@18.559000,73.786800,16z', CAST(18.559000 AS DECIMAL(9,6)), CAST(73.786800 AS DECIMAL(9,6)), N'Boundary wall masonry & drainage [SUP: Unassigned]',       NULL,                  1),
    (N'[SITE-07] Riverfront Bridge',    N'Pimpri-Chinchwad, Pune',   N'https://www.google.com/maps/@18.629800,73.799700,16z', CAST(18.629800 AS DECIMAL(9,6)), CAST(73.799700 AS DECIMAL(9,6)), N'Abutment pile cap excavation [SUP: Unassigned]',           NULL,                  1),
    (N'[SITE-08] Horizon Civic Center', N'Vashi, Navi Mumbai',       N'https://www.google.com/maps/@19.077100,72.998600,16z', CAST(19.077100 AS DECIMAL(9,6)), CAST(72.998600 AS DECIMAL(9,6)), N'Basement waterproofing & screed [SUP: Unassigned]',          NULL,                  1),
    (N'[SITE-09] Solitaire Hospital',   N'Thane West, Thane',        N'https://www.google.com/maps/@19.218300,72.978100,16z', CAST(19.218300 AS DECIMAL(9,6)), CAST(72.978100 AS DECIMAL(9,6)), N'HVAC ducting & partition framing [SUP: Unassigned]',       NULL,                  1),
    (N'[SITE-10] Western Bypass Pkg-2', N'Panvel, Raigad',           N'https://www.google.com/maps/@18.989400,73.117500,16z', CAST(18.989400 AS DECIMAL(9,6)), CAST(73.117500 AS DECIMAL(9,6)), N'Sub-base compaction & kerbstones [SUP: Unassigned]',       NULL,                  1),
    (N'[SITE-11] Orion Cold Storage',   N'Taloja MIDC, Navi Mumbai', NULL,                                                    NULL,                           NULL,                           N'Insulated panel erection [SUP: Unassigned]',               NULL,                  1),
    (N'[SITE-12] Lotus School Block',   N'Kharghar, Navi Mumbai',    NULL,                                                    NULL,                           NULL,                           N'First floor brick masonry [SUP: Unassigned]',              NULL,                  1),
    (N'[SITE-13] Old Quarry Depot',     N'Lonavala, Pune',           NULL,                                                    NULL,                           NULL,                           N'Decommissioned aggregate yard [SUP: Unassigned]',          NULL,                  0),
    (N'[SITE-14] Phase-0 Legacy Annex', N'Dadar, Mumbai',            NULL,                                                    NULL,                           NULL,                           N'Handed over & archived [SUP: Unassigned]',                 NULL,                  0)
) AS [source] ([SiteName], [Location], [GoogleMapsUrl], [Latitude], [Longitude], [Description], [SupervisorId], [IsActive])
ON [target].[SiteName] = [source].[SiteName]
WHEN MATCHED THEN
    UPDATE SET
        [target].[Location]      = [source].[Location],
        [target].[GoogleMapsUrl] = [source].[GoogleMapsUrl],
        [target].[Latitude]      = [source].[Latitude],
        [target].[Longitude]     = [source].[Longitude],
        [target].[Description]   = [source].[Description],
        [target].[SupervisorId]  = [source].[SupervisorId],
        [target].[IsActive]      = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([SiteName], [Location], [GoogleMapsUrl], [Latitude], [Longitude], [Description], [SupervisorId], [CreatedBy], [IsActive])
    VALUES ([source].[SiteName], [source].[Location], [source].[GoogleMapsUrl], [source].[Latitude], [source].[Longitude], [source].[Description], [source].[SupervisorId], N'USR-DEV-ADMIN', [source].[IsActive]);

-- 3. dbo.UserSiteAssignments (24 rows: max 1 Supervisor & max 1 Manager per site, multi-site Managers)
MERGE [dbo].[UserSiteAssignments] AS [target]
USING (
    SELECT [v].[UserId], [s].[SiteId]
    FROM (VALUES
        -- 5 Supervisors (1 per site on [SITE-01]..[SITE-05])
        (N'USR-DEV-SUPERVISOR', N'[SITE-01] Skyline Residency'),
        (N'USR-SUP-01',         N'[SITE-02] Metro Corridor P4'),
        (N'USR-SUP-02',         N'[SITE-03] Emerald IT Park'),
        (N'USR-SUP-03',         N'[SITE-04] Harbour Logistics Hub'),
        (N'USR-SUP-04',         N'[SITE-05] Crest Commercial'),
        -- 10 Manager assignments (max 1 Manager per site, multi-site Managers across [SITE-01]..[SITE-10])
        (N'USR-DEV-MANAGER',    N'[SITE-01] Skyline Residency'),
        (N'USR-DEV-MANAGER',    N'[SITE-02] Metro Corridor P4'),
        (N'USR-MGR-01',         N'[SITE-03] Emerald IT Park'),
        (N'USR-MGR-01',         N'[SITE-04] Harbour Logistics Hub'),
        (N'USR-MGR-01',         N'[SITE-05] Crest Commercial'),
        (N'USR-MGR-02',         N'[SITE-06] Greenfield Villas'),
        (N'USR-MGR-02',         N'[SITE-07] Riverfront Bridge'),
        (N'USR-MGR-02',         N'[SITE-08] Horizon Civic Center'),
        (N'USR-MGR-03',         N'[SITE-09] Solitaire Hospital'),
        (N'USR-MGR-03',         N'[SITE-10] Western Bypass Pkg-2'),
        -- 9 Employee assignments (USR-ATT-TEST-1 -> [SITE-01], USR-ATT-TEST-2 -> [SITE-02])
        (N'USR-ATT-TEST-1',     N'[SITE-01] Skyline Residency'),
        (N'USR-ATT-TEST-2',     N'[SITE-02] Metro Corridor P4'),
        (N'USR-DEV-EMPLOYEE',   N'[SITE-01] Skyline Residency'),
        (N'USR-EMP-01',         N'[SITE-01] Skyline Residency'),
        (N'USR-EMP-02',         N'[SITE-02] Metro Corridor P4'),
        (N'USR-EMP-03',         N'[SITE-03] Emerald IT Park'),
        (N'USR-EMP-04',         N'[SITE-04] Harbour Logistics Hub'),
        (N'USR-EMP-05',         N'[SITE-05] Crest Commercial'),
        (N'USR-EMP-06',         N'[SITE-06] Greenfield Villas')
    ) AS [v] ([UserId], [SiteName])
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
) AS [source]
ON [target].[UserId] = [source].[UserId] AND [target].[SiteId] = [source].[SiteId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([UserId], [SiteId], [AssignedOn])
    VALUES ([source].[UserId], [source].[SiteId], @Now);

-- 4. dbo.Contractors (12 rows: [CTR-01]..[CTR-12], 10 Active + 2 Inactive)
MERGE [dbo].[Contractors] AS [target]
USING (VALUES
    (N'[CTR-01] Shakti Civil Works',     N'Shakti Infra Pvt Ltd',     N'9820001001', 1),
    (N'[CTR-02] Sahyadri Steel Fixers',  N'Sahyadri Rebar Co',        N'9820001002', 1),
    (N'[CTR-03] VoltEdge Electricals',   N'VoltEdge MEP Services',    N'9820001003', 1),
    (N'[CTR-04] AquaFlow Plumbing',      N'AquaFlow Utilities',       N'9820001004', 1),
    (N'[CTR-05] Apex Shuttering Co',     N'Apex Formwork Systems',    N'9820001005', 1),
    (N'[CTR-06] Deccan Masonry Guild',   N'Deccan Builders Guild',    N'9820001006', 1),
    (N'[CTR-07] Konkan Welders Assoc',   N'Konkan Structural Steel',  N'9820001007', 1),
    (N'[CTR-08] Prism Finishers',        N'Prism Coatings & Tiles',   N'9820001008', 1),
    (N'[CTR-09] Navbharat Rigging',      N'Navbharat Heavy Cranes',   N'9820001009', 1),
    (N'[CTR-10] Maratha Labour Supply',  N'Maratha Manpower LLP',     N'9820001010', 1),
    (N'[CTR-11] Legacy Quarry Labor',    N'Old Quarry Contractors',   N'9820001011', 0),
    (N'[CTR-12] Retired Earthmovers',    N'West Coast Earthworks',    N'9820001012', 0)
) AS [source] ([ContractorName], [Company], [PhoneNumber], [IsActive])
ON [target].[ContractorName] = [source].[ContractorName]
WHEN MATCHED THEN
    UPDATE SET
        [target].[Company]     = [source].[Company],
        [target].[PhoneNumber] = [source].[PhoneNumber],
        [target].[IsActive]    = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ContractorName], [Company], [PhoneNumber], [IsActive])
    VALUES ([source].[ContractorName], [source].[Company], [source].[PhoneNumber], [source].[IsActive]);

-- 5. dbo.WorkerSubcategories (12 rows: 11 Active + 1 Inactive)
MERGE [dbo].[WorkerSubcategories] AS [target]
USING (VALUES
    (N'Mason',          1),
    (N'Carpenter',      1),
    (N'Electrician',    1),
    (N'Plumber',        1),
    (N'Bar Bender',     1),
    (N'Welder',         1),
    (N'Painter',        1),
    (N'Tile Fixer',     1),
    (N'Rigger',         1),
    (N'Scaffolder',     1),
    (N'Helper',         1),
    (N'Legacy Blaster', 0)
) AS [source] ([SubcategoryName], [IsActive])
ON [target].[SubcategoryName] = [source].[SubcategoryName]
WHEN MATCHED THEN
    UPDATE SET [target].[IsActive] = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([SubcategoryName], [IsActive])
    VALUES ([source].[SubcategoryName], [source].[IsActive]);

-- 6. dbo.Workers (20 rows: 18 Active + 2 Inactive; Name embeds [CTR-xx | <Trade>])
MERGE [dbo].[Workers] AS [target]
USING (
    SELECT
        [v].[Name],
        [v].[DateOfBirth],
        [v].[PhoneNumber],
        [v].[WorkerCategory],
        [v].[IdProofType],
        [v].[IdProofNumber],
        [c].[ContractorId],
        [sc].[SubcategoryId],
        [v].[IsActive]
    FROM (VALUES
        (N'Ramesh Yadav [CTR-01 | Mason]',          CAST('1988-04-12' AS DATE), N'9700000001', N'Skilled',     N'Aadhar', N'AAD-1001', N'[CTR-01] Shakti Civil Works',    N'Mason',          1),
        (N'Mahesh Kadam [CTR-05 | Carpenter]',      CAST('1990-07-19' AS DATE), N'9700000002', N'Skilled',     N'Aadhar', N'AAD-1002', N'[CTR-05] Apex Shuttering Co',    N'Carpenter',      1),
        (N'Santosh Gawde [CTR-03 | Electrician]',   CAST('1992-11-05' AS DATE), N'9700000003', N'Skilled',     N'PAN',    N'PAN-1003', N'[CTR-03] VoltEdge Electricals',  N'Electrician',    1),
        (N'Vijay Chavan [CTR-04 | Plumber]',        CAST('1991-02-23' AS DATE), N'9700000004', N'Skilled',     N'Aadhar', N'AAD-1004', N'[CTR-04] AquaFlow Plumbing',     N'Plumber',        1),
        (N'Arjun Paswan [CTR-02 | Bar Bender]',     CAST('1989-09-14' AS DATE), N'9700000005', N'Skilled',     N'Aadhar', N'AAD-1005', N'[CTR-02] Sahyadri Steel Fixers', N'Bar Bender',     1),
        (N'Imran Shaikh [CTR-07 | Welder]',         CAST('1987-06-30' AS DATE), N'9700000006', N'Skilled',     N'Voter',  N'VOT-1006', N'[CTR-07] Konkan Welders Assoc',  N'Welder',         1),
        (N'Dinesh Solanki [CTR-08 | Painter]',      CAST('1993-01-18' AS DATE), N'9700000007', N'SemiSkilled', N'Aadhar', N'AAD-1007', N'[CTR-08] Prism Finishers',       N'Painter',        1),
        (N'Harish Mhatre [CTR-08 | Tile Fixer]',    CAST('1994-08-22' AS DATE), N'9700000008', N'Skilled',     N'Aadhar', N'AAD-1008', N'[CTR-08] Prism Finishers',       N'Tile Fixer',     1),
        (N'Babu Naik [CTR-09 | Rigger]',            CAST('1986-12-03' AS DATE), N'9700000009', N'Skilled',     N'PAN',    N'PAN-1009', N'[CTR-09] Navbharat Rigging',     N'Rigger',         1),
        (N'Ganesh Kamble [CTR-05 | Scaffolder]',    CAST('1995-05-11' AS DATE), N'9700000010', N'SemiSkilled', N'Aadhar', N'AAD-1010', N'[CTR-05] Apex Shuttering Co',    N'Scaffolder',     1),
        (N'Sohan Bisht [CTR-10 | Helper]',          CAST('1998-03-27' AS DATE), N'9700000011', N'Unskilled',   N'Aadhar', N'AAD-1011', N'[CTR-10] Maratha Labour Supply', N'Helper',         1),
        (N'Lakshmi Devi [CTR-10 | Helper]',         CAST('1996-10-09' AS DATE), N'9700000012', N'Unskilled',   N'Aadhar', N'AAD-1012', N'[CTR-10] Maratha Labour Supply', N'Helper',         1),
        (N'Raju Vishwakarma [CTR-06 | Mason]',      CAST('1985-07-02' AS DATE), N'9700000013', N'Skilled',     N'Aadhar', N'AAD-1013', N'[CTR-06] Deccan Masonry Guild',  N'Mason',          1),
        (N'Kishore Mondal [CTR-02 | Bar Bender]',   CAST('1991-09-25' AS DATE), N'9700000014', N'SemiSkilled', N'Aadhar', N'AAD-1014', N'[CTR-02] Sahyadri Steel Fixers', N'Bar Bender',     1),
        (N'Pankaj Thakur [CTR-03 | Electrician]',   CAST('1994-04-16' AS DATE), N'9700000015', N'SemiSkilled', N'Aadhar', N'AAD-1015', N'[CTR-03] VoltEdge Electricals',  N'Electrician',    1),
        (N'Sunita Jadhav [CTR-10 | Helper]',        CAST('1997-11-29' AS DATE), N'9700000016', N'Unskilled',   N'Aadhar', N'AAD-1016', N'[CTR-10] Maratha Labour Supply', N'Helper',         1),
        (N'Nitin Bhoir [CTR-06 | Mason]',           CAST('1990-01-08' AS DATE), N'9700000017', N'Skilled',     N'Aadhar', N'AAD-1017', N'[CTR-06] Deccan Masonry Guild',  N'Mason',          1),
        (N'Mukesh Rawat [CTR-01 | Carpenter]',      CAST('1992-06-15' AS DATE), N'9700000018', N'SemiSkilled', N'Aadhar', N'AAD-1018', N'[CTR-01] Shakti Civil Works',    N'Carpenter',      1),
        (N'Balu Koli [CTR-11 | Legacy Blaster]',    CAST('1982-02-14' AS DATE), N'9700000019', N'Skilled',     N'PAN',    N'PAN-1019', N'[CTR-11] Legacy Quarry Labor',   N'Legacy Blaster', 0),
        (N'Tukaraman Mane [CTR-12 | Helper]',       CAST('1984-08-07' AS DATE), N'9700000020', N'Unskilled',   N'Aadhar', N'AAD-1020', N'[CTR-12] Retired Earthmovers',   N'Helper',         0)
    ) AS [v] ([Name], [DateOfBirth], [PhoneNumber], [WorkerCategory], [IdProofType], [IdProofNumber], [ContractorName], [SubcategoryName], [IsActive])
    LEFT JOIN [dbo].[Contractors] AS [c] ON [c].[ContractorName] = [v].[ContractorName]
    LEFT JOIN [dbo].[WorkerSubcategories] AS [sc] ON [sc].[SubcategoryName] = [v].[SubcategoryName]
) AS [source]
ON [target].[Name] = [source].[Name]
WHEN MATCHED THEN
    UPDATE SET
        [target].[DateOfBirth]    = [source].[DateOfBirth],
        [target].[PhoneNumber]    = [source].[PhoneNumber],
        [target].[WorkerCategory] = [source].[WorkerCategory],
        [target].[IdProofType]    = [source].[IdProofType],
        [target].[IdProofNumber]  = [source].[IdProofNumber],
        [target].[ContractorId]   = [source].[ContractorId],
        [target].[SubcategoryId]  = [source].[SubcategoryId],
        [target].[IsActive]       = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Name], [DateOfBirth], [PhoneNumber], [WorkerCategory], [IdProofType], [IdProofNumber], [ContractorId], [SubcategoryId], [IsActive])
    VALUES ([source].[Name], [source].[DateOfBirth], [source].[PhoneNumber], [source].[WorkerCategory], [source].[IdProofType], [source].[IdProofNumber], [source].[ContractorId], [source].[SubcategoryId], [source].[IsActive]);

-- 7. dbo.WorkerSiteAssignments (22 rows across [SITE-01]..[SITE-10])
MERGE [dbo].[WorkerSiteAssignments] AS [target]
USING (
    SELECT [w].[WorkerId], [s].[SiteId]
    FROM (VALUES
        (N'Ramesh Yadav [CTR-01 | Mason]',        N'[SITE-01] Skyline Residency'),
        (N'Mahesh Kadam [CTR-05 | Carpenter]',    N'[SITE-01] Skyline Residency'),
        (N'Arjun Paswan [CTR-02 | Bar Bender]',   N'[SITE-01] Skyline Residency'),
        (N'Sohan Bisht [CTR-10 | Helper]',        N'[SITE-01] Skyline Residency'),
        (N'Santosh Gawde [CTR-03 | Electrician]', N'[SITE-02] Metro Corridor P4'),
        (N'Imran Shaikh [CTR-07 | Welder]',       N'[SITE-02] Metro Corridor P4'),
        (N'Lakshmi Devi [CTR-10 | Helper]',       N'[SITE-02] Metro Corridor P4'),
        (N'Vijay Chavan [CTR-04 | Plumber]',      N'[SITE-03] Emerald IT Park'),
        (N'Pankaj Thakur [CTR-03 | Electrician]', N'[SITE-03] Emerald IT Park'),
        (N'Dinesh Solanki [CTR-08 | Painter]',    N'[SITE-04] Harbour Logistics Hub'),
        (N'Kishore Mondal [CTR-02 | Bar Bender]', N'[SITE-04] Harbour Logistics Hub'),
        (N'Harish Mhatre [CTR-08 | Tile Fixer]',  N'[SITE-05] Crest Commercial'),
        (N'Ganesh Kamble [CTR-05 | Scaffolder]',  N'[SITE-05] Crest Commercial'),
        (N'Raju Vishwakarma [CTR-06 | Mason]',    N'[SITE-06] Greenfield Villas'),
        (N'Sunita Jadhav [CTR-10 | Helper]',      N'[SITE-06] Greenfield Villas'),
        (N'Babu Naik [CTR-09 | Rigger]',          N'[SITE-07] Riverfront Bridge'),
        (N'Nitin Bhoir [CTR-06 | Mason]',         N'[SITE-08] Horizon Civic Center'),
        (N'Mukesh Rawat [CTR-01 | Carpenter]',    N'[SITE-09] Solitaire Hospital'),
        (N'Ramesh Yadav [CTR-01 | Mason]',        N'[SITE-10] Western Bypass Pkg-2'),
        (N'Arjun Paswan [CTR-02 | Bar Bender]',   N'[SITE-07] Riverfront Bridge'),
        (N'Santosh Gawde [CTR-03 | Electrician]', N'[SITE-09] Solitaire Hospital'),
        (N'Babu Naik [CTR-09 | Rigger]',          N'[SITE-10] Western Bypass Pkg-2')
    ) AS [v] ([WorkerName], [SiteName])
    INNER JOIN [dbo].[Workers] AS [w] ON [w].[Name] = [v].[WorkerName]
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
) AS [source]
ON [target].[WorkerId] = [source].[WorkerId] AND [target].[SiteId] = [source].[SiteId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([WorkerId], [SiteId], [AssignedOn])
    VALUES ([source].[WorkerId], [source].[SiteId], @Now);

-- 8. dbo.WorkerDocuments (16 rows with deterministic worker-docs/seed-* StorageKey)
MERGE [dbo].[WorkerDocuments] AS [target]
USING (
    SELECT
        [w].[WorkerId],
        [v].[DocumentType],
        [v].[FileName],
        [v].[StorageKey],
        [v].[ContentType],
        [v].[SizeBytes]
    FROM (VALUES
        (N'Ramesh Yadav [CTR-01 | Mason]',        N'Aadhar',       N'[WRK-01_Ramesh Yadav]_Aadhar.pdf',        N'worker-docs/seed-wrk-01-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Ramesh Yadav [CTR-01 | Mason]',        N'PAN',          N'[WRK-01_Ramesh Yadav]_PAN.pdf',           N'worker-docs/seed-wrk-01-pan.pdf',       N'application/pdf', CAST(256 AS BIGINT)),
        (N'Mahesh Kadam [CTR-05 | Carpenter]',    N'Aadhar',       N'[WRK-02_Mahesh Kadam]_Aadhar.pdf',        N'worker-docs/seed-wrk-02-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Santosh Gawde [CTR-03 | Electrician]', N'WiremanCert',  N'[WRK-03_Santosh Gawde]_WiremanCert.pdf',  N'worker-docs/seed-wrk-03-wireman.pdf',   N'application/pdf', CAST(256 AS BIGINT)),
        (N'Vijay Chavan [CTR-04 | Plumber]',      N'Aadhar',       N'[WRK-04_Vijay Chavan]_Aadhar.pdf',        N'worker-docs/seed-wrk-04-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Arjun Paswan [CTR-02 | Bar Bender]',   N'Aadhar',       N'[WRK-05_Arjun Paswan]_Aadhar.pdf',        N'worker-docs/seed-wrk-05-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Imran Shaikh [CTR-07 | Welder]',       N'WeldingCert',  N'[WRK-06_Imran Shaikh]_WeldingCert.pdf',   N'worker-docs/seed-wrk-06-welding.pdf',   N'application/pdf', CAST(256 AS BIGINT)),
        (N'Dinesh Solanki [CTR-08 | Painter]',    N'Aadhar',       N'[WRK-07_Dinesh Solanki]_Aadhar.pdf',      N'worker-docs/seed-wrk-07-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Harish Mhatre [CTR-08 | Tile Fixer]',  N'Aadhar',       N'[WRK-08_Harish Mhatre]_Aadhar.pdf',       N'worker-docs/seed-wrk-08-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Babu Naik [CTR-09 | Rigger]',          N'SafetyPass',   N'[WRK-09_Babu Naik]_SafetyPass.pdf',       N'worker-docs/seed-wrk-09-safety.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Ganesh Kamble [CTR-05 | Scaffolder]',  N'HeightPermit', N'[WRK-10_Ganesh Kamble]_HeightPermit.pdf', N'worker-docs/seed-wrk-10-height.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Sohan Bisht [CTR-10 | Helper]',        N'Aadhar',       N'[WRK-11_Sohan Bisht]_Aadhar.pdf',         N'worker-docs/seed-wrk-11-aadhar.pdf',    N'application/pdf', CAST(256 AS BIGINT)),
        (N'Lakshmi Devi [CTR-10 | Helper]',       N'PhotoID',      N'[WRK-12_Lakshmi Devi]_PhotoID.png',       N'worker-docs/seed-wrk-12-photoid.png',   N'image/png',       CAST(68 AS BIGINT)),
        (N'Raju Vishwakarma [CTR-06 | Mason]',    N'PhotoID',      N'[WRK-13_Raju Vishwakarma]_PhotoID.png',   N'worker-docs/seed-wrk-13-photoid.png',   N'image/png',       CAST(68 AS BIGINT)),
        (N'Kishore Mondal [CTR-02 | Bar Bender]', N'PhotoID',      N'[WRK-14_Kishore Mondal]_PhotoID.png',     N'worker-docs/seed-wrk-14-photoid.png',   N'image/png',       CAST(68 AS BIGINT)),
        (N'Pankaj Thakur [CTR-03 | Electrician]', N'PhotoID',      N'[WRK-15_Pankaj Thakur]_PhotoID.png',      N'worker-docs/seed-wrk-15-photoid.png',   N'image/png',       CAST(68 AS BIGINT))
    ) AS [v] ([WorkerName], [DocumentType], [FileName], [StorageKey], [ContentType], [SizeBytes])
    INNER JOIN [dbo].[Workers] AS [w] ON [w].[Name] = [v].[WorkerName]
) AS [source]
ON [target].[StorageKey] = [source].[StorageKey]
WHEN MATCHED THEN
    UPDATE SET
        [target].[WorkerId]     = [source].[WorkerId],
        [target].[DocumentType] = [source].[DocumentType],
        [target].[FileName]     = [source].[FileName],
        [target].[ContentType]  = [source].[ContentType],
        [target].[SizeBytes]    = [source].[SizeBytes]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([WorkerId], [DocumentType], [FileName], [StorageKey], [ContentType], [SizeBytes], [UploadedAt])
    VALUES ([source].[WorkerId], [source].[DocumentType], [source].[FileName], [source].[StorageKey], [source].[ContentType], [source].[SizeBytes], @Now);

-- 9. dbo.WorkSchedules (20 rows across [SITE-01]..[SITE-10] & Today-2..Today+2)
MERGE [dbo].[WorkSchedules] AS [target]
USING (
    SELECT
        [s].[SiteId],
        DATEADD(DAY, [v].[DayOffset], @Today) AS [ScheduleDate],
        [v].[StartTime],
        [v].[EndTime],
        [v].[CreatedBy]
    FROM (VALUES
        (N'[SITE-01] Skyline Residency',     -1, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-DEV-SUPERVISOR'),
        (N'[SITE-01] Skyline Residency',      0, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-DEV-SUPERVISOR'),
        (N'[SITE-01] Skyline Residency',      1, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-DEV-SUPERVISOR'),
        (N'[SITE-01] Skyline Residency',      2, CAST('08:00:00' AS TIME(0)), CAST('14:00:00' AS TIME(0)), N'USR-DEV-SUPERVISOR'),
        (N'[SITE-02] Metro Corridor P4',     -2, CAST('07:30:00' AS TIME(0)), CAST('16:30:00' AS TIME(0)), N'USR-SUP-01'),
        (N'[SITE-02] Metro Corridor P4',      0, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-SUP-01'),
        (N'[SITE-02] Metro Corridor P4',      1, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-SUP-01'),
        (N'[SITE-03] Emerald IT Park',       -1, CAST('08:30:00' AS TIME(0)), CAST('17:30:00' AS TIME(0)), N'USR-SUP-02'),
        (N'[SITE-03] Emerald IT Park',        0, CAST('08:30:00' AS TIME(0)), CAST('17:30:00' AS TIME(0)), N'USR-SUP-02'),
        (N'[SITE-03] Emerald IT Park',        2, CAST('08:30:00' AS TIME(0)), CAST('17:30:00' AS TIME(0)), N'USR-SUP-02'),
        (N'[SITE-04] Harbour Logistics Hub',  0, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-SUP-03'),
        (N'[SITE-04] Harbour Logistics Hub',  1, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-SUP-03'),
        (N'[SITE-05] Crest Commercial',       0, CAST('09:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), N'USR-SUP-04'),
        (N'[SITE-05] Crest Commercial',       1, CAST('09:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), N'USR-SUP-04'),
        (N'[SITE-06] Greenfield Villas',      0, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-MGR-02'),
        (N'[SITE-07] Riverfront Bridge',      0, CAST('07:00:00' AS TIME(0)), CAST('16:00:00' AS TIME(0)), N'USR-MGR-02'),
        (N'[SITE-08] Horizon Civic Center',   0, CAST('08:00:00' AS TIME(0)), CAST('17:00:00' AS TIME(0)), N'USR-MGR-02'),
        (N'[SITE-09] Solitaire Hospital',     0, CAST('08:30:00' AS TIME(0)), CAST('17:30:00' AS TIME(0)), N'USR-MGR-03'),
        (N'[SITE-10] Western Bypass Pkg-2',  -1, CAST('07:00:00' AS TIME(0)), CAST('16:00:00' AS TIME(0)), N'USR-MGR-03'),
        (N'[SITE-10] Western Bypass Pkg-2',   0, CAST('07:00:00' AS TIME(0)), CAST('16:00:00' AS TIME(0)), N'USR-MGR-03')
    ) AS [v] ([SiteName], [DayOffset], [StartTime], [EndTime], [CreatedBy])
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
) AS [source]
ON [target].[SiteId] = [source].[SiteId] AND [target].[ScheduleDate] = [source].[ScheduleDate]
WHEN MATCHED THEN
    UPDATE SET
        [target].[StartTime] = [source].[StartTime],
        [target].[EndTime]   = [source].[EndTime],
        [target].[CreatedBy] = [source].[CreatedBy]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([SiteId], [ScheduleDate], [StartTime], [EndTime], [CreatedBy], [CreatedAt])
    VALUES ([source].[SiteId], [source].[ScheduleDate], [source].[StartTime], [source].[EndTime], [source].[CreatedBy], @Now);

-- 10. dbo.WorkSchedulePresets (10 custom presets + 4 IsDefault=1 = 14 total)
MERGE [dbo].[WorkSchedulePresets] AS [target]
USING (
    SELECT
        [v].[Label],
        [v].[StartTime],
        [v].[EndTime],
        [v].[UserId],
        [s].[SiteId],
        [v].[DisplayOrder]
    FROM (VALUES
        (N'[SITE-01] Concrete Shift',       CAST('07:00:00' AS TIME(0)), CAST('15:00:00' AS TIME(0)), N'USR-DEV-SUPERVISOR', N'[SITE-01] Skyline Residency',     10),
        (N'[SITE-02] Excavation Shift',     CAST('07:30:00' AS TIME(0)), CAST('16:30:00' AS TIME(0)), N'USR-SUP-01',         N'[SITE-02] Metro Corridor P4',     11),
        (N'[SITE-03] MEP Rough-In',         CAST('08:30:00' AS TIME(0)), CAST('17:30:00' AS TIME(0)), N'USR-SUP-02',         N'[SITE-03] Emerald IT Park',       12),
        (N'[SITE-04] Dispatch Window',      CAST('06:00:00' AS TIME(0)), CAST('14:00:00' AS TIME(0)), N'USR-SUP-03',         N'[SITE-04] Harbour Logistics Hub', 13),
        (N'[SITE-05] Facade Crew',          CAST('09:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), N'USR-SUP-04',         N'[SITE-05] Crest Commercial',      14),
        (N'[SITE-10] Highway Paving',       CAST('06:30:00' AS TIME(0)), CAST('15:30:00' AS TIME(0)), N'USR-MGR-03',         N'[SITE-10] Western Bypass Pkg-2',  15),
        (N'[att-test-emp-1] Early Shift',   CAST('07:00:00' AS TIME(0)), CAST('16:00:00' AS TIME(0)), N'USR-ATT-TEST-1',     NULL,                               16),
        (N'[att-test-emp-2] Extended',      CAST('08:00:00' AS TIME(0)), CAST('19:00:00' AS TIME(0)), N'USR-ATT-TEST-2',     NULL,                               17),
        (N'[USR-DEV-MANAGER] Inspection',   CAST('10:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), N'USR-DEV-MANAGER',    NULL,                               18),
        (N'[USR-MGR-01] Half-Day Audit',    CAST('09:00:00' AS TIME(0)), CAST('13:00:00' AS TIME(0)), N'USR-MGR-01',         NULL,                               19)
    ) AS [v] ([Label], [StartTime], [EndTime], [UserId], [SiteName], [DisplayOrder])
    LEFT JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
) AS [source]
ON [target].[Label] = [source].[Label]
   AND ISNULL([target].[UserId], N'') = ISNULL([source].[UserId], N'')
   AND ISNULL([target].[SiteId], -1) = ISNULL([source].[SiteId], -1)
WHEN MATCHED THEN
    UPDATE SET
        [target].[StartTime]    = [source].[StartTime],
        [target].[EndTime]      = [source].[EndTime],
        [target].[DisplayOrder] = [source].[DisplayOrder],
        [target].[UpdatedAt]    = @Now
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Label], [StartTime], [EndTime], [UserId], [SiteId], [IsDefault], [DisplayOrder], [CreatedAt])
    VALUES ([source].[Label], [source].[StartTime], [source].[EndTime], [source].[UserId], [source].[SiteId], 0, [source].[DisplayOrder], @Now);

-- 11. dbo.AttendanceRecords (~125 rows: 45 for USR-ATT-TEST-1, 60 for USR-ATT-TEST-2, 20 recent-week)
;WITH [Digits] AS (
    SELECT [d]
    FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS [t]([d])
),
[Tally] AS (
    SELECT ([a].[d] * 10 + [b].[d]) AS [n]
    FROM [Digits] AS [a]
    CROSS JOIN [Digits] AS [b]
),
[Test1Rows] AS (
    -- 45 days (n = 1..45) for USR-ATT-TEST-1 on [SITE-01]
    SELECT
        N'USR-ATT-TEST-1' AS [UserId],
        [s].[SiteId],
        DATEADD(DAY, -[t].[n], @Today) AS [AttendanceDate],
        DATEADD(HOUR, 8, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7))) AS [EntryTime],
        CASE
            WHEN [t].[n] % 7 = 0 THEN DATEADD(HOUR, 12, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
            WHEN [t].[n] % 5 = 0 THEN DATEADD(HOUR, 18, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
            ELSE DATEADD(HOUR, 17, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
        END AS [ExitTime],
        N'Checked Out' AS [Status],
        CASE
            WHEN [t].[n] % 7 = 0 THEN 240
            WHEN [t].[n] % 5 = 0 THEN 600
            ELSE 540
        END AS [WorkedMinutes],
        N'[SITE-01 | att-test-emp-1] Seeded ' + CASE WHEN [t].[n] % 7 = 0 THEN N'half-day' WHEN [t].[n] % 5 = 0 THEN N'overtime' ELSE N'regular' END AS [Notes]
    FROM [Tally] AS [t]
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = N'[SITE-01] Skyline Residency'
    WHERE [t].[n] BETWEEN 1 AND 45
),
[Test2Rows] AS (
    -- 60 days (n = 0..59) for USR-ATT-TEST-2 on [SITE-02]
    SELECT
        N'USR-ATT-TEST-2' AS [UserId],
        [s].[SiteId],
        DATEADD(DAY, -[t].[n], @Today) AS [AttendanceDate],
        DATEADD(HOUR, 8, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7))) AS [EntryTime],
        CASE
            WHEN [t].[n] = 0 THEN NULL
            WHEN [t].[n] % 6 = 0 THEN DATEADD(HOUR, 13, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
            WHEN [t].[n] % 4 = 0 THEN DATEADD(HOUR, 18, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
            ELSE DATEADD(HOUR, 17, CAST(DATEADD(DAY, -[t].[n], @Today) AS DATETIME2(7)))
        END AS [ExitTime],
        CASE WHEN [t].[n] = 0 THEN N'Checked In' ELSE N'Checked Out' END AS [Status],
        CASE
            WHEN [t].[n] = 0 THEN NULL
            WHEN [t].[n] % 6 = 0 THEN 300
            WHEN [t].[n] % 4 = 0 THEN 600
            ELSE 540
        END AS [WorkedMinutes],
        N'[SITE-02 | att-test-emp-2] Seeded ' + CASE WHEN [t].[n] = 0 THEN N'open shift' WHEN [t].[n] % 6 = 0 THEN N'half-day' WHEN [t].[n] % 4 = 0 THEN N'overtime' ELSE N'regular' END AS [Notes]
    FROM [Tally] AS [t]
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = N'[SITE-02] Metro Corridor P4'
    WHERE [t].[n] BETWEEN 0 AND 59
),
[RecentCrewRows] AS (
    -- 20 recent-week rows across USR-DEV-EMPLOYEE, USR-EMP-01..05, USR-SUP-01..03 (incl. Today Checked In)
    SELECT
        [v].[UserId],
        [s].[SiteId],
        DATEADD(DAY, [v].[DayOffset], @Today) AS [AttendanceDate],
        DATEADD(HOUR, 8, CAST(DATEADD(DAY, [v].[DayOffset], @Today) AS DATETIME2(7))) AS [EntryTime],
        CASE WHEN [v].[DayOffset] = 0 THEN NULL ELSE DATEADD(MINUTE, [v].[Minutes], DATEADD(HOUR, 8, CAST(DATEADD(DAY, [v].[DayOffset], @Today) AS DATETIME2(7)))) END AS [ExitTime],
        CASE WHEN [v].[DayOffset] = 0 THEN N'Checked In' ELSE N'Checked Out' END AS [Status],
        CASE WHEN [v].[DayOffset] = 0 THEN NULL ELSE [v].[Minutes] END AS [WorkedMinutes],
        [v].[Notes]
    FROM (VALUES
        (N'USR-DEV-EMPLOYEE', N'[SITE-01] Skyline Residency',      0, 0,   N'[SITE-01 | Site Employee] Active shift'),
        (N'USR-DEV-EMPLOYEE', N'[SITE-01] Skyline Residency',     -1, 540, N'[SITE-01 | Site Employee] Completed shift'),
        (N'USR-DEV-EMPLOYEE', N'[SITE-01] Skyline Residency',     -2, 480, N'[SITE-01 | Site Employee] Completed shift'),
        (N'USR-EMP-01',       N'[SITE-01] Skyline Residency',      0, 0,   N'[SITE-01 | Amit Tiwari] Active shift'),
        (N'USR-EMP-01',       N'[SITE-01] Skyline Residency',     -1, 510, N'[SITE-01 | Amit Tiwari] Completed shift'),
        (N'USR-EMP-01',       N'[SITE-01] Skyline Residency',     -3, 540, N'[SITE-01 | Amit Tiwari] Completed shift'),
        (N'USR-EMP-02',       N'[SITE-02] Metro Corridor P4',      0, 0,   N'[SITE-02 | Pooja Sawant] Active shift'),
        (N'USR-EMP-02',       N'[SITE-02] Metro Corridor P4',     -2, 480, N'[SITE-02 | Pooja Sawant] Completed shift'),
        (N'USR-EMP-03',       N'[SITE-03] Emerald IT Park',       -1, 540, N'[SITE-03 | Rahul More] Completed shift'),
        (N'USR-EMP-03',       N'[SITE-03] Emerald IT Park',       -2, 480, N'[SITE-03 | Rahul More] Completed shift'),
        (N'USR-EMP-04',       N'[SITE-04] Harbour Logistics Hub', -1, 600, N'[SITE-04 | Sneha Iyer] Overtime shift'),
        (N'USR-EMP-04',       N'[SITE-04] Harbour Logistics Hub', -2, 540, N'[SITE-04 | Sneha Iyer] Completed shift'),
        (N'USR-EMP-05',       N'[SITE-05] Crest Commercial',      -1, 540, N'[SITE-05 | Nikhil Pawar] Completed shift'),
        (N'USR-EMP-05',       N'[SITE-05] Crest Commercial',      -4, 480, N'[SITE-05 | Nikhil Pawar] Completed shift'),
        (N'USR-SUP-01',       N'[SITE-02] Metro Corridor P4',      0, 0,   N'[SITE-02 | Manoj Patil] Active shift'),
        (N'USR-SUP-01',       N'[SITE-02] Metro Corridor P4',     -1, 570, N'[SITE-02 | Manoj Patil] Completed shift'),
        (N'USR-SUP-02',       N'[SITE-03] Emerald IT Park',        0, 0,   N'[SITE-03 | Deepak Verma] Active shift'),
        (N'USR-SUP-02',       N'[SITE-03] Emerald IT Park',       -1, 540, N'[SITE-03 | Deepak Verma] Completed shift'),
        (N'USR-SUP-03',       N'[SITE-04] Harbour Logistics Hub', -1, 540, N'[SITE-04 | Kiran Rao] Completed shift'),
        (N'USR-SUP-03',       N'[SITE-04] Harbour Logistics Hub', -2, 510, N'[SITE-04 | Kiran Rao] Completed shift')
    ) AS [v] ([UserId], [SiteName], [DayOffset], [Minutes], [Notes])
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
),
[AllAttendance] AS (
    SELECT * FROM [Test1Rows]
    UNION ALL
    SELECT * FROM [Test2Rows]
    UNION ALL
    SELECT * FROM [RecentCrewRows]
)
MERGE [dbo].[AttendanceRecords] AS [target]
USING [AllAttendance] AS [source]
ON [target].[UserId] = [source].[UserId] AND [target].[AttendanceDate] = [source].[AttendanceDate]
WHEN MATCHED THEN
    UPDATE SET
        [target].[SiteId]        = [source].[SiteId],
        [target].[EntryTime]     = [source].[EntryTime],
        [target].[ExitTime]      = [source].[ExitTime],
        [target].[Status]        = [source].[Status],
        [target].[WorkedMinutes] = [source].[WorkedMinutes],
        [target].[Notes]         = [source].[Notes],
        [target].[UpdatedAt]     = @Now
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([UserId], [SiteId], [AttendanceDate], [EntryTime], [ExitTime], [Status], [WorkedMinutes], [Notes], [CreatedAt])
    VALUES ([source].[UserId], [source].[SiteId], [source].[AttendanceDate], [source].[EntryTime], [source].[ExitTime], [source].[Status], [source].[WorkedMinutes], [source].[Notes], @Now);

-- 12. dbo.MachineryTypes (12 rows: [MCH-TYPE-01]..[MCH-TYPE-12], 10 Active + 2 Inactive)
MERGE [dbo].[MachineryTypes] AS [target]
USING (VALUES
    (N'[MCH-TYPE-01] Excavator',        1),
    (N'[MCH-TYPE-02] Concrete Mixer',   1),
    (N'[MCH-TYPE-03] Tower Crane',      1),
    (N'[MCH-TYPE-04] JCB Backhoe',      1),
    (N'[MCH-TYPE-05] Tipper Truck',     1),
    (N'[MCH-TYPE-06] Road Roller',      1),
    (N'[MCH-TYPE-07] Piling Rig',       1),
    (N'[MCH-TYPE-08] Boom Pump',        1),
    (N'[MCH-TYPE-09] DG Generator',     1),
    (N'[MCH-TYPE-10] Bobcat Loader',    1),
    (N'[MCH-TYPE-11] Legacy Compactor', 0),
    (N'[MCH-TYPE-12] Retired Hoist',    0)
) AS [source] ([TypeName], [IsActive])
ON [target].[TypeName] = [source].[TypeName]
WHEN MATCHED THEN
    UPDATE SET [target].[IsActive] = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([TypeName], [IsActive], [CreatedAt])
    VALUES ([source].[TypeName], [source].[IsActive], @Now);

-- 13. dbo.Machinery (15 rows: [MCH-01 | Excavator]..[MCH-15 | Tower Crane], Hourly/Daily/FixedMonthly, DeductDiesel 0/1)
MERGE [dbo].[Machinery] AS [target]
USING (
    SELECT
        [v].[MachineryNumber],
        [mt].[MachineryTypeId],
        [v].[OwnershipType],
        [v].[UsageType],
        [v].[BillingMode],
        [v].[BaseRate],
        [v].[DeductDiesel],
        [v].[Status],
        [v].[EngineNumber],
        [v].[ChassisNumber],
        [v].[RCBookNumber],
        [v].[OwnerName],
        [v].[OwnerPhoneNumber],
        [v].[PhotoStorageKey],
        [v].[PhotoContentType],
        [v].[IsActive]
    FROM (VALUES
        (N'[MCH-01 | Excavator] CAT 320D',        N'[MCH-TYPE-01] Excavator',      N'Our',    N'HoursBased', N'Hourly',       CAST(900.00 AS DECIMAL(18,2)),   1, N'Active',   N'ENG-CAT-3201', N'CHS-CAT-3201', N'MH-12-EX-0101', NULL,                   NULL,         N'machinery-photos/seed-mch-01.png', N'image/png', 1),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   N'[MCH-TYPE-01] Excavator',      N'Rental', N'HoursBased', N'Hourly',       CAST(1150.00 AS DECIMAL(18,2)),  1, N'Active',   NULL,            NULL,            NULL,             N'Patel Earthmovers',   N'9823001101',N'machinery-photos/seed-mch-02.png', N'image/png', 1),
        (N'[MCH-03 | JCB Backhoe] JCB 3DX Super', N'[MCH-TYPE-04] JCB Backhoe',    N'Our',    N'HoursBased', N'Hourly',       CAST(850.00 AS DECIMAL(18,2)),   0, N'Active',   N'ENG-JCB-3003', N'CHS-JCB-3003', N'MH-12-JC-0303', NULL,                   NULL,         N'machinery-photos/seed-mch-03.png', N'image/png', 1),
        (N'[MCH-04 | JCB Backhoe] JCB 4DX Eco',   N'[MCH-TYPE-04] JCB Backhoe',    N'Rental', N'HoursBased', N'Hourly',       CAST(950.00 AS DECIMAL(18,2)),   1, N'Active',   NULL,            NULL,            NULL,             N'Sahyadri Rentals',    N'9823001104',N'machinery-photos/seed-mch-04.png', N'image/png', 1),
        (N'[MCH-05 | Concrete Mixer] Schwing TM', N'[MCH-TYPE-02] Concrete Mixer', N'Our',    N'DayBased',   N'Daily',        CAST(3200.00 AS DECIMAL(18,2)),  0, N'Active',   N'ENG-MIX-0505', N'CHS-MIX-0505', N'MH-04-MX-0505', NULL,                   NULL,         N'machinery-photos/seed-mch-05.png', N'image/png', 1),
        (N'[MCH-06 | Concrete Mixer] Ajax Fiori', N'[MCH-TYPE-02] Concrete Mixer', N'Rental', N'DayBased',   N'Daily',        CAST(3800.00 AS DECIMAL(18,2)),  1, N'Active',   NULL,            NULL,            NULL,             N'Konkan Transit Mix',  N'9823001106',NULL,                                NULL,         1),
        (N'[MCH-07 | Tipper Truck] Tata Prima',   N'[MCH-TYPE-05] Tipper Truck',   N'Our',    N'DayBased',   N'Daily',        CAST(2800.00 AS DECIMAL(18,2)),  1, N'Active',   N'ENG-TAT-0707', N'CHS-TAT-0707', N'MH-43-TP-0707', NULL,                   NULL,         NULL,                                NULL,         1),
        (N'[MCH-08 | Tipper Truck] BharatBenz',   N'[MCH-TYPE-05] Tipper Truck',   N'Rental', N'DayBased',   N'Daily',        CAST(3100.00 AS DECIMAL(18,2)),  0, N'Active',   NULL,            NULL,            NULL,             N'Deccan Haulage',      N'9823001108',NULL,                                NULL,         1),
        (N'[MCH-09 | Road Roller] Hamm HD99',     N'[MCH-TYPE-06] Road Roller',    N'Our',    N'HoursBased', N'Hourly',       CAST(1050.00 AS DECIMAL(18,2)),  1, N'Active',   N'ENG-HAM-0909', N'CHS-HAM-0909', N'MH-14-RR-0909', NULL,                   NULL,         NULL,                                NULL,         1),
        (N'[MCH-10 | Piling Rig] Bauer BG20',     N'[MCH-TYPE-07] Piling Rig',     N'Rental', N'HoursBased', N'FixedMonthly', CAST(425000.00 AS DECIMAL(18,2)),1, N'Active',   NULL,            NULL,            NULL,             N'Apex Foundation Co',  N'9823001110',NULL,                                NULL,         1),
        (N'[MCH-11 | Boom Pump] Putzmeister 36m', N'[MCH-TYPE-08] Boom Pump',      N'Rental', N'HoursBased', N'Hourly',       CAST(2400.00 AS DECIMAL(18,2)),  0, N'Active',   NULL,            NULL,            NULL,             N'Metro Pumping LLP',   N'9823001111',NULL,                                NULL,         1),
        (N'[MCH-12 | DG Generator] Cummins 125k', N'[MCH-TYPE-09] DG Generator',   N'Our',    N'DayBased',   N'FixedMonthly', CAST(65000.00 AS DECIMAL(18,2)), 1, N'Active',   N'ENG-DG-1212',  N'CHS-DG-1212',  N'DG-IND-1212',   NULL,                   NULL,         NULL,                                NULL,         1),
        (N'[MCH-13 | Bobcat Loader] S450 Skid',   N'[MCH-TYPE-10] Bobcat Loader',  N'Rental', N'HoursBased', N'Daily',        CAST(2900.00 AS DECIMAL(18,2)),  1, N'Active',   NULL,            NULL,            NULL,             N'Urban Skid Rentals',  N'9823001113',NULL,                                NULL,         1),
        (N'[MCH-14 | Tower Crane] Potain MC85B',  N'[MCH-TYPE-03] Tower Crane',    N'Rental', N'DayBased',   N'FixedMonthly', CAST(310000.00 AS DECIMAL(18,2)),0, N'Active',   NULL,            NULL,            NULL,             N'SkyLift Cranes',      N'9823001114',NULL,                                NULL,         1),
        (N'[MCH-15 | Tower Crane] Zoomlion TC50', N'[MCH-TYPE-03] Tower Crane',    N'Our',    N'DayBased',   N'FixedMonthly', CAST(285000.00 AS DECIMAL(18,2)),0, N'Inactive', N'ENG-ZML-1515', N'CHS-ZML-1515', N'TC-MH-1515',    NULL,                   NULL,         NULL,                                NULL,         0)
    ) AS [v] ([MachineryNumber], [TypeName], [OwnershipType], [UsageType], [BillingMode], [BaseRate], [DeductDiesel], [Status], [EngineNumber], [ChassisNumber], [RCBookNumber], [OwnerName], [OwnerPhoneNumber], [PhotoStorageKey], [PhotoContentType], [IsActive])
    INNER JOIN [dbo].[MachineryTypes] AS [mt] ON [mt].[TypeName] = [v].[TypeName]
) AS [source]
ON [target].[MachineryNumber] = [source].[MachineryNumber]
WHEN MATCHED THEN
    UPDATE SET
        [target].[MachineryTypeId]  = [source].[MachineryTypeId],
        [target].[OwnershipType]    = [source].[OwnershipType],
        [target].[UsageType]        = [source].[UsageType],
        [target].[BillingMode]      = [source].[BillingMode],
        [target].[BaseRate]         = [source].[BaseRate],
        [target].[DeductDiesel]     = [source].[DeductDiesel],
        [target].[Status]           = [source].[Status],
        [target].[EngineNumber]     = [source].[EngineNumber],
        [target].[ChassisNumber]    = [source].[ChassisNumber],
        [target].[RCBookNumber]     = [source].[RCBookNumber],
        [target].[OwnerName]        = [source].[OwnerName],
        [target].[OwnerPhoneNumber] = [source].[OwnerPhoneNumber],
        [target].[PhotoStorageKey]  = [source].[PhotoStorageKey],
        [target].[PhotoContentType] = [source].[PhotoContentType],
        [target].[IsActive]         = [source].[IsActive],
        [target].[UpdatedAt]        = @Now
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([MachineryNumber], [MachineryTypeId], [OwnershipType], [UsageType], [BillingMode], [BaseRate], [DeductDiesel], [Status], [EngineNumber], [ChassisNumber], [RCBookNumber], [OwnerName], [OwnerPhoneNumber], [PhotoStorageKey], [PhotoContentType], [IsActive], [CreatedAt])
    VALUES ([source].[MachineryNumber], [source].[MachineryTypeId], [source].[OwnershipType], [source].[UsageType], [source].[BillingMode], [source].[BaseRate], [source].[DeductDiesel], [source].[Status], [source].[EngineNumber], [source].[ChassisNumber], [source].[RCBookNumber], [source].[OwnerName], [source].[OwnerPhoneNumber], [source].[PhotoStorageKey], [source].[PhotoContentType], [source].[IsActive], @Now);

-- 14. dbo.MachineryLogSessions (28 rows across [MCH-01]..[MCH-10] & last 30 days: Working, Idle, NoWork, Transfer + 2 open Working sessions)
MERGE [dbo].[MachineryLogSessions] AS [target]
USING (
    SELECT
        [m].[MachineryId],
        [s].[SiteId],
        [ds].[SiteId] AS [DestinationSiteId],
        [w].[WorkerId] AS [OperatorWorkerId],
        [v].[OperatorName],
        DATEADD(DAY, [v].[DayOffset], @Today) AS [LogDate],
        [v].[LogStatus],
        [v].[WorkDescription],
        [v].[StartReading],
        [v].[EndReading],
        CASE WHEN [v].[StartHour] IS NOT NULL THEN DATEADD(HOUR, [v].[StartHour], CAST(DATEADD(DAY, [v].[DayOffset], @Today) AS DATETIME2(7))) ELSE NULL END AS [StartTime],
        CASE WHEN [v].[EndHour] IS NOT NULL THEN DATEADD(HOUR, [v].[EndHour], CAST(DATEADD(DAY, [v].[DayOffset], @Today) AS DATETIME2(7))) ELSE NULL END AS [EndTime],
        [v].[DieselAddedLiters],
        [v].[DieselCost],
        [v].[PhotoStorageKey],
        [v].[PhotoContentType],
        [v].[EndPhotoStorageKey],
        [v].[EndPhotoContentType],
        [v].[CreatedByUserId]
    FROM (VALUES
        (N'[MCH-01 | Excavator] CAT 320D',        N'[SITE-01] Skyline Residency',     NULL,                                N'Ramesh Yadav [CTR-01 | Mason]',        N'Ramesh Yadav',   -27, N'Working',  N'[SEED-MLOG-01][MCH-01 | SITE-01 | WRK-01] Foundation trench excavation wing A',         CAST(1010.00 AS DECIMAL(18,2)), CAST(1018.50 AS DECIMAL(18,2)), 8,  17, CAST(45.00 AS DECIMAL(18,2)), CAST(4275.00 AS DECIMAL(18,2)), N'machinery-logs/seed-mlog-01-start.png', N'image/png', N'machinery-logs/seed-mlog-01-end.png', N'image/png', N'USR-DEV-SUPERVISOR'),
        (N'[MCH-01 | Excavator] CAT 320D',        N'[SITE-01] Skyline Residency',     NULL,                                N'Ramesh Yadav [CTR-01 | Mason]',        N'Ramesh Yadav',   -19, N'Working',  N'[SEED-MLOG-02][MCH-01 | SITE-01 | WRK-01] Basement footing excavation',                   CAST(1018.50 AS DECIMAL(18,2)), CAST(1026.00 AS DECIMAL(18,2)), 8,  16, CAST(35.00 AS DECIMAL(18,2)), CAST(3325.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-01 | Excavator] CAT 320D',        N'[SITE-01] Skyline Residency',     NULL,                                NULL,                                    NULL,              -12, N'Idle',     N'[SEED-MLOG-03][MCH-01 | SITE-01] Scheduled hydraulic service idle day',                   NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-01 | Excavator] CAT 320D',        N'[SITE-01] Skyline Residency',     NULL,                                N'Ramesh Yadav [CTR-01 | Mason]',        N'Ramesh Yadav',    -4, N'Working',  N'[SEED-MLOG-04][MCH-01 | SITE-01 | WRK-01] Storm drain channel cutting',                   CAST(1026.00 AS DECIMAL(18,2)), CAST(1033.50 AS DECIMAL(18,2)), 9,  17, CAST(40.00 AS DECIMAL(18,2)), CAST(3800.00 AS DECIMAL(18,2)), N'machinery-logs/seed-mlog-04-start.png', N'image/png', NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-01 | Excavator] CAT 320D',        N'[SITE-01] Skyline Residency',     NULL,                                N'Ramesh Yadav [CTR-01 | Mason]',        N'Ramesh Yadav',     0, N'Working',  N'[SEED-MLOG-05][MCH-01 | SITE-01 | WRK-01] Active podium pit excavation shift',            CAST(1033.50 AS DECIMAL(18,2)), NULL,                           8,  NULL, NULL,                        NULL,                           N'machinery-logs/seed-mlog-05-start.png', N'image/png', NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   N'[SITE-02] Metro Corridor P4',     NULL,                                N'Santosh Gawde [CTR-03 | Electrician]', N'Santosh Gawde',  -25, N'Working',  N'[SEED-MLOG-06][MCH-02 | SITE-02 | WRK-03] Pier cap pit excavation P14',                   CAST(2400.00 AS DECIMAL(18,2)), CAST(2409.00 AS DECIMAL(18,2)), 8,  18, CAST(55.00 AS DECIMAL(18,2)), CAST(5225.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-01'),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   N'[SITE-02] Metro Corridor P4',     NULL,                                N'Santosh Gawde [CTR-03 | Electrician]', N'Santosh Gawde',  -14, N'Working',  N'[SEED-MLOG-07][MCH-02 | SITE-02 | WRK-03] Utility diversion trenching',                   CAST(2409.00 AS DECIMAL(18,2)), CAST(2417.00 AS DECIMAL(18,2)), 8,  16, CAST(50.00 AS DECIMAL(18,2)), CAST(4750.00 AS DECIMAL(18,2)), N'machinery-logs/seed-mlog-07-start.png', N'image/png', N'machinery-logs/seed-mlog-07-end.png', N'image/png', N'USR-SUP-01'),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   N'[SITE-02] Metro Corridor P4',     N'[SITE-03] Emerald IT Park',        NULL,                                    NULL,               -6, N'Transfer', N'[SEED-MLOG-08][MCH-02 | SITE-02->SITE-03] Mobilized via flatbed to Emerald IT Park',      NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-MGR-01'),
        (N'[MCH-03 | JCB Backhoe] JCB 3DX Super', N'[SITE-02] Metro Corridor P4',     NULL,                                N'Imran Shaikh [CTR-07 | Welder]',       N'Imran Shaikh',   -22, N'Working',  N'[SEED-MLOG-09][MCH-03 | SITE-02 | WRK-06] Backfilling around abutment wall',              CAST(510.00 AS DECIMAL(18,2)),  CAST(517.50 AS DECIMAL(18,2)),  8,  16, CAST(28.00 AS DECIMAL(18,2)), CAST(2660.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-01'),
        (N'[MCH-03 | JCB Backhoe] JCB 3DX Super', N'[SITE-02] Metro Corridor P4',     NULL,                                N'Imran Shaikh [CTR-07 | Welder]',       N'Imran Shaikh',   -10, N'Working',  N'[SEED-MLOG-10][MCH-03 | SITE-02 | WRK-06] Aggregate loading & site leveling',             CAST(517.50 AS DECIMAL(18,2)),  CAST(524.50 AS DECIMAL(18,2)),  9,  16, CAST(25.00 AS DECIMAL(18,2)), CAST(2375.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-01'),
        (N'[MCH-03 | JCB Backhoe] JCB 3DX Super', N'[SITE-02] Metro Corridor P4',     NULL,                                N'Imran Shaikh [CTR-07 | Welder]',       N'Imran Shaikh',     0, N'Working',  N'[SEED-MLOG-11][MCH-03 | SITE-02 | WRK-06] Active approach road grading shift',            CAST(524.50 AS DECIMAL(18,2)),  NULL,                           9,  NULL, NULL,                        NULL,                           N'machinery-logs/seed-mlog-11-start.png', N'image/png', NULL,                                  NULL,         N'USR-SUP-01'),
        (N'[MCH-04 | JCB Backhoe] JCB 4DX Eco',   N'[SITE-03] Emerald IT Park',       NULL,                                N'Vijay Chavan [CTR-04 | Plumber]',      N'Vijay Chavan',   -21, N'Working',  N'[SEED-MLOG-12][MCH-04 | SITE-03 | WRK-04] STP pit excavation block B',                    CAST(840.00 AS DECIMAL(18,2)),  CAST(848.00 AS DECIMAL(18,2)),  8,  17, CAST(32.00 AS DECIMAL(18,2)), CAST(3040.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-02'),
        (N'[MCH-04 | JCB Backhoe] JCB 4DX Eco',   N'[SITE-03] Emerald IT Park',       NULL,                                NULL,                                    NULL,              -11, N'NoWork',   N'[SEED-MLOG-13][MCH-04 | SITE-03] Heavy rain site closure - no work',                      NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-02'),
        (N'[MCH-04 | JCB Backhoe] JCB 4DX Eco',   N'[SITE-03] Emerald IT Park',       NULL,                                N'Vijay Chavan [CTR-04 | Plumber]',      N'Vijay Chavan',    -3, N'Working',  N'[SEED-MLOG-14][MCH-04 | SITE-03 | WRK-04] Compound wall trench excavation',               CAST(848.00 AS DECIMAL(18,2)),  CAST(855.50 AS DECIMAL(18,2)),  8,  16, CAST(30.00 AS DECIMAL(18,2)), CAST(2850.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-02'),
        (N'[MCH-05 | Concrete Mixer] Schwing TM', N'[SITE-01] Skyline Residency',     NULL,                                N'Mahesh Kadam [CTR-05 | Carpenter]',    N'Mahesh Kadam',   -24, N'Working',  N'[SEED-MLOG-15][MCH-05 | SITE-01 | WRK-02] Slab concreting Tower A 4th floor',             NULL,                           NULL,                           8,  18, CAST(38.00 AS DECIMAL(18,2)), CAST(3610.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-05 | Concrete Mixer] Schwing TM', N'[SITE-01] Skyline Residency',     NULL,                                N'Mahesh Kadam [CTR-05 | Carpenter]',    N'Mahesh Kadam',   -13, N'Working',  N'[SEED-MLOG-16][MCH-05 | SITE-01 | WRK-02] Column pour grid C1-C8',                        NULL,                           NULL,                           8,  17, CAST(34.00 AS DECIMAL(18,2)), CAST(3230.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-05 | Concrete Mixer] Schwing TM', N'[SITE-01] Skyline Residency',     NULL,                                NULL,                                    NULL,               -5, N'Idle',     N'[SEED-MLOG-17][MCH-05 | SITE-01] Waiting on rebar inspection sign-off',                   NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-SUPERVISOR'),
        (N'[MCH-06 | Concrete Mixer] Ajax Fiori', N'[SITE-04] Harbour Logistics Hub', NULL,                                N'Dinesh Solanki [CTR-08 | Painter]',    N'Dinesh Solanki', -20, N'Working',  N'[SEED-MLOG-18][MCH-06 | SITE-04 | WRK-07] Warehouse bay 2 PCC bedding',                   NULL,                           NULL,                           8,  17, CAST(42.00 AS DECIMAL(18,2)), CAST(3990.00 AS DECIMAL(18,2)), N'machinery-logs/seed-mlog-18-start.png', N'image/png', N'machinery-logs/seed-mlog-18-end.png', N'image/png', N'USR-SUP-03'),
        (N'[MCH-06 | Concrete Mixer] Ajax Fiori', N'[SITE-04] Harbour Logistics Hub', NULL,                                N'Dinesh Solanki [CTR-08 | Painter]',    N'Dinesh Solanki',  -8, N'Working',  N'[SEED-MLOG-19][MCH-06 | SITE-04 | WRK-07] Dock apron concrete batching',                  NULL,                           NULL,                           8,  16, CAST(36.00 AS DECIMAL(18,2)), CAST(3420.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-03'),
        (N'[MCH-07 | Tipper Truck] Tata Prima',   N'[SITE-05] Crest Commercial',      NULL,                                N'Harish Mhatre [CTR-08 | Tile Fixer]',  N'Harish Mhatre',  -23, N'Working',  N'[SEED-MLOG-20][MCH-07 | SITE-05 | WRK-08] Excavated soil haulage 14 trips',               NULL,                           NULL,                           8,  18, CAST(60.00 AS DECIMAL(18,2)), CAST(5700.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-04'),
        (N'[MCH-07 | Tipper Truck] Tata Prima',   N'[SITE-05] Crest Commercial',      NULL,                                NULL,                                    NULL,              -15, N'Idle',     N'[SEED-MLOG-21][MCH-07 | SITE-05] Tyre replacement & brake check idle',                    NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-SUP-04'),
        (N'[MCH-07 | Tipper Truck] Tata Prima',   N'[SITE-05] Crest Commercial',      N'[SITE-06] Greenfield Villas',      NULL,                                    NULL,               -7, N'Transfer', N'[SEED-MLOG-22][MCH-07 | SITE-05->SITE-06] Reassigned to Greenfield Villas earthwork',     NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-MANAGER'),
        (N'[MCH-08 | Tipper Truck] BharatBenz',   N'[SITE-06] Greenfield Villas',     NULL,                                N'Raju Vishwakarma [CTR-06 | Mason]',    N'Raju Vishwakarma',-18, N'Working',  N'[SEED-MLOG-23][MCH-08 | SITE-06 | WRK-13] Sub-base murrum transport 11 trips',            NULL,                           NULL,                           8,  17, CAST(52.00 AS DECIMAL(18,2)), CAST(4940.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-MANAGER'),
        (N'[MCH-08 | Tipper Truck] BharatBenz',   N'[SITE-06] Greenfield Villas',     NULL,                                N'Raju Vishwakarma [CTR-06 | Mason]',    N'Raju Vishwakarma', -9, N'Working',  N'[SEED-MLOG-24][MCH-08 | SITE-06 | WRK-13] Crusher aggregate delivery',                    NULL,                           NULL,                           8,  16, CAST(48.00 AS DECIMAL(18,2)), CAST(4560.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-MANAGER'),
        (N'[MCH-09 | Road Roller] Hamm HD99',     N'[SITE-07] Riverfront Bridge',     NULL,                                N'Babu Naik [CTR-09 | Rigger]',          N'Babu Naik',      -17, N'Working',  N'[SEED-MLOG-25][MCH-09 | SITE-07 | WRK-09] Embankment layer 3 compaction',                 CAST(310.00 AS DECIMAL(18,2)),  CAST(317.50 AS DECIMAL(18,2)),  8,  16, CAST(34.00 AS DECIMAL(18,2)), CAST(3230.00 AS DECIMAL(18,2)), NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-ADMIN'),
        (N'[MCH-09 | Road Roller] Hamm HD99',     N'[SITE-07] Riverfront Bridge',     NULL,                                NULL,                                    NULL,               -2, N'NoWork',   N'[SEED-MLOG-26][MCH-09 | SITE-07] Public holiday - no compaction work',                    NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-ADMIN'),
        (N'[MCH-10 | Piling Rig] Bauer BG20',     N'[SITE-07] Riverfront Bridge',     NULL,                                N'Arjun Paswan [CTR-02 | Bar Bender]',   N'Arjun Paswan',   -16, N'Working',  N'[SEED-MLOG-27][MCH-10 | SITE-07 | WRK-05] 900mm bored cast-in-situ pile P4',              CAST(1420.00 AS DECIMAL(18,2)), CAST(1429.00 AS DECIMAL(18,2)), 7,  18, CAST(85.00 AS DECIMAL(18,2)), CAST(8075.00 AS DECIMAL(18,2)), N'machinery-logs/seed-mlog-27-start.png', N'image/png', N'machinery-logs/seed-mlog-27-end.png', N'image/png', N'USR-DEV-ADMIN'),
        (N'[MCH-10 | Piling Rig] Bauer BG20',     N'[SITE-07] Riverfront Bridge',     NULL,                                NULL,                                    NULL,               -1, N'Idle',     N'[SEED-MLOG-28][MCH-10 | SITE-07] Kelly bar inspection & bentonite tank cleaning',         NULL,                           NULL,                           NULL,NULL, NULL,                        NULL,                           NULL,                                    NULL,         NULL,                                  NULL,         N'USR-DEV-ADMIN')
    ) AS [v] (
        [MachineryNumber], [SiteName], [DestinationSiteName], [OperatorWorkerName], [OperatorName],
        [DayOffset], [LogStatus], [WorkDescription], [StartReading], [EndReading],
        [StartHour], [EndHour], [DieselAddedLiters], [DieselCost],
        [PhotoStorageKey], [PhotoContentType], [EndPhotoStorageKey], [EndPhotoContentType], [CreatedByUserId]
    )
    INNER JOIN [dbo].[Machinery] AS [m] ON [m].[MachineryNumber] = [v].[MachineryNumber]
    INNER JOIN [dbo].[ConstructionSites] AS [s] ON [s].[SiteName] = [v].[SiteName]
    LEFT JOIN [dbo].[ConstructionSites] AS [ds] ON [ds].[SiteName] = [v].[DestinationSiteName]
    LEFT JOIN [dbo].[Workers] AS [w] ON [w].[Name] = [v].[OperatorWorkerName]
) AS [source]
ON [target].[MachineryId] = [source].[MachineryId] AND [target].[WorkDescription] = [source].[WorkDescription]
WHEN MATCHED THEN
    UPDATE SET
        [target].[SiteId]              = [source].[SiteId],
        [target].[DestinationSiteId]   = [source].[DestinationSiteId],
        [target].[OperatorWorkerId]    = [source].[OperatorWorkerId],
        [target].[OperatorName]        = [source].[OperatorName],
        [target].[LogDate]             = [source].[LogDate],
        [target].[LogStatus]           = [source].[LogStatus],
        [target].[StartReading]        = [source].[StartReading],
        [target].[EndReading]          = [source].[EndReading],
        [target].[StartTime]           = [source].[StartTime],
        [target].[EndTime]             = [source].[EndTime],
        [target].[DieselAddedLiters]   = [source].[DieselAddedLiters],
        [target].[DieselCost]          = [source].[DieselCost],
        [target].[PhotoStorageKey]     = [source].[PhotoStorageKey],
        [target].[PhotoContentType]    = [source].[PhotoContentType],
        [target].[EndPhotoStorageKey]  = [source].[EndPhotoStorageKey],
        [target].[EndPhotoContentType] = [source].[EndPhotoContentType],
        [target].[CreatedByUserId]     = [source].[CreatedByUserId],
        [target].[UpdatedAt]           = @Now
WHEN NOT MATCHED BY TARGET THEN
    INSERT (
        [MachineryId], [SiteId], [DestinationSiteId], [OperatorWorkerId], [OperatorName],
        [LogDate], [LogStatus], [WorkDescription], [StartReading], [EndReading],
        [StartTime], [EndTime], [DieselAddedLiters], [DieselCost],
        [PhotoStorageKey], [PhotoContentType], [EndPhotoStorageKey], [EndPhotoContentType],
        [CreatedByUserId], [CreatedAt]
    )
    VALUES (
        [source].[MachineryId], [source].[SiteId], [source].[DestinationSiteId], [source].[OperatorWorkerId], [source].[OperatorName],
        [source].[LogDate], [source].[LogStatus], [source].[WorkDescription], [source].[StartReading], [source].[EndReading],
        [source].[StartTime], [source].[EndTime], [source].[DieselAddedLiters], [source].[DieselCost],
        [source].[PhotoStorageKey], [source].[PhotoContentType], [source].[EndPhotoStorageKey], [source].[EndPhotoContentType],
        [source].[CreatedByUserId], @Now
    );

-- 15. dbo.MachinerySettlementAdjustments (12 rows across [MCH-01]..[MCH-10] & recent billing months)
DECLARE @PrevMonthDate DATE = DATEADD(MONTH, -1, @Today);
DECLARE @CurrMonthStr NVARCHAR(7) = CONVERT(NVARCHAR(7), @Today, 120);
DECLARE @PrevMonthStr NVARCHAR(7) = CONVERT(NVARCHAR(7), @PrevMonthDate, 120);

MERGE [dbo].[MachinerySettlementAdjustments] AS [target]
USING (
    SELECT
        [m].[MachineryId],
        [v].[BillingYear],
        [v].[BillingMonth],
        [v].[Title],
        [v].[AmountDelta],
        [v].[Notes],
        [v].[CreatedByUserId]
    FROM (VALUES
        (N'[MCH-01 | Excavator] CAT 320D',        YEAR(@Today),         MONTH(@Today),         N'[MCH-01 | ' + @CurrMonthStr + N'] Mobilization Bonus',      CAST(2500.00 AS DECIMAL(18,2)),  N'[MCH-01 | ' + @CurrMonthStr + N'] On-time podium shift mobilization credit', N'USR-DEV-MANAGER'),
        (N'[MCH-01 | Excavator] CAT 320D',        YEAR(@PrevMonthDate), MONTH(@PrevMonthDate), N'[MCH-01 | ' + @PrevMonthStr + N'] Hydraulic Hose Deduction',  CAST(-1200.00 AS DECIMAL(18,2)), N'[MCH-01 | ' + @PrevMonthStr + N'] Consumable hose replacement recovery',     N'USR-DEV-ADMIN'),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   YEAR(@Today),         MONTH(@Today),         N'[MCH-02 | ' + @CurrMonthStr + N'] Night Shift Allowance',     CAST(3600.00 AS DECIMAL(18,2)),  N'[MCH-02 | ' + @CurrMonthStr + N'] Extra pier excavation night shift',        N'USR-MGR-01'),
        (N'[MCH-02 | Excavator] Hitachi ZX210',   YEAR(@PrevMonthDate), MONTH(@PrevMonthDate), N'[MCH-02 | ' + @PrevMonthStr + N'] Idle Standby Credit',       CAST(1800.00 AS DECIMAL(18,2)),  N'[MCH-02 | ' + @PrevMonthStr + N'] Minimum guarantee adjustment',               N'USR-MGR-01'),
        (N'[MCH-03 | JCB Backhoe] JCB 3DX Super', YEAR(@Today),         MONTH(@Today),         N'[MCH-03 | ' + @CurrMonthStr + N'] Bucket Tooth Replacement',  CAST(-950.00 AS DECIMAL(18,2)),  N'[MCH-03 | ' + @CurrMonthStr + N'] Minor bucket wear recovery',                 N'USR-MGR-01'),
        (N'[MCH-04 | JCB Backhoe] JCB 4DX Eco',   YEAR(@Today),         MONTH(@Today),         N'[MCH-04 | ' + @CurrMonthStr + N'] Rain Downtime Rebate',      CAST(-1500.00 AS DECIMAL(18,2)), N'[MCH-04 | ' + @CurrMonthStr + N'] Vendor agreed rain day rebate',              N'USR-DEV-MANAGER'),
        (N'[MCH-05 | Concrete Mixer] Schwing TM', YEAR(@PrevMonthDate), MONTH(@PrevMonthDate), N'[MCH-05 | ' + @PrevMonthStr + N'] Drum Wash Recovery',        CAST(-650.00 AS DECIMAL(18,2)),  N'[MCH-05 | ' + @PrevMonthStr + N'] Chute cleaning material charge',             N'USR-DEV-ADMIN'),
        (N'[MCH-06 | Concrete Mixer] Ajax Fiori', YEAR(@Today),         MONTH(@Today),         N'[MCH-06 | ' + @CurrMonthStr + N'] Early Pour Incentive',      CAST(2200.00 AS DECIMAL(18,2)),  N'[MCH-06 | ' + @CurrMonthStr + N'] Continuous warehouse PCC batch bonus',       N'USR-MGR-02'),
        (N'[MCH-07 | Tipper Truck] Tata Prima',   YEAR(@Today),         MONTH(@Today),         N'[MCH-07 | ' + @CurrMonthStr + N'] Tyre Breakdown Deduction',  CAST(-1400.00 AS DECIMAL(18,2)), N'[MCH-07 | ' + @CurrMonthStr + N'] Half-day tyre breakdown penalty',            N'USR-DEV-MANAGER'),
        (N'[MCH-08 | Tipper Truck] BharatBenz',   YEAR(@PrevMonthDate), MONTH(@PrevMonthDate), N'[MCH-08 | ' + @PrevMonthStr + N'] Toll & Weighbridge Refund', CAST(1150.00 AS DECIMAL(18,2)),  N'[MCH-08 | ' + @PrevMonthStr + N'] Reimbursed highway toll slips',              N'USR-DEV-MANAGER'),
        (N'[MCH-09 | Road Roller] Hamm HD99',     YEAR(@Today),         MONTH(@Today),         N'[MCH-09 | ' + @CurrMonthStr + N'] Operator Overtime Bonus',   CAST(1600.00 AS DECIMAL(18,2)),  N'[MCH-09 | ' + @CurrMonthStr + N'] Embankment compaction overtime credit',      N'USR-DEV-ADMIN'),
        (N'[MCH-10 | Piling Rig] Bauer BG20',     YEAR(@Today),         MONTH(@Today),         N'[MCH-10 | ' + @CurrMonthStr + N'] Kelly Inspection Waiver',   CAST(-4500.00 AS DECIMAL(18,2)), N'[MCH-10 | ' + @CurrMonthStr + N'] Fixed monthly downtime pro-rata deduction',  N'USR-DEV-ADMIN')
    ) AS [v] ([MachineryNumber], [BillingYear], [BillingMonth], [Title], [AmountDelta], [Notes], [CreatedByUserId])
    INNER JOIN [dbo].[Machinery] AS [m] ON [m].[MachineryNumber] = [v].[MachineryNumber]
) AS [source]
ON [target].[MachineryId] = [source].[MachineryId]
   AND [target].[BillingYear] = [source].[BillingYear]
   AND [target].[BillingMonth] = [source].[BillingMonth]
   AND [target].[Title] = [source].[Title]
WHEN MATCHED THEN
    UPDATE SET
        [target].[AmountDelta]     = [source].[AmountDelta],
        [target].[Notes]           = [source].[Notes],
        [target].[CreatedByUserId] = [source].[CreatedByUserId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([MachineryId], [BillingYear], [BillingMonth], [Title], [AmountDelta], [Notes], [CreatedByUserId], [CreatedAt])
    VALUES ([source].[MachineryId], [source].[BillingYear], [source].[BillingMonth], [source].[Title], [source].[AmountDelta], [source].[Notes], [source].[CreatedByUserId], @Now);
