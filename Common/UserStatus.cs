namespace HotelManagement.API.Common;

public static class UserStatus
{
    /// <summary>Khoá bộ nhớ đệm trạng thái khoá tài khoản (Program.cs kiểm tra mỗi request, nhớ 30 giây).</summary>
    public static string LockCacheKey(int userId) => $"user-locked:{userId}";

    public const string Active = "active";
    /// <summary>Admin khoá tài khoản: không đăng nhập được, token cũ bị từ chối</summary>
    public const string Locked = "locked";

    public static bool IsLocked(string? status) => string.Equals(status, Locked, StringComparison.OrdinalIgnoreCase);
}
