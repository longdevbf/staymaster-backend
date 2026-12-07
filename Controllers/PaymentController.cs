using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HotelManagement.API.Common;
using HotelManagement.API.DTOs.Payment;
using HotelManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private static readonly Regex BookingIdRegex = new(@"BK(\d+)", RegexOptions.IgnoreCase);

    private readonly IBookingService _bookingService;
    private readonly IConfiguration _config;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        IBookingService bookingService,
        IConfiguration config,
        ILogger<PaymentController> logger)
    {
        _bookingService = bookingService;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Tài khoản nhận tiền để frontend tạo mã VietQR. Lấy từ cấu hình SePay để luôn khớp với tài khoản
    /// mà webhook SePay theo dõi (trước đây frontend viết cứng một tài khoản khác).
    /// </summary>
    [HttpGet("bank-info")]
    public IActionResult BankInfo()
    {
        var bankId = _config["SePay:BankId"];
        var accountNumber = _config["SePay:AccountNumber"];
        if (string.IsNullOrWhiteSpace(bankId) || string.IsNullOrWhiteSpace(accountNumber))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Chưa cấu hình tài khoản nhận tiền" });

        return Ok(new { bankId, accountNumber, accountName = _config["SePay:AccountName"] ?? "" });
    }

    /// <summary>SePay gọi vào đây khi tài khoản nhận được chuyển khoản.</summary>
    [HttpPost("sepay-webhook")]
    public async Task<IActionResult> SePayWebhook([FromBody] SePayWebhookRequest request)
    {
        // 1. Xác thực: SePay gửi header "Authorization: Apikey <KEY>" (hoặc "Bearer <KEY>")
        var apiKey = _config["SePay:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogError("SePay webhook rejected: SePay:ApiKey is not configured");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Webhook is not configured" });
        }

        var authHeader = Request.Headers.Authorization.ToString();
        var presentedKey = authHeader.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
        if (!FixedTimeEquals(presentedKey, apiKey))
        {
            _logger.LogWarning("Unauthorized SePay webhook attempt from {Ip}", HttpContext.Connection.RemoteIpAddress);
            return Unauthorized(new { message = "Invalid API Key" });
        }

        _logger.LogInformation("SePay webhook: content {Content}, amount {Amount}", request.BookingContent, request.AmountIn);

        if (!string.Equals(request.transferType, "in", StringComparison.OrdinalIgnoreCase) && request.transferType is not null)
            return Ok(new { message = "Ignored outgoing transfer" });

        // Chỉ tính tiền vào đúng tài khoản nhận của StayMaster (cùng tài khoản SePay có thể gắn tài khoản khác)
        var account = _config["SePay:AccountNumber"]?.Trim();
        if (!string.IsNullOrEmpty(account) && request.accountNumber?.Trim() != account)
        {
            _logger.LogWarning("SePay webhook for another account ignored: {Account}", request.accountNumber);
            return Ok(new { message = "Ignored transfer to another account" });
        }

        // 2. Lấy mã đơn từ nội dung chuyển khoản (BK123)
        var match = BookingIdRegex.Match(request.BookingContent);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out var bookingId))
        {
            _logger.LogWarning("SePay webhook content contains no booking id: {Content}", request.BookingContent);
            return Ok(new { message = "No booking ID found in content" });
        }

        // 3. Đối chiếu với đơn
        var info = await _bookingService.GetAccessInfoAsync(bookingId);
        if (info is null)
        {
            _logger.LogWarning("SePay webhook: booking {BookingId} not found", bookingId);
            return Ok(new { message = "Booking not found" });
        }

        var reference = request.Reference ?? request.id?.ToString();
        if (await _bookingService.IsPaymentProcessedAsync(bookingId, request.AmountIn, reference))
            return Ok(new { message = "Payment already processed" });

        if (BookingStatus.Is(info.Status, BookingStatus.Pending) && request.AmountIn >= info.AmountDue)
        {
            var result = await _bookingService.ConfirmPaidBookingAsync(bookingId, request.AmountIn, "sepay-webhook", reference);
            if (result is not null)
            {
                _logger.LogInformation("Booking {BookingId} confirmed via SePay webhook", bookingId);
                return Ok(new { success = true, bookingId });
            }
            // Cùng lúc trang thanh toán vừa xác nhận đơn bằng chính khoản này
            if (await _bookingService.IsPaymentProcessedAsync(bookingId, request.AmountIn, reference))
                return Ok(new { message = "Payment already processed" });
        }

        // 4. Tiền về nhưng không xác nhận đơn được (trễ hạn, thiếu, trả lần hai): khôi phục đơn hoặc báo admin hoàn tiền
        var outcome = await _bookingService.HandleUnsettledPaymentAsync(bookingId, request.AmountIn, reference);
        _logger.LogWarning("SePay webhook: booking {BookingId}, {Amount}: {Outcome}", bookingId, request.AmountIn, outcome);
        return Ok(new { message = outcome });
    }

    private static bool FixedTimeEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
