using System;
using System.Globalization;
using pis1;
using Xunit;

namespace pis1.Tests
{
    public class RateTests
    {

        [Fact]
        public void Constructor_UppercasesAndTrimsCurrencies()
        {
            var r = new Rate(" rub ", "usd", 90.5, new DateTime(2026, 1, 1));

            Assert.Equal("RUB", r.From);
            Assert.Equal("USD", r.To);
        }

        [Fact]
        public void Constructor_DefaultIsActiveTrue()
        {
            var r = new Rate("RUB", "USD", 90, new DateTime(2026, 1, 1));
            Assert.True(r.IsActive);
        }

        [Fact]
        public void Constructor_StoresCourseAndDate()
        {
            var date = new DateTime(2026, 3, 15);
            var r = new Rate("RUB", "USD", 92.3, date);

            Assert.Equal(92.3, r.Course);
            Assert.Equal(date, r.Date);
        }


        [Theory]
        [InlineData("RUB", "USD", "rub", "usd", true)]
        [InlineData("RUB", "USD", "RUB", "USD", true)]
        [InlineData("RUB", "USD", "usd", "rub", false)]
        [InlineData("RUB", "USD", "RUB", "EUR", false)]
        [InlineData("RUB", "USD", "eur", "usd", false)]
        public void Matches_IsCaseInsensitiveAndDirectional(
            string from, string to, string qFrom, string qTo, bool expected)
        {
            var r = new Rate(from, to, 1, new DateTime(2026, 1, 1));

            Assert.Equal(expected, r.Matches(qFrom, qTo));
        }


        [Fact]
        public void Convert_DirectDirection_DividesByCourse()
        {
            var r = new Rate("RUB", "USD", 80, new DateTime(2026, 1, 1));

            Assert.Equal(1.25, r.Convert(100, "RUB", "USD"), 10);
        }

        [Fact]
        public void Convert_DirectDirection_CaseAndSpacesIgnored()
        {
            var r = new Rate("RUB", "USD", 80, new DateTime(2026, 1, 1));

            Assert.Equal(1.25, r.Convert(100, " rub ", " usd "), 10);
        }


        [Fact]
        public void Convert_ReverseDirection_MultipliesByCourse()
        {
            var r = new Rate("RUB", "USD", 80, new DateTime(2026, 1, 1));

            Assert.Equal(8000, r.Convert(100, "USD", "RUB"), 10);
        }


        [Fact]
        public void Convert_WrongPair_Throws()
        {
            var r = new Rate("RUB", "USD", 80, new DateTime(2026, 1, 1));

            var ex = Assert.Throws<Exception>(() => r.Convert(100, "EUR", "USD"));
            Assert.Contains("ÌÂ ÔÓ‰ıÓ‰ËÚ", ex.Message);
        }


        [Fact]
        public void ToString_Active_ContainsCourseAndNoStatus()
        {
            var r = new Rate("RUB", "USD", 90.5, new DateTime(2026, 1, 1));

            var s = r.toString();

            Assert.Contains("[÷¡]", s);
            Assert.Contains("RUB", s);
            Assert.Contains("USD", s);
            Assert.Contains("90,5", s);
            Assert.DoesNotContain("Õ≈¿ “»¬≈Õ", s);
        }

        [Fact]
        public void ToString_Inactive_ShowsStatus()
        {
            var r = new Rate("RUB", "USD", 90.5, new DateTime(2026, 1, 1), isActive: false);

            Assert.Contains("Õ≈¿ “»¬≈Õ", r.toString());
        }
    }
}
