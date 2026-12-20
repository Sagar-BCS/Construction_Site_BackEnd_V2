CREATE TABLE [dbo].[MenuItems]
(
    [Id]           INT            IDENTITY (1, 1) NOT NULL,
    [Title]        NVARCHAR (100) NOT NULL,
    [Route]        NVARCHAR (200) NOT NULL,
    [Icon]         NVARCHAR (100) NOT NULL,
    [Roles]        NVARCHAR (200) NOT NULL,
    [DisplayOrder] INT            NOT NULL CONSTRAINT [DF_MenuItems_DisplayOrder] DEFAULT ((0)),
    [GroupName]    NVARCHAR (50)  NULL,
    [IsActive]     BIT            NOT NULL CONSTRAINT [DF_MenuItems_IsActive] DEFAULT ((1)),
    CONSTRAINT [PK_MenuItems] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_MenuItems_Route] UNIQUE NONCLUSTERED ([Route] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_MenuItems_IsActive_DisplayOrder]
    ON [dbo].[MenuItems] ([IsActive] ASC, [DisplayOrder] ASC);
GO
