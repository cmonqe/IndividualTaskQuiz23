using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface IAttemptAnswerRepository
    {
        List<AttemptAnswer> GetByAttempt(System.Guid attemptId);
        void Add(AttemptAnswer answer);
    }
}
