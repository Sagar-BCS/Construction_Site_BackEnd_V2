CREATE TABLE [dbo].[AttendanceRecords]
(
    [AttendanceId]   INT            IDENTITY (1, 1) NOT NULL,
    [UserId]         NVARCHAR (50)  NOT NULL,
    [SiteId]         INT            NOT NULL,
    [AttendanceDate] DATE           NOT NULL,
    [EntryTime]      DATETIME2 (7)  NOT NULL,
    [ExitTime]       DATETIME2 (7)  NULL,
    [Status]         NVARCHAR (30)  NOT NULL CONSTRAINT [DF_AttendanceRecords_Status] DEFAULT (N'Checked In'),
    [WorkedMinutes]  INT            NULL,
    [Notes]          NVARCHAR (300) NULL,
    [CreatedAt]      DATETIME2 (7)  NOT NULL CONSTRAINT [DF_AttendanceRecords_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]      DATETIME2 (7)  NULL,
    CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY CLUSTERED ([AttendanceId] ASC),
    CONSTRAINT [FK_AttendanceRecords_UserDetails] FOREIGN KEY ([UserId]) REFERENCES [dbo].[UserDetails] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AttendanceRecords_ConstructionSites] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]) ON DELETE CASCADE,
    CONSTRAINT [UQ_AttendanceRecords_UserId_AttendanceDate] UNIQUE NONCLUSTERED ([UserId] ASC, [AttendanceDate] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_AttendanceRecords_SiteId_AttendanceDate]
    ON [dbo].[AttendanceRecords] ([SiteId] ASC, [AttendanceDate] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_AttendanceRecords_UserId_AttendanceDate]
    ON [dbo].[AttendanceRecords] ([UserId] ASC, [AttendanceDate] ASC);
GO
