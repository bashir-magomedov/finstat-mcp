using System.Security.Cryptography;
using System.Text;

namespace FinStat.Mcp.Auth;

public static class ApiKeyValidator
{
    public static bool Matches(string expected, string? provided)
    {
        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided));
    }
}
