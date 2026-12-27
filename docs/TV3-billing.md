# Module Điện nước (TV3)

## API

| Method | Đường dẫn | Vai trò |
|---|---|---|
| POST | /api/v1/utility-readings | Admin, Manager |
| POST | /api/v1/utility-bills/generate | Admin, Manager |
| GET | /api/v1/utility-bills/{id} | Admin, Manager, Student (của mình) |
| POST | /api/v1/utility-bills/{id}/payments | Admin, Manager |
| GET | /api/v1/utility-bills/{id}/receipt-pdf | Admin, Manager, Student (của mình) |
| GET | /api/v1/tariff-rates | Admin, Manager |
| POST | /api/v1/tariff-rates | Admin |

## Cách tính

- Điện: 0-100 kWh 2.000 đ, 100-200 là 2.500 đ, trên 200 là 3.000 đ. Ví dụ 250 kWh = 600.000 đ.
- Nước: 0-10 m3 7.000 đ, 10-20 là 9.000 đ, trên 20 là 12.000 đ.
- Chia theo số ngày ở: 545.000 đ cho 28, 19, 5 ngày là 293.461, 199.135, 52.404 đ.
- Phạt trễ hạn: 2% mỗi tháng trên phần gốc chưa trả. Hạn là ngày 10 tháng sau.

## Trạng thái

- Domain và Application: xong, có unit test.
- Infrastructure, API: đã build được, mới chạy thử đăng nhập và xem biểu giá. Test tích hợp chưa chạy.
