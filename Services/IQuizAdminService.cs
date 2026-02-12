using System;
using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Services
{
    public interface IQuizAdminService
    {
        QuizDefinition CreateQuizDefinition(string title, Guid categoryId, Guid createdByUserId);
        void UpdateQuizDefinition(QuizDefinition def);
        void DeleteQuizDefinition(Guid id);

        void CreateQuestion(Question q);
        void UpdateQuestion(Question q);
        void DeleteQuestion(Guid id);

        // Category management
        Category CreateCategory(string name, string? description = null);
        void UpdateCategory(Category c);
        void DeleteCategory(Guid id);

        // User management
        void SetUserRole(Guid userId, Domain.Entities.UserRole role);
        List<User> GetAllUsers();

        // Export questions to file
        void ExportAllQuestions(string filePath);
    }
}
