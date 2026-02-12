using System;
using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Services
{
    public interface IStatisticsService
    {
        List<QuizAttempt> GetHistory(Guid userId);
        double GetAverage(Guid userId);
        QuizAttempt? GetBest(Guid userId);

        // Per-category methods
        double GetAverageByCategory(Guid userId, Guid categoryId);
        List<QuizAttempt> GetAttemptsByCategory(Guid userId, Guid categoryId);
        CategorySummary GetCategorySummary(Guid userId, Guid categoryId);

        // All users statistics (admin)
        List<UserStatistics> GetAllUsersStatistics();

        // Answer breakdown for a user
        (int TotalCorrect, int TotalWrong, int TotalUnanswered) GetAnswerBreakdown(Guid userId);
    }
}
