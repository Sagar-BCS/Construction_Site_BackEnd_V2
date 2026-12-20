CREATE TABLE [dbo].[UserDetails]
(
    [Id]                 NVARCHAR (50)  NOT NULL,
    [FullName]           NVARCHAR (150) NOT NULL,
    [Gender]             NVARCHAR (20)  NULL,
    [ContactNumber]      NVARCHAR (30)  NOT NULL,
    [EmergencyContact]   NVARCHAR (30)  NULL,
    [Email]              NVARCHAR (256) NOT NULL,
    [Role]               NVARCHAR (30)  NOT NULL,
    [DOB]                DATETIME2 (7)  NULL,
    [Address]            NVARCHAR (500) NULL,
    [JoiningDate]        DATETIME2 (7)  NULL,
    [AadharNumber]       NVARCHAR (20)  NULL,
    [PanNumber]          NVARCHAR (20)  NULL,
    [BloodGroup]         NVARCHAR (10)  NULL,
    [LicenseNumber]      NVARCHAR (50)  NULL,
    [LicenseValidity]    DATETIME2 (7)  NULL,
    [DrivingExperience]  INT            NULL,
    [Remarks]            NVARCHAR (500) NULL,
    [UserPhotoPath]      NVARCHAR (500) NULL,
    [UserAdharPhotoPath] NVARCHAR (500) NULL,
    [Status]             NVARCHAR (20)  NOT NULL CONSTRAINT [DF_UserDetails_Status] DEFAULT (N'Active'),
    [Password]           NVARCHAR (500) NOT NULL,
    [CreatedDateTime]    DATETIME2 (7)  NOT NULL CONSTRAINT [DF_UserDetails_CreatedDateTime] DEFAULT (SYSUTCDATETIME()),
    [CreatedBy]          NVARCHAR (50)  NULL,
    CONSTRAINT [PK_UserDetails] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_UserDetails_Email] UNIQUE NONCLUSTERED ([Email] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_UserDetails_Role_Status]
    ON [dbo].[UserDetails] ([Role] ASC, [Status] ASC);
GO
