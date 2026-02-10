using System;
using System.Security.Cryptography;
using System.Text;

namespace MiniSocialApp.Helpers
{
    public static class AuthHelper
    {
        /// <summary>
        /// Hashes a password using SHA256
        /// </summary>
        public static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }

        /// <summary>
        /// Verifies if a password matches its hash
        /// </summary>
        public static bool VerifyPassword(string password, string passwordHash)
        {
            string hashedInput = HashPassword(password);
            return string.Equals(hashedInput, passwordHash, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Generates a random salt for additional security (optional enhancement)
        /// </summary>
        public static string GenerateSalt()
        {
            byte[] saltBytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }
    }
}