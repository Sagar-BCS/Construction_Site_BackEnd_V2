CREATE TABLE [dbo].[Contractors]
(
    [ContractorId]   INT            IDENTITY (1, 1) NOT NULL,
    [ContractorName] NVARCHAR (150) NOT NULL,
    [Company]        NVARCHAR (200) NULL,
    [PhoneNumber]    NVARCHAR (30)  NULL,
    [IsActive]       BIT            NOT NULL CONSTRAINT [DF_Contractors_IsActive] DEFAULT ((1)),
    [CreatedAt]      DATETIME2 (7)  NOT NULL CONSTRAINT [DF_Contractors_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Contractors] PRIMARY KEY CLUSTERED ([ContractorId] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_Contractors_IsActive_Name]
    ON [dbo].[Contractors] ([IsActive] ASC, [ContractorName] ASC);
GO
