CREATE TABLE [dbo].[ConstructionSites]
(
    [SiteId]        INT             IDENTITY (1, 1) NOT NULL,
    [SiteName]      NVARCHAR (200)  NOT NULL,
    [Location]      NVARCHAR (300)  NOT NULL,
    [GoogleMapsUrl] NVARCHAR (1000) NULL,
    [Latitude]      DECIMAL (9, 6)  NULL,
    [Longitude]     DECIMAL (9, 6)  NULL,
    [Description]   NVARCHAR (1000) NULL,
    [SupervisorId]  NVARCHAR (50)   NULL,
    [CreatedBy]     NVARCHAR (50)   NULL,
    [CreatedTime]   DATETIME2 (7)   NOT NULL CONSTRAINT [DF_ConstructionSites_CreatedTime] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]    NVARCHAR (50)   NULL,
    [ModifiedDate]  DATETIME2 (7)   NULL,
    [IsActive]      BIT             NOT NULL CONSTRAINT [DF_ConstructionSites_IsActive] DEFAULT ((1)),
    CONSTRAINT [PK_ConstructionSites] PRIMARY KEY CLUSTERED ([SiteId] ASC),
    CONSTRAINT [FK_ConstructionSites_Supervisor] FOREIGN KEY ([SupervisorId]) REFERENCES [dbo].[UserDetails] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_ConstructionSites_IsActive_SiteName]
    ON [dbo].[ConstructionSites] ([IsActive] ASC, [SiteName] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_ConstructionSites_SupervisorId]
    ON [dbo].[ConstructionSites] ([SupervisorId] ASC);
GO
