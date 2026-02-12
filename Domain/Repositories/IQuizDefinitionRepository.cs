using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface IQuizDefinitionRepository
    {
        QuizDefinition? GetById(System.Guid id);
        List<QuizDefinition> GetByCategory(System.Guid categoryId);
        void Add(QuizDefinition quiz);
        void Update(QuizDefinition quiz);
        void Remove(System.Guid id);
    }
}
