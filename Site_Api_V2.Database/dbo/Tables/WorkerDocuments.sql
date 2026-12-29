CREATE TABLE [dbo].[WorkerDocuments]
(
    [DocumentId]   INT            IDENTITY (1, 1) NOT NULL,
    [WorkerId]     INT            NOT NULL,
    [DocumentType] NVARCHAR (50)  NOT NULL,
    [FileName]     NVARCHAR (255) NOT NULL,
    [StorageKey]   NVARCHAR (500) NOT NULL,
    [ContentType]  NVARCHAR (100) NOT NULL,
    [SizeBytes]    BIGINT         NOT NULL,
    [UploadedAt]   DATETIME2 (7)  NOT NULL CONSTRAINT [DF_WorkerDocuments_UploadedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_WorkerDocuments] PRIMARY KEY CLUSTERED ([DocumentId] ASC),
    CONSTRAINT [FK_WorkerDocuments_Workers] FOREIGN KEY ([WorkerId]) REFERENCES [dbo].[Workers] ([WorkerId]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_WorkerDocuments_WorkerId]
    ON [dbo].[WorkerDocuments] ([WorkerId] ASC);
GO
