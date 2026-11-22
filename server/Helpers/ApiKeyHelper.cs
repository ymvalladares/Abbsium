using System.Security.Cryptography;
using System.Text;

namespace Server.Helpers
{
    public static class ApiKeyHelper
    {
        public static string HashApiKey(string apiKey)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(apiKey);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public static bool VerifyApiKey(string apiKey, string storedHash)
        {
            if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(storedHash))
                return false;

            var hash = HashApiKey(apiKey);
            return hash == storedHash;
        }
    }
}
