# Nhật ký kiểm thử website ngày 21/12/2026

Trích 47 kết quả đạt của 9 nhóm thử trong tests/live. Mã gốc của từng kịch bản đi kèm trong kho. Đây là các phép thử có thể kiểm tra nhiều tiêu chí cùng lúc. Xem [bảng 63 ca](TEST-RESULTS.md) để biết giới hạn của từng kết quả. Không lưu cookie, khóa, tệp cơ sở dữ liệu hoặc thông tin đăng nhập vào kho.

Bản sao thử trên máy nằm tại D:/coffee-qa/live/suite-66827c66877c474981be0e76c2ac7d78. Nhóm cart3 ghi cảnh báo antiforgery khi khởi động lại bằng khóa tạm mới. Phiên đăng nhập mới gửi lại mã đơn thành công, không trừ kho thêm. Các nhóm khác trong lượt này có nhật ký lỗi máy chủ trống.

## cart3 (7)

- PASS 08 simultaneous first cart
- PASS 09 stale absolute quantity conflict
- PASS extra simultaneous increment
- PASS 07 stale checkout
- PASS 59 restart after commit before client follows redirect
- PASS 60 back and replay same checkout
- PASS 10 old tab after logout and different login

## roles (8)

- PASS 14 invalid points account
- PASS 63 F5 assisted account, preview and server price
- PASS 22 coupon changed after preview
- PASS 13 17 assisted ownership and full delivery address
- PASS 21 free checkout
- PASS 51 delivered count and zero receipt
- PASS 57 delayed review repeat
- PASS 23 two sessions use same loyalty offer

## cancel4 (5)

- PASS 38 two separate admin sessions
- PASS 42 contact from refreshed card
- PASS 32 drop acknowledgement after bank report POST
- PASS 31 report without cancellation updates second tab
- PASS 39 rejection after expiry

## delivery (7)

- PASS 43 failed contact timestamp
- PASS 44 consent, stale and repeated approval
- PASS 47 report one missing of five
- PASS 48 private photo, reject invalid content, reply
- PASS 40 partial restoration
- PASS 45 COD refusal with waste and no delivered revenue
- PASS 46 paid delivery failure separates retry from refund

## native (1)

- PASS 11 restore previous Chrome tabs natively

## payments (6)

- PASS 34 two installments retained, no automatic settlement
- PASS extra duplicate callback
- PASS 35 ambiguous allocation
- PASS 36 stored recipient account and wrong account review
- PASS 52 paid cancellation pending refund
- PASS 53 duplicate refund

## resilience (3)

- PASS 59 cut response after commit, restart, retry
- PASS 57 slow acknowledgement and another tab sending same review
- PASS 58 reconnect and check each id after reload

## ux3 (6)

- PASS 12 storage blocked
- PASS 04 size cap
- PASS 15 guest lookup hint
- PASS 56 keyboard checkout
- PASS 55 reduced viewport 360x350
- PASS 05 discontinued size on reorder

## extra (4)

- PASS X01 two guest sessions compete for the last item
- PASS X02 unconfigured admin record cannot break primary login or notifications
- PASS X03 unrelated guest cannot cancel or view private support
- PASS X04 touch checkout while visual viewport shrinks
