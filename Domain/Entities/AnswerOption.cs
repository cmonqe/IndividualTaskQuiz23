using System;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class AnswerOption
    {

        // ====== Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public string Text { get; private set; } = string.Empty;

        private AnswerOption() { }

        // ====== Factory method ======
        public static AnswerOption Create(string text, Guid? id = null)
        {
            text = NormalizeText(text);

            return new AnswerOption
            {
                Id = id ?? Guid.NewGuid(),
                Text = text
            };
        }

        // ====== Public domain methods ======
        public void UpdateText(string newText)
        {
            Text = NormalizeText(newText);
        }

        // ====== Private helper methods ======
        private static string NormalizeText(string text)
        {
            // Нормалізація і валідація тексту варіанту відповіді
            if (text is null)
                throw new ArgumentNullException(nameof(text));

            text = text.Trim();

            if (text.Length == 0)
                throw new ArgumentException("Answer option text cannot be empty.", nameof(text));

            return text;
        }
    }
}
