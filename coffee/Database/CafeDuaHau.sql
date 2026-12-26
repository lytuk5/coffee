-- Dưa Hấu Coffee | SQL Server | Database First
-- Chọn một database trống trước khi chạy. Toàn bộ lược đồ và dữ liệu mẫu
-- được tạo trong một giao dịch. Tệp này không thay đổi database đã có bảng.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_ID() <= 4 OR EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 51000, N'Hãy chọn một database người dùng trống để khởi tạo.', 1;

BEGIN TRANSACTION;

CREATE TABLE [dbo].[AdminAccounts] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserName] nvarchar(64) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [LoginVersion] bigint NOT NULL CONSTRAINT [DF_AdminAccounts_LoginVersion] DEFAULT (0),
    CONSTRAINT [PK_AdminAccounts] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[AdminFactors] (
    [AdminId] int NOT NULL,
    [ProtectedSecret] nvarchar(2048) NOT NULL,
    [LastStep] bigint NOT NULL,
    [RecoveryHash] varbinary(32) NULL,
    CONSTRAINT [PK_AdminFactors] PRIMARY KEY ([AdminId])
);

CREATE TABLE [dbo].[Categories] (
    [Id] nvarchar(32) NOT NULL,
    [Name] nvarchar(80) COLLATE Latin1_General_100_CI_AS NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[ChatMessages] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CustomerAccountId] uniqueidentifier NULL,
    [FromAdmin] bit NOT NULL,
    [Text] nvarchar(1000) NOT NULL,
    [SentAt] datetimeoffset NOT NULL,
    [GuestId] uniqueidentifier NULL,
    CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ChatMessages_Owner] CHECK ([CustomerAccountId] IS NULL AND [GuestId] IS NOT NULL OR [CustomerAccountId] IS NOT NULL AND [GuestId] IS NULL)
);

CREATE TABLE [dbo].[CustomerAccounts] (
    [Id] uniqueidentifier NOT NULL,
    [UserName] nvarchar(64) NOT NULL,
    [NormalizedUserName] nvarchar(64) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [ExternalProvider] nvarchar(16) NULL,
    [ExternalSubject] nvarchar(255) NULL,
    [PhoneNumber] nvarchar(10) NULL,
    [LoginVersion] bigint NOT NULL CONSTRAINT [DF_CustomerAccounts_LoginVersion] DEFAULT (0),
    [RegistrationBonusPoints] int NOT NULL CONSTRAINT [DF_CustomerAccounts_RegistrationBonusPoints] DEFAULT (0),
    [RegistrationBonusNotified] bit NOT NULL CONSTRAINT [DF_CustomerAccounts_RegistrationBonusNotified] DEFAULT (0),
    [IsLocked] bit NOT NULL CONSTRAINT [DF_CustomerAccounts_IsLocked] DEFAULT (0),
    [FullName] nvarchar(100) NULL,
    [RegisteredAtUtc] datetime2 NULL,
    [LastLoginUtc] datetime2 NULL,
    [LockedUntilUtc] datetime2 NULL,
    [LockReason] nvarchar(300) NULL,
    [StaffNote] nvarchar(1000) NULL,
    CONSTRAINT [PK_CustomerAccounts] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[CustomerCarts] (
    [CustomerId] uniqueidentifier NOT NULL,
    [ItemsJson] nvarchar(max) NOT NULL,
    [Revision] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CustomerCarts] PRIMARY KEY ([CustomerId])
);

CREATE TABLE [dbo].[DeliveryChanges] (
    [OrderId] nvarchar(32) NOT NULL,
    [Revision] uniqueidentifier NOT NULL,
    [Address] nvarchar(400) NOT NULL,
    [Fee] int NOT NULL,
    [ScheduledUtc] datetime2 NOT NULL,
    [AcceptedUtc] datetime2 NULL,
    CONSTRAINT [PK_DeliveryChanges] PRIMARY KEY ([OrderId])
);

CREATE TABLE [dbo].[DeliveryClaims] (
    [OrderId] nvarchar(32) NOT NULL,
    [Description] nvarchar(400) NOT NULL,
    [SubmittedUtc] datetime2 NOT NULL,
    [Evidence] varbinary(max) NOT NULL,
    [Reply] nvarchar(400) NULL,
    [RepliedUtc] datetime2 NULL,
    CONSTRAINT [PK_DeliveryClaims] PRIMARY KEY ([OrderId])
);

CREATE TABLE [dbo].[LegacyAddressZones] (
    [Id] uniqueidentifier NOT NULL,
    [Zone] nvarchar(max) NULL
);

CREATE TABLE [dbo].[LegacyDeliverySettings] (
    [Id] int NOT NULL,
    [Extras] nvarchar(4000) NULL,
    [Zones] nvarchar(4000) NULL,
    [UseMaps] bit NOT NULL
);

CREATE TABLE [dbo].[LoyaltySettings] (
    [Id] int NOT NULL,
    [RequiredOrders] int NOT NULL,
    [DiscountPercent] int NOT NULL,
    [RegistrationBonusPoints] int NOT NULL CONSTRAINT [DF_LoyaltySettings_RegistrationBonusPoints] DEFAULT (0),
    CONSTRAINT [PK_LoyaltySettings] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[MenuItems] (
    [Id] nvarchar(32) NOT NULL,
    [Name] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [CategoryId] nvarchar(max) NOT NULL,
    [Price] int NOT NULL,
    [ImageUrl] nvarchar(max) NOT NULL,
    [IsSoldOut] bit NOT NULL,
    [IsHot] bit NOT NULL CONSTRAINT [DF_MenuItems_IsHot] DEFAULT (0),
    [DiscountPercent] int NULL,
    [StockQuantity] int NULL,
    [IsPaused] bit NOT NULL CONSTRAINT [DF_MenuItems_IsPaused] DEFAULT (0),
    CONSTRAINT [PK_MenuItems] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[MenuPhotos] (
    [Id] uniqueidentifier NOT NULL,
    [MenuItemId] nvarchar(32) NOT NULL,
    [Position] int NOT NULL,
    [ContentType] nvarchar(20) NOT NULL,
    [Content] varbinary(max) NOT NULL,
    [Thumbnail] varbinary(max) NULL,
    CONSTRAINT [PK_MenuPhotos] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[MenuReviews] (
    [MenuItemId] nvarchar(32) NOT NULL,
    [CustomerAccountId] uniqueidentifier NOT NULL,
    [Rating] int NOT NULL,
    [Comment] nvarchar(1000) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MenuReviews] PRIMARY KEY ([MenuItemId], [CustomerAccountId]),
    CONSTRAINT [CK_MenuReviews_Rating] CHECK ([Rating]>=(1) AND [Rating]<=(5))
);

CREATE TABLE [dbo].[MenuSizes] (
    [MenuItemId] nvarchar(32) NOT NULL,
    [Id] int IDENTITY(1,1) NOT NULL,
    [Label] nvarchar(max) NOT NULL,
    [Price] int NOT NULL,
    CONSTRAINT [PK_MenuSizes] PRIMARY KEY ([MenuItemId], [Id])
);

CREATE TABLE [dbo].[OnlineSettings] (
    [Id] int NOT NULL,
    [Paused] bit NOT NULL,
    [Opens] time NOT NULL,
    [Closes] time NOT NULL,
    [Coupons] nvarchar(4000) NULL,
    [Revision] uniqueidentifier NOT NULL,
    [FreeKm] float NOT NULL CONSTRAINT [DF_OnlineSettings_FreeKm] DEFAULT (0),
    [PricePerKm] int NOT NULL CONSTRAINT [DF_OnlineSettings_PricePerKm] DEFAULT (0),
    [ShopAddress] nvarchar(400) NULL,
    [MaxKm] float NOT NULL CONSTRAINT [DF_OnlineSettings_MaxKm] DEFAULT (0),
    [ShopPin] nvarchar(48) NULL,
    CONSTRAINT [PK_OnlineSettings] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[OrderEvents] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] nvarchar(32) NOT NULL,
    [OccurredUtc] datetime2 NOT NULL CONSTRAINT [DF_OrderEvents_OccurredUtc] DEFAULT (sysutcdatetime()),
    [Actor] nvarchar(128) NOT NULL,
    [Detail] nvarchar(512) NOT NULL,
    [IsRefund] bit NOT NULL CONSTRAINT [DF_OrderEvents_IsRefund] DEFAULT (0),
    [Kind] varchar(32) NULL,
    CONSTRAINT [PK_OrderEvents] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[OrderItems] (
    [OrderId] nvarchar(32) NOT NULL,
    [Id] int IDENTITY(1,1) NOT NULL,
    [ItemId] nvarchar(max) NOT NULL,
    [Name] nvarchar(max) NOT NULL,
    [Price] int NOT NULL,
    [Quantity] int NOT NULL,
    [Note] nvarchar(max) NOT NULL,
    [Size] nvarchar(max) NULL,
    [StockDeducted] bit NOT NULL CONSTRAINT [DF_OrderItems_StockDeducted] DEFAULT (0),
    [Ice] int NULL,
    [Sugar] int NULL,
    [Topping] nvarchar(max) NULL,
    [OriginalPrice] int NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY ([OrderId], [Id])
);

CREATE TABLE [dbo].[Orders] (
    [Id] nvarchar(32) NOT NULL,
    [CustomerKey] nvarchar(64) NOT NULL,
    [CustomerName] nvarchar(max) NOT NULL,
    [CustomerPhone] nvarchar(max) NOT NULL,
    [DeliveryAddress] nvarchar(max) NOT NULL,
    [TotalAmount] int NOT NULL,
    [Note] nvarchar(max) NOT NULL,
    [PaymentMethod] nvarchar(max) NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [CustomerAccountId] uniqueidentifier NULL,
    [LoyaltyDiscountPercent] int NOT NULL CONSTRAINT [DF_Orders_LoyaltyDiscountPercent] DEFAULT (0),
    [LoyaltyDiscountAmount] int NOT NULL CONSTRAINT [DF_Orders_LoyaltyDiscountAmount] DEFAULT (0),
    [LoyaltyOrdersUsed] bigint NOT NULL CONSTRAINT [DF_Orders_LoyaltyOrdersUsed] DEFAULT (0),
    [DeliveredAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NULL,
    [BankTransferRecipient] nvarchar(max) NULL,
    [TransferConfirmedAtUtc] datetime2 NULL,
    [BankTransferAccountNumber] nvarchar(max) NULL,
    [BankTransferTransactionId] bigint NULL,
    [BankTransferBankCode] nvarchar(20) NULL,
    [BankTransferDemo] bit NOT NULL CONSTRAINT [DF_Orders_BankTransferDemo] DEFAULT (0),
    [AssistedCustomerId] uniqueidentifier NULL,
    [ManualTransfer] bit NOT NULL CONSTRAINT [DF_Orders_ManualTransfer] DEFAULT (0),
    [DeliveryFee] int NOT NULL CONSTRAINT [DF_Orders_DeliveryFee] DEFAULT (0),
    [Voucher] nvarchar(max) NULL,
    [VoucherDiscount] int NOT NULL CONSTRAINT [DF_Orders_VoucherDiscount] DEFAULT (0),
    [Zone] nvarchar(max) NULL,
    [DeliveryPin] nvarchar(max) NULL,
    [RouteMeters] int NULL,
    [TransferReportedAtUtc] datetime2 NULL,
    [CancellationDeniedUtc] datetime2 NULL,
    [CancellationRequestId] uniqueidentifier NULL,
    [CancellationRequestedUtc] datetime2 NULL,
    [CreatedByStaff] bit NULL,
    [FreeShippingDiscount] int NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[PaymentSettings] (
    [Id] int NOT NULL,
    [BankName] nvarchar(80) NOT NULL,
    [BankCode] nvarchar(20) NOT NULL,
    [AccountNumber] nvarchar(19) NOT NULL,
    [AccountName] nvarchar(80) NOT NULL,
    [ReferenceImage] varbinary(max) NULL,
    CONSTRAINT [PK_PaymentSettings] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[RefundInstructions] (
    [OrderId] nvarchar(32) NOT NULL,
    [Recipient] nvarchar(2048) NOT NULL,
    [Memo] varchar(24) NOT NULL,
    [IssuedUtc] datetime2 NULL,
    [IssuedBy] nvarchar(256) NULL,
    [SentBy] nvarchar(256) NULL,
    [OutgoingId] bigint NULL,
    [OutgoingRef] nvarchar(128) NULL,
    [ChangeRequested] bit NOT NULL CONSTRAINT [DF_RefundInstructions_ChangeRequested] DEFAULT (0),
    CONSTRAINT [PK_RefundInstructions] PRIMARY KEY ([OrderId]),
    CONSTRAINT [UQ_RefundInstructions_Memo] UNIQUE ([Memo])
);

CREATE TABLE [dbo].[SavedAddresses] (
    [Id] uniqueidentifier NOT NULL,
    [CustomerId] uniqueidentifier NOT NULL,
    [Address] nvarchar(max) NOT NULL,
    [IsDefault] bit NOT NULL,
    [DeliveryPin] nvarchar(max) NULL,
    CONSTRAINT [PK_SavedAddresses] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[SecurityEvents] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [OccurredUtc] datetime2 NOT NULL CONSTRAINT [DF_SecurityEvents_OccurredUtc] DEFAULT (sysutcdatetime()),
    [Actor] nvarchar(128) NOT NULL,
    [Activity] nvarchar(128) NOT NULL,
    [Outcome] nvarchar(48) NOT NULL,
    CONSTRAINT [PK_SecurityEvents] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[TransferReviews] (
    [TransactionId] bigint NOT NULL,
    [OrderId] nvarchar(32) NULL,
    [Amount] int NOT NULL,
    [Expected] int NULL,
    [Reason] nvarchar(128) NOT NULL,
    [ReceivedUtc] datetime2 NOT NULL CONSTRAINT [DF_TransferReviews_ReceivedUtc] DEFAULT (sysutcdatetime()),
    [Resolution] nvarchar(256) NULL,
    [ResolvedUtc] datetime2 NULL,
    [ResolvedBy] nvarchar(128) NULL,
    [IsOutgoing] bit NOT NULL CONSTRAINT [DF_TransferReviews_IsOutgoing] DEFAULT (0),
    CONSTRAINT [PK_TransferReviews] PRIMARY KEY ([TransactionId])
);

ALTER TABLE [dbo].[AdminFactors] ADD CONSTRAINT [FK_AdminFactors_AdminAccounts_AdminId]
    FOREIGN KEY ([AdminId]) REFERENCES [dbo].[AdminAccounts] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[ChatMessages] ADD CONSTRAINT [FK_ChatMessages_CustomerAccounts_CustomerAccountId]
    FOREIGN KEY ([CustomerAccountId]) REFERENCES [dbo].[CustomerAccounts] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[CustomerCarts] ADD CONSTRAINT [FK_CustomerCarts_CustomerAccounts_CustomerId]
    FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[CustomerAccounts] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[DeliveryChanges] ADD CONSTRAINT [FK_DeliveryChanges_Orders_OrderId]
    FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[DeliveryClaims] ADD CONSTRAINT [FK_DeliveryClaims_Orders_OrderId]
    FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[MenuPhotos] ADD CONSTRAINT [FK_MenuPhotos_MenuItems_MenuItemId]
    FOREIGN KEY ([MenuItemId]) REFERENCES [dbo].[MenuItems] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[MenuReviews] ADD CONSTRAINT [FK_MenuReviews_CustomerAccounts_CustomerAccountId]
    FOREIGN KEY ([CustomerAccountId]) REFERENCES [dbo].[CustomerAccounts] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[MenuReviews] ADD CONSTRAINT [FK_MenuReviews_MenuItems_MenuItemId]
    FOREIGN KEY ([MenuItemId]) REFERENCES [dbo].[MenuItems] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[MenuSizes] ADD CONSTRAINT [FK_MenuSizes_MenuItems_MenuItemId]
    FOREIGN KEY ([MenuItemId]) REFERENCES [dbo].[MenuItems] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [FK_OrderItems_Orders_OrderId]
    FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [FK_Orders_CustomerAccounts_AssistedCustomerId]
    FOREIGN KEY ([AssistedCustomerId]) REFERENCES [dbo].[CustomerAccounts] ([Id]);
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [FK_Orders_CustomerAccounts_CustomerAccountId]
    FOREIGN KEY ([CustomerAccountId]) REFERENCES [dbo].[CustomerAccounts] ([Id]);
ALTER TABLE [dbo].[RefundInstructions] ADD CONSTRAINT [FK_RefundInstructions_Orders_OrderId]
    FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]);
ALTER TABLE [dbo].[SavedAddresses] ADD CONSTRAINT [FK_SavedAddresses_CustomerAccounts_CustomerId]
    FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[CustomerAccounts] ([Id]) ON DELETE CASCADE;

CREATE UNIQUE INDEX [IX_Categories_Name] ON [dbo].[Categories] ([Name])
    WHERE ([Name] IS NOT NULL);
CREATE INDEX [IX_ChatMessages_CustomerAccountId_Id] ON [dbo].[ChatMessages] ([CustomerAccountId], [Id]);
CREATE INDEX [IX_ChatMessages_GuestId_Id] ON [dbo].[ChatMessages] ([GuestId], [Id]);
CREATE UNIQUE INDEX [IX_CustomerAccounts_ExternalProvider_ExternalSubject] ON [dbo].[CustomerAccounts] ([ExternalProvider], [ExternalSubject])
    WHERE ([ExternalProvider] IS NOT NULL AND [ExternalSubject] IS NOT NULL);
CREATE UNIQUE INDEX [IX_CustomerAccounts_NormalizedUserName] ON [dbo].[CustomerAccounts] ([NormalizedUserName]);
CREATE INDEX [IX_MenuPhotos_MenuItemId_Position] ON [dbo].[MenuPhotos] ([MenuItemId], [Position]);
CREATE INDEX [IX_MenuReviews_CustomerAccountId] ON [dbo].[MenuReviews] ([CustomerAccountId]);
CREATE INDEX [IX_OrderEvents_Order] ON [dbo].[OrderEvents] ([OrderId], [Id]);
CREATE UNIQUE INDEX [UX_OrderEvents_Refund] ON [dbo].[OrderEvents] ([OrderId])
    WHERE ([IsRefund]=(1));
CREATE INDEX [IX_Orders_AssistedCustomerId] ON [dbo].[Orders] ([AssistedCustomerId]);
CREATE UNIQUE INDEX [IX_Orders_BankTransferTransactionId] ON [dbo].[Orders] ([BankTransferTransactionId])
    WHERE ([BankTransferTransactionId] IS NOT NULL);
CREATE INDEX [IX_Orders_CustomerAccountId_CreatedAt] ON [dbo].[Orders] ([CustomerAccountId], [CreatedAt]);
CREATE INDEX [IX_Orders_Expiry] ON [dbo].[Orders] ([CreatedAtUtc])
    WHERE ([Status]=(0) AND [PaymentMethod]=N'transfer' AND [TransferConfirmedAtUtc] IS NULL);
CREATE INDEX [IX_Orders_Revenue] ON [dbo].[Orders] ([DeliveredAtUtc], [UpdatedAt]) INCLUDE ([TotalAmount])
    WHERE ([Status]=(2));
CREATE UNIQUE INDEX [UX_RefundOutgoing] ON [dbo].[RefundInstructions] ([OutgoingId])
    WHERE ([OutgoingId] IS NOT NULL);
CREATE UNIQUE INDEX [IX_SavedAddresses_CustomerId] ON [dbo].[SavedAddresses] ([CustomerId])
    WHERE ([IsDefault]=(1));
CREATE INDEX [IX_SecurityEvents_Occurred] ON [dbo].[SecurityEvents] ([OccurredUtc]);

-- Cấu hình mặc định và thực đơn mẫu. Không kèm tài khoản hoặc giao dịch.
INSERT INTO [dbo].[OnlineSettings] ([Id], [Paused], [Opens], [Closes], [Coupons], [Revision], [FreeKm], [PricePerKm], [ShopAddress], [MaxKm], [ShopPin])
VALUES
    (1, 0, N'00:00:00', N'00:00:00', NULL, N'00000000-0000-0000-0000-000000000000', 0.0, 0, NULL, 0.0, NULL);

INSERT INTO [dbo].[PaymentSettings] ([Id], [BankName], [BankCode], [AccountNumber], [AccountName], [ReferenceImage])
VALUES
    (1, N'', N'', N'', N'', NULL);

INSERT INTO [dbo].[LoyaltySettings] ([Id], [RequiredOrders], [DiscountPercent], [RegistrationBonusPoints])
VALUES
    (1, 5, 0, 0);

INSERT INTO [dbo].[Categories] ([Id], [Name])
VALUES
    (N'banh', N'Bánh ngọt'),
    (N'ca-phe', N'Cà phê'),
    (N'sinh-to', N'Sinh tố & Nước ép'),
    (N'tra', N'Trà & Trà sữa');

INSERT INTO [dbo].[MenuItems] ([Id], [Name], [Description], [CategoryId], [Price], [ImageUrl], [IsSoldOut], [IsHot], [DiscountPercent], [StockQuantity], [IsPaused])
VALUES
    (N'bac-xiu', N'Bạc xỉu', N'Nhiều sữa, ít cà phê, vị nhẹ dễ uống.', N'ca-phe', 0, N'/images/menu/bac-xiu.jpg', 0, 0, NULL, NULL, 0),
    (N'banh-croissant', N'Bánh croissant', N'Bánh sừng bò bơ giòn xốp.', N'banh', 35000, N'/images/menu/banh-croissant.jpg', 1, 0, NULL, 0, 0),
    (N'ca-phe-den', N'Cà phê đen', N'Cà phê phin truyền thống, đậm đà.', N'ca-phe', 0, N'/images/menu/ca-phe-den.jpg', 0, 0, NULL, NULL, 0),
    (N'ca-phe-sua', N'Cà phê sữa', N'Cà phê phin pha sữa đặc béo ngọt.', N'ca-phe', 0, N'/images/menu/ca-phe-sua.jpg', 0, 0, NULL, NULL, 0),
    (N'cappuccino', N'Cappuccino', N'Espresso với lớp bọt sữa mịn.', N'ca-phe', 45000, N'/images/menu/cappuccino.jpg', 0, 0, NULL, NULL, 0),
    (N'nuoc-ep-cam', N'Nước ép cam', N'Cam tươi vắt nguyên chất.', N'sinh-to', 40000, N'/images/menu/nuoc-ep-cam.jpg', 0, 0, NULL, NULL, 0),
    (N'sinh-to-bo', N'Sinh tố bơ', N'Bơ sáp xay cùng sữa, béo mịn.', N'sinh-to', 45000, N'/images/menu/sinh-to-bo.webp', 0, 0, NULL, NULL, 0),
    (N'sinh-to-dua-hau', N'Sinh tố dưa hấu', N'Dưa hấu xay mịn, mát lạnh giải nhiệt.', N'sinh-to', 0, N'/images/menu/sinh-to-dua-hau.jpg', 0, 0, NULL, NULL, 0),
    (N'tiramisu', N'Tiramisu', N'Bánh tiramisu vị cà phê và cacao.', N'banh', 45000, N'/images/menu/tiramisu.jpg', 0, 0, NULL, NULL, 0),
    (N'tra-dao-cam-sa', N'Trà đào cam sả', N'Trà đào thanh mát, thêm cam và sả thơm.', N'tra', 0, N'/images/menu/tra-dao-cam-sa.jpg', 0, 0, NULL, NULL, 0),
    (N'tra-sua-tran-chau', N'Trà sữa trân châu', N'Trà sữa truyền thống với trân châu dai giòn.', N'tra', 0, N'/images/menu/tra-sua-tran-chau.jpg', 0, 0, NULL, NULL, 0),
    (N'tra-vai', N'Trà vải', N'Trà xanh kết hợp vải thiều ngọt thanh.', N'tra', 38000, N'/images/menu/tra-vai.jpeg', 0, 0, NULL, NULL, 0);

SET IDENTITY_INSERT [dbo].[MenuSizes] ON;
INSERT INTO [dbo].[MenuSizes] ([MenuItemId], [Id], [Label], [Price])
VALUES
    (N'bac-xiu', 1, N'M', 29000),
    (N'ca-phe-den', 1, N'M', 25000),
    (N'ca-phe-sua', 1, N'M', 29000),
    (N'sinh-to-dua-hau', 1, N'M', 35000),
    (N'tra-dao-cam-sa', 1, N'M', 39000),
    (N'tra-sua-tran-chau', 1, N'M', 35000),
    (N'tra-sua-tran-chau', 2, N'L', 42000),
    (N'tra-dao-cam-sa', 2, N'L', 45000),
    (N'sinh-to-dua-hau', 2, N'L', 42000),
    (N'ca-phe-sua', 2, N'L', 35000),
    (N'ca-phe-den', 2, N'L', 30000),
    (N'bac-xiu', 2, N'L', 35000);

SET IDENTITY_INSERT [dbo].[MenuSizes] OFF;
INSERT INTO [dbo].[LegacyDeliverySettings] ([Id], [Extras], [Zones], [UseMaps])
VALUES
    (1, NULL, NULL, 0);

COMMIT TRANSACTION;
