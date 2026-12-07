using System.Globalization;

namespace HotelManagement.API.Common;

/// <summary>Số tiền viết kiểu Việt Nam cho tin nhắn gửi người dùng: 1.265.000 đ</summary>
public static class Money
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string Vnd(decimal value) => value.ToString("#,##0", Vi) + " đ";
}
