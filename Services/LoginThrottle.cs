using Microsoft.Extensions.Caching.Memory;

namespace HotelManagement.API.Services;

/// <summary>
/// Chặn đoán mật khẩu: một tài khoản (email/số điện thoại) nhập sai <see cref="MaxFailures"/> lần trong
/// <see cref="Window"/> từ cùng một IP thì tạm khoá đăng nhập cho cặp đó tới khi hết cửa sổ thời gian.
/// Tính theo cặp tài khoản + IP để người khác không khoá được tài khoản của bạn từ máy của họ; thêm giới hạn
/// theo IP để chặn một máy thử lần lượt nhiều tài khoản. Lưu trong bộ nhớ (khởi động lại API thì đếm lại).
/// </summary>
public class LoginThrottle
{
    public const int MaxFailures = 5;
    public const int MaxFailuresPerIp = 50;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;
    private readonly object _gate = new();

    public LoginThrottle(IMemoryCache cache) => _cache = cache;

    private static string AccountKey(string identifier, string? ip) =>
        $"login-fail:{identifier.Trim().ToLowerInvariant()}|{ip}";
    private static string IpKey(string? ip) => $"login-fail-ip:{ip}";

    /// <summary>
    /// Còn bị chặn thì trả thời gian phải chờ (và chặn vì cả máy này sai quá nhiều lần hay vì riêng tài khoản này),
    /// không thì null.
    /// </summary>
    public (TimeSpan Wait, bool ByIp)? BlockedFor(string identifier, string? ip)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            var account = Recent(AccountKey(identifier, ip), now);
            if (account.Count >= MaxFailures) return (account[account.Count - MaxFailures] + Window - now, false);
            var byIp = Recent(IpKey(ip), now);
            if (byIp.Count >= MaxFailuresPerIp) return (byIp[byIp.Count - MaxFailuresPerIp] + Window - now, true);
            return null;
        }
    }

    /// <summary>Ghi một lần sai; trả số lần còn được thử với tài khoản này trước khi bị chặn.</summary>
    public int RecordFailure(string identifier, string? ip)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            var account = Recent(AccountKey(identifier, ip), now);
            account.Add(now);
            _cache.Set(AccountKey(identifier, ip), account, Window);
            var byIp = Recent(IpKey(ip), now);
            byIp.Add(now);
            _cache.Set(IpKey(ip), byIp, Window);
            return Math.Max(0, MaxFailures - account.Count);
        }
    }

    /// <summary>Đăng nhập đúng: xoá số lần sai của tài khoản này (giới hạn theo IP vẫn giữ).</summary>
    public void Reset(string identifier, string? ip)
    {
        lock (_gate) _cache.Remove(AccountKey(identifier, ip));
    }

    private List<DateTime> Recent(string key, DateTime now) =>
        (_cache.TryGetValue(key, out List<DateTime>? list) && list is not null ? list : new List<DateTime>())
            .Where(t => now - t < Window).OrderBy(t => t).ToList();
}
