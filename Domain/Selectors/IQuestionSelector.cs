using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Selectors
{
    public interface IQuestionSelector
    {
        List<Question> GetRandomQuestions(System.Guid categoryId, int count);
    }
}
