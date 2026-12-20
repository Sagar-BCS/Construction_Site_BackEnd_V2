CREATE TABLE [dbo].[WorkSchedules]
(
    [ScheduleId]   INT           IDENTITY (1, 1) NOT NULL,
    [SiteId]       INT           NOT NULL,
    [ScheduleDate] DATE          NOT NULL,
    [StartTime]    TIME (0)      NOT NULL,
    [EndTime]      TIME (0)      NOT NULL,
    [CreatedBy]    NVARCHAR (50) NULL,
    [CreatedAt]    DATETIME2 (7) NOT NULL CONSTRAINT [DF_WorkSchedules_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_WorkSchedules] PRIMARY KEY CLUSTERED ([ScheduleId] ASC),
    CONSTRAINT [FK_WorkSchedules_ConstructionSites] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]) ON DELETE CASCADE,
    CONSTRAINT [UQ_WorkSchedules_SiteId_ScheduleDate] UNIQUE NONCLUSTERED ([SiteId] ASC, [ScheduleDate] ASC)
);
GO
