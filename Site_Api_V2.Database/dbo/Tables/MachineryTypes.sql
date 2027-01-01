CREATE TABLE [dbo].[MachineryTypes]
(
    [MachineryTypeId] INT            IDENTITY (1, 1) NOT NULL,
    [TypeName]        NVARCHAR (100) NOT NULL,
    [IsActive]        BIT            NOT NULL CONSTRAINT [DF_MachineryTypes_IsActive] DEFAULT ((1)),
    [CreatedAt]       DATETIME2 (7)  NOT NULL CONSTRAINT [DF_MachineryTypes_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_MachineryTypes] PRIMARY KEY CLUSTERED ([MachineryTypeId] ASC),
    CONSTRAINT [UQ_MachineryTypes_TypeName] UNIQUE NONCLUSTERED ([TypeName] ASC)
);
GO
