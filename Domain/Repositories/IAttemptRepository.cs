using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface IAttemptRepository
    {
        QuizAttempt? GetById(System.Guid id);
        List<QuizAttempt> GetByUser(System.Guid userId);
        List<QuizAttempt> GetAll();
        void Add(QuizAttempt attempt);
        void Update(QuizAttempt attempt);
        void Delete(System.Guid id);
    }
}
