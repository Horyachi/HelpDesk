using System;
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class SlaCalculatorTests
    {
        /// <summary>
        /// Проверяет, что для каждого известного приоритета срок SLA
        /// равен времени создания заявки плюс нормативное количество часов.
        /// </summary>
        /// <param name="priority">Проверяемый приоритет заявки.</param>
        /// <param name="expectedHours">Ожидаемое количество часов по нормативу.</param>
        [Theory]
        [InlineData(Priority.Critical, 4)]
        [InlineData(Priority.High, 8)]
        [InlineData(Priority.Normal, 24)]
        [InlineData(Priority.Low, 72)]
        public void CalculateSlaDeadline_AllPriorities_AddsExpectedHours(
            Priority priority,
            int expectedHours)
        {
            // Arrange
            var calculator = new SlaCalculator();
            var createdAt = new DateTimeOffset(2026, 5, 10, 10, 0, 0, TimeSpan.Zero);

            // Act
            var actualDeadline = calculator.CalculateSlaDeadline(createdAt, priority);

            // Assert
            Assert.Equal(createdAt.AddHours(expectedHours), actualDeadline);
        }

        /// <summary>
        /// Проверяет негативный сценарий: неизвестное значение приоритета
        /// не должно молча превращаться в срок SLA, а должно приводить
        /// к явному исключению ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void CalculateSlaDeadline_UnknownPriority_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var calculator = new SlaCalculator();
            var createdAt = new DateTimeOffset(2026, 5, 10, 10, 0, 0, TimeSpan.Zero);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                calculator.CalculateSlaDeadline(createdAt, (Priority)999));
        }
    }
}