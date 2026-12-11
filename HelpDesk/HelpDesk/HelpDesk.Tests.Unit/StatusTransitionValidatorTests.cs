using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class StatusTransitionValidatorTests
    {
        /// <summary>
        /// Проверяет ключевые пары матрицы переходов: разрешённые переходы
        /// должны возвращать true, а запрещённые — false.
        /// </summary>
        /// <param name="from">Исходный статус заявки.</param>
        /// <param name="to">Целевой статус заявки.</param>
        /// <param name="expected">Ожидаемый результат проверки перехода.</param>
        [Theory]
        [InlineData(Status.New, Status.InProgress, true)]
        [InlineData(Status.New, Status.Cancelled, true)]
        [InlineData(Status.InProgress, Status.Resolved, true)]
        [InlineData(Status.InProgress, Status.Cancelled, true)]
        [InlineData(Status.Resolved, Status.Closed, true)]
        [InlineData(Status.New, Status.Closed, false)]
        [InlineData(Status.Closed, Status.InProgress, false)]
        public void IsTransitionAllowed_MatrixCases_ReturnsExpectedResult(
            Status from,
            Status to,
            bool expected)
        {
            // Arrange
            var validator = new StatusTransitionValidator();

            // Act
            bool actual = validator.IsTransitionAllowed(from, to);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Проверяет, что переход заявки в тот же самый статус запрещён
        /// для всех статусов жизненного цикла.
        /// </summary>
        /// <param name="status">Статус, который проверяется как исходный и целевой.</param>
        [Theory]
        [InlineData(Status.New)]
        [InlineData(Status.InProgress)]
        [InlineData(Status.Resolved)]
        [InlineData(Status.Closed)]
        [InlineData(Status.Cancelled)]
        public void IsTransitionAllowed_SameStatus_ReturnsFalse(Status status)
        {
            // Arrange
            var validator = new StatusTransitionValidator();

            // Act
            bool actual = validator.IsTransitionAllowed(status, status);

            // Assert
            Assert.False(actual);
        }
    }
}