-- SQL Server, Database First. Chạy trên database Dưa Hấu Coffee hiện có.
-- Tài khoản cũ vẫn hoạt động. Chạy lại không đổi trạng thái đã lưu.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_ID() <= 4 OR COL_LENGTH('dbo.CustomerAccounts', 'RegistrationBonusNotified') IS NULL
    OR COL_LENGTH('dbo.CustomerAccounts', 'LoginVersion') IS NULL
    OR OBJECT_ID('dbo.AdminAccounts', 'U') IS NULL
    THROW 51003, N'Hãy chọn đúng database Dưa Hấu Coffee và nâng cấp lược đồ cũ trước.', 1;

BEGIN TRANSACTION;
IF COL_LENGTH('dbo.CustomerAccounts', 'IsLocked') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [IsLocked] bit NOT NULL
        CONSTRAINT [DF_CustomerAccounts_IsLocked] DEFAULT (0) WITH VALUES;

IF COL_LENGTH('dbo.CustomerAccounts', 'FullName') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [FullName] nvarchar(100) NULL;
IF COL_LENGTH('dbo.CustomerAccounts', 'RegisteredAtUtc') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [RegisteredAtUtc] datetime2 NULL;
IF COL_LENGTH('dbo.CustomerAccounts', 'LastLoginUtc') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [LastLoginUtc] datetime2 NULL;
IF COL_LENGTH('dbo.CustomerAccounts', 'LockedUntilUtc') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [LockedUntilUtc] datetime2 NULL;
IF COL_LENGTH('dbo.CustomerAccounts', 'LockReason') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [LockReason] nvarchar(300) NULL;
IF COL_LENGTH('dbo.CustomerAccounts', 'StaffNote') IS NULL
    ALTER TABLE [dbo].[CustomerAccounts] ADD [StaffNote] nvarchar(1000) NULL;
COMMIT TRANSACTION;
