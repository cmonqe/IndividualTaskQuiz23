using System;
using System.Linq;
using IndividualTaskQuiz.Repositories.InMemory;
using IndividualTaskQuiz.Selectors;
using IndividualTaskQuiz.Services;
using Xunit;

public class QuizServiceTests
{
    [Fact]
    public void StartNewAttempt_WithValidQuestions_CreatesAttempt()
    {
        var qRepo = new InMemoryQuestionRepository();
        var cat = Guid.NewGuid();
        for (int i = 0; i < 10; i++)
        {
            var q = IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion.Create(
                $"q{i}", cat, 1, 1, new[] { "a", "b" }, 1);
            qRepo.Add(q);
        }

        var attemptRepo = new InMemoryAttemptRepository();
        var answerRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryAttemptAnswerRepository();
        var selector = new RandomQuestionSelector(qRepo, new Random(3));
        var quizDefRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryQuizDefinitionRepository();

        var svc = new QuizService(attemptRepo, answerRepo, qRepo, selector, quizDefRepo);

        var userId = Guid.NewGuid();
        var attempt = svc.StartNewAttempt(userId, cat);

        Assert.NotNull(attempt);
        Assert.Equal(userId, attempt.UserId);
        Assert.Equal(10, attempt.QuestionIds.Count);
    }

    [Fact]
    public void SubmitAnswer_RaisesEvent_AndUpdatesAttempt()
    {
        var qRepo = new InMemoryQuestionRepository();
        var cat = Guid.NewGuid();
        var q = IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion.Create("q", cat, 1, 2, new[] { "a", "b" }, 2);
        qRepo.Add(q);

        // fill with 9 other questions for total 10
        for (int i = 0; i < 9; i++)
        {
            var qq = IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion.Create($"r{i}", cat, 1, 1, new[] { "a", "b" }, 1);
            qRepo.Add(qq);
        }

        var attemptRepo = new InMemoryAttemptRepository();
        var answerRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryAttemptAnswerRepository();
        var selector = new RandomQuestionSelector(qRepo, new Random(4));
        var quizDefRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryQuizDefinitionRepository();
        var svc = new QuizService(attemptRepo, answerRepo, qRepo, selector, quizDefRepo);

        var attempt = svc.StartNewAttempt(Guid.NewGuid(), cat);
        bool eventRaised = false;
        svc.AnswerSubmitted += (s, e) => { eventRaised = true; };

        svc.SubmitAnswer(attempt.Id, q.Id, "2");

        Assert.True(eventRaised);
        var stored = attemptRepo.GetById(attempt.Id);
        Assert.NotNull(stored);
        Assert.Equal(2, stored.Score);
        Assert.Equal(1, stored.Answers.Count);
    }

    [Fact]
    public void FinishAttempt_RaisesAttemptFinished()
    {
        var qRepo = new InMemoryQuestionRepository();
        var cat = Guid.NewGuid();
        for (int i = 0; i < 10; i++)
        {
            var q = IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion.Create($"q{i}", cat, 1, 1, new[] { "a", "b" }, 1);
            qRepo.Add(q);
        }

        var attemptRepo = new InMemoryAttemptRepository();
        var answerRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryAttemptAnswerRepository();
        var selector = new RandomQuestionSelector(qRepo, new Random(5));
        var quizDefRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryQuizDefinitionRepository();
        var svc = new QuizService(attemptRepo, answerRepo, qRepo, selector, quizDefRepo);

        var attempt = svc.StartNewAttempt(Guid.NewGuid(), cat);
        bool finishedRaised = false;
        svc.AttemptFinished += (s, e) => { finishedRaised = true; };

        svc.FinishAttempt(attempt.Id);

        Assert.True(finishedRaised);
        var stored = attemptRepo.GetById(attempt.Id);
        Assert.True(stored.IsFinished);
    }
}
