using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface IQuestionRepository
    {
        Question? GetById(System.Guid id);
        List<Question> GetByCategory(System.Guid categoryId);
        List<Question> GetAll();
        void Add(Question question);
        void Update(Question question);
        void Remove(System.Guid id);
    }
}
