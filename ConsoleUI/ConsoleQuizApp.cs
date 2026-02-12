using System;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;
using IndividualTaskQuiz.Services;

namespace IndividualTaskQuiz.ConsoleUi
{
    public sealed class ConsoleQuizApp
    {
        private readonly IAuthenticationService _auth;
        private readonly IQuizService _quiz;
        private readonly IStatisticsService _stats;
        private readonly IQuizAdminService _admin;

        private readonly ICategoryRepository _categoryRepo;
        private readonly IQuestionRepository _questionRepo;
        private readonly IQuizDefinitionRepository _quizDefRepo;
        private readonly IAttemptRepository _attemptRepo;

        private User? _currentUser;

        public ConsoleQuizApp(
            IAuthenticationService auth,
            IQuizService quiz,
            IStatisticsService stats,
            ICategoryRepository categoryRepo,
            IQuestionRepository questionRepo,
            IQuizDefinitionRepository quizDefRepo,
            IAttemptRepository attemptRepo,
            IQuizAdminService admin)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
            _quiz = quiz ?? throw new ArgumentNullException(nameof(quiz));
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
            _categoryRepo = categoryRepo ?? throw new ArgumentNullException(nameof(categoryRepo));
            _questionRepo = questionRepo ?? throw new ArgumentNullException(nameof(questionRepo));
            _quizDefRepo = quizDefRepo ?? throw new ArgumentNullException(nameof(quizDefRepo));
            _attemptRepo = attemptRepo ?? throw new ArgumentNullException(nameof(attemptRepo));
            _admin = admin ?? throw new ArgumentNullException(nameof(admin));
        }

        public void Run()
        {
            // set console encoding to support Unicode symbols where possible
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }

            while (true)
            {
                EnsureLoggedIn();

                var exit = MainMenu();
                if (exit) return;
            }
        }

        private void EnsureLoggedIn()
        {
            while (_currentUser == null)
            {
                Console.Clear();
                PrintHeader("QUIZ APP");
                Console.WriteLine("1) Login");
                Console.WriteLine("2) Register");
                Console.WriteLine("3) Admin quick login");
                Console.WriteLine("0) Exit");

                var choice = ReadInt("Choose: ", 0, 3);
                if (choice == 0) Environment.Exit(0);

                string login;
                string pass;

                if (choice == 3)
                {
                    // quick admin login (seeded in Program)
                    login = "admin";
                    pass = "admin123";
                    Console.WriteLine("Using admin credentials.");
                }
                else
                {
                    Console.Write("Login: ");
                    login = (Console.ReadLine() ?? "").Trim();
                    Console.Write("Password: ");
                    pass = Console.ReadLine() ?? "";
                }

                if (choice == 1 || choice == 3)
                {
                    var user = _auth.Login(login, pass);
                    if (user == null)
                    {
                        PrintStatusLine(false, "Wrong login/password. Press any key...");
                        Console.ReadKey();
                        continue;
                    }
                    _currentUser = user;
                }
                else if (choice == 2)
                {
                    var user = _auth.Register(login, pass);
                    if (user == null)
                    {
                        PrintStatusLine(false, "Cannot register (login exists or invalid). Press any key...");
                        Console.ReadKey();
                        continue;
                    }
                    _currentUser = user;
                }
            }
        }

        private bool MainMenu()
        {
            while (true)
            {
                Console.Clear();

                if (_currentUser!.Role == UserRole.Admin)
                {
                    PrintAdminHeader($"ADMIN PANEL — {_currentUser.Login}");
                    Console.WriteLine("1) Start quiz");
                    Console.WriteLine("2) Manage quiz definitions");
                    Console.WriteLine("3) Create question");
                    Console.WriteLine("4) Manage users");
                    Console.WriteLine("5) All users statistics");
                    Console.WriteLine("6) Manage questions");
                    Console.WriteLine("9) Logout");
                    Console.WriteLine("0) Exit");

                    var choice = ReadInt("Choose: ", 0, 9);

                    switch (choice)
                    {
                        case 1:
                            StartQuizFlow();
                            break;
                        case 2:
                            ManageQuizDefinitions();
                            break;
                        case 3:
                            CreateQuestionFlow();
                            break;
                        case 4:
                            ManageUsersFlow();
                            break;
                        case 5:
                            AllUsersStatsFlow();
                            break;
                        case 6:
                            ManageQuestionsFlow();
                            break;
                        case 9:
                            _currentUser = null;
                            return false;
                        case 0:
                            return true;
                    }
                }
                else
                {
                    PrintHeader($"MAIN MENU — {_currentUser.Login}");
                    Console.WriteLine("1) Start quiz");
                    Console.WriteLine("2) My statistics");
                    Console.WriteLine("9) Logout");
                    Console.WriteLine("0) Exit");

                    var choice = ReadInt("Choose: ", 0, 9);

                    switch (choice)
                    {
                        case 1:
                            StartQuizFlow();
                            break;
                        case 2:
                            MyStatsFlow();
                            break;
                        case 9:
                            _currentUser = null;
                            return false;
                        case 0:
                            return true;
                    }
                }
            }
        }

        // Admin actions are now inlined in MainMenu for admin users.

        private void ManageQuizDefinitions()
        {
            while (true)
            {
                Console.Clear();
                var categories = _categoryRepo.GetAll();
                var defs = categories.SelectMany(c => _quizDefRepo.GetByCategory(c.Id)).ToList();
                PrintHeader("QUIZ DEFINITIONS");
                for (int i = 0; i < defs.Count; i++)
                {
                    var cat = _categoryRepo.GetById(defs[i].CategoryId);
                    Console.WriteLine($"{i + 1}) {defs[i].Title}  [{cat?.Name ?? "Unknown"}]  Active: {defs[i].IsActive}");
                }
                Console.WriteLine("a) Add new");
                Console.WriteLine("0) Back");

                Console.Write("Choose (number/a/0): ");
                var s = (Console.ReadLine() ?? "").Trim();
                if (s == "0") return;
                if (s.Equals("a", StringComparison.OrdinalIgnoreCase))
                {
                    Console.Write("Title: ");
                    var title = (Console.ReadLine() ?? "").Trim();
                    var cats = _categoryRepo.GetAll();
                    for (int i = 0; i < cats.Count; i++) Console.WriteLine($"{i + 1}) {cats[i].Name}");
                    var pick = ReadInt("Category: ", 1, cats.Count);
                    try
                    {
                        _admin.CreateQuizDefinition(title, cats[pick - 1].Id, _currentUser!.Id);
                        PrintStatusLine(true, "Created.");
                    }
                    catch (Exception ex)
                    {
                        PrintStatusLine(false, $"Error: {ex.Message}");
                    }
                    Pause();
                    continue;
                }

                if (int.TryParse(s, out var idx) && idx >= 1 && idx <= defs.Count)
                {
                    var def = defs[idx - 1];
                    Console.WriteLine($"1) Rename\n2) Toggle active\n3) Delete\n0) Back");
                    var action = ReadInt("Action: ", 0, 3);
                    try
                    {
                        switch (action)
                        {
                            case 1:
                                Console.Write("New title: ");
                                var newTitle = (Console.ReadLine() ?? "").Trim();
                                def.Rename(newTitle);
                                _admin.UpdateQuizDefinition(def);
                                PrintStatusLine(true, "Renamed.");
                                break;
                            case 2:
                                if (def.IsActive) def.Deactivate(); else def.Activate();
                                _admin.UpdateQuizDefinition(def);
                                PrintStatusLine(true, "Toggled active state.");
                                break;
                            case 3:
                                _admin.DeleteQuizDefinition(def.Id);
                                PrintStatusLine(true, "Deleted.");
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        PrintStatusLine(false, $"Error: {ex.Message}");
                    }

                    Pause();
                }
            }
        }

        private void CreateQuestionFlow()
        {
            Console.Clear();
            PrintHeader("CREATE QUESTION");
            var cats = _categoryRepo.GetAll();
            for (int i = 0; i < cats.Count; i++) Console.WriteLine($"{i + 1}) {cats[i].Name}");
            var pick = ReadInt("Category: ", 1, cats.Count);
            var catId = cats[pick - 1].Id;

            Console.Write("Question text: ");
            var text = (Console.ReadLine() ?? "").Trim();
            var diff = ReadInt("Difficulty (1..5): ", 1, 5);
            var points = ReadInt("Points: ", 1, 100);

            Console.Write("Number of options (>=2): ");
            var opts = ReadInt("Options: ", 2, 10);
            var list = new System.Collections.Generic.List<string>();
            for (int i = 0; i < opts; i++)
            {
                Console.Write($"Option {i + 1}: ");
                list.Add((Console.ReadLine() ?? "").Trim());
            }
            var correct = ReadInt("Correct option number: ", 1, opts);

            try
            {
                var mcq = MultipleChoiceQuestion.Create(text, catId, diff, points, list, correct);
                _admin.CreateQuestion(mcq);
                PrintStatusLine(true, "Question created.");

                // Auto-create quiz definition if category has none
                var existingDefs = _quizDefRepo.GetByCategory(catId);
                if (existingDefs.Count == 0)
                {
                    var catObj = _categoryRepo.GetById(catId);
                    var qCount = _questionRepo.GetByCategory(catId).Count;
                    var title = $"{catObj?.Name ?? "Quiz"} \u2014 {qCount} questions";
                    _admin.CreateQuizDefinition(title, catId, _currentUser!.Id);
                    PrintStatusLine(true, $"Quiz definition '{title}' auto-created.");
                }
            }
            catch (Exception ex)
            {
                PrintStatusLine(false, $"Error: {ex.Message}");
            }
            Pause();
        }

        private void ManageQuestionsFlow()
        {
            while (true)
            {
                Console.Clear();
                PrintHeader("MANAGE QUESTIONS");
                var cats = _categoryRepo.GetAll();
                for (int i = 0; i < cats.Count; i++)
                {
                    var qCount = _questionRepo.GetByCategory(cats[i].Id).Count;
                    Console.WriteLine($"{i + 1}) {cats[i].Name}  ({qCount} questions)");
                }
                Console.WriteLine("0) Back");

                var pick = ReadInt("Select category: ", 0, cats.Count);
                if (pick == 0) return;

                var catId = cats[pick - 1].Id;
                var catName = cats[pick - 1].Name;

                while (true)
                {
                    Console.Clear();
                    var questions = _questionRepo.GetByCategory(catId);
                    PrintHeader($"QUESTIONS \u2014 {catName} ({questions.Count})");

                    if (questions.Count == 0)
                    {
                        Console.WriteLine("No questions in this category.");
                        Pause();
                        break;
                    }

                    for (int i = 0; i < questions.Count; i++)
                    {
                        var q = questions[i];
                        var label = q.Text.Length > 50 ? q.Text.Substring(0, 50) + "..." : q.Text;
                        Console.WriteLine($"{i + 1}) {label}  [diff:{q.Difficulty} pts:{q.Points}]");
                    }
                    Console.WriteLine("0) Back");

                    var qPick = ReadInt("Select question to delete (0 to back): ", 0, questions.Count);
                    if (qPick == 0) break;

                    var selected = questions[qPick - 1];
                    Console.WriteLine();
                    Console.WriteLine($"Question: {selected.Text}");
                    if (selected is MultipleChoiceQuestion mcq)
                    {
                        for (int i = 0; i < mcq.Options.Count; i++)
                        {
                            var mark = mcq.Options[i].Id == mcq.CorrectOptionId ? " \u2190 correct" : "";
                            Console.WriteLine($"  {(char)('A' + i)}) {mcq.Options[i].Text}{mark}");
                        }
                    }

                    Console.Write("Delete this question? (y/n): ");
                    var confirm = (Console.ReadLine() ?? "").Trim();
                    if (!confirm.Equals("y", StringComparison.OrdinalIgnoreCase))
                    {
                        PrintStatusLine(false, "Cancelled.");
                        Pause();
                        continue;
                    }

                    try
                    {
                        _admin.DeleteQuestion(selected.Id);
                        PrintStatusLine(true, "Question deleted.");

                        // Update quiz count in display — the quiz adapts dynamically
                        var remaining = _questionRepo.GetByCategory(catId).Count;
                        Console.WriteLine($"Questions remaining in '{catName}': {remaining}");
                        if (remaining < 1)
                        {
                            PrintStatusLine(false, "No questions left. Quiz will not be available until questions are added.");
                        }
                        else
                        {
                            var usedCount = Math.Min(11, remaining);
                            Console.WriteLine($"Quizzes in this category will now use {usedCount} questions.");
                        }
                    }
                    catch (Exception ex)
                    {
                        PrintStatusLine(false, $"Error: {ex.Message}");
                    }
                    Pause();
                }
            }
        }

        private void StartQuizFlow()
        {
            var categories = _categoryRepo.GetAll();
            var defs = categories
                .SelectMany(c => _quizDefRepo.GetByCategory(c.Id))
                .Where(d => d.IsActive)
                .ToList();

            Console.Clear();
            if (defs.Count == 0)
            {
                PrintStatusLine(false, "No active quizzes.");
                Pause();
                return;
            }

            PrintHeader("AVAILABLE QUIZZES");
            for (int i = 0; i < defs.Count; i++)
            {
                var cat = _categoryRepo.GetById(defs[i].CategoryId);
                var catName = cat?.Name ?? "Unknown";
                var qAvail = _questionRepo.GetByCategory(defs[i].CategoryId).Count;
                var qUsed = Math.Min(11, qAvail);
                Console.WriteLine($"{i + 1}) {defs[i].Title}  [{catName}]  ({qUsed} questions)");
            }
            Console.WriteLine("0) Back");

            var pick = ReadInt("Choose quiz: ", 0, defs.Count);
            if (pick == 0) return;

            var def = defs[pick - 1];

            QuizAttempt attempt;
            try
            {
                attempt = _quiz.StartNewAttempt(_currentUser!.Id, def.CategoryId, def.Id);
            }
            catch (Exception ex)
            {
                PrintStatusLine(false, $"Cannot start quiz: {ex.Message}");
                Pause();
                return;
            }

            RunAttempt(attempt);

            try
            {
                _quiz.FinishAttempt(attempt.Id);
            }
            catch (Exception ex)
            {
                PrintStatusLine(false, $"Finish error: {ex.Message}");
            }

            var finished = _attemptRepo.GetById(attempt.Id);
            if (finished != null)
            {
                while (true)
                {
                    Console.Clear();
                    PrintHeader("QUIZ FINISHED");
                    var correctCount = finished.Answers.Count(a => a.IsCorrect);
                    var totalCount = finished.QuestionIds.Count;
                    var percent = finished.MaxScore == 0 ? 0 : (100.0 * finished.Score / finished.MaxScore);
                    PrintStatusLine(true, $"Result: {correctCount}/{totalCount} correct");
                    PrintStatusLine(true, $"Total score: {finished.Score}/{finished.MaxScore} ({percent:F1}%)");
                    Console.WriteLine();
                    Console.WriteLine("1) Review answers");
                    Console.WriteLine("0) Back");
                    var choice = ReadInt("Choose: ", 0, 1);
                    if (choice == 0) break;

                    Console.Clear();
                    ShowDetailedAnswerReview(finished);
                    Pause();
                }
            }
        }

        private void RunAttempt(QuizAttempt attempt)
        {
            Console.Clear();
            PrintHeader("QUIZ IN PROGRESS");
            Console.WriteLine($"Attempt: {attempt.Id}");
            Console.WriteLine($"Questions: {attempt.QuestionIds.Count}    Max score: {attempt.MaxScore}\n");

            int qnum = 0;
            foreach (var qId in attempt.QuestionIds)
            {
                qnum++;
                var q = _questionRepo.GetById(qId);
                if (q == null) continue;

                PrintSeparator();
                Console.WriteLine($"Q{qnum}: {q.Text}   (+{q.Points})\n");

                if (q is MultipleChoiceQuestion mcq)
                {
                    for (int i = 0; i < mcq.Options.Count; i++)
                        Console.WriteLine($"  {i + 1}) {mcq.Options[i].Text}");
                    Console.WriteLine("  0) Skip");

                    var ansNum = ReadInt("Your answer: ", 0, mcq.Options.Count);

                    if (ansNum == 0)
                    {
                        PrintStatusLine(false, "Skipped.");
                    }
                    else
                    {
                        var ans = ansNum.ToString();
                        var preview = mcq.CheckAnswer(ans);
                        if (preview)
                            PrintStatusLine(true, "Correct!");
                        else
                            PrintStatusLine(false, "Wrong!");

                        _quiz.SubmitAnswer(attempt.Id, q.Id, ans);
                    }
                }
                else
                {
                    Console.WriteLine("  (Enter empty or 'skip' to skip)");
                    Console.Write("Your answer: ");
                    var ans = (Console.ReadLine() ?? "").Trim();

                    if (ans.Length == 0 || ans.Equals("skip", StringComparison.OrdinalIgnoreCase))
                    {
                        PrintStatusLine(false, "Skipped.");
                    }
                    else
                    {
                        var preview = q.CheckAnswer(ans);
                        if (preview)
                            PrintStatusLine(true, "Correct!");
                        else
                            PrintStatusLine(false, "Wrong!");

                        _quiz.SubmitAnswer(attempt.Id, q.Id, ans);
                    }
                }
            }
        }

        private void MyAttemptsFlow()
        {
            Console.Clear();
            var list = _attemptRepo.GetByUser(_currentUser!.Id)
                .OrderByDescending(a => a.StartedAt)
                .ToList();

            if (list.Count == 0)
            {
                PrintStatusLine(false, "No attempts yet.");
                Pause();
                return;
            }

            while (true)
            {
                Console.Clear();
                PrintHeader("MY ATTEMPTS");
                for (int i = 0; i < list.Count; i++)
                {
                    var attemptItem = list[i];
                    var displayType = !string.IsNullOrEmpty(attemptItem.QuizDefinitionTitle)
                        ? attemptItem.QuizDefinitionTitle
                        : (!string.IsNullOrEmpty(attemptItem.CategoryName)
                            ? attemptItem.CategoryName
                            : _categoryRepo.GetById(attemptItem.CategoryId)?.Name ?? "Unknown");
                    var status = attemptItem.IsFinished ? "Finished" : "In progress";
                    Console.WriteLine($"{i + 1}) {attemptItem.StartedAt:u}  [{displayType}]  {attemptItem.Score}/{attemptItem.MaxScore}  ({status})");
                }
                Console.WriteLine("0) Back");

                var pick = ReadInt("Open attempt: ", 0, list.Count);
                if (pick == 0) return;

                var fresh = _attemptRepo.GetById(list[pick - 1].Id);
                if (fresh != null)
                {
                    while (true)
                    {
                        Console.Clear();
                        ShowAttemptDetails(fresh);
                        Console.WriteLine();
                        Console.WriteLine("1) Review full answers");
                        Console.WriteLine("2) Delete this attempt");
                        Console.WriteLine("0) Back");
                        var action = ReadInt("Choose: ", 0, 2);
                        if (action == 0) break;
                        if (action == 1)
                        {
                            Console.Clear();
                            ShowDetailedAnswerReview(fresh);
                            Pause();
                            continue;
                        }
                        if (action == 2)
                        {
                            Console.Write("Are you sure you want to delete this attempt? (y/n): ");
                            var confirm = (Console.ReadLine() ?? "").Trim();
                            if (!confirm.Equals("y", StringComparison.OrdinalIgnoreCase))
                            {
                                PrintStatusLine(false, "Deletion cancelled.");
                                Pause();
                                continue;
                            }
                            try
                            {
                                _attemptRepo.Delete(fresh.Id);
                                list.RemoveAt(pick - 1);
                                PrintStatusLine(true, "Attempt deleted.");
                                if (list.Count == 0)
                                {
                                    Pause();
                                    return;
                                }
                            }
                            catch (Exception ex)
                            {
                                PrintStatusLine(false, $"Error: {ex.Message}");
                            }
                            Pause();
                            break;
                        }
                    }
                }
            }
        }

        private void MyStatsFlow()
        {
            while (true)
            {
                Console.Clear();
                var avg = _stats.GetAverage(_currentUser!.Id);
                var best = _stats.GetBest(_currentUser!.Id);
                var history = _stats.GetHistory(_currentUser!.Id);
                var (totalCorrect, totalWrong, totalUnanswered) = _stats.GetAnswerBreakdown(_currentUser!.Id);
                var finishedCount = history.Count(a => a.IsFinished);
                var totalQuestions = totalCorrect + totalWrong + totalUnanswered;
                var original = Console.ForegroundColor;

                PrintHeader($"STATISTICS \u2014 {_currentUser!.Login}");
                Console.WriteLine();

                var boxW = 54;

                // --- Overview section ---
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.Write("  \u250C\u2500 Overview ");
                    Console.WriteLine(new string('\u2500', boxW - 5 - "Overview".Length) + "\u2510");
                Console.ForegroundColor = original;
                var line1 = $"Completed quizzes:      {finishedCount}";
                var line2 = $"Total attempts:         {history.Count}";
                var line3 = $"Overall average score:  {avg:F2}";
                Console.WriteLine($"  \u2502  {line1.PadRight(boxW - 4)}\u2502");
                Console.WriteLine($"  \u2502  {line2.PadRight(boxW - 4)}\u2502");
                Console.WriteLine($"  \u2502  {line3.PadRight(boxW - 4)}\u2502");
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
                Console.ForegroundColor = original;
                Console.WriteLine();

                // --- Answers breakdown section ---
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("  \u250C\u2500 Answers Breakdown ");
                Console.WriteLine(new string('\u2500', boxW - 5 - "Answers Breakdown".Length) + "\u2510");
                Console.ForegroundColor = original;

                var qLine = $"Total questions:  {totalQuestions}";
                Console.WriteLine($"  \u2502  {qLine.PadRight(boxW - 4)}\u2502");

                var correctStr = $"\u2714 Correct: {totalCorrect}";
                var wrongStr = $"\u2718 Wrong: {totalWrong}";
                var skipStr = $"? Skip: {totalUnanswered}";
                // Build the colored line with exact padding
                var breakdownContent = $"{correctStr,-16}{wrongStr,-14}{skipStr}";
                var breakdownPad = boxW - 4 - breakdownContent.Length;
                Console.Write("  \u2502  ");
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write($"{correctStr,-16}");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write($"{wrongStr,-14}");
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.Write(skipStr);
                Console.ForegroundColor = original;
                Console.WriteLine(new string(' ', Math.Max(0, breakdownPad)) + "\u2502");

                if (totalQuestions > 0)
                {
                    var correctPct = 100.0 * totalCorrect / totalQuestions;
                    var pctStr = $"{correctPct:F1}%";
                    var prefix = $"Accuracy: {pctStr} ";
                    var barWidth = boxW - 4 - prefix.Length;
                    var filled = barWidth > 0 ? (int)Math.Round(correctPct / 100.0 * barWidth) : 0;
                    var empty = barWidth > 0 ? barWidth - filled : 0;

                    Console.Write("  \u2502  ");
                    Console.Write($"Accuracy: {pctStr} ");
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write(new string('\u2588', filled));
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write(new string('\u2591', empty));
                    Console.ForegroundColor = original;
                    Console.WriteLine("\u2502");
                }

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
                Console.ForegroundColor = original;
                Console.WriteLine();

                // --- Best attempt section ---
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("  \u250C\u2500 Best Attempt ");
                Console.WriteLine(new string('\u2500', boxW - 5 - "Best Attempt".Length) + "\u2510");
                Console.ForegroundColor = original;
                if (best != null)
                {
                    var catName = string.IsNullOrEmpty(best.CategoryName) ? "Unknown" : best.CategoryName;
                    var bestPct = best.MaxScore == 0 ? 0 : (100.0 * best.Score / best.MaxScore);
                    var s1 = $"\u2605 Score:     {best.Score}/{best.MaxScore} ({bestPct:F1}%)";
                    var s2 = $"  Category:  {catName}";
                    var s3 = $"  Date:      {best.StartedAt:u}";
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.WriteLine($"  \u2502  {s1.PadRight(boxW - 4)}\u2502");
                    Console.WriteLine($"  \u2502  {s2.PadRight(boxW - 4)}\u2502");
                    Console.WriteLine($"  \u2502  {s3.PadRight(boxW - 4)}\u2502");
                    Console.ForegroundColor = original;
                }
                else
                {
                    var noAtt = "No attempts yet.";
                    Console.WriteLine($"  \u2502  {noAtt.PadRight(boxW - 4)}\u2502");
                }
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
                Console.ForegroundColor = original;

                Console.WriteLine();
                PrintSeparator();
                Console.WriteLine();
                Console.WriteLine("  1) My attempts");
                Console.WriteLine("  0) Back");
                Console.WriteLine();

                var choice = ReadInt("  Choose: ", 0, 1);
                if (choice == 0) return;
                if (choice == 1) MyAttemptsFlow();
            }
        }

        private void ShowDetailedAnswerReview(QuizAttempt attempt)
        {
            var original = Console.ForegroundColor;
            var cat = _categoryRepo.GetById(attempt.CategoryId);
            var typeName = !string.IsNullOrEmpty(attempt.QuizDefinitionTitle) ? attempt.QuizDefinitionTitle : (!string.IsNullOrEmpty(attempt.CategoryName) ? attempt.CategoryName : cat?.Name ?? "Unknown");
            var catName = !string.IsNullOrEmpty(attempt.CategoryName) ? attempt.CategoryName : cat?.Name ?? "Unknown";

            var correctCount = attempt.Answers.Count(a => a.IsCorrect);
            var wrongCount = attempt.Answers.Count(a => !a.IsCorrect);
            var skippedCount = attempt.QuestionIds.Count - attempt.Answers.Count;
            var scorePct = attempt.MaxScore == 0 ? 0 : (100.0 * attempt.Score / attempt.MaxScore);

            var boxW = 60;

            // ─── Title bar ───
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  \u250C" + new string('\u2500', boxW - 2) + "\u2510");
            Console.ForegroundColor = original;
            var titleText = $"\u2736  ANSWER REVIEW: {typeName}";
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write("  \u2502");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  {titleText}".PadRight(boxW - 2));
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("\u2502");
            Console.WriteLine("  \u251C" + new string('\u2500', boxW - 2) + "\u2524");
            Console.ForegroundColor = original;

            // ─── Info rows ───
            var infoLines = new[]
            {
                $"Category:    {catName}",
                $"Date:        {attempt.StartedAt:u}",
                $"Questions:   {attempt.QuestionIds.Count}"
            };
            foreach (var line in infoLines)
            {
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.Write("  \u2502");
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write($"  {line}".PadRight(boxW - 2));
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.WriteLine("\u2502");
            }

            // ─── Separator ───
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  \u251C" + new string('\u2500', boxW - 2) + "\u2524");
            Console.ForegroundColor = original;

            // ─── Score row ───
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write("  \u2502");
            Console.ForegroundColor = ConsoleColor.White;
            var scoreText = $"  Score: {attempt.Score}/{attempt.MaxScore} ({scorePct:F1}%)";
            Console.Write(scoreText.PadRight(boxW - 2));
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("\u2502");

            // ─── Correct / Wrong / Skipped row ───
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write("  \u2502  ");
            Console.ForegroundColor = ConsoleColor.Green;
            var cTag = $"\u2714 {correctCount} correct";
            Console.Write($"{cTag,-18}");
            Console.ForegroundColor = ConsoleColor.Red;
            var wTag = $"\u2718 {wrongCount} wrong";
            Console.Write($"{wTag,-16}");
            Console.ForegroundColor = ConsoleColor.Yellow;
            var sTag = $"\u25CB {skippedCount} skipped";
            Console.Write(sTag);
            var tagPad = boxW - 2 - 2 - 18 - 16 - sTag.Length;
            Console.ForegroundColor = original;
            Console.Write(new string(' ', Math.Max(0, tagPad)));
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("\u2502");

            // ─── Accuracy bar ───
            if (attempt.MaxScore > 0)
            {
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.Write("  \u2502  ");
                Console.ForegroundColor = ConsoleColor.Gray;
                var accLabel = $"Accuracy: {scorePct:F1}% ";
                Console.Write(accLabel);
                var barWidth = boxW - 4 - accLabel.Length;
                var filled = barWidth > 0 ? (int)Math.Round(scorePct / 100.0 * barWidth) : 0;
                var emptyBar = barWidth > 0 ? barWidth - filled : 0;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write(new string('\u2588', filled));
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write(new string('\u2591', emptyBar));
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.WriteLine("\u2502");
            }

            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
            Console.ForegroundColor = original;
            Console.WriteLine();

            // ═══ Questions detail ═══
            int qnum = 0;
            foreach (var qId in attempt.QuestionIds)
            {
                qnum++;
                var q = _questionRepo.GetById(qId);
                if (q == null) continue;

                var ans = attempt.Answers.FirstOrDefault(a => a.QuestionId == qId);
                var isCorrect = ans?.IsCorrect == true;
                var statusColor = ans == null ? ConsoleColor.Yellow : (isCorrect ? ConsoleColor.Green : ConsoleColor.Red);
                var marker = ans == null ? "\u25CB" : (isCorrect ? "\u2714" : "\u2718");
                var statusLabel = ans == null ? "SKIPPED" : (isCorrect ? "CORRECT" : "WRONG");

                // Question box top
                Console.ForegroundColor = statusColor;
                Console.WriteLine("  \u250C" + new string('\u2500', boxW - 2) + "\u2510");

                // Question header: [marker] Q#  (+points)  STATUS
                Console.Write("  \u2502 ");
                Console.ForegroundColor = ConsoleColor.White;
                var qHeader = $"Q{qnum}";
                Console.Write(qHeader);
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write($"  (+{q.Points} pts)");
                var headerUsed = 1 + qHeader.Length + 2 + $"(+{q.Points} pts)".Length;
                var statusPad = boxW - 2 - headerUsed - statusLabel.Length - 3;
                Console.Write(new string(' ', Math.Max(1, statusPad)));
                Console.ForegroundColor = statusColor;
                Console.Write($"[{marker}] {statusLabel}");
                Console.Write(new string(' ', Math.Max(0, boxW - 2 - headerUsed - Math.Max(1, statusPad) - statusLabel.Length - 3)));
                Console.ForegroundColor = statusColor;
                Console.WriteLine("\u2502");

                // Separator
                Console.WriteLine("  \u251C" + new string('\u2500', boxW - 2) + "\u2524");

                // Question text (word-wrapped)
                var questionLines = WrapText(q.Text, boxW - 6);
                foreach (var ql in questionLines)
                {
                    Console.ForegroundColor = statusColor;
                    Console.Write("  \u2502  ");
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write(ql.PadRight(boxW - 4));
                    Console.ForegroundColor = statusColor;
                    Console.WriteLine("\u2502");
                }

                // Empty line
                Console.ForegroundColor = statusColor;
                Console.Write("  \u2502");
                Console.Write(new string(' ', boxW - 2));
                Console.WriteLine("\u2502");

                if (q is MultipleChoiceQuestion mcq)
                {
                    for (int i = 0; i < mcq.Options.Count; i++)
                    {
                        var opt = mcq.Options[i];
                        var isGiven = ans != null && int.TryParse(ans.GivenAnswer, out int n) && n == i + 1;
                        var isCorrectOpt = opt.Id == mcq.CorrectOptionId;

                        Console.ForegroundColor = statusColor;
                        Console.Write("  \u2502  ");

                        string optPrefix;
                        string optSuffix = "";
                        if (isGiven && isCorrectOpt)
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            optPrefix = "  \u25BA ";
                            optSuffix = "  \u2714 your answer (correct)";
                        }
                        else if (isGiven)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            optPrefix = "  \u25BA ";
                            optSuffix = "  \u2718 your answer";
                        }
                        else if (isCorrectOpt)
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            optPrefix = "    ";
                            optSuffix = "  \u2190 correct";
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.DarkGray;
                            optPrefix = "    ";
                        }

                        var optText = $"{optPrefix}{(char)('A' + i)}) {opt.Text}{optSuffix}";
                        var optContentW = boxW - 4;
                        if (optText.Length > optContentW)
                            optText = optText.Substring(0, optContentW);
                        Console.Write(optText.PadRight(optContentW));
                        Console.ForegroundColor = statusColor;
                        Console.WriteLine("\u2502");
                    }
                }
                else
                {
                    Console.ForegroundColor = statusColor;
                    Console.Write("  \u2502  ");
                    Console.ForegroundColor = ConsoleColor.Gray;
                    var yourAns = $"Your answer: {ans?.GivenAnswer ?? "(no answer)"}";
                    Console.Write(yourAns.PadRight(boxW - 4));
                    Console.ForegroundColor = statusColor;
                    Console.WriteLine("\u2502");
                }

                // Points row
                Console.ForegroundColor = statusColor;
                Console.Write("  \u2502");
                Console.Write(new string(' ', boxW - 2));
                Console.WriteLine("\u2502");
                Console.Write("  \u2502  ");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                var ptsText = $"Points earned: {ans?.EarnedPoints ?? 0}/{q.Points}";
                Console.Write(ptsText.PadRight(boxW - 4));
                Console.ForegroundColor = statusColor;
                Console.WriteLine("\u2502");

                // Bottom
                Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
                Console.ForegroundColor = original;
                Console.WriteLine();
            }
        }

        private static System.Collections.Generic.List<string> WrapText(string text, int maxWidth)
        {
            var lines = new System.Collections.Generic.List<string>();
            if (string.IsNullOrEmpty(text) || maxWidth <= 0)
            {
                lines.Add(text ?? "");
                return lines;
            }

            var words = text.Split(' ');
            var current = "";
            foreach (var word in words)
            {
                if (current.Length == 0)
                {
                    current = word;
                }
                else if (current.Length + 1 + word.Length <= maxWidth)
                {
                    current += " " + word;
                }
                else
                {
                    lines.Add(current);
                    current = word;
                }
            }
            if (current.Length > 0)
                lines.Add(current);
            if (lines.Count == 0)
                lines.Add("");
            return lines;
        }

        private void ShowAttemptDetails(QuizAttempt attempt)
        {
            PrintHeader("ATTEMPT DETAILS");
            var original = Console.ForegroundColor;
            var cat = _categoryRepo.GetById(attempt.CategoryId);
            var typeName = !string.IsNullOrEmpty(attempt.QuizDefinitionTitle) ? attempt.QuizDefinitionTitle : (!string.IsNullOrEmpty(attempt.CategoryName) ? attempt.CategoryName : cat?.Name ?? "Unknown");
            var catName = !string.IsNullOrEmpty(attempt.CategoryName) ? attempt.CategoryName : cat?.Name ?? "Unknown";

            var correctTotal = attempt.Answers.Count(a => a.IsCorrect);
            var wrongTotal = attempt.Answers.Count(a => !a.IsCorrect);
            var scorePct = attempt.MaxScore == 0 ? 0 : (100.0 * attempt.Score / attempt.MaxScore);

            var boxW = 54;

            // --- Info section ---
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("  \u250C\u2500 Info ");
            Console.WriteLine(new string('\u2500', boxW - 5 - "Info".Length) + "\u2510");
            Console.ForegroundColor = original;
            var i1 = $"Category:   {catName}";
            var i2 = $"Quiz type:  {typeName}";
            var i3 = $"Started:    {attempt.StartedAt:u}";
            var i4 = $"Finished:   {(attempt.FinishedAt?.ToString("u") ?? "-")}";
            Console.WriteLine($"  \u2502  {i1.PadRight(boxW - 4)}\u2502");
            Console.WriteLine($"  \u2502  {i2.PadRight(boxW - 4)}\u2502");
            Console.WriteLine($"  \u2502  {i3.PadRight(boxW - 4)}\u2502");
            Console.WriteLine($"  \u2502  {i4.PadRight(boxW - 4)}\u2502");
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
            Console.ForegroundColor = original;
            Console.WriteLine();

            // --- Result section ---
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("  \u250C\u2500 Result ");
            Console.WriteLine(new string('\u2500', boxW - 5 - "Result".Length) + "\u2510");
            Console.ForegroundColor = original;

            var r1 = $"Score: {attempt.Score}/{attempt.MaxScore} ({scorePct:F1}%)";
            Console.WriteLine($"  \u2502  {r1.PadRight(boxW - 4)}\u2502");

            var cStr = $"\u2714 Correct: {correctTotal}";
            var wStr = $"\u2718 Wrong: {wrongTotal}";
            var tStr = $"Total: {attempt.QuestionIds.Count}";
            var resultContent = $"{cStr,-18}{wStr,-16}{tStr}";
            var resultPad = boxW - 4 - resultContent.Length;
            Console.Write("  \u2502  ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"{cStr,-18}");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"{wStr,-16}");
            Console.ForegroundColor = original;
            Console.Write(tStr);
            Console.WriteLine(new string(' ', Math.Max(0, resultPad)) + "\u2502");

            if (attempt.MaxScore > 0)
            {
                var correctPct = scorePct;
                var pctStr = $"{correctPct:F1}%";
                var prefix = $"Accuracy: {pctStr} ";
                var barWidth = boxW - 4 - prefix.Length;
                var filled = barWidth > 0 ? (int)Math.Round(correctPct / 100.0 * barWidth) : 0;
                var empty = barWidth > 0 ? barWidth - filled : 0;

                Console.Write("  \u2502  ");
                Console.Write(prefix);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write(new string('\u2588', filled));
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write(new string('\u2591', empty));
                Console.ForegroundColor = original;
                Console.WriteLine("\u2502");
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("  \u2514" + new string('\u2500', boxW - 2) + "\u2518");
            Console.ForegroundColor = original;
        }

        private void ManageUsersFlow()
        {
            while (true)
            {
                Console.Clear();
                PrintHeader("USERS");
                var users = _admin.GetAllUsers();
                for (int i = 0; i < users.Count; i++)
                {
                    Console.WriteLine($"{i + 1}) {users[i].Login}  [{users[i].Role}]  Registered: {users[i].RegisteredAt:u}");
                }
                Console.WriteLine("0) Back");
                var pick = ReadInt("Select user to view details (0 to back): ", 0, Math.Max(0, users.Count));
                if (pick == 0) return;
                var u = users[pick - 1];
                Console.Clear();
                PrintHeader($"USER: {u.Login}");
                Console.WriteLine($"Login: {u.Login}");
                Console.WriteLine($"Id: {u.Id}");
                Console.WriteLine($"Role: {u.Role}");
                Console.WriteLine($"Registered: {u.RegisteredAt:u}");
                Pause();
            }
        }

        private void AllUsersStatsFlow()
        {
            Console.Clear();
            var allStats = _stats.GetAllUsersStatistics();
            PrintHeader("ALL USERS STATISTICS");

            if (allStats.Count == 0)
            {
                Console.WriteLine("No users found.");
                Pause();
                return;
            }

            Console.WriteLine($"{"Login",-20} {"Attempts",10} {"Avg Score",10} {"Best",12} {"Category",-20} {"Date",-20}");
            PrintSeparator();

            foreach (var s in allStats)
            {
                if (s.AttemptsCount == 0)
                {
                    Console.WriteLine($"{s.Login,-20} {0,10} {"-",10} {"-",12} {"-",-20} {"-",-20}");
                }
                else
                {
                    var bestScore = s.BestAttempt != null ? $"{s.BestAttempt.Score}/{s.BestAttempt.MaxScore}" : "-";
                    var bestCat = s.BestAttempt != null && !string.IsNullOrEmpty(s.BestAttempt.CategoryName) ? s.BestAttempt.CategoryName : "-";
                    var bestDate = s.BestAttempt?.StartedAt.ToString("u") ?? "-";
                    Console.WriteLine($"{s.Login,-20} {s.AttemptsCount,10} {s.AverageScore,10:F2} {bestScore,12} {bestCat,-20} {bestDate,-20}");
                }
            }

            Console.WriteLine();
            Pause();
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                var s = (Console.ReadLine() ?? "").Trim();

                if (int.TryParse(s, out var n) && n >= min && n <= max)
                    return n;

                Console.WriteLine($"Enter number from {min} to {max}.");
            }
        }

        private static void Pause()
        {
            Console.WriteLine("\nPress 0 to go back...");
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.KeyChar == '0') return;
            }
        }

        // UI helpers
        private static void PrintSeparator() => Console.WriteLine(new string('-', 60));

        private static void PrintHeader(string title)
        {
            var inner = $"  {title}  ";
            var remaining = 60 - inner.Length;
            var left = remaining / 2;
            var right = remaining - left;
            Console.WriteLine(new string('=', left) + inner + new string('=', right));
        }

        private static void PrintAdminHeader(string title)
        {
            var original = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Yellow;
            var inner = $"  \u2605  {title}  \u2605  ";
            var remaining = 60 - inner.Length;
            var left = remaining / 2;
            var right = remaining - left;
            Console.WriteLine(new string('*', left) + inner + new string('*', right));
            Console.ForegroundColor = original;
        }

        private static void PrintStatusLine(bool success, string message)
        {
            var original = Console.ForegroundColor;
            Console.ForegroundColor = success ? ConsoleColor.Green : ConsoleColor.Red;
            var symbol = success ? '\u2714' : '\u2718';
            Console.WriteLine($"[{symbol}] {message}");
            Console.ForegroundColor = original;
        }

        private static void PrintResult(bool? isCorrect, int earned, int total)
        {
            var original = Console.ForegroundColor;
            string symbol;
            if (isCorrect == true)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                symbol = "✔";
            }
            else if (isCorrect == false)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                symbol = "✖";
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                symbol = "?";
            }

            Console.WriteLine($"Result: {symbol}   Points: {earned}/{total}");
            Console.ForegroundColor = original;
        }
    }
}
