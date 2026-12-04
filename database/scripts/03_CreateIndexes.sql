USE [PolarisCARDB];
GO
-- Indexes are installed by 02_CreateSchema.sql with their owning migration.
SELECT OBJECT_NAME(object_id) AS TableName, name AS IndexName, is_unique
FROM sys.indexes
WHERE object_id IN (OBJECT_ID(N'dbo.CorrectiveActions'), OBJECT_ID(N'dbo.CarHistory'),
    OBJECT_ID(N'dbo.CarAttachments'), OBJECT_ID(N'dbo.NotificationOutbox'))
ORDER BY TableName, IndexName;
GO
