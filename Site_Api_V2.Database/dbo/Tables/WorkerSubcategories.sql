CREATE TABLE [dbo].[WorkerSubcategories]
(
    [SubcategoryId]   INT            IDENTITY (1, 1) NOT NULL,
    [SubcategoryName] NVARCHAR (100) NOT NULL,
    [IsActive]        BIT            NOT NULL CONSTRAINT [DF_WorkerSubcategories_IsActive] DEFAULT ((1)),
    CONSTRAINT [PK_WorkerSubcategories] PRIMARY KEY CLUSTERED ([SubcategoryId] ASC),
    CONSTRAINT [UQ_WorkerSubcategories_Name] UNIQUE NONCLUSTERED ([SubcategoryName] ASC)
);
GO
