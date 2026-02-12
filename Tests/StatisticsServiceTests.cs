using System;
using System.Linq;
using IndividualTaskQuiz.Repositories.InMemory;
using IndividualTaskQuiz.Services;
using IndividualTaskQuiz.Domain.Entities;
using Xunit;

public class StatisticsServiceTests
{
    [Fact]
    public void GetAverage_NoAttempts_ReturnsZero()
    {
        var attemptRepo = new InMemoryAttemptRepository();
        var svc = new StatisticsService(attemptRepo);
        var avg = svc.GetAverage(Guid.NewGuid());
        Assert.Equal(0, avg);
    }

    [Fact]
    public void GetAverage_WithAttempts_ComputesAverage()
    {
        var attemptRepo = new InMemoryAttemptRepository();
        var uid = Guid.NewGuid();
        attemptRepo.Add(QuizAttempt.Create(uid, Guid.NewGuid(), Enumerable.Range(0,10).Select(_=>Guid.NewGuid()), 10));
        var a2 = QuizAttempt.Create(uid, Guid.NewGuid(), Enumerable.Range(0,10).Select(_=>Guid.NewGuid()), 10);
        // manually manipulate score via reflection isn't necessary; use internal AddAnswer flows.
        // but easier: we can create attempts then set Score by adding answers
        var answerRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryAttemptAnswerRepository();
        var qRepo = new IndividualTaskQuiz.Repositories.InMemory.InMemoryQuestionRepository();

        // create two attempts and add answers to set different scores
        var q1 = Guid.NewGuid();
        var qids = Enumerable.Range(0,10).Select(_=>Guid.NewGuid()).ToList();
        var att1 = QuizAttempt.Create(uid, Guid.NewGuid(), qids, 10);
        var att2 = QuizAttempt.Create(uid, Guid.NewGuid(), qids, 10);
        // add one correct answer to att1 (points 5)
        var aa1 = AttemptAnswer.Create(att1.Id, qids[0], "", true, 5);
        att1.AddAnswer(aa1);
        // add two correct answers to att2 (3+2)
        var aa2 = AttemptAnswer.Create(att2.Id, qids[0], "", true, 3);
        var aa3 = AttemptAnswer.Create(att2.Id, qids[1], "", true, 2);
        att2.AddAnswer(aa2);
        att2.AddAnswer(aa3);

        attemptRepo.Add(att1);
        attemptRepo.Add(att2);

        var svc = new StatisticsService(attemptRepo);
        var avg = svc.GetAverage(uid);
        Assert.Equal((5 + 5) / 2.0, avg); // max score values used: att1.Score=5, att2.Score=5

        var best = svc.GetBest(uid);
        Assert.NotNull(best);
        Assert.Equal(5, best.Score);

        var hist = svc.GetHistory(uid);
        Assert.Equal(2, hist.Count);
    }
}
