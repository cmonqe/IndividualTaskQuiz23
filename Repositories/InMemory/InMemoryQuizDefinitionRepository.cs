using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryQuizDefinitionRepository : IQuizDefinitionRepository
    {
        private readonly List<QuizDefinition> _defs = new();

        public QuizDefinition? GetById(Guid id) => _defs.FirstOrDefault(d => d.Id == id);

        public List<QuizDefinition> GetByCategory(Guid categoryId)
            => _defs.Where(d => d.CategoryId == categoryId).ToList();

        public void Add(QuizDefinition quiz)
        {
            if (quiz is null) throw new ArgumentNullException(nameof(quiz));
            if (_defs.Any(d => d.Id == quiz.Id))
                throw new InvalidOperationException("QuizDefinition with same Id already exists.");
            _defs.Add(quiz);
        }

        public void Update(QuizDefinition quiz)
        {
            if (quiz is null) throw new ArgumentNullException(nameof(quiz));
            var idx = _defs.FindIndex(d => d.Id == quiz.Id);
            if (idx < 0) throw new InvalidOperationException("QuizDefinition not found.");
            _defs[idx] = quiz;
        }

        public void Remove(Guid id)
        {
            var idx = _defs.FindIndex(d => d.Id == id);
            if (idx >= 0) _defs.RemoveAt(idx);
        }
    }
}
