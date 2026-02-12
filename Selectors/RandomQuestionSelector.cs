using System;
using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;
using IndividualTaskQuiz.Domain.Selectors;

namespace IndividualTaskQuiz.Selectors
{
    public class RandomQuestionSelector : IQuestionSelector
    {
        private readonly IQuestionRepository _questionRepo;
        private readonly Random _rnd;

        public RandomQuestionSelector(IQuestionRepository questionRepo)
            : this(questionRepo, new Random())
        {
        }

        public RandomQuestionSelector(IQuestionRepository questionRepo, Random rnd)
        {
            _questionRepo = questionRepo ?? throw new ArgumentNullException(nameof(questionRepo));
            _rnd = rnd ?? throw new ArgumentNullException(nameof(rnd));
        }

        public List<Question> GetRandomQuestions(Guid categoryId, int count)
        {
            if (categoryId == Guid.Empty)
                throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));
            if (count <= 0)
                throw new ArgumentException("Count must be positive.", nameof(count));

            var all = _questionRepo.GetByCategory(categoryId);
            if (all.Count < count)
                throw new InvalidOperationException($"Not enough questions. Need {count}, have {all.Count}.");

            // partial Fisher–Yates shuffle
            for (int i = 0; i < count; i++)
            {
                int j = _rnd.Next(i, all.Count);
                (all[i], all[j]) = (all[j], all[i]);
            }

            return all.GetRange(0, count);
        }
    }
}
