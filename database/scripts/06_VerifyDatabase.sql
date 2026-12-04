USE [PolarisCARDB];
GO
IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
    OR OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
    OR OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
    OR OBJECT_ID(N'dbo.CorrectiveActions', N'U') IS NULL
    OR OBJECT_ID(N'dbo.CarHistory', N'U') IS NULL
    OR OBJECT_ID(N'dbo.CarAttachments', N'U') IS NULL
    OR OBJECT_ID(N'dbo.NotificationOutbox', N'U') IS NULL
    OR OBJECT_ID(N'dbo.CarNumberSequence', N'SO') IS NULL
    OR OBJECT_ID(N'dbo.TR_CarHistory_AppendOnly', N'TR') IS NULL
    OR NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CorrectiveActions')
        AND name = N'RowVersion' AND system_type_id = 189)
    OR (SELECT COUNT(*) FROM dbo.AspNetRoles WHERE NormalizedName IN (N'CAR.INITIATOR', N'CAR.OWNER', N'CAR.APPROVER')) <> 3
    THROW 51000, 'Polaris CAR database verification failed.', 1;
SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
GO
