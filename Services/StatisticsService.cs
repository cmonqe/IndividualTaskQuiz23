using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Services
{
    public class StatisticsService : IStatisticsService
    {
        private readonly IAttemptRepository _attemptRepo;
        private readonly IUserRepository _userRepo;

        public StatisticsService(IAttemptRepository attemptRepo, IUserRepository userRepo)
        {
            _attemptRepo = attemptRepo;
            _userRepo = userRepo;
        }

        public List<QuizAttempt> GetHistory(Guid userId) => _attemptRepo.GetByUser(userId);

        public double GetAverage(Guid userId)
        {
            var list = _attemptRepo.GetByUser(userId);
            if (!list.Any()) return 0;
            return list.Average(x => x.Score);
        }

        public QuizAttempt? GetBest(Guid userId)
        {
            var list = _attemptRepo.GetByUser(userId);
            return list.OrderByDescending(x => x.Score).FirstOrDefault();
        }

        // New: per-category average score for user
        public double GetAverageByCategory(Guid userId, Guid categoryId)
        {
            var list = _attemptRepo.GetByUser(userId).Where(a => a.CategoryId == categoryId).ToList();
            if (!list.Any()) return 0;
            return list.Average(a => a.Score);
        }

        // New: get attempts by category
        public List<QuizAttempt> GetAttemptsByCategory(Guid userId, Guid categoryId)
        {
            return _attemptRepo.GetByUser(userId).Where(a => a.CategoryId == categoryId).OrderByDescending(a => a.StartedAt).ToList();
        }

        // New: summary per category
        public CategorySummary GetCategorySummary(Guid userId, Guid categoryId)
        {
            var attempts = GetAttemptsByCategory(userId, categoryId);
            var total = attempts.Count;
            var avg = attempts.Any() ? attempts.Average(a => a.Score) : 0;
            var best = attempts.OrderByDescending(a => a.Score).FirstOrDefault();
            return new CategorySummary(categoryId, total, avg, best);
        }

        public List<UserStatistics> GetAllUsersStatistics()
        {
            var users = _userRepo.GetAll();
            var allAttempts = _attemptRepo.GetAll();
            var grouped = allAttempts.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.ToList());

            var result = new List<UserStatistics>();
            foreach (var user in users)
            {
                if (!grouped.TryGetValue(user.Id, out var attempts) || attempts.Count == 0)
                {
                    result.Add(new UserStatistics(user.Id, user.Login, 0, 0, null));
                    continue;
                }

                var avg = attempts.Average(a => a.Score);
                var best = attempts.OrderByDescending(a => a.Score).First();
                result.Add(new UserStatistics(user.Id, user.Login, attempts.Count, avg, best));
            }
            return result;
        }

        public (int TotalCorrect, int TotalWrong, int TotalUnanswered) GetAnswerBreakdown(Guid userId)
        {
            var attempts = _attemptRepo.GetByUser(userId).Where(a => a.IsFinished).ToList();
            int correct = 0, wrong = 0, unanswered = 0;

            foreach (var attempt in attempts)
            {
                foreach (var qId in attempt.QuestionIds)
                {
                    var ans = attempt.Answers.FirstOrDefault(a => a.QuestionId == qId);
                    if (ans == null)
                        unanswered++;
                    else if (ans.IsCorrect)
                        correct++;
                    else
                        wrong++;
                }
            }

            return (correct, wrong, unanswered);
        }
    }

    public record CategorySummary(Guid CategoryId, int AttemptsCount, double AverageScore, QuizAttempt? BestAttempt);
    public record UserStatistics(Guid UserId, string Login, int AttemptsCount, double AverageScore, QuizAttempt? BestAttempt);
}
