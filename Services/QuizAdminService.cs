using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Services
{
    public class QuizAdminService : IQuizAdminService
    {
        private readonly IQuizDefinitionRepository _quizDefRepo;
        private readonly IQuestionRepository _questionRepo;
        private readonly ICategoryRepository _categoryRepo;
        private readonly IUserRepository _userRepo;

        public QuizAdminService(
            IQuizDefinitionRepository quizDefRepo,
            IQuestionRepository questionRepo,
            ICategoryRepository categoryRepo,
            IUserRepository userRepo)
        {
            _quizDefRepo = quizDefRepo ?? throw new ArgumentNullException(nameof(quizDefRepo));
            _questionRepo = questionRepo ?? throw new ArgumentNullException(nameof(questionRepo));
            _categoryRepo = categoryRepo ?? throw new ArgumentNullException(nameof(categoryRepo));
            _userRepo = userRepo ?? throw new ArgumentNullException(nameof(userRepo));
        }

        public QuizDefinition CreateQuizDefinition(string title, Guid categoryId, Guid createdByUserId)
        {
            if (_categoryRepo.GetById(categoryId) == null)
                throw new InvalidOperationException("Category does not exist.");

            var creator = _userRepo.GetById(createdByUserId)
                          ?? throw new InvalidOperationException("Creator user does not exist.");

            if (creator.Role != UserRole.Admin)
                throw new InvalidOperationException("Only Admin can create quiz definitions.");

            var def = QuizDefinition.Create(title, categoryId, createdByUserId);
            _quizDefRepo.Add(def);
            return def;
        }

        public void UpdateQuizDefinition(QuizDefinition def)
        {
            if (def is null) throw new ArgumentNullException(nameof(def));

            if (_categoryRepo.GetById(def.CategoryId) == null)
                throw new InvalidOperationException("Category for QuizDefinition does not exist.");

            _quizDefRepo.Update(def);
        }

        public void DeleteQuizDefinition(Guid id)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            _quizDefRepo.Remove(id);
        }

        public void CreateQuestion(Question q)
        {
            if (q is null) throw new ArgumentNullException(nameof(q));
            if (_categoryRepo.GetById(q.CategoryId) == null)
                throw new InvalidOperationException("Category for Question does not exist.");

            _questionRepo.Add(q);
        }

        public void UpdateQuestion(Question q)
        {
            if (q is null) throw new ArgumentNullException(nameof(q));
            if (_categoryRepo.GetById(q.CategoryId) == null)
                throw new InvalidOperationException("Category for Question does not exist.");

            _questionRepo.Update(q);
        }

        public void DeleteQuestion(Guid id)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            _questionRepo.Remove(id);
        }

        // New: category management
        public Category CreateCategory(string name, string? description = null)
        {
            var cat = Category.Create(name, description);
            _categoryRepo.Add(cat);
            return cat;
        }

        public void UpdateCategory(Category c)
        {
            if (c is null) throw new ArgumentNullException(nameof(c));
            _categoryRepo.Update(c);
        }

        public void DeleteCategory(Guid id)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            _categoryRepo.Remove(id);
        }

        // New: user management
        public void SetUserRole(Guid userId, Domain.Entities.UserRole role)
        {
            var user = _userRepo.GetById(userId) ?? throw new InvalidOperationException("User not found.");
            user.SetRole(role);
            _userRepo.Update(user);
        }

        public System.Collections.Generic.List<User> GetAllUsers()
        {
            return _userRepo.GetAll();
        }

        public void SetUserPassword(Guid userId, string newPassword)
        {
            var user = _userRepo.GetById(userId) ?? throw new InvalidOperationException("User not found.");
            user.SetPasswordDirect(newPassword);
            _userRepo.Update(user);
        }

        // Export all questions to a JSON file for admin
        public void ExportAllQuestions(string filePath)
        {
            var all = _questionRepo.GetAll();
            var options = new JsonSerializerOptions { WriteIndented = true };
            // For serialization of polymorphic Question types, we serialize a simplified DTO
            var dtoList = new List<object>();
            foreach (var q in all)
            {
                if (q is IndividualTaskQuiz.Domain.Entities.MultipleChoiceQuestion mcq)
                {
                    var opts = mcq.Options.Select(o => o.Text).ToList();
                    var correctIndex = mcq.Options.Select((o, i) => new { o, i })
                        .Where(x => x.o.Id == mcq.CorrectOptionId)
                        .Select(x => (int?)x.i)
                        .FirstOrDefault() ?? -1;

                    dtoList.Add(new
                    {
                        Type = "MultipleChoice",
                        Id = mcq.Id,
                        Text = mcq.Text,
                        CategoryId = mcq.CategoryId,
                        Difficulty = mcq.Difficulty,
                        Points = mcq.Points,
                        Options = opts,
                        CorrectOptionIndex = correctIndex
                    });
                }
                else
                {
                    // generic fallback
                    dtoList.Add(new
                    {
                        Type = "Unknown",
                        Id = q.Id,
                        Text = q.Text,
                        CategoryId = q.CategoryId,
                        Difficulty = q.Difficulty,
                        Points = q.Points
                    });
                }
            }

            var json = JsonSerializer.Serialize(dtoList, options);
            File.WriteAllText(filePath, json);
        }
    }
}
