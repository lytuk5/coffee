-- Chuyển database cũ có lịch sử EF từ TransferReviewAndRouteOnly trở đi.
-- Sao lưu trước khi chạy. Giữ nguyên các bảng và lịch sử cũ. Phiên bản
-- Database First mới không sử dụng bảng lịch sử này để quản lý lược đồ.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ANSI_PADDING ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
IF DB_ID() <= 4 OR OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51001, N'Chỉ dùng cho database Code First của Dưa Hấu Coffee.', 1;

BEGIN TRANSACTION;
DECLARE @version nvarchar(150) = (SELECT MAX(MigrationId) FROM dbo.__EFMigrationsHistory WITH (UPDLOCK,HOLDLOCK));
IF @version IS NULL OR @version < N'20261218052502_TransferReviewAndRouteOnly'
    THROW 51002, N'Phiên bản cũ chưa hỗ trợ. Hãy kiểm tra bản sao lưu trước khi cập nhật.', 1;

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

IF COL_LENGTH('dbo.CustomerAccounts','RegistrationBonusNotified') IS NOT NULL
BEGIN
    COMMIT TRANSACTION;
    RETURN;
END;

IF @version < N'20261218141811_CustomerCarts'
BEGIN
    EXEC sys.sp_executesql N'
CREATE TABLE [CustomerCarts] (
    [CustomerId] uniqueidentifier NOT NULL,
    [ItemsJson] nvarchar(max) NOT NULL,
    [Revision] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CustomerCarts] PRIMARY KEY ([CustomerId]),
    CONSTRAINT [FK_CustomerCarts_CustomerAccounts_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CustomerAccounts] ([Id]) ON DELETE CASCADE
);
';
END;

IF @version < N'20261220132809_OrderCancellationApproval'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [Orders] ADD [CancellationDeniedUtc] datetime2 NULL;

ALTER TABLE [Orders] ADD [CancellationRequestId] uniqueidentifier NULL;

ALTER TABLE [Orders] ADD [CancellationRequestedUtc] datetime2 NULL;
';
END;

IF @version < N'20261221074002_DeliverySupport'
BEGIN
    EXEC sys.sp_executesql N'
CREATE TABLE [DeliveryChanges] (
    [OrderId] nvarchar(32) NOT NULL,
    [Revision] uniqueidentifier NOT NULL,
    [Address] nvarchar(400) NOT NULL,
    [Fee] int NOT NULL,
    [ScheduledUtc] datetime2 NOT NULL,
    [AcceptedUtc] datetime2 NULL,
    CONSTRAINT [PK_DeliveryChanges] PRIMARY KEY ([OrderId]),
    CONSTRAINT [FK_DeliveryChanges_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [DeliveryClaims] (
    [OrderId] nvarchar(32) NOT NULL,
    [Description] nvarchar(400) NOT NULL,
    [SubmittedUtc] datetime2 NOT NULL,
    [Evidence] varbinary(max) NOT NULL,
    [Reply] nvarchar(400) NULL,
    [RepliedUtc] datetime2 NULL,
    CONSTRAINT [PK_DeliveryClaims] PRIMARY KEY ([OrderId]),
    CONSTRAINT [FK_DeliveryClaims_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);
';
END;

IF @version < N'20261222000001_GuestChat'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE ChatMessages DROP CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId;
DROP INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages;
ALTER TABLE ChatMessages ALTER COLUMN CustomerAccountId uniqueidentifier NULL;
ALTER TABLE ChatMessages ADD GuestId uniqueidentifier NULL;
';
    EXEC sys.sp_executesql N'
ALTER TABLE ChatMessages ADD CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId
    FOREIGN KEY (CustomerAccountId) REFERENCES CustomerAccounts(Id) ON DELETE CASCADE;
CREATE INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages(CustomerAccountId, Id);

ALTER TABLE ChatMessages ADD CONSTRAINT CK_ChatMessages_Owner CHECK
    ((CustomerAccountId IS NULL AND GuestId IS NOT NULL) OR
     (CustomerAccountId IS NOT NULL AND GuestId IS NULL));
CREATE INDEX IX_ChatMessages_GuestId_Id ON ChatMessages(GuestId, Id);
';
END;

IF @version < N'20261222000002_OrderOrigin'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [Orders] ADD [CreatedByStaff] bit NULL;

';
    EXEC sys.sp_executesql N'
UPDATE Orders SET CreatedByStaff = CASE WHEN AssistedCustomerId IS NOT NULL THEN 1 ELSE 0 END
WHERE AssistedCustomerId IS NOT NULL OR CustomerAccountId IS NOT NULL;
';
END;

IF @version < N'20261222000003_FreeShippingDiscount'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [Orders] ADD [FreeShippingDiscount] int NULL;
';
END;

IF @version < N'20261222000004_OrderItemOriginalPrice'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [OrderItems] ADD [OriginalPrice] int NULL;
';
END;

IF @version < N'20261223000001_RefundInstructions'
BEGIN
    EXEC sys.sp_executesql N'
CREATE TABLE RefundInstructions(
    OrderId nvarchar(32) PRIMARY KEY REFERENCES Orders(Id),
    Recipient nvarchar(2048) NOT NULL,
    Memo varchar(24) NOT NULL UNIQUE,
    IssuedUtc datetime2 NULL,
    IssuedBy nvarchar(256) NULL,
    SentBy nvarchar(256) NULL,
    OutgoingId bigint NULL,
    OutgoingRef nvarchar(128) NULL
);
CREATE UNIQUE INDEX UX_RefundOutgoing ON RefundInstructions(OutgoingId) WHERE OutgoingId IS NOT NULL;
';
END;

IF @version < N'20261223000002_RefundAudit'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [RefundInstructions] ADD [ChangeRequested] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [OrderEvents] ADD [Kind] varchar(32) NULL;

ALTER TABLE [TransferReviews] ADD [IsOutgoing] bit NOT NULL DEFAULT CAST(0 AS bit);


';
    EXEC sys.sp_executesql N'
UPDATE OrderEvents SET Kind=CASE
    WHEN IsRefund=1 THEN ''Refunded''
    WHEN Detail=N''Đã đặt đơn'' THEN ''Placed''
    WHEN Detail LIKE N''Đã hủy%'' OR Detail LIKE N''Khách hủy%'' OR Detail LIKE N''Duyệt hủy%'' THEN ''Cancelled''
    WHEN Detail LIKE N''Đã đối chiếu%'' OR Detail LIKE N''Khớp tiền ra%'' THEN ''Matched''
    WHEN Detail LIKE N''Đã cấp QR%'' OR Detail LIKE N''Đã kiểm tra người nhận%'' THEN ''RefundPending''
    ELSE NULL END;
';
END;

IF @version < N'20261223000003_RegistrationBonusPoints'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [LoyaltySettings] ADD [RegistrationBonusPoints] int NOT NULL DEFAULT 0;

ALTER TABLE [CustomerAccounts] ADD [RegistrationBonusPoints] int NOT NULL DEFAULT 0;
';
END;

IF @version < N'20261223000004_RegistrationBonusNotification'
BEGIN
    EXEC sys.sp_executesql N'
ALTER TABLE [CustomerAccounts] ADD [RegistrationBonusNotified] bit NOT NULL DEFAULT CAST(0 AS bit);
';
END;

COMMIT TRANSACTION;
