using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryUserRepository : IUserRepository
    {
        private readonly List<User> _users = new();

        public User? GetByLogin(string login)
        {
            if (login is null) return null;
            return _users.FirstOrDefault(u => string.Equals(u.Login, login.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public User? GetById(Guid id) => _users.FirstOrDefault(u => u.Id == id);

        public void Add(User user)
        {
            if (user is null) throw new ArgumentNullException(nameof(user));

            if (_users.Any(u => u.Id == user.Id))
                throw new InvalidOperationException("User with same Id already exists.");

            if (_users.Any(u => string.Equals(u.Login, user.Login, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("User with same Login already exists.");

            _users.Add(user);
        }

        public void Update(User user)
        {
            if (user is null) throw new ArgumentNullException(nameof(user));

            var idx = _users.FindIndex(u => u.Id == user.Id);
            if (idx < 0) throw new InvalidOperationException("User not found.");

            // ѕерев≥рка ун≥кальност≥ лог≥ну
            if (_users.Any(u => u.Id != user.Id && string.Equals(u.Login, user.Login, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Another user with same Login already exists.");

            _users[idx] = user;
        }

        public List<User> GetAll() => _users.ToList();

        public void Remove(Guid id)
        {
            var idx = _users.FindIndex(u => u.Id == id);
            if (idx >= 0) _users.RemoveAt(idx);
        }
    }
}
