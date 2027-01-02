CREATE TABLE [dbo].[MachineryLogSessions]
(
    [SessionId]           INT             IDENTITY (1, 1) NOT NULL,
    [MachineryId]         INT             NOT NULL,
    [SiteId]              INT             NOT NULL,
    [DestinationSiteId]   INT             NULL,
    [OperatorWorkerId]    INT             NULL,
    [OperatorName]        NVARCHAR (150)  NULL,
    [LogDate]             DATE            NOT NULL,
    [LogStatus]           NVARCHAR (20)   NOT NULL,
    [WorkDescription]     NVARCHAR (500)  NULL,
    [StartReading]        DECIMAL (18, 2) NULL,
    [EndReading]          DECIMAL (18, 2) NULL,
    [StartTime]           DATETIME2 (7)   NULL,
    [EndTime]             DATETIME2 (7)   NULL,
    [DieselAddedLiters]   DECIMAL (18, 2) NULL,
    [DieselCost]          DECIMAL (18, 2) NULL,
    [PhotoStorageKey]     NVARCHAR (500)  NULL,
    [PhotoContentType]    NVARCHAR (100)  NULL,
    [EndPhotoStorageKey]  NVARCHAR (500)  NULL,
    [EndPhotoContentType] NVARCHAR (100)  NULL,
    [CreatedByUserId]     NVARCHAR (50)   NOT NULL,
    [CreatedAt]           DATETIME2 (7)   NOT NULL CONSTRAINT [DF_MachineryLogSessions_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]           DATETIME2 (7)   NULL,
    CONSTRAINT [PK_MachineryLogSessions] PRIMARY KEY CLUSTERED ([SessionId] ASC),
    CONSTRAINT [FK_MachineryLogSessions_Machinery] FOREIGN KEY ([MachineryId]) REFERENCES [dbo].[Machinery] ([MachineryId]),
    CONSTRAINT [FK_MachineryLogSessions_Site] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]),
    CONSTRAINT [FK_MachineryLogSessions_DestinationSite] FOREIGN KEY ([DestinationSiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]),
    CONSTRAINT [FK_MachineryLogSessions_OperatorWorker] FOREIGN KEY ([OperatorWorkerId]) REFERENCES [dbo].[Workers] ([WorkerId]),
    CONSTRAINT [FK_MachineryLogSessions_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[UserDetails] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_MachineryLogSessions_Machinery_LogDate]
    ON [dbo].[MachineryLogSessions] ([MachineryId] ASC, [LogDate] DESC, [SessionId] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_MachineryLogSessions_Site_LogDate]
    ON [dbo].[MachineryLogSessions] ([SiteId] ASC, [LogDate] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_MachineryLogSessions_Status_EndTime]
    ON [dbo].[MachineryLogSessions] ([LogStatus] ASC, [EndTime] ASC)
    INCLUDE ([MachineryId], [SiteId]);
GO
