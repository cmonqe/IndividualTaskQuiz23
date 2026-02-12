using System;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Services
{
    // Event args raised when an answer is submitted
    public class AttemptAnswerEventArgs : EventArgs
    {
        public AttemptAnswer AttemptAnswer { get; }

        public AttemptAnswerEventArgs(AttemptAnswer attemptAnswer)
        {
            AttemptAnswer = attemptAnswer ?? throw new ArgumentNullException(nameof(attemptAnswer));
        }
    }

    // Event args raised when an attempt is finished
    public class AttemptFinishedEventArgs : EventArgs
    {
        public QuizAttempt Attempt { get; }

        public AttemptFinishedEventArgs(QuizAttempt attempt)
        {
            Attempt = attempt ?? throw new ArgumentNullException(nameof(attempt));
        }
    }
}
