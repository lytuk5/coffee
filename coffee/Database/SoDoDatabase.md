# Dưa Hấu Coffee · Sơ đồ cơ sở dữ liệu

Đến migration [DeliverySupport](../Migrations/20261221074002_DeliverySupport.cs), lược đồ SQL Server có **21 bảng nghiệp vụ, 156 cột và 13 khóa ngoại**. Không tính bảng lịch sử migration của EF Core. Kết quả dựa trên mô hình thiết kế và SQL sinh ngoại tuyến, chưa đối chiếu máy chủ đang vận hành.

![Sơ đồ các khóa ngoại và các bảng độc lập](SoDoDatabase.svg)

[Mở sơ đồ toàn trang](SoDoDatabase.svg) · [Snapshot EF](../Migrations/CafeDbContextModelSnapshot.cs) · [Cấu hình quan hệ](../Data/CafeDbContext.cs)

## Nguồn và phạm vi

- EF Core ánh xạ 17 bảng, gồm cả MenuSizes và OrderItems. Hai bảng DeliveryChanges và DeliveryClaims được bổ sung trong DeliverySupport.
- [OrderOperations](../Migrations/20261215140000_OrderOperations.cs) tạo OrderEvents và TransferReviews bằng SQL. Chỉ mục duy nhất UX_OrderEvents_Refund giới hạn một sự kiện hoàn tiền cho mỗi OrderId khi IsRefund bằng 1. Một giao dịch trong TransferReviews có thể chưa xác định được đơn.
- [AccountProtection](../Migrations/20261215160000_AccountProtection.cs) tạo AdminFactors và SecurityEvents bằng SQL. AdminFactors.AdminId vừa là khóa chính vừa tham chiếu AdminAccounts.Id. SecurityEvents.Actor lưu tên tác nhân.
- [Tệp SQL khởi tạo cũ](CafeDuaHau.sql) chỉ chứa một phần lịch sử. Khi kiểm tra cấu trúc hiện tại, dùng toàn bộ migration.

## Khóa ngoại

| Bảng cha | Cột ở bảng con | Cho phép trống | Số dòng con trên mỗi dòng cha | Khi xóa dòng cha |
|---|---|---|---|---|
| CustomerAccounts | `ChatMessages.CustomerAccountId` | Không | 0 đến nhiều | Xóa theo |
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
| CustomerAccounts | `SavedAddresses.CustomerId` | Không | 0 đến nhiều | Xóa theo |
| AdminAccounts | `AdminFactors.AdminId` | Không | 0 hoặc 1 | Xóa theo |

- Đơn khách vãng lai có thể không có tài khoản. `CustomerAccountId` xác định chủ đơn. `AssistedCustomerId` dùng để tích điểm khi nhân viên đặt hộ và không cấp quyền xem đơn. Cả hai quan hệ đều chặn xóa tài khoản đang được tham chiếu.
- `CustomerCarts.CustomerId` vừa là khóa chính vừa là khóa ngoại. Mỗi tài khoản có tối đa một giỏ. Các món trong giỏ nằm trong `ItemsJson`.
- `MenuItems.CategoryId` và `OrderItems.ItemId` là mã tham chiếu nghiệp vụ. EF Core không khai báo khóa ngoại cho hai cột này. Chi tiết đơn giữ tên, kích cỡ và giá tại thời điểm mua.
- Mỗi cặp khách hàng và món chỉ có một đánh giá. Chỉ mục có điều kiện trên `SavedAddresses.CustomerId` giới hạn mỗi khách ở một địa chỉ mặc định.
- OrderEvents.OrderId và TransferReviews.OrderId dùng để đối chiếu nghiệp vụ. Hai migration tạo các bảng này không khai báo khóa ngoại cho các mã đơn.

## Sơ đồ chi tiết

PK là khóa chính, FK là khóa ngoại. Các cột cùng ghi PK tạo khóa ghép. Mỗi quan hệ khai báo một lần ở nhóm chứa bảng con. Dấu * trong bảng tra cứu bên dưới chỉ bảng tạo bằng SQL trực tiếp.

### Tài khoản và liên lạc

```mermaid
erDiagram
    CustomerAccounts ||..o{ ChatMessages : "CustomerAccountId"
    CustomerAccounts ||--o| CustomerCarts : "CustomerId"
    CustomerAccounts ||..o{ SavedAddresses : "CustomerId"
    AdminAccounts ||--o| AdminFactors : "AdminId"
    CustomerAccounts {
        uniqueidentifier Id PK
        nvarchar(16) ExternalProvider "NULL"
        nvarchar(255) ExternalSubject "NULL"
        bigint LoginVersion
        nvarchar(64) NormalizedUserName
        nvarchar(max) PasswordHash
        nvarchar(10) PhoneNumber "NULL"
        nvarchar(64) UserName
    }
    CustomerCarts {
        uniqueidentifier CustomerId PK, FK
        nvarchar(max) ItemsJson
        uniqueidentifier Revision
    }
    SavedAddresses {
        uniqueidentifier Id PK
        nvarchar(max) Address
        uniqueidentifier CustomerId FK
        nvarchar(max) DeliveryPin "NULL"
        bit IsDefault
    }
    ChatMessages {
        bigint Id PK
        uniqueidentifier CustomerAccountId FK
        bit FromAdmin
        datetimeoffset SentAt
        nvarchar(1000) Text
    }
    AdminAccounts {
        int Id PK
        bigint LoginVersion
        nvarchar(max) PasswordHash
        nvarchar(64) UserName
    }
    AdminFactors {
        int AdminId PK, FK
        nvarchar(2048) ProtectedSecret
        bigint LastStep
        varbinary(32) RecoveryHash "NULL"
    }
    SecurityEvents {
        bigint Id PK
        datetime2 OccurredUtc
        nvarchar(128) Actor
        nvarchar(128) Activity
        nvarchar(48) Outcome
    }
```

### Đơn hàng và hỗ trợ giao hàng

```mermaid
erDiagram
    Orders ||--o| DeliveryChanges : "OrderId"
    Orders ||--o| DeliveryClaims : "OrderId"
    Orders ||--o{ OrderItems : "OrderId"
    CustomerAccounts o|..o{ Orders : "AssistedCustomerId"
    CustomerAccounts o|..o{ Orders : "CustomerAccountId"
    Orders {
        nvarchar(32) Id PK
        uniqueidentifier AssistedCustomerId FK "NULL"
        nvarchar(max) BankTransferAccountNumber "NULL"
        nvarchar(20) BankTransferBankCode "NULL"
        bit BankTransferDemo
        nvarchar(max) BankTransferRecipient "NULL"
        bigint BankTransferTransactionId "NULL"
        datetime2 CancellationDeniedUtc "NULL"
        uniqueidentifier CancellationRequestId "NULL"
        datetime2 CancellationRequestedUtc "NULL"
        datetime2 CreatedAt
        datetime2 CreatedAtUtc "NULL"
        uniqueidentifier CustomerAccountId FK "NULL"
        nvarchar(64) CustomerKey
        nvarchar(max) CustomerName
        nvarchar(max) CustomerPhone
        datetime2 DeliveredAtUtc "NULL"
        nvarchar(max) DeliveryAddress
        int DeliveryFee
        nvarchar(max) DeliveryPin "NULL"
        int LoyaltyDiscountAmount
        int LoyaltyDiscountPercent
        bigint LoyaltyOrdersUsed
        bit ManualTransfer
        nvarchar(max) Note
        nvarchar(max) PaymentMethod
        int RouteMeters "NULL"
        int Status
        int TotalAmount
        datetime2 TransferConfirmedAtUtc "NULL"
        datetime2 TransferReportedAtUtc "NULL"
        datetime2 UpdatedAt
        nvarchar(max) Voucher "NULL"
        int VoucherDiscount
        nvarchar(max) Zone "NULL"
    }
    OrderItems {
        nvarchar(32) OrderId PK, FK
        int Id PK
        int Ice "NULL"
        nvarchar(max) ItemId
        nvarchar(max) Name
        nvarchar(max) Note
        int Price
        int Quantity
        nvarchar(max) Size "NULL"
        bit StockDeducted
        int Sugar "NULL"
        nvarchar(max) Topping "NULL"
    }
    DeliveryChanges {
        nvarchar(32) OrderId PK, FK
        datetime2 AcceptedUtc "NULL"
        nvarchar(400) Address
        int Fee
        uniqueidentifier Revision
        datetime2 ScheduledUtc
    }
    DeliveryClaims {
        nvarchar(32) OrderId PK, FK
        nvarchar(400) Description
        varbinary(max) Evidence
        datetime2 RepliedUtc "NULL"
        nvarchar(400) Reply "NULL"
        datetime2 SubmittedUtc
    }
    OrderEvents {
        bigint Id PK
        nvarchar(32) OrderId
        datetime2 OccurredUtc
        nvarchar(128) Actor
        nvarchar(512) Detail
        bit IsRefund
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
        nvarchar(max) CategoryId
        nvarchar(max) Description
        int DiscountPercent "NULL"
        nvarchar(max) ImageUrl
        bit IsHot
        bit IsPaused
        bit IsSoldOut
        nvarchar(max) Name
        int Price
        int StockQuantity "NULL"
    }
    MenuSizes {
        nvarchar(32) MenuItemId PK, FK
        int Id PK
        nvarchar(max) Label
        int Price
    }
    MenuPhotos {
        uniqueidentifier Id PK
        varbinary(max) Content
        nvarchar(20) ContentType
        nvarchar(32) MenuItemId FK
        int Position
        varbinary(max) Thumbnail "NULL"
    }
    MenuReviews {
        nvarchar(32) MenuItemId PK, FK
        uniqueidentifier CustomerAccountId PK, FK
        nvarchar(1000) Comment
        datetime2 CreatedAt
        int Rating
    }
```

### Thiết lập

```mermaid
erDiagram
    OnlineSettings {
        int Id PK
        time Closes
        nvarchar(4000) Coupons "NULL"
        float FreeKm
        float MaxKm
        time Opens
        bit Paused
        int PricePerKm
        uniqueidentifier Revision
        nvarchar(400) ShopAddress "NULL"
        nvarchar(48) ShopPin "NULL"
    }
    LoyaltySettings {
        int Id PK
        int DiscountPercent
        int RequiredOrders
    }
    PaymentSettings {
        int Id PK
        nvarchar(80) AccountName
        nvarchar(19) AccountNumber
        nvarchar(20) BankCode
        nvarchar(80) BankName
        varbinary(max) ReferenceImage "NULL"
    }
```

## Bảng tra cứu

| Bảng | Số cột | Khóa chính |
|---|---:|---|
| AdminAccounts | 4 | Id |
| Categories | 2 | Id |
| ChatMessages | 5 | Id |
| CustomerAccounts | 8 | Id |
| CustomerCarts | 3 | CustomerId |
| DeliveryChanges | 6 | OrderId |
| DeliveryClaims | 6 | OrderId |
| LoyaltySettings | 3 | Id |
| MenuItems | 11 | Id |
| MenuPhotos | 6 | Id |
| MenuReviews | 5 | MenuItemId, CustomerAccountId |
| MenuSizes | 4 | MenuItemId, Id |
| OnlineSettings | 11 | Id |
| OrderItems | 12 | OrderId, Id |
| Orders | 35 | Id |
| PaymentSettings | 6 | Id |
| SavedAddresses | 5 | Id |
| OrderEvents \* | 6 | Id |
| TransferReviews \* | 9 | TransactionId |
| AdminFactors \* | 4 | AdminId |
| SecurityEvents \* | 5 | Id |

Các cột ghi NULL trong sơ đồ cho phép giá trị trống. Kiểu SQL và giới hạn độ dài lấy từ mô hình thiết kế hoặc câu lệnh tạo bảng tương ứng.

## Trạng thái đơn hàng

Theo [OrderStatus](../Models/Orders/OrderStatus.cs), `Orders.Status` nhận các giá trị sau.

| 0 | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| Đã đặt | Đã hủy | Đã giao | Đang chuẩn bị | Đang giao |

Yêu cầu hủy cả đơn dùng ba cột trên `Orders` gồm `CancellationRequestId`, `CancellationRequestedUtc` và `CancellationDeniedUtc`. Xem [quy trình duyệt hủy](../../docs/ORDER-CANCELLATION.md).
