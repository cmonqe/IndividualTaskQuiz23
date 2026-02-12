using System;
using System.Linq;
using IndividualTaskQuiz.Repositories.InMemory;
using IndividualTaskQuiz.Selectors;
using Xunit;

public class RandomQuestionSelectorTests
{
    [Fact]
    public void GetRandomQuestions_NotEnough_Throws()
    {
        var repo = new InMemoryQuestionRepository();
        var cat = Guid.NewGuid();
        var selector = new RandomQuestionSelector(repo, new Random(1));

        Assert.Throws<InvalidOperationException>(() => selector.GetRandomQuestions(cat, 5));
    }

    [Fact]
    public void GetRandomQuestions_ReturnsCount_AndUnique()
    {
        var repo = new InMemoryQuestionRepository();
        var cat = Guid.NewGuid();

        // add 10 dummy questions
        for (int i = 0; i < 10; i++)
        {
            var q = IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion.Create(
                $"q{i}", cat, 1, 1, new[] { "a", "b" }, 1);
            repo.Add(q);
        }

        var selector = new RandomQuestionSelector(repo, new Random(2));
        var chosen = selector.GetRandomQuestions(cat, 10);
        Assert.Equal(10, chosen.Count);
        Assert.Equal(10, chosen.Select(q => q.Id).Distinct().Count());
    }
}
