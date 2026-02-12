using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.FileRepo
{
    public class FileQuizDefinitionRepository : IQuizDefinitionRepository
    {
        private readonly List<QuizDefinition> _defs = new();
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public FileQuizDefinitionRepository(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "data", "quizdefs.json");
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Load();
        }

        private record QuizDefDto(Guid Id, string Title, Guid CategoryId, Guid CreatedByUserId, DateTime CreatedAt, bool IsActive);

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return;
                var json = File.ReadAllText(_filePath);
                var list = JsonSerializer.Deserialize<List<QuizDefDto>>(json);
                if (list == null) return;
                _defs.Clear();
                foreach (var d in list)
                {
                    try
                    {
                        var qd = QuizDefinition.Restore(d.Id, d.Title, d.CategoryId, d.CreatedByUserId, d.CreatedAt, d.IsActive);
                        _defs.Add(qd);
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
            var list = _defs.Select(d => new QuizDefDto(d.Id, d.Title, d.CategoryId, d.CreatedByUserId, d.CreatedAt, d.IsActive)).ToList();
            var json = JsonSerializer.Serialize(list, _jsonOptions);
            File.WriteAllText(_filePath, json);
        }

        public QuizDefinition? GetById(Guid id) => _defs.FirstOrDefault(d => d.Id == id);

        public List<QuizDefinition> GetByCategory(Guid categoryId)
            => _defs.Where(d => d.CategoryId == categoryId).ToList();

        public void Add(QuizDefinition quiz)
        {
            if (quiz is null) throw new ArgumentNullException(nameof(quiz));
            if (_defs.Any(d => d.Id == quiz.Id))
                throw new InvalidOperationException("QuizDefinition with same Id already exists.");
            _defs.Add(quiz);
            Save();
        }

        public void Update(QuizDefinition quiz)
        {
            if (quiz is null) throw new ArgumentNullException(nameof(quiz));
            var idx = _defs.FindIndex(d => d.Id == quiz.Id);
            if (idx < 0) throw new InvalidOperationException("QuizDefinition not found.");
            _defs[idx] = quiz;
            Save();
        }

        public void Remove(Guid id)
        {
            var idx = _defs.FindIndex(d => d.Id == id);
            if (idx >= 0)
            {
                _defs.RemoveAt(idx);
                Save();
            }
        }
    }
}
