CREATE TABLE [dbo].[WorkSchedulePresets]
(
    [PresetId]     INT           IDENTITY (1, 1) NOT NULL,
    [Label]        NVARCHAR (30) NOT NULL,
    [StartTime]    TIME (0)      NOT NULL,
    [EndTime]      TIME (0)      NOT NULL,
    [UserId]       NVARCHAR (50) NULL,
    [SiteId]       INT           NULL,
    [IsDefault]    BIT           NOT NULL CONSTRAINT [DF_WorkSchedulePresets_IsDefault] DEFAULT ((0)),
    [DisplayOrder] INT           NOT NULL CONSTRAINT [DF_WorkSchedulePresets_DisplayOrder] DEFAULT ((0)),
    [CreatedAt]    DATETIME2 (7) NOT NULL CONSTRAINT [DF_WorkSchedulePresets_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]    DATETIME2 (7) NULL,
    CONSTRAINT [PK_WorkSchedulePresets] PRIMARY KEY CLUSTERED ([PresetId] ASC),
    CONSTRAINT [FK_WorkSchedulePresets_UserDetails] FOREIGN KEY ([UserId]) REFERENCES [dbo].[UserDetails] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_WorkSchedulePresets_ConstructionSites] FOREIGN KEY ([SiteId]) REFERENCES [dbo].[ConstructionSites] ([SiteId]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_WorkSchedulePresets_UserId_SiteId_Order]
    ON [dbo].[WorkSchedulePresets] ([UserId] ASC, [SiteId] ASC, [DisplayOrder] ASC);
GO
