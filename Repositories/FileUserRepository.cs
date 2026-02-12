using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.FileRepo
{
    public class FileUserRepository : IUserRepository
    {
        private readonly List<User> _users = new();
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public FileUserRepository(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "data", "users.json");

            // Ensure directory exists for target
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            // If a legacy users.json exists in app base dir (before switching to data\users.json), migrate
            try
            {
                var legacy = Path.Combine(AppContext.BaseDirectory, "users.json");
                if (!string.Equals(Path.GetFullPath(legacy), Path.GetFullPath(_filePath), StringComparison.OrdinalIgnoreCase)
                    && File.Exists(legacy) && !File.Exists(_filePath))
                {
                    // Copy legacy to new location (simple migration)
                    File.Copy(legacy, _filePath);
                }
            }
            catch
            {
                // ignore migration errors
            }

            Load();
        }

        private record UserDto(Guid Id, string Login, string PasswordHash, string Salt, int PasswordIterations, Domain.Entities.UserRole Role, DateTime RegisteredAt);

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return;
                var json = File.ReadAllText(_filePath);
                var list = JsonSerializer.Deserialize<List<UserDto>>(json);
                if (list == null) return;
                _users.Clear();
                foreach (var d in list)
                {
                    try
                    {
                        var u = User.Restore(d.Id, d.Login, d.PasswordHash, d.Salt, d.PasswordIterations, d.Role, d.RegisteredAt);
                        _users.Add(u);
                    }
                    catch
                    {
                        // skip invalid entries
                    }
                }
            }
            catch
            {
                // ignore load errors (start with empty list)
            }
        }

        private void Save()
        {
            var list = _users.Select(u => new UserDto(u.Id, u.Login, u.PasswordHash, u.Salt, u.PasswordIterations, u.Role, u.RegisteredAt)).ToList();
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(list, _jsonOptions);
            File.WriteAllText(_filePath, json);
        }

        public User? GetByLogin(string login)
        {
            if (login is null) return null;
            return _users.FirstOrDefault(u => string.Equals(u.Login, login.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public User? GetById(Guid id) => _users.FirstOrDefault(u => u.Id == id);

        public void Add(User user)
        {
            if (user is null) throw new ArgumentNullException(nameof(user));
            if (_users.Any(u => u.Id == user.Id)) throw new InvalidOperationException("User with same Id already exists.");
            if (_users.Any(u => string.Equals(u.Login, user.Login, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("User with same Login already exists.");
            _users.Add(user);
            Save();
        }

        public void Update(User user)
        {
            if (user is null) throw new ArgumentNullException(nameof(user));
            var idx = _users.FindIndex(u => u.Id == user.Id);
            if (idx < 0) throw new InvalidOperationException("User not found.");
            if (_users.Any(u => u.Id != user.Id && string.Equals(u.Login, user.Login, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Another user with same Login already exists.");
            _users[idx] = user;
            Save();
        }

        public List<User> GetAll() => _users.ToList();

        public void Remove(Guid id)
        {
            var idx = _users.FindIndex(u => u.Id == id);
            if (idx >= 0) _users.RemoveAt(idx);
            Save();
        }
    }
}
