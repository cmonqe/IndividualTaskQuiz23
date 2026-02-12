using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryAttemptAnswerRepository : IAttemptAnswerRepository
    {
        private readonly List<AttemptAnswer> _answers = new();

        public List<AttemptAnswer> GetByAttempt(Guid attemptId)
            => _answers.Where(a => a.AttemptId == attemptId).ToList();

        public void Add(AttemptAnswer answer)
        {
            if (answer is null) throw new ArgumentNullException(nameof(answer));

            // Не даємо дублювати відповідь на те саме питання в межах спроби
            if (_answers.Any(a => a.AttemptId == answer.AttemptId && a.QuestionId == answer.QuestionId))
                throw new InvalidOperationException("Answer for this question already exists in this attempt.");

            _answers.Add(answer);
        }
    }
}
