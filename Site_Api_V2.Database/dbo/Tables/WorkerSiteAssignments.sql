CREATE TABLE [dbo].[WorkerSiteAssignments]
(
    [WorkerId]   INT           NOT NULL,
    [SiteId]     INT           NOT NULL,
    [AssignedOn] DATETIME2 (7) NOT NULL CONSTRAINT [DF_WorkerSiteAssignments_AssignedOn] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_WorkerSiteAssignments] PRIMARY KEY CLUSTERED ([WorkerId] ASC, [SiteId] ASC),
    CONSTRAINT [FK_WorkerSiteAssignments_Workers] FOREIGN KEY ([WorkerId]) REFERENCES [dbo].[Workers] ([WorkerId]) ON DELETE CASCADE,
    CONSTRAINT [FK_WorkerSiteAssignments_ConstructionSites] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_WorkerSiteAssignments_SiteId]
    ON [dbo].[WorkerSiteAssignments] ([SiteId] ASC);
GO
