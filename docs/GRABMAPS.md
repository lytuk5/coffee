# GrabMaps cho Dưa Hấu Coffee

Mặc định vẫn là Geoapify. Khi bật GrabMaps, tra cứu sổ địa chỉ và báo giá giao hàng dùng Amazon Location Service tại Singapore. Vị trí quán vẫn lấy từ ShopPin đã lưu. Không thay lớp bản đồ hiển thị hay chính sách phí.

## Chuẩn bị trước khi bật

1. Xác nhận chi phí, quyền lưu tọa độ cho sổ địa chỉ và đơn hàng, yêu cầu ghi nguồn và thông báo cho khách về xử lý địa chỉ tại Singapore. Đặt ngân sách và cảnh báo sử dụng AWS. Mỗi lần tính lại có thể phát sinh lượt gọi.
2. Tạo Place Index và Route Calculator ở ap-southeast-1, cả hai dùng Grab. Dùng API v1 theo hướng dẫn của AWS dành cho Grab. Chỉ cấp khóa quyền geo:SearchPlaceIndexForText và geo:CalculateRoute cho hai tài nguyên này. Không dùng khóa truy cập IAM làm API key.
3. Cấu hình phía máy chủ qua biến môi trường hoặc kho bí mật. Không đưa khóa vào Git, JavaScript, ảnh chụp hay tin nhắn. Không ghi query string của yêu cầu AWS vào nhật ký proxy hoặc APM.

| Biến môi trường | Giá trị |
| --- | --- |
| GrabMaps__PlaceIndex | Tên Place Index |
| GrabMaps__RouteCalculator | Tên Route Calculator |
| GrabMaps__ApiKey | Khóa Amazon Location |
| Delivery__Provider | GrabMaps |

Khởi động lại ứng dụng. Kiểm tra địa chỉ công cộng đã biết, hẻm, trùng tên, điểm ngoài phạm vi, lỗi quyền và mất mạng trên môi trường thử trước khi nhận đơn thật. Đối chiếu nhãn, số nhà, tọa độ, quãng đường và phí. Chế độ Car giữ cách tính theo đường ô tô trước đây. Nếu cần đổi sang Motorcycle, kiểm chứng lại quãng đường và báo giá.

Khi kết quả thiếu trường, không khớp hoặc có nhiều điểm phù hợp, hệ thống yêu cầu làm rõ. Nhãn AWS có thể khác cách viết của khách. Cần kiểm tra dữ liệu thực tế trước khi nới điều kiện. Không tự chuyển sang Geoapify khi AWS lỗi.

Để quay lại, đặt Delivery__Provider thành Geoapify và kiểm tra khóa Geoapify rồi khởi động lại ứng dụng. Báo giá cũ phải tính lại sau khi đổi nhà cung cấp.

## Kiểm thử ngoại tuyến

Chạy từ thư mục gốc trên .NET 10.

```powershell
dotnet run --project tests/GrabMapsTests -c Release
```

Bộ thử dùng HttpMessageHandler giả lập, không gửi dữ liệu ra AWS. Bộ tests/run-isolated.ps1 -Browser dùng Geoapify giả lập khi chạy với cấu hình mặc định, cần LocalDB, Chrome và playwright-core. Không đặt biến môi trường GrabMaps thật khi chạy bộ hồi quy này.

- [GrabMaps và khu vực hỗ trợ](https://docs.aws.amazon.com/location/previous/developerguide/grab.html)
- [SearchPlaceIndexForText](https://docs.aws.amazon.com/location/previous/APIReference/API_SearchPlaceIndexForText.html)
- [CalculateRoute](https://docs.aws.amazon.com/location/previous/APIReference/API_CalculateRoute.html)
