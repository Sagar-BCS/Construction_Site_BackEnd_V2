CREATE TABLE [dbo].[Machinery]
(
    [MachineryId]         INT             IDENTITY (1, 1) NOT NULL,
    [MachineryNumber]     NVARCHAR (100)  NOT NULL,
    [MachineryTypeId]     INT             NOT NULL,
    [OwnershipType]       NVARCHAR (20)   NOT NULL,
    [UsageType]           NVARCHAR (20)   NOT NULL,
    [BillingMode]         NVARCHAR (20)   NOT NULL CONSTRAINT [DF_Machinery_BillingMode] DEFAULT (N'Hourly'),
    [BaseRate]            DECIMAL (18, 2) NOT NULL CONSTRAINT [DF_Machinery_BaseRate] DEFAULT ((0)),
    [DeductDiesel]        BIT             NOT NULL CONSTRAINT [DF_Machinery_DeductDiesel] DEFAULT ((0)),
    [Status]              NVARCHAR (30)   NOT NULL CONSTRAINT [DF_Machinery_Status] DEFAULT (N'Active'),
    [EngineNumber]        NVARCHAR (100)  NULL,
    [ChassisNumber]       NVARCHAR (100)  NULL,
    [RCBookNumber]        NVARCHAR (100)  NULL,
    [RegistrationDate]    DATE            NULL,
    [InsuranceExpiryDate] DATE            NULL,
    [InsuranceProvider]   NVARCHAR (150)  NULL,
    [PUCExpiryDate]       DATE            NULL,
    [TaxPaidTill]         DATE            NULL,
    [OwnerName]           NVARCHAR (150)  NULL,
    [OwnerPhoneNumber]    NVARCHAR (30)   NULL,
    [PhotoStorageKey]     NVARCHAR (500)  NULL,
    [PhotoContentType]    NVARCHAR (100)  NULL,
    [IsActive]            BIT             NOT NULL CONSTRAINT [DF_Machinery_IsActive] DEFAULT ((1)),
    [CreatedAt]           DATETIME2 (7)   NOT NULL CONSTRAINT [DF_Machinery_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]           DATETIME2 (7)   NULL,
    CONSTRAINT [PK_Machinery] PRIMARY KEY CLUSTERED ([MachineryId] ASC),
    CONSTRAINT [UQ_Machinery_MachineryNumber] UNIQUE NONCLUSTERED ([MachineryNumber] ASC),
    CONSTRAINT [FK_Machinery_MachineryTypes] FOREIGN KEY ([MachineryTypeId]) REFERENCES [dbo].[MachineryTypes] ([MachineryTypeId])
);
GO

CREATE NONCLUSTERED INDEX [IX_Machinery_IsActive_Type_Number]
    ON [dbo].[Machinery] ([IsActive] ASC, [MachineryTypeId] ASC, [MachineryNumber] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Machinery_BillingMode]
    ON [dbo].[Machinery] ([BillingMode] ASC);
GO
