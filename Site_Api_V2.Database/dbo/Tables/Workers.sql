CREATE TABLE [dbo].[Workers]
(
    [WorkerId]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]              NVARCHAR (150) NOT NULL,
    [DateOfBirth]       DATE           NOT NULL,
    [PhoneNumber]       NVARCHAR (30)  NOT NULL,
    [WorkerCategory]    NVARCHAR (30)  NOT NULL,
    [IdProofType]       NVARCHAR (50)  NULL,
    [IdProofNumber]     NVARCHAR (50)  NULL,
    [BankAccountNumber] NVARCHAR (50)  NULL,
    [BankIfscCode]      NVARCHAR (20)  NULL,
    [BankName]          NVARCHAR (100) NULL,
    [ContractorId]      INT            NULL,
    [SubcategoryId]     INT            NULL,
    [IsActive]          BIT            NOT NULL CONSTRAINT [DF_Workers_IsActive] DEFAULT ((1)),
    [CreatedAt]         DATETIME2 (7)  NOT NULL CONSTRAINT [DF_Workers_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Workers] PRIMARY KEY CLUSTERED ([WorkerId] ASC),
    CONSTRAINT [FK_Workers_Contractors] FOREIGN KEY ([ContractorId]) REFERENCES [dbo].[Contractors] ([ContractorId]),
    CONSTRAINT [FK_Workers_WorkerSubcategories] FOREIGN KEY ([SubcategoryId]) REFERENCES [dbo].[WorkerSubcategories] ([SubcategoryId])
);
GO

CREATE NONCLUSTERED INDEX [IX_Workers_IsActive_Name]
    ON [dbo].[Workers] ([IsActive] ASC, [Name] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Workers_ContractorId]
    ON [dbo].[Workers] ([ContractorId] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Workers_SubcategoryId]
    ON [dbo].[Workers] ([SubcategoryId] ASC);
GO
