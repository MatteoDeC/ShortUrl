namespace ShortUrl.Core.Features.GetQrCode;

public sealed record GetQrCodeQuery(string ShortCode, int Size = 300) : IRequest<Result<QrCodeResponse>>;
