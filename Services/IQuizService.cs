using IndividualTaskQuiz.Domain.Entities;
using System;

namespace IndividualTaskQuiz.Services
{
    public interface IQuizService
    {
        QuizAttempt StartNewAttempt(System.Guid userId, System.Guid categoryId, System.Guid? quizDefinitionId = null);
        void SubmitAnswer(System.Guid attemptId, System.Guid questionId, string answer);
        void FinishAttempt(System.Guid attemptId);

        event EventHandler<AttemptAnswerEventArgs>? AnswerSubmitted;
        event EventHandler<AttemptFinishedEventArgs>? AttemptFinished;
    }
}
