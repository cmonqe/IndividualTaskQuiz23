using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using IndividualTaskQuiz.ConsoleUi;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Repositories.InMemory;
using IndividualTaskQuiz.Repositories.FileRepo;
using IndividualTaskQuiz.Selectors;
using IndividualTaskQuiz.Services;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz
{
    internal class Program
    {
        static void Main()
        {
            // ===== Repos =====
            // user repository backed by file in data folder
            var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
            Directory.CreateDirectory(dataDir);
            var userFile = Path.Combine(dataDir, "users.json");
            var userRepo = new FileUserRepository(userFile);

            var categoryRepo = new InMemoryCategoryRepository();
            var questionRepo = new FileQuestionRepository(Path.Combine(dataDir, "questions.json"));
            var quizDefRepo = new FileQuizDefinitionRepository(Path.Combine(dataDir, "quizdefs.json"));
            var attemptRepo = new FileAttemptRepository(Path.Combine(dataDir, "attempts.json"));
            var answerRepo = new InMemoryAttemptAnswerRepository();

            // ===== Seed =====
            Seed(categoryRepo, questionRepo, quizDefRepo, userRepo);

            // ===== Services =====
            var auth = new AuthenticationService(userRepo);
            var selector = new RandomQuestionSelector(questionRepo);
            var quizService = new QuizService(attemptRepo, answerRepo, questionRepo, selector, quizDefRepo, categoryRepo);
            var stats = new StatisticsService(attemptRepo, userRepo);
            var adminSvc = new QuizAdminService(quizDefRepo, questionRepo, categoryRepo, userRepo);

            // ===== Optional file logger =====
            var logPath = System.IO.Path.Combine(AppContext.BaseDirectory, "quiz_activity.log");
            using var fileLogger = new FileActivityLogger(logPath);
            fileLogger.Subscribe(quizService);

            // ===== Run console UI =====
            var app = new ConsoleQuizApp(
                auth, quizService, stats,
                categoryRepo, questionRepo, quizDefRepo, attemptRepo, adminSvc);

            app.Run();

            fileLogger.Unsubscribe(quizService);
        }

        private static Guid DeterministicGuid(string input)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var bytes = new byte[16];
            Array.Copy(hash, bytes, 16);
            return new Guid(bytes);
        }

        private static void Seed(
            InMemoryCategoryRepository categoryRepo,
            IQuestionRepository questionRepo,
            IQuizDefinitionRepository quizDefRepo,
            IUserRepository userRepo)
        {
            // Categories
            var geo = Category.Create("Geography", "Countries, capitals, nature", DeterministicGuid("cat:Geography"));
            var prog = Category.Create("Programming (C#)", "C# basics and .NET", DeterministicGuid("cat:Programming (C#)"));
            var hist = Category.Create("History", "Events and dates", DeterministicGuid("cat:History"));
            var algHard = Category.Create("Algebra (Hard)", "Equations, factoring, inequalities", DeterministicGuid("cat:Algebra (Hard)"));
            var algDiff = Category.Create("Algebra (Difficult)", "Logs, quadratics, absolute values, complex numbers", DeterministicGuid("cat:Algebra (Difficult)"));

            categoryRepo.Add(geo);
            categoryRepo.Add(prog);
            categoryRepo.Add(hist);
            categoryRepo.Add(algHard);
            categoryRepo.Add(algDiff);

            // Admin
            var existingAdmin = userRepo.GetByLogin("admin");
            if (existingAdmin == null)
            {
                existingAdmin = User.Create("admin", "admin123", UserRole.Admin);
                userRepo.Add(existingAdmin);
            }
            var adminId = existingAdmin.Id;

            // Quiz definitions (tests) — add only if not already persisted
            SeedQuizDef(quizDefRepo, "Geography — Mixed", geo.Id, adminId, DeterministicGuid("qd:Geography — Mixed"));
            SeedQuizDef(quizDefRepo, "C# — Basics", prog.Id, adminId, DeterministicGuid("qd:C# — Basics"));
            SeedQuizDef(quizDefRepo, "History — Mixed", hist.Id, adminId, DeterministicGuid("qd:History — Mixed"));
            SeedQuizDef(quizDefRepo, "Algebra — Hard", algHard.Id, adminId, DeterministicGuid("qd:Algebra — Hard"));
            SeedQuizDef(quizDefRepo, "Algebra — Difficult", algDiff.Id, adminId, DeterministicGuid("qd:Algebra — Difficult"));

            // ===== Geography questions (>= 10) =====
            AddMcq(questionRepo, geo.Id, "Capital of France?", 1, 1, new[] { "Paris", "Lyon", "Marseille", "Nice" }, 1);
            AddMcq(questionRepo, geo.Id, "Capital of Japan?", 1, 1, new[] { "Osaka", "Kyoto", "Tokyo", "Nagoya" }, 3);
            AddMcq(questionRepo, geo.Id, "Largest ocean on Earth?", 1, 1, new[] { "Atlantic", "Indian", "Pacific", "Arctic" }, 3);
            AddMcq(questionRepo, geo.Id, "River that flows through Egypt?", 2, 1, new[] { "Amazon", "Nile", "Danube", "Ganges" }, 2);
            AddMcq(questionRepo, geo.Id, "Which country is Sydney in?", 1, 1, new[] { "USA", "Australia", "Canada", "New Zealand" }, 2);
            AddMcq(questionRepo, geo.Id, "Currency of the United Kingdom?", 2, 1, new[] { "Euro", "Dollar", "Pound sterling", "Yen" }, 3);
            AddMcq(questionRepo, geo.Id, "Sahara desert is on which continent?", 1, 1, new[] { "Asia", "Africa", "Europe", "South America" }, 2);
            AddMcq(questionRepo, geo.Id, "The 'Big Apple' is a nickname of…", 2, 1, new[] { "Los Angeles", "New York City", "Chicago", "Miami" }, 2);
            AddMcq(questionRepo, geo.Id, "Capital of Canada?", 2, 1, new[] { "Toronto", "Vancouver", "Ottawa", "Montreal" }, 3);
            AddMcq(questionRepo, geo.Id, "Which country is NOT in the EU?", 2, 1, new[] { "Germany", "Spain", "Norway", "Italy" }, 3);
            AddMcq(questionRepo, geo.Id, "Highest mountain in the world?", 2, 1, new[] { "K2", "Everest", "Kilimanjaro", "Elbrus" }, 2);
            AddMcq(questionRepo, geo.Id, "Which is a Scandinavian country?", 2, 1, new[] { "Portugal", "Sweden", "Greece", "Hungary" }, 2);

            // ===== Programming questions (>= 10) =====
            AddMcq(questionRepo, prog.Id, "Which keyword defines a class in C#?", 1, 1, new[] { "class", "struct", "void", "using" }, 1);
            AddMcq(questionRepo, prog.Id, "Which type is a value type?", 1, 1, new[] { "string", "int", "object", "Array" }, 2);
            AddMcq(questionRepo, prog.Id, "Namespace for List<T>?", 2, 1, new[] { "System.Linq", "System.Text", "System.Collections.Generic", "System.Threading" }, 3);
            AddMcq(questionRepo, prog.Id, "What is used to handle exceptions?", 1, 1, new[] { "if/else", "try/catch", "for", "switch" }, 2);
            AddMcq(questionRepo, prog.Id, "Which keyword creates an object?", 1, 1, new[] { "new", "make", "create", "var" }, 1);
            AddMcq(questionRepo, prog.Id, "Which access modifier makes member visible only inside class?", 2, 1, new[] { "public", "internal", "private", "protected" }, 3);
            AddMcq(questionRepo, prog.Id, "LINQ extension method to filter sequence?", 2, 1, new[] { "Select", "Where", "OrderBy", "ToList" }, 2);
            AddMcq(questionRepo, prog.Id, "Keyword to create abstract class?", 2, 1, new[] { "virtual", "sealed", "abstract", "override" }, 3);
            AddMcq(questionRepo, prog.Id, "What does 'interface' describe?", 2, 1, new[] { "Implementation", "Contract", "Database", "Constructor" }, 2);
            AddMcq(questionRepo, prog.Id, "Which loop is good when count is known?", 1, 1, new[] { "foreach", "for", "do/while", "goto" }, 2);
            AddMcq(questionRepo, prog.Id, "Which keyword overrides base method?", 2, 1, new[] { "override", "new", "base", "this" }, 1);
            AddMcq(questionRepo, prog.Id, "Which is a reference type?", 1, 1, new[] { "double", "bool", "string", "int" }, 3);

            // ===== History questions (>= 10) =====
            AddMcq(questionRepo, hist.Id, "World War II started in…", 2, 1, new[] { "1914", "1939", "1945", "1929" }, 2);
            AddMcq(questionRepo, hist.Id, "Berlin Wall fell in…", 2, 1, new[] { "1989", "1979", "1999", "1969" }, 1);
            AddMcq(questionRepo, hist.Id, "First man on the Moon (year)?", 2, 1, new[] { "1959", "1969", "1979", "1949" }, 2);
            AddMcq(questionRepo, hist.Id, "Magna Carta was signed in…", 3, 2, new[] { "1215", "1315", "1415", "1515" }, 1);
            AddMcq(questionRepo, hist.Id, "Renaissance began in…", 2, 1, new[] { "Italy", "China", "USA", "Egypt" }, 1);
            AddMcq(questionRepo, hist.Id, "Roman Empire capital city?", 1, 1, new[] { "Rome", "Athens", "Carthage", "Alexandria" }, 1);
            AddMcq(questionRepo, hist.Id, "Christopher Columbus reached Americas in…", 2, 1, new[] { "1492", "1592", "1392", "1692" }, 1);
            AddMcq(questionRepo, hist.Id, "French Revolution started in…", 2, 1, new[] { "1776", "1789", "1812", "1917" }, 2);
            AddMcq(questionRepo, hist.Id, "Start of World War I?", 2, 1, new[] { "1914", "1939", "1905", "1920" }, 1);
            AddMcq(questionRepo, hist.Id, "Ancient Egyptian writing system?", 2, 1, new[] { "Latin", "Cuneiform", "Hieroglyphs", "Runes" }, 3);
            AddMcq(questionRepo, hist.Id, "Which era came first?", 2, 1, new[] { "Middle Ages", "Renaissance", "Industrial Age", "Information Age" }, 1);
            AddMcq(questionRepo, hist.Id, "Who was the first President of the USA?", 2, 1, new[] { "Abraham Lincoln", "George Washington", "Thomas Edison", "J. F. Kennedy" }, 2);

            // ===== Algebra (Hard) questions =====
            AddMcq(questionRepo, algHard.Id, "Solve: 2x + 3 = 11. x = ?", 3, 2, new[] { "3", "4", "5", "6" }, 2);
            AddMcq(questionRepo, algHard.Id, "Factor: x^2 - 9 =", 3, 2, new[] { "(x-9)(x+1)", "(x-3)(x+3)", "(x-1)(x+9)", "(x+3)^2" }, 2);
            AddMcq(questionRepo, algHard.Id, "Solve: 3x - 5 > 4. x > ?", 3, 2, new[] { "1", "2", "3", "4" }, 3);
            AddMcq(questionRepo, algHard.Id, "Simplify: a^3 * a^2 =", 3, 2, new[] { "a^5", "a^6", "a^1", "a^9" }, 1);
            AddMcq(questionRepo, algHard.Id, "Solve: x/5 = 7. x = ?", 3, 2, new[] { "12", "30", "35", "40" }, 3);
            AddMcq(questionRepo, algHard.Id, "If 4x = 28 then x = ?", 3, 2, new[] { "5", "6", "7", "8" }, 3);
            AddMcq(questionRepo, algHard.Id, "Simplify: (x^2)(x^3) =", 3, 2, new[] { "x^5", "x^6", "x^1", "x^9" }, 1);
            AddMcq(questionRepo, algHard.Id, "Solve: x^2 = 49. x = ?", 3, 2, new[] { "7", "-7", "7 or -7", "0" }, 3);
            AddMcq(questionRepo, algHard.Id, "Solve: 5(x-2)=15. x = ?", 3, 2, new[] { "1", "3", "5", "7" }, 4);
            AddMcq(questionRepo, algHard.Id, "Which is equivalent to 2(x+3)?", 3, 2, new[] { "2x+3", "2x+6", "x+6", "x+3" }, 2);
            AddMcq(questionRepo, algHard.Id, "Solve: x + 4 = 1. x = ?", 3, 2, new[] { "3", "-3", "-5", "5" }, 2);
            AddMcq(questionRepo, algHard.Id, "Factor: x^2 + 5x =", 3, 2, new[] { "x(x+5)", "(x+5)(x+5)", "x(x-5)", "(x-5)^2" }, 1);

            // ===== Algebra (Difficult) questions =====
            AddMcq(questionRepo, algDiff.Id, "log2(8) =", 5, 3, new[] { "2", "3", "4", "8" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Solve: |x - 2| = 5", 5, 3, new[] { "x=7", "x=-3", "x=7 or x=-3", "x=3" }, 3);
            AddMcq(questionRepo, algDiff.Id, "Quadratic roots sum for x^2 - 5x + 6 = 0 equals…", 5, 3, new[] { "5", "6", "3", "2" }, 1);
            AddMcq(questionRepo, algDiff.Id, "If x^0 (x≠0) equals…", 5, 3, new[] { "0", "1", "x", "undefined" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Simplify: (a^b)^c =", 5, 3, new[] { "a^(b+c)", "a^(bc)", "a^(b/c)", "a^(c-b)" }, 2);
            AddMcq(questionRepo, algDiff.Id, "i^2 equals…", 5, 3, new[] { "1", "-1", "i", "0" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Solve: x^2 - 9x = 0", 5, 3, new[] { "x=9", "x=0", "x=0 or x=9", "x=3" }, 3);
            AddMcq(questionRepo, algDiff.Id, "Solve: 2^(x) = 32", 5, 3, new[] { "4", "5", "6", "32" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Which is true for (x+y)^2?", 5, 3, new[] { "x^2 + y^2", "x^2 + 2xy + y^2", "x^2 - 2xy + y^2", "2x^2 + 2y^2" }, 2);
            AddMcq(questionRepo, algDiff.Id, "If f(x)=x^2 then f(3)=", 5, 3, new[] { "6", "9", "3", "12" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Solve: x^2 = 2 (real x).", 5, 3, new[] { "x=2", "x=±√2", "x=√2 only", "no solutions" }, 2);
            AddMcq(questionRepo, algDiff.Id, "Solve: (x-1)(x+1)=0", 5, 3, new[] { "x=1", "x=-1", "x=1 or x=-1", "x=0" }, 3);
        }

        private static void SeedQuizDef(
            IQuizDefinitionRepository repo,
            string title,
            Guid categoryId,
            Guid adminId,
            Guid id)
        {
            if (repo.GetById(id) == null)
                repo.Add(QuizDefinition.Create(title, categoryId, adminId, id));
        }

        private static void AddMcq(
            IQuestionRepository repo,
            Guid categoryId,
            string text,
            int difficulty,
            int points,
            string[] options,
            int correctOptionNumber)
        {
            var qId = DeterministicGuid($"q:{categoryId}:{text}");
            if (repo.GetById(qId) != null) return;
            repo.Add(MultipleChoiceQuestion.Create(
                text,
                categoryId,
                difficulty,
                points,
                options,
                correctOptionNumber,
                qId));
        }
    }
}
