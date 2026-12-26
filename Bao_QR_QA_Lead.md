Phần của Bảo (QR, Dashboard, test). Chưa build cùng code chung. Cần ghép:
1. Thêm DbSet GatePassQrs, GateAccessLogs và 2 cấu hình trong GatePassConfigurations.cs vào DbContext, tạo Migration.
2. Program.cs: đăng ký TimeProvider.System, IQrTokenGenerator (HmacQrTokenGenerator, khóa Qr:HmacSecret >= 32 byte), IQrImageRenderer, IGateRepository, IDashboardReader, QrIssuer; bật JsonStringEnumConverter.
3. Sửa tên thuộc tính entity trong GateRepository.cs cho khớp; gộp DomainException nếu trùng, trả đúng 403/404/429 và errorCode.
4. Hợp đồng cần Publish các event trong ContractEvents.cs.
5. Frontend: dùng axiosClient, useAuthStore chung; thêm 3 route, import gate.css; cài rsuite 5, zustand 5, zod 3, axios.
6. NuGet: MediatR 12.5.0, FluentValidation 11.11.0, QRCoder 1.6.0, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.0.
7. Thêm 3 project test; ApiIntegrationTests cần sửa theo đăng nhập thật.