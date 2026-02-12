using System;
using System.IO;
using System.Text.Json;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Services
{
    public class FileActivityLogger : IDisposable
    {
        private readonly string _path;
        private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = false };

        public FileActivityLogger(string path)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
            // ensure file exists
            try { Directory.CreateDirectory(Path.GetDirectoryName(_path) ?? string.Empty); } catch { }
            if (!File.Exists(_path)) File.WriteAllText(_path, string.Empty);
        }

        public void Subscribe(IQuizService quizService)
        {
            if (quizService is null) throw new ArgumentNullException(nameof(quizService));
            quizService.AnswerSubmitted += OnAnswerSubmitted;
            quizService.AttemptFinished += OnAttemptFinished;
        }

        public void Unsubscribe(IQuizService quizService)
        {
            if (quizService is null) throw new ArgumentNullException(nameof(quizService));
            quizService.AnswerSubmitted -= OnAnswerSubmitted;
            quizService.AttemptFinished -= OnAttemptFinished;
        }


        private void OnAnswerSubmitted(object? sender, AttemptAnswerEventArgs e)
        {
            var entry = new
            {
                Type = "AnswerSubmitted",
                Time = DateTime.UtcNow,
                AttemptId = e.AttemptAnswer.AttemptId,
                QuestionId = e.AttemptAnswer.QuestionId,
                Given = e.AttemptAnswer.GivenAnswer,
                IsCorrect = e.AttemptAnswer.IsCorrect,
                EarnedPoints = e.AttemptAnswer.EarnedPoints,
                AnsweredAt = e.AttemptAnswer.AnsweredAt
            };

            AppendJson(entry);
        }

        private void OnAttemptFinished(object? sender, AttemptFinishedEventArgs e)
        {
            var entry = new
            {
                Type = "AttemptFinished",
                Time = DateTime.UtcNow,
                AttemptId = e.Attempt.Id,
                UserId = e.Attempt.UserId,
                Score = e.Attempt.Score,
                MaxScore = e.Attempt.MaxScore,
                FinishedAt = e.Attempt.FinishedAt
            };

            AppendJson(entry);
        }

        private void AppendJson(object o)
        {
            try
            {
                var line = JsonSerializer.Serialize(o, _jsonOptions);
                File.AppendAllText(_path, line + Environment.NewLine);
            }
            catch
            {
                // best effort logging only
            }
        }

        public void Dispose()
        {
            // nothing to dispose
        }
    }
}
