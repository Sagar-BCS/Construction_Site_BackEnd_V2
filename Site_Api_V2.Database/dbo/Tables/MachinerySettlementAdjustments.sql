CREATE TABLE [dbo].[MachinerySettlementAdjustments]
(
    [AdjustmentId]    INT             IDENTITY (1, 1) NOT NULL,
    [MachineryId]     INT             NOT NULL,
    [BillingYear]     INT             NOT NULL,
    [BillingMonth]    INT             NOT NULL,
    [Title]           NVARCHAR (150)  NOT NULL,
    [AmountDelta]     DECIMAL (18, 2) NOT NULL,
    [Notes]           NVARCHAR (300)  NULL,
    [CreatedByUserId] NVARCHAR (50)   NOT NULL,
    [CreatedAt]       DATETIME2 (7)   NOT NULL CONSTRAINT [DF_MachinerySettlementAdjustments_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_MachinerySettlementAdjustments] PRIMARY KEY CLUSTERED ([AdjustmentId] ASC),
    CONSTRAINT [FK_MachinerySettlementAdjustments_Machinery] FOREIGN KEY ([MachineryId]) REFERENCES [dbo].[Machinery] ([MachineryId]),
    CONSTRAINT [FK_MachinerySettlementAdjustments_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[UserDetails] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_MachinerySettlementAdjustments_Machinery_Period]
    ON [dbo].[MachinerySettlementAdjustments] ([MachineryId] ASC, [BillingYear] DESC, [BillingMonth] DESC, [AdjustmentId] DESC);
GO
