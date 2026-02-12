using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryQuestionRepository : IQuestionRepository
    {
        private readonly List<Question> _questions = new();

        public Question? GetById(Guid id) => _questions.FirstOrDefault(q => q.Id == id);

        public List<Question> GetByCategory(Guid categoryId)
            => _questions.Where(q => q.CategoryId == categoryId).ToList();

        public List<Question> GetAll() => _questions.ToList();

        public void Add(Question question)
        {
            if (question is null) throw new ArgumentNullException(nameof(question));
            if (_questions.Any(q => q.Id == question.Id))
                throw new InvalidOperationException("Question with same Id already exists.");
            _questions.Add(question);
        }

        public void Update(Question question)
        {
            if (question is null) throw new ArgumentNullException(nameof(question));
            var idx = _questions.FindIndex(q => q.Id == question.Id);
            if (idx < 0) throw new InvalidOperationException("Question not found.");
            _questions[idx] = question;
        }

        public void Remove(Guid id)
        {
            var idx = _questions.FindIndex(q => q.Id == id);
            if (idx >= 0) _questions.RemoveAt(idx);
        }
    }
}
