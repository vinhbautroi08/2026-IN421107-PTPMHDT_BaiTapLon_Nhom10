using DormHub.Application.Common;
using QRCoder;

namespace DormHub.Infrastructure.Security;

public class QrCoderImageRenderer : IQrImageRenderer
{
    public string RenderPngBase64(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        // PngByteQRCode không phụ thuộc System.Drawing nên chạy được trên Linux/Docker
        return Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(8));
    }
}
