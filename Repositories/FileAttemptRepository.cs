using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.FileRepo
{
    public class FileAttemptRepository : IAttemptRepository
    {
        private readonly List<QuizAttempt> _attempts = new();
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public FileAttemptRepository(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "data", "attempts.json");
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Load();
        }

        private record AttemptDto(Guid Id, Guid UserId, Guid CategoryId, string CategoryName, Guid? QuizDefinitionId, string QuizDefinitionTitle, DateTime StartedAt, DateTime? FinishedAt, int Score, int MaxScore, List<Guid> QuestionIds, List<AttemptAnswerDto> Answers);
        private record AttemptAnswerDto(Guid Id, Guid AttemptId, Guid QuestionId, string GivenAnswer, bool IsCorrect, int EarnedPoints, DateTime AnsweredAt);

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return;
                var json = File.ReadAllText(_filePath);
                var list = JsonSerializer.Deserialize<List<AttemptDto>>(json);
                if (list == null) return;
                _attempts.Clear();
                foreach (var d in list)
                {
                    try
                    {
                        var answers = d.Answers?.Select(a => AttemptAnswer.Restore(a.Id, a.AttemptId, a.QuestionId, a.GivenAnswer, a.IsCorrect, a.EarnedPoints, a.AnsweredAt)).ToList() ?? new List<AttemptAnswer>();
                        var attempt = QuizAttempt.Restore(d.Id, d.UserId, d.CategoryId, d.CategoryName, d.QuizDefinitionId, d.QuizDefinitionTitle, d.StartedAt, d.FinishedAt, d.Score, d.MaxScore, d.QuestionIds, answers);
                        _attempts.Add(attempt);
                    }
                    catch
                    {
                        // skip invalid entries
                    }
                }
            }
            catch
            {
                // ignore load errors
            }
        }

        private void Save()
        {
            var list = _attempts.Select(a => new AttemptDto(a.Id, a.UserId, a.CategoryId, a.CategoryName, a.QuizDefinitionId, a.QuizDefinitionTitle, a.StartedAt, a.FinishedAt, a.Score, a.MaxScore, a.QuestionIds.ToList(), a.Answers.Select(ans => new AttemptAnswerDto(ans.Id, ans.AttemptId, ans.QuestionId, ans.GivenAnswer, ans.IsCorrect, ans.EarnedPoints, ans.AnsweredAt)).ToList())).ToList();
            var json = JsonSerializer.Serialize(list, _jsonOptions);
            File.WriteAllText(_filePath, json);
        }

        public QuizAttempt? GetById(Guid id) => _attempts.FirstOrDefault(a => a.Id == id);

        public List<QuizAttempt> GetByUser(Guid userId) => _attempts.Where(a => a.UserId == userId).OrderByDescending(a => a.StartedAt).ToList();

        public List<QuizAttempt> GetAll() => _attempts.ToList();

        public void Add(QuizAttempt attempt)
        {
            if (attempt is null) throw new ArgumentNullException(nameof(attempt));
            if (_attempts.Any(a => a.Id == attempt.Id)) throw new InvalidOperationException("Attempt with same Id already exists.");
            _attempts.Add(attempt);
            Save();
        }

        public void Update(QuizAttempt attempt)
        {
            if (attempt is null) throw new ArgumentNullException(nameof(attempt));
            var idx = _attempts.FindIndex(a => a.Id == attempt.Id);
            if (idx < 0) throw new InvalidOperationException("Attempt not found.");
            _attempts[idx] = attempt;
            Save();
        }

        public void Delete(Guid id)
        {
            var idx = _attempts.FindIndex(a => a.Id == id);
            if (idx < 0) throw new InvalidOperationException("Attempt not found.");
            _attempts.RemoveAt(idx);
            Save();
        }
    }
}
