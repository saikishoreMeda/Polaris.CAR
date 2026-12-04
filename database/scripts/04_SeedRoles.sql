USE [PolarisCARDB];
GO
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
INSERT dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT CONVERT(nvarchar(450), NEWID()), input.RoleName, UPPER(input.RoleName), CONVERT(nvarchar(36), NEWID())
FROM (VALUES (N'Car.Initiator'), (N'Car.Owner'), (N'Car.Approver')) AS input(RoleName)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedName = UPPER(input.RoleName)
);
COMMIT;
GO
