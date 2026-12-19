using System;
using pis1;
using Xunit;

namespace pis1.Tests
{
    public class ExchangerTests
    {
        private static readonly DateTime Date = new DateTime(2026, 2, 1);


        [Fact]
        public void Constructor_SetsNameAndOwnCourse()
        {
            var ex = new Exchanger("RUB", "USD", Date, "Сбер", 90.5);

            Assert.Equal("Сбер", ex.Name);
            Assert.Equal(90.5, ex.OwnCourse);
            Assert.Equal("RUB", ex.From);
            Assert.Equal("USD", ex.To);
            Assert.True(ex.IsActive);
        }

        [Fact]
        public void Exchanger_IsSubclassOfRate()
        {
            var ex = new Exchanger("RUB", "USD", Date, "Сбёр", 90);

            Assert.IsAssignableFrom<Rate>(ex);
        }


        [Theory]
        [InlineData(90.0, 100.0, "RUB", "USD", 1.1111111111)]
        [InlineData(90.0, 100.0, "USD", "RUB", 9000.0)]
        public void Convert_DirectAndReverse(double course, double amount,
                                                string from, string to, double expected)
        {
            var ex = new Exchanger("RUB", "USD", Date, "Тест", course);

            Assert.Equal(expected, ex.Convert(amount, from, to), 8);
        }


        [Fact]
        public void Convert_WrongPair_ThrowsWithOwnMessage()
        {
            var ex = new Exchanger("RUB", "USD", Date, "Тест", 90);

            var exc = Assert.Throws<Exception>(() => ex.Convert(100, "EUR", "USD"));

            Assert.Contains("EUR->USD", exc.Message);
        }


        [Fact]
        public void Convert_ChangingOwnCourse_AffectsResult()
        {
            var ex = new Exchanger("RUB", "USD", Date, "Тест", 90);
            ex.OwnCourse = 100;

            Assert.Equal(1, ex.Convert(100, "RUB", "USD"), 10);
        }


        [Fact]
        public void ToString_Active_ContainsNameAndCourse()
        {
            var ex = new Exchanger("RUB", "USD", new DateTime(2026, 2, 1), "Сбёр", 90.5);

            var s = ex.toString();

            Assert.StartsWith("[Сбёр]", s);
            Assert.Contains("[АКТИВЕН]", s);
            Assert.DoesNotContain("НЕАКТИВЕН", s);
        }

        [Fact]
        public void ToString_Inactive_ShowsStatus()
        {
            var ex = new Exchanger("RUB", "USD", Date, "Тест", 90, isActive: false);

            Assert.Contains("НЕАКТИВЕН", ex.toString());
        }
    }
}