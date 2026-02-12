using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryAttemptRepository : IAttemptRepository
    {
        private readonly List<QuizAttempt> _attempts = new();

        public QuizAttempt? GetById(Guid id) => _attempts.FirstOrDefault(a => a.Id == id);

        public List<QuizAttempt> GetByUser(Guid userId)
            => _attempts.Where(a => a.UserId == userId).ToList();

        public List<QuizAttempt> GetAll() => _attempts.ToList();

        public void Add(QuizAttempt attempt)
        {
            if (attempt is null) throw new ArgumentNullException(nameof(attempt));
            if (_attempts.Any(a => a.Id == attempt.Id))
                throw new InvalidOperationException("Attempt with same Id already exists.");
            _attempts.Add(attempt);
        }

        public void Update(QuizAttempt attempt)
        {
            if (attempt is null) throw new ArgumentNullException(nameof(attempt));
            var idx = _attempts.FindIndex(a => a.Id == attempt.Id);
            if (idx < 0) throw new InvalidOperationException("Attempt not found.");
            _attempts[idx] = attempt;
        }

        public void Delete(Guid id)
        {
            var idx = _attempts.FindIndex(a => a.Id == id);
            if (idx < 0) throw new InvalidOperationException("Attempt not found.");
            _attempts.RemoveAt(idx);
        }
    }
}
