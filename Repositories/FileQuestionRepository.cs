using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.FileRepo
{
    public class FileQuestionRepository : IQuestionRepository
    {
        private readonly List<Question> _questions = new();
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public FileQuestionRepository(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "data", "questions.json");
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Load();
        }

        private record OptionDto(Guid Id, string Text);
        private record QuestionDto(string Type, Guid Id, string Text, Guid CategoryId, int Difficulty, int Points, List<OptionDto>? Options, Guid? CorrectOptionId);

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return;
                var json = File.ReadAllText(_filePath);
                var list = JsonSerializer.Deserialize<List<QuestionDto>>(json);
                if (list == null) return;
                _questions.Clear();
                foreach (var d in list)
                {
                    try
                    {
                        if (d.Type == "MultipleChoice" && d.Options != null && d.CorrectOptionId.HasValue)
                        {
                            var opts = d.Options.Select(o => AnswerOption.Create(o.Text, o.Id)).ToList();
                            var q = MultipleChoiceQuestion.Restore(d.Id, d.Text, d.CategoryId, d.Difficulty, d.Points, opts, d.CorrectOptionId.Value);
                            _questions.Add(q);
                        }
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
            var list = _questions.Select(q =>
            {
                if (q is MultipleChoiceQuestion mcq)
                {
                    var opts = mcq.Options.Select(o => new OptionDto(o.Id, o.Text)).ToList();
                    return new QuestionDto("MultipleChoice", mcq.Id, mcq.Text, mcq.CategoryId, mcq.Difficulty, mcq.Points, opts, mcq.CorrectOptionId);
                }
                return new QuestionDto("Unknown", q.Id, q.Text, q.CategoryId, q.Difficulty, q.Points, null, null);
            }).ToList();
            var json = JsonSerializer.Serialize(list, _jsonOptions);
            File.WriteAllText(_filePath, json);
        }

        public Question? GetById(Guid id) => _questions.FirstOrDefault(q => q.Id == id);

        public List<Question> GetByCategory(Guid categoryId)
            => _questions.Where(q => q.CategoryId == categoryId).ToList();

        public List<Question> GetAll() => _questions.ToList();

        public void Add(Question question)
        {
            if (question is null) throw new ArgumentNullException(nameof(question));
            if (_questions.Any(q => q.Id == question.Id))
                throw new InvalidOperationException("Question with same Id already exists.");
            _questions.Add(question);
            Save();
        }

        public void Update(Question question)
        {
            if (question is null) throw new ArgumentNullException(nameof(question));
            var idx = _questions.FindIndex(q => q.Id == question.Id);
            if (idx < 0) throw new InvalidOperationException("Question not found.");
            _questions[idx] = question;
            Save();
        }

        public void Remove(Guid id)
        {
            var idx = _questions.FindIndex(q => q.Id == id);
            if (idx >= 0)
            {
                _questions.RemoveAt(idx);
                Save();
            }
        }
    }
}
