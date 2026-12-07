using HotelManagement.API.Models;

namespace HotelManagement.API.Common;

/// <summary>
/// Số điện thoại Việt Nam. Lưu một dạng duy nhất "0912345678" để đăng nhập bằng "0912 345 678", "+84912345678"...
/// đều khớp và một số không thuộc về hai tài khoản.
/// </summary>
public static class Phone
{
    /// <summary>"0912 345 678", "+84 912 345 678", "84912345678" → "0912345678". Null nếu không phải số điện thoại.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        if (input.Any(c => !char.IsDigit(c) && c is not (' ' or '+' or '.' or '-' or '(' or ')'))) return null;
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("84") && digits.Length >= 11) digits = "0" + digits[2..];
        else if (!digits.StartsWith('0')) digits = "0" + digits;
        return digits.Length is 10 or 11 ? digits : null;
    }

    /// <summary>Các dạng một số có thể đã được lưu (dữ liệu cũ lưu cả "+84...", "84...").</summary>
    public static List<string> Variants(string input)
    {
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.Length < 8) return new List<string>();
        var local = digits.StartsWith("84") && digits.Length >= 11 ? "0" + digits[2..] : digits;
        var national = local.StartsWith('0') ? local[1..] : local;
        return new List<string> { local, "+84" + national, "84" + national }.Distinct().ToList();
    }

    /// <summary>
    /// Người dùng có số này (so cả số lưu kèm dấu cách, chấm, gạch ngang của dữ liệu cũ).
    /// </summary>
    public static IQueryable<User> WithPhone(this IQueryable<User> users, string input)
    {
        var variants = Variants(input);
        return users.Where(u => u.Phone != null &&
            variants.Contains(u.Phone.Replace(" ", "").Replace(".", "").Replace("-", "")));
    }

    public const string InvalidMessage = "Số điện thoại không hợp lệ (ví dụ 0912 345 678)";
    public const string TakenMessage = "Số điện thoại đã được sử dụng bởi một tài khoản khác.";
}
