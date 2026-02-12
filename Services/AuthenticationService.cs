using System;
using System.IO;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepo;

        public AuthenticationService(IUserRepository userRepo)
        {
            _userRepo = userRepo ?? throw new ArgumentNullException(nameof(userRepo));
        }

        public User? Login(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login)) return null;
            var normalizedLogin = login.Trim();
            var user = _userRepo.GetByLogin(normalizedLogin);
            if (user == null)
            {
                LogAttempt(normalizedLogin, success: false, reason: "UserNotFound");
                return null;
            }

            var pass = (password ?? string.Empty).Trim();
            var ok = user.VerifyPassword(pass);
            if (!ok)
            {
                LogAttempt(normalizedLogin, success: false, reason: "BadPassword");
                return null;
            }

            LogAttempt(normalizedLogin, success: true, reason: "Success");
            return user;
        }

        public User? Register(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login)) return null;

            if (_userRepo.GetByLogin(login) != null)
                return null;

            try
            {
                var trimmedLogin = login.Trim();
                var pass = (password ?? string.Empty).Trim();

                var user = User.Create(trimmedLogin, pass, UserRole.Student);
                _userRepo.Add(user);
                return user;
            }
            catch
            {
                return null;
            }
        }

        public void Logout(Guid userId)
        {
            // no-op for in-memory
        }

        private static void LogAttempt(string login, bool success, string reason)
        {
            try
            {
                var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
                if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                var path = Path.Combine(dataDir, "auth.log");
                var line = $"[{DateTime.UtcNow:u}] Login attempt: {login} Success={success} Reason={reason}";
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch
            {
                // ignore logging errors
            }
        }
    }
}
