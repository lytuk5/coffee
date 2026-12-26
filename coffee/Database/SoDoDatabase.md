# Dưa Hấu Coffee · Cơ sở dữ liệu SQL Server

Dự án dùng **Database First**. [CafeDuaHau.sql](CafeDuaHau.sql) tạo 24 bảng, 187 cột và 14 khóa ngoại. Hai bảng có tiền tố `Legacy` lưu dữ liệu giao hàng cũ và không có khóa chính. Database mới không cần bảng `__EFMigrationsHistory`. Trên database nâng cấp, bảng lịch sử cũ được giữ riêng để tra cứu.

![Sơ đồ quan hệ của Dưa Hấu Coffee](SoDoDatabase.svg)

[Mở sơ đồ toàn trang](SoDoDatabase.svg) · [Cách khởi tạo và nâng cấp](../../README.md#cơ-sở-dữ-liệu) · [DbContext](../Data/CafeDbContext.cs) · [Các lớp sinh từ SQL](../Models/Generated)

## Khóa ngoại

| Bảng cha | Cột ở bảng con | Cho phép trống | Số dòng con trên mỗi dòng cha | Khi xóa dòng cha |
|---|---|---|---|---|
| AdminAccounts | `AdminFactors.AdminId` | Không | 0 hoặc 1 | Xóa theo |
| CustomerAccounts | `ChatMessages.CustomerAccountId` | Có | 0 đến nhiều | Xóa theo |
| CustomerAccounts | `CustomerCarts.CustomerId` | Không | 0 hoặc 1 | Xóa theo |
| Orders | `DeliveryChanges.OrderId` | Không | 0 hoặc 1 | Xóa theo |
| Orders | `DeliveryClaims.OrderId` | Không | 0 hoặc 1 | Xóa theo |
| MenuItems | `MenuPhotos.MenuItemId` | Không | 0 đến nhiều | Xóa theo |
| CustomerAccounts | `MenuReviews.CustomerAccountId` | Không | 0 đến nhiều | Xóa theo |
| MenuItems | `MenuReviews.MenuItemId` | Không | 0 đến nhiều | Xóa theo |
| MenuItems | `MenuSizes.MenuItemId` | Không | 0 đến nhiều | Xóa theo |
| Orders | `OrderItems.OrderId` | Không | 0 đến nhiều | Xóa theo |
| CustomerAccounts | `Orders.AssistedCustomerId` | Có | 0 đến nhiều | Chặn nếu còn tham chiếu |
| CustomerAccounts | `Orders.CustomerAccountId` | Có | 0 đến nhiều | Chặn nếu còn tham chiếu |
| Orders | `RefundInstructions.OrderId` | Không | 0 hoặc 1 | Chặn nếu còn tham chiếu |
| CustomerAccounts | `SavedAddresses.CustomerId` | Không | 0 đến nhiều | Xóa theo |

- `Orders.CustomerAccountId` xác định chủ đơn. `AssistedCustomerId` lưu tài khoản nhận điểm khi quán đặt hộ. `CreatedByStaff` có thể trống đối với đơn cũ.
- Mỗi tin nhắn có đúng một trong hai mã `CustomerAccountId` và `GuestId`. Mỗi thành viên có tối đa một giỏ. Nội dung giỏ nằm trong `CustomerCarts.ItemsJson`.
- Một khách có thể lưu nhiều địa chỉ. Chỉ mục có điều kiện chỉ cho phép một địa chỉ mặc định. Mỗi khách có tối đa một đánh giá từ 1 đến 5 sao cho từng món.
- `MenuItems.CategoryId` và `OrderItems.ItemId` là mã tham chiếu nghiệp vụ. Chi tiết đơn giữ tên, kích cỡ và giá tại thời điểm mua.
- `OrderEvents` và `TransferReviews` lưu mã đơn để đối chiếu và không có khóa ngoại đến `Orders`. Chỉ mục `UX_OrderEvents_Refund` giới hạn mỗi đơn ở một sự kiện hoàn tiền. `RefundInstructions.OrderId` là khóa chính đồng thời là khóa ngoại đến `Orders.Id`.

## Sơ đồ chi tiết

PK là khóa chính, FK là khóa ngoại. Các cột cùng ghi PK tạo khóa ghép. NULL đánh dấu cột được phép trống. IDENTITY đánh dấu cột tự tăng. Quan hệ hiển thị trong nhóm chứa bảng con.

### Tài khoản và liên lạc

```mermaid
erDiagram
    AdminAccounts ||--o| AdminFactors : "AdminId"
    CustomerAccounts |o..o{ ChatMessages : "CustomerAccountId"
    CustomerAccounts ||--o| CustomerCarts : "CustomerId"
    CustomerAccounts ||..o{ SavedAddresses : "CustomerId"
    CustomerAccounts {
        uniqueidentifier Id PK
        nvarchar(64) UserName
        nvarchar(64) NormalizedUserName
        nvarchar(max) PasswordHash
        nvarchar(16) ExternalProvider "NULL"
        nvarchar(255) ExternalSubject "NULL"
        nvarchar(10) PhoneNumber "NULL"
        bigint LoginVersion
        int RegistrationBonusPoints
        bit RegistrationBonusNotified
        bit IsLocked
        nvarchar FullName
        datetime2 RegisteredAtUtc
        datetime2 LastLoginUtc
        datetime2 LockedUntilUtc
        nvarchar LockReason
        nvarchar StaffNote
    }
    CustomerCarts {
        uniqueidentifier CustomerId PK, FK
        nvarchar(max) ItemsJson
        uniqueidentifier Revision
    }
    ChatMessages {
        bigint Id PK "IDENTITY"
        uniqueidentifier CustomerAccountId FK "NULL"
        bit FromAdmin
        nvarchar(1000) Text
        datetimeoffset SentAt
        uniqueidentifier GuestId "NULL"
    }
    SavedAddresses {
        uniqueidentifier Id PK
        uniqueidentifier CustomerId FK
        nvarchar(max) Address
        bit IsDefault
        nvarchar(max) DeliveryPin "NULL"
    }
    AdminAccounts {
        int Id PK "IDENTITY"
        nvarchar(64) UserName
        nvarchar(max) PasswordHash
        bigint LoginVersion
    }
    AdminFactors {
        int AdminId PK, FK
        nvarchar(2048) ProtectedSecret
        bigint LastStep
        varbinary(32) RecoveryHash "NULL"
    }
    SecurityEvents {
        bigint Id PK "IDENTITY"
        datetime2 OccurredUtc
        nvarchar(128) Actor
        nvarchar(128) Activity
        nvarchar(48) Outcome
    }
```

### Thực đơn và đánh giá

```mermaid
erDiagram
    MenuItems ||..o{ MenuPhotos : "MenuItemId"
    CustomerAccounts ||--o{ MenuReviews : "CustomerAccountId"
    MenuItems ||--o{ MenuReviews : "MenuItemId"
    MenuItems ||--o{ MenuSizes : "MenuItemId"
    Categories {
        nvarchar(32) Id PK
        nvarchar(80) Name
    }
    MenuItems {
        nvarchar(32) Id PK
        nvarchar(max) Name
        nvarchar(max) Description
        nvarchar(max) CategoryId
        int Price
        nvarchar(max) ImageUrl
        bit IsSoldOut
        bit IsHot
        int DiscountPercent "NULL"
        int StockQuantity "NULL"
        bit IsPaused
    }
    MenuSizes {
        nvarchar(32) MenuItemId PK, FK
        int Id PK "IDENTITY"
        nvarchar(max) Label
        int Price
    }
    MenuPhotos {
        uniqueidentifier Id PK
        nvarchar(32) MenuItemId FK
        int Position
        nvarchar(20) ContentType
        varbinary(max) Content
        varbinary(max) Thumbnail "NULL"
    }
    MenuReviews {
        nvarchar(32) MenuItemId PK, FK
        uniqueidentifier CustomerAccountId PK, FK
        int Rating
        nvarchar(1000) Comment
        datetime2 CreatedAt
    }
```

### Đơn hàng và giao hàng

```mermaid
erDiagram
    Orders ||--o| DeliveryChanges : "OrderId"
    Orders ||--o| DeliveryClaims : "OrderId"
    Orders ||--o{ OrderItems : "OrderId"
    CustomerAccounts |o..o{ Orders : "AssistedCustomerId"
    CustomerAccounts |o..o{ Orders : "CustomerAccountId"
    Orders ||--o| RefundInstructions : "OrderId"
    Orders {
        nvarchar(32) Id PK
        nvarchar(64) CustomerKey
        nvarchar(max) CustomerName
        nvarchar(max) CustomerPhone
        nvarchar(max) DeliveryAddress
        int TotalAmount
        nvarchar(max) Note
        nvarchar(max) PaymentMethod
        int Status
        datetime2 CreatedAt
        datetime2 UpdatedAt
        uniqueidentifier CustomerAccountId FK "NULL"
        int LoyaltyDiscountPercent
        int LoyaltyDiscountAmount
        bigint LoyaltyOrdersUsed
        datetime2 DeliveredAtUtc "NULL"
        datetime2 CreatedAtUtc "NULL"
        nvarchar(max) BankTransferRecipient "NULL"
        datetime2 TransferConfirmedAtUtc "NULL"
        nvarchar(max) BankTransferAccountNumber "NULL"
        bigint BankTransferTransactionId "NULL"
        nvarchar(20) BankTransferBankCode "NULL"
        bit BankTransferDemo
        uniqueidentifier AssistedCustomerId FK "NULL"
        bit ManualTransfer
        int DeliveryFee
        nvarchar(max) Voucher "NULL"
        int VoucherDiscount
        nvarchar(max) Zone "NULL"
        nvarchar(max) DeliveryPin "NULL"
        int RouteMeters "NULL"
        datetime2 TransferReportedAtUtc "NULL"
        datetime2 CancellationDeniedUtc "NULL"
        uniqueidentifier CancellationRequestId "NULL"
        datetime2 CancellationRequestedUtc "NULL"
        bit CreatedByStaff "NULL"
        int FreeShippingDiscount "NULL"
    }
    OrderItems {
        nvarchar(32) OrderId PK, FK
        int Id PK "IDENTITY"
        nvarchar(max) ItemId
        nvarchar(max) Name
        int Price
        int Quantity
        nvarchar(max) Note
        nvarchar(max) Size "NULL"
        bit StockDeducted
        int Ice "NULL"
        int Sugar "NULL"
        nvarchar(max) Topping "NULL"
        int OriginalPrice "NULL"
    }
    DeliveryChanges {
        nvarchar(32) OrderId PK, FK
        uniqueidentifier Revision
        nvarchar(400) Address
        int Fee
        datetime2 ScheduledUtc
        datetime2 AcceptedUtc "NULL"
    }
    DeliveryClaims {
        nvarchar(32) OrderId PK, FK
        nvarchar(400) Description
        datetime2 SubmittedUtc
        varbinary(max) Evidence
        nvarchar(400) Reply "NULL"
        datetime2 RepliedUtc "NULL"
    }
    RefundInstructions {
        nvarchar(32) OrderId PK, FK
        nvarchar(2048) Recipient
        varchar(24) Memo
        datetime2 IssuedUtc "NULL"
        nvarchar(256) IssuedBy "NULL"
        nvarchar(256) SentBy "NULL"
        bigint OutgoingId "NULL"
        nvarchar(128) OutgoingRef "NULL"
        bit ChangeRequested
    }
```

### Thanh toán, sự kiện và cấu hình

```mermaid
erDiagram
    OrderEvents {
        bigint Id PK "IDENTITY"
        nvarchar(32) OrderId
        datetime2 OccurredUtc
        nvarchar(128) Actor
        nvarchar(512) Detail
        bit IsRefund
        varchar(32) Kind "NULL"
    }
    TransferReviews {
        bigint TransactionId PK
        nvarchar(32) OrderId "NULL"
        int Amount
        int Expected "NULL"
        nvarchar(128) Reason
        datetime2 ReceivedUtc
        nvarchar(256) Resolution "NULL"
        datetime2 ResolvedUtc "NULL"
        nvarchar(128) ResolvedBy "NULL"
        bit IsOutgoing
    }
    LoyaltySettings {
        int Id PK
        int RequiredOrders
        int DiscountPercent
        int RegistrationBonusPoints
    }
    OnlineSettings {
        int Id PK
        bit Paused
        time Opens
        time Closes
        nvarchar(4000) Coupons "NULL"
        uniqueidentifier Revision
        float FreeKm
        int PricePerKm
        nvarchar(400) ShopAddress "NULL"
        float MaxKm
        nvarchar(48) ShopPin "NULL"
    }
    PaymentSettings {
        int Id PK
        nvarchar(80) BankName
        nvarchar(20) BankCode
        nvarchar(19) AccountNumber
        nvarchar(80) AccountName
        varbinary(max) ReferenceImage "NULL"
    }
```

### Dữ liệu giao hàng cũ

```mermaid
erDiagram
    LegacyAddressZones {
        uniqueidentifier Id
        nvarchar(max) Zone "NULL"
    }
    LegacyDeliverySettings {
        int Id
        nvarchar(4000) Extras "NULL"
        nvarchar(4000) Zones "NULL"
        bit UseMaps
    }
```

## Tra cứu bảng

| Tên bảng | Số cột | Khóa chính |
|---|---:|---|
| AdminAccounts | 4 | Id |
| AdminFactors | 4 | AdminId |
| Categories | 2 | Id |
| ChatMessages | 6 | Id |
| CustomerAccounts | 17 | Id |
| CustomerCarts | 3 | CustomerId |
| DeliveryChanges | 6 | OrderId |
| DeliveryClaims | 6 | OrderId |
| LegacyAddressZones | 2 | Không có |
| LegacyDeliverySettings | 4 | Không có |
| LoyaltySettings | 4 | Id |
| MenuItems | 11 | Id |
| MenuPhotos | 6 | Id |
| MenuReviews | 5 | MenuItemId, CustomerAccountId |
| MenuSizes | 4 | MenuItemId, Id |
| OnlineSettings | 11 | Id |
| OrderEvents | 7 | Id |
| OrderItems | 13 | OrderId, Id |
| Orders | 37 | Id |
| PaymentSettings | 6 | Id |
| RefundInstructions | 9 | OrderId |
| SavedAddresses | 5 | Id |
| SecurityEvents | 5 | Id |
| TransferReviews | 10 | TransactionId |

## Trạng thái đơn hàng

Theo [OrderStatus](../Models/Orders/OrderStatus.cs), `Orders.Status` nhận các giá trị sau.

| 0 | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| Đã đặt | Đã hủy | Đã giao | Đang chuẩn bị | Đang giao |

Yêu cầu hủy cả đơn dùng ba cột trên `Orders` gồm `CancellationRequestId`, `CancellationRequestedUtc` và `CancellationDeniedUtc`. Xem [quy trình duyệt hủy](../../docs/ORDER-CANCELLATION.md).
