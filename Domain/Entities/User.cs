using System;
using System.Security.Cryptography;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class User
    {
        // ====== Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public string Login { get; private set; } = string.Empty;

        public string PasswordHash { get; private set; } = string.Empty;
        public string Salt { get; private set; } = string.Empty;

        public int PasswordIterations { get; private set; }

        public UserRole Role { get; private set; } = UserRole.Student;
        public DateTime RegisteredAt { get; private set; }

        // ====== Constructors ======
        // Приватний конструктор, щоб змусити створювати User через Create(...)
        private User() { }

        // New: restore from persisted state
        public static User Restore(Guid id, string login, string passwordHash, string salt, int iterations, UserRole role, DateTime registeredAt)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            if (string.IsNullOrWhiteSpace(login)) throw new ArgumentException("Login cannot be empty.", nameof(login));
            if (string.IsNullOrEmpty(passwordHash)) throw new ArgumentException("PasswordHash cannot be empty.", nameof(passwordHash));
            if (string.IsNullOrEmpty(salt)) throw new ArgumentException("Salt cannot be empty.", nameof(salt));
            if (iterations <= 0) throw new ArgumentException("Iterations must be positive.", nameof(iterations));

            var u = new User
            {
                Id = id,
                Login = login,
                PasswordHash = passwordHash,
                Salt = salt,
                PasswordIterations = iterations,
                Role = role,
                RegisteredAt = registeredAt
            };

            return u;
        }

        // ====== Factory method ======
        public static User Create(string login, string password, UserRole role = UserRole.Student)
        {
            login = NormalizeLogin(login);

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be empty.", nameof(password));

            var user = new User
            {
                Id = Guid.NewGuid(),
                Login = login,
                Role = role,
                RegisteredAt = DateTime.UtcNow
            };

            user.SetPasswordInternal(password);

            return user;
        }

        // ====== Public domain methods ======
        public bool VerifyPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password)) return false;
            if (string.IsNullOrEmpty(PasswordHash) || string.IsNullOrEmpty(Salt)) return false;
            if (PasswordIterations <= 0) return false;

            try
            {
                var hashToCheck = HashPassword(password, Salt, PasswordIterations);
                return SecureEqualsBase64(PasswordHash, hashToCheck);
            }
            catch
            {
                // якщо Salt/Hash зіпсовані (не base64), або щось пішло не так — просто false
                return false;
            }
        }

        public void ChangePassword(string oldPassword, string newPassword)
        {
            if (!VerifyPassword(oldPassword))
                throw new InvalidOperationException("Old password is incorrect.");

            if (string.IsNullOrWhiteSpace(newPassword))
                throw new ArgumentException("New password cannot be empty.", nameof(newPassword));

            SetPasswordInternal(newPassword);
        }

        public void ChangeLogin(string newLogin)
        {
            Login = NormalizeLogin(newLogin);
        }

        public void SetRole(UserRole role)
        {
            Role = role;
        }

        // Allow admin to set new password without old password (for admin operations)
        public void SetPasswordDirect(string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword))
                throw new ArgumentException("New password cannot be empty.", nameof(newPassword));

            SetPasswordInternal(newPassword);
        }

        // ====== Private helpers ======
        private void SetPasswordInternal(string password)
        {
            // Можеш підняти пізніше (і це не зламає старих, бо ми зберігаємо PasswordIterations)
            const int iterations = 100_000;
            const int saltSizeBytes = 32;

            var saltBytes = RandomNumberGenerator.GetBytes(saltSizeBytes);
            Salt = Convert.ToBase64String(saltBytes);

            PasswordIterations = iterations;
            PasswordHash = HashPassword(password, Salt, PasswordIterations);
        }

        private static string HashPassword(string password, string saltBase64, int iterations)
        {
            const int hashBytes = 32; // 256-bit

            var salt = Convert.FromBase64String(saltBase64);

            var hash = Rfc2898DeriveBytes.Pbkdf2(
                password: password,
                salt: salt,
                iterations: iterations,
                hashAlgorithm: HashAlgorithmName.SHA256,
                outputLength: hashBytes);

            return Convert.ToBase64String(hash);
        }

        private static bool SecureEqualsBase64(string aBase64, string bBase64)
        {
            var a = Convert.FromBase64String(aBase64);
            var b = Convert.FromBase64String(bBase64);

            // FixedTimeEquals працює коректно тільки при однаковій довжині
            if (a.Length != b.Length) return false;

            return CryptographicOperations.FixedTimeEquals(a, b);
        }

        private static string NormalizeLogin(string login)
        {
            if (login is null)
                throw new ArgumentNullException(nameof(login));

            login = login.Trim();

            if (login.Length < 3)
                throw new ArgumentException("Login must be at least 3 characters long.", nameof(login));

            // за бажанням: заборонити пробіли всередині
            if (login.Contains(' '))
                throw new ArgumentException("Login cannot contain spaces.", nameof(login));

            return login;
        }
    }
}
