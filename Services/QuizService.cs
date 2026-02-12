using System;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;
using IndividualTaskQuiz.Domain.Selectors;

namespace IndividualTaskQuiz.Services
{
    public class QuizService : IQuizService
    {
        private readonly IAttemptRepository _attemptRepo;
        private readonly IAttemptAnswerRepository _answerRepo;
        private readonly IQuestionRepository _questionRepo;
        private readonly IQuestionSelector _selector;
        private readonly IQuizDefinitionRepository _quizDefRepo;
        private readonly ICategoryRepository _categoryRepo;

        public QuizService(
            IAttemptRepository attemptRepo,
            IAttemptAnswerRepository answerRepo,
            IQuestionRepository questionRepo,
            IQuestionSelector selector,
            IQuizDefinitionRepository quizDefRepo,
            ICategoryRepository categoryRepo)
        {
            _attemptRepo = attemptRepo;
            _answerRepo = answerRepo;
            _questionRepo = questionRepo;
            _selector = selector;
            _quizDefRepo = quizDefRepo;
            _categoryRepo = categoryRepo;
        }

        public event EventHandler<AttemptAnswerEventArgs>? AnswerSubmitted;
        public event EventHandler<AttemptFinishedEventArgs>? AttemptFinished;

        public QuizAttempt StartNewAttempt(Guid userId, Guid categoryId, Guid? quizDefinitionId = null)
        {
            if (quizDefinitionId != null)
            {
                var def = _quizDefRepo.GetById(quizDefinitionId.Value)
                          ?? throw new InvalidOperationException("QuizDefinition not found.");

                if (!def.IsActive)
                    throw new InvalidOperationException("QuizDefinition is not active.");

                if (def.CategoryId != categoryId)
                    throw new InvalidOperationException("QuizDefinition category mismatch.");
            }

            var category = _categoryRepo.GetById(categoryId)
                          ?? throw new InvalidOperationException("Category not found.");

            var allCount = _questionRepo.GetByCategory(categoryId).Count;
            var pickCount = Math.Min(11, allCount);
            if (pickCount < 1)
                throw new InvalidOperationException("No questions available in this category.");
            var questions = _selector.GetRandomQuestions(categoryId, pickCount);
            var maxScore = questions.Sum(q => q.Points);
            var questionIds = questions.Select(q => q.Id).ToList();

            var attempt = QuizAttempt.Create(userId, categoryId, questionIds, maxScore, quizDefinitionId, category.Name);
            _attemptRepo.Add(attempt);
            return attempt;
        }

        public void SubmitAnswer(Guid attemptId, Guid questionId, string answer)
        {
            var attempt = _attemptRepo.GetById(attemptId)
                         ?? throw new InvalidOperationException("Attempt not found.");

            var q = _questionRepo.GetById(questionId)
                    ?? throw new InvalidOperationException("Question not found.");

            var isCorrect = q.CheckAnswer(answer);
            var attemptAnswer = AttemptAnswer.Create(attemptId, questionId, answer, isCorrect, q.Points);

            attempt.AddAnswer(attemptAnswer);
            _answerRepo.Add(attemptAnswer);

            _attemptRepo.Update(attempt);

            // Raise event after successfully recording the answer
            try
            {
                AnswerSubmitted?.Invoke(this, new AttemptAnswerEventArgs(attemptAnswer));
            }
            catch
            {
                // Swallow exceptions from subscribers to avoid breaking quiz flow
            }
        }

        public void FinishAttempt(Guid attemptId)
        {
            var attempt = _attemptRepo.GetById(attemptId)
                         ?? throw new InvalidOperationException("Attempt not found.");

            attempt.Finish();
            _attemptRepo.Update(attempt);

            try
            {
                AttemptFinished?.Invoke(this, new AttemptFinishedEventArgs(attempt));
            }
            catch
            {
                // ignore subscriber exceptions
            }
        }
    }
}
