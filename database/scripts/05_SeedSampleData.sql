USE [PolarisCARDB];
GO
-- Run the development --seed-demo command documented in DEVELOPMENT-SETUP.md.
-- UserManager creates the sample users and hashes their passwords.
SELECT COUNT_BIG(*) AS SyntheticCars
FROM dbo.CorrectiveActions
WHERE CarNumber LIKE N'CAR-2026-00[01][0-9]' OR CarNumber = N'CAR-2026-0020';
GO
