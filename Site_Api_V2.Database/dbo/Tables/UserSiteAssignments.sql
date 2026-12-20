CREATE TABLE [dbo].[UserSiteAssignments]
(
    [UserId]     NVARCHAR (50) NOT NULL,
    [SiteId]     INT           NOT NULL,
    [AssignedOn] DATETIME2 (7) NOT NULL CONSTRAINT [DF_UserSiteAssignments_AssignedOn] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_UserSiteAssignments] PRIMARY KEY CLUSTERED ([UserId] ASC, [SiteId] ASC),
    CONSTRAINT [FK_UserSiteAssignments_UserDetails] FOREIGN KEY ([UserId]) REFERENCES [dbo].[UserDetails] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UserSiteAssignments_ConstructionSites] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_UserSiteAssignments_SiteId]
    ON [dbo].[UserSiteAssignments] ([SiteId] ASC);
GO
