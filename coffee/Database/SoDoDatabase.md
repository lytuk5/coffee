# Dưa Hấu Coffee · Sơ đồ cơ sở dữ liệu

Mô hình SQL Server gồm **15 bảng, 120 cột và 10 khóa ngoại** theo [EF Core](../Migrations/CafeDbContextModelSnapshot.cs) đến migration `20261220132809_OrderCancellationApproval`. [Tệp SQL khởi tạo](CafeDuaHau.sql) chỉ phản ánh một phiên bản cũ hơn.

![Sơ đồ quan hệ Dưa Hấu Coffee](SoDoDatabase.svg)

[Mở sơ đồ toàn trang](SoDoDatabase.svg) · [Cấu hình quan hệ](../Data/CafeDbContext.cs)

## Khóa ngoại

Mỗi dòng nối cột `Id` ở bảng cha với cột ở bảng con. Hai khóa ngoại từ `Orders` đều cho phép NULL. Các khóa ngoại còn lại bắt buộc có giá trị.

| Bảng cha | Bảng con và khóa ngoại | Ý nghĩa | Số bản ghi con trên một bản ghi cha |
|---|---|---|---|
| CustomerAccounts | `CustomerCarts.CustomerId` | Giỏ thành viên | 0 hoặc 1 |
| CustomerAccounts | `SavedAddresses.CustomerId` | Địa chỉ đã lưu | 0 đến nhiều |
| CustomerAccounts | `ChatMessages.CustomerAccountId` | Tin nhắn | 0 đến nhiều |
| CustomerAccounts | `Orders.CustomerAccountId` | Chủ đơn | 0 đến nhiều |
| CustomerAccounts | `Orders.AssistedCustomerId` | Tích điểm khi đặt hộ | 0 đến nhiều |
| Orders | `OrderItems.OrderId` | Chi tiết đơn | 0 đến nhiều |
| CustomerAccounts | `MenuReviews.CustomerAccountId` | Người đánh giá | 0 đến nhiều |
| MenuItems | `MenuReviews.MenuItemId` | Món được đánh giá | 0 đến nhiều |
| MenuItems | `MenuSizes.MenuItemId` | Kích cỡ | 0 đến nhiều |
| MenuItems | `MenuPhotos.MenuItemId` | Ảnh món | 0 đến nhiều |

- Đơn khách vãng lai có thể không có tài khoản. `CustomerAccountId` xác định chủ đơn. `AssistedCustomerId` dùng để tích điểm khi nhân viên đặt hộ và không cấp quyền xem đơn. Cả hai quan hệ đều chặn xóa tài khoản đang được tham chiếu.
- `CustomerCarts.CustomerId` vừa là khóa chính vừa là khóa ngoại. Mỗi tài khoản có tối đa một giỏ. Các món trong giỏ nằm trong `ItemsJson`.
- `MenuItems.CategoryId` và `OrderItems.ItemId` là mã tham chiếu nghiệp vụ. EF Core không khai báo khóa ngoại cho hai cột này. Chi tiết đơn giữ tên, kích cỡ và giá tại thời điểm mua.
- Mỗi cặp khách hàng và món chỉ có một đánh giá. Chỉ mục có điều kiện trên `SavedAddresses.CustomerId` giới hạn mỗi khách ở một địa chỉ mặc định.

## Sơ đồ chi tiết

PK là khóa chính, FK là khóa ngoại. Nhiều cột PK trong một bảng tạo thành khóa chính ghép. Nét liền biểu thị khóa ngoại thuộc khóa chính của bảng con. Nét đứt biểu thị các khóa ngoại còn lại.

### Tài khoản, giỏ hàng và liên lạc

```mermaid
erDiagram
    CustomerAccounts ||--o| CustomerCarts : "CustomerId"
    CustomerAccounts ||..o{ SavedAddresses : "CustomerId"
    CustomerAccounts ||..o{ ChatMessages : "CustomerAccountId"
    CustomerAccounts {
        uniqueidentifier Id PK
        nvarchar(16) ExternalProvider
        nvarchar(255) ExternalSubject
        bigint LoginVersion
        nvarchar(64) NormalizedUserName
        nvarchar(max) PasswordHash
        nvarchar(10) PhoneNumber
        nvarchar(64) UserName
    }
    CustomerCarts {
        uniqueidentifier CustomerId PK, FK
        nvarchar(max) ItemsJson
        uniqueidentifier Revision
    }
    SavedAddresses {
        uniqueidentifier Id PK
        uniqueidentifier CustomerId FK
        nvarchar(max) Address
        nvarchar(max) DeliveryPin
        bit IsDefault
    }
    ChatMessages {
        bigint Id PK
        uniqueidentifier CustomerAccountId FK
        bit FromAdmin
        datetimeoffset SentAt
        nvarchar(1000) Text
    }
```

### Đơn hàng và thanh toán

```mermaid
erDiagram
    CustomerAccounts o|..o{ Orders : "CustomerAccountId"
    CustomerAccounts o|..o{ Orders : "AssistedCustomerId"
    Orders ||--o{ OrderItems : "OrderId"
    CustomerAccounts {
        uniqueidentifier Id PK
        nvarchar(16) ExternalProvider
        nvarchar(255) ExternalSubject
        bigint LoginVersion
        nvarchar(64) NormalizedUserName
        nvarchar(max) PasswordHash
        nvarchar(10) PhoneNumber
        nvarchar(64) UserName
    }
    Orders {
        nvarchar(32) Id PK
        uniqueidentifier CustomerAccountId FK
        uniqueidentifier AssistedCustomerId FK
        nvarchar(max) BankTransferAccountNumber
        nvarchar(20) BankTransferBankCode
        bit BankTransferDemo
        nvarchar(max) BankTransferRecipient
        bigint BankTransferTransactionId
        datetime2 CancellationDeniedUtc
        uniqueidentifier CancellationRequestId
        datetime2 CancellationRequestedUtc
        datetime2 CreatedAt
        datetime2 CreatedAtUtc
        nvarchar(64) CustomerKey
        nvarchar(max) CustomerName
        nvarchar(max) CustomerPhone
        datetime2 DeliveredAtUtc
        nvarchar(max) DeliveryAddress
        int DeliveryFee
        nvarchar(max) DeliveryPin
        int LoyaltyDiscountAmount
        int LoyaltyDiscountPercent
        bigint LoyaltyOrdersUsed
        bit ManualTransfer
        nvarchar(max) Note
        nvarchar(max) PaymentMethod
        int RouteMeters
        int Status
        int TotalAmount
        datetime2 TransferConfirmedAtUtc
        datetime2 TransferReportedAtUtc
        datetime2 UpdatedAt
        nvarchar(max) Voucher
        int VoucherDiscount
        nvarchar(max) Zone
    }
    OrderItems {
        nvarchar(32) OrderId PK, FK
        int Id PK
        int Ice
        nvarchar(max) ItemId
        nvarchar(max) Name
        nvarchar(max) Note
        int Price
        int Quantity
        nvarchar(max) Size
        bit StockDeducted
        int Sugar
        nvarchar(max) Topping
    }
```

### Thực đơn và đánh giá

```mermaid
erDiagram
    CustomerAccounts ||--o{ MenuReviews : "CustomerAccountId"
    MenuItems ||--o{ MenuReviews : "MenuItemId"
    MenuItems ||--o{ MenuSizes : "MenuItemId"
    MenuItems ||..o{ MenuPhotos : "MenuItemId"
    CustomerAccounts {
        uniqueidentifier Id PK
        nvarchar(16) ExternalProvider
        nvarchar(255) ExternalSubject
        bigint LoginVersion
        nvarchar(64) NormalizedUserName
        nvarchar(max) PasswordHash
        nvarchar(10) PhoneNumber
        nvarchar(64) UserName
    }
    MenuReviews {
        nvarchar(32) MenuItemId PK, FK
        uniqueidentifier CustomerAccountId PK, FK
        nvarchar(1000) Comment
        datetime2 CreatedAt
        int Rating
    }
    MenuItems {
        nvarchar(32) Id PK
        nvarchar(max) CategoryId
        nvarchar(max) Description
        int DiscountPercent
        nvarchar(max) ImageUrl
        bit IsHot
        bit IsPaused
        bit IsSoldOut
        nvarchar(max) Name
        int Price
        int StockQuantity
    }
    MenuSizes {
        nvarchar(32) MenuItemId PK, FK
        int Id PK
        nvarchar(max) Label
        int Price
    }
    MenuPhotos {
        uniqueidentifier Id PK
        nvarchar(32) MenuItemId FK
        varbinary(max) Content
        nvarchar(20) ContentType
        int Position
        varbinary(max) Thumbnail
    }
```

### Quản trị, danh mục và cấu hình

```mermaid
erDiagram
    AdminAccounts {
        int Id PK
        bigint LoginVersion
        nvarchar(max) PasswordHash
        nvarchar(64) UserName
    }
    Categories {
        nvarchar(32) Id PK
        nvarchar(80) Name
    }
    LoyaltySettings {
        int Id PK
        int DiscountPercent
        int RequiredOrders
    }
    OnlineSettings {
        int Id PK
        time Closes
        nvarchar(4000) Coupons
        float FreeKm
        float MaxKm
        time Opens
        bit Paused
        int PricePerKm
        uniqueidentifier Revision
        nvarchar(400) ShopAddress
        nvarchar(48) ShopPin
    }
    PaymentSettings {
        int Id PK
        nvarchar(80) AccountName
        nvarchar(19) AccountNumber
        nvarchar(20) BankCode
        nvarchar(80) BankName
        varbinary(max) ReferenceImage
    }
```

## Trạng thái đơn hàng

Theo [OrderStatus](../Models/Orders/OrderStatus.cs), `Orders.Status` nhận các giá trị sau.

| 0 | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| Đã đặt | Đã hủy | Đã giao | Đang chuẩn bị | Đang giao |

Yêu cầu hủy cả đơn dùng ba cột trên `Orders` gồm `CancellationRequestId`, `CancellationRequestedUtc` và `CancellationDeniedUtc`. Xem [quy trình duyệt hủy](../../docs/ORDER-CANCELLATION.md).