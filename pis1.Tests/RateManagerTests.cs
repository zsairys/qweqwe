using System;
using System.Globalization;
using System.IO;
using pis1;
using Xunit;

namespace pis1.Tests
{
    public class RateManagerTests : IDisposable
    {
        private readonly RateManager _manager = new RateManager();
        private readonly string _tempFile;

        public RateManagerTests()
        {
            _tempFile = Path.Combine(Path.GetTempPath(),
                $"rates_test_{Guid.NewGuid():N}.txt");
        }

        public void Dispose()
        {
            if (File.Exists(_tempFile)) File.Delete(_tempFile);
        }


        [Fact]
        public void AddCbRate_IncreasesCount()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 90, DateTime.Today));

            Assert.Equal(1, _manager.CbCount);
            Assert.Equal(0, _manager.ExchangerCount);
            Assert.False(_manager.IsEmpty());
        }

        [Fact]
        public void AddExchanger_IncreasesCount()
        {
            _manager.AddExchanger(new Exchanger("RUB", "USD", DateTime.Today, "Тест", 90));

            Assert.Equal(1, _manager.ExchangerCount);
        }

        [Fact]
        public void AddCbRate_Null_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.AddCbRate(null));
        }

        [Fact]
        public void AddExchanger_Null_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.AddExchanger(null));
        }

        [Fact]
        public void NewManager_IsEmpty()
        {
            Assert.True(_manager.IsEmpty());
        }


        [Fact]
        public void GetExchangerAt_ValidIndex_ReturnsExchanger()
        {
            var ex = new Exchanger("RUB", "USD", DateTime.Today, "Первый", 90);
            _manager.AddExchanger(ex);

            Assert.Same(ex, _manager.GetExchangerAt(0));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        [InlineData(100)]
        public void GetExchangerAt_BadIndex_ReturnsNull(int index)
        {
            Assert.Null(_manager.GetExchangerAt(index));
        }


        [Fact]
        public void FindCbRate_FindsInBothDirections()
        {
            var r = new Rate("RUB", "USD", 90, DateTime.Today);
            _manager.AddCbRate(r);

            Assert.Same(r, _manager.FindCbRate("RUB", "USD"));
            Assert.Same(r, _manager.FindCbRate("USD", "RUB"));
        }

        [Fact]
        public void FindCbRate_SkipsInactive()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 90, DateTime.Today, isActive: false));

            Assert.Null(_manager.FindCbRate("RUB", "USD"));
        }

        [Fact]
        public void FindCbRate_NoMatch_ReturnsNull()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 90, DateTime.Today));

            Assert.Null(_manager.FindCbRate("EUR", "USD"));
        }


        [Fact]
        public void Convert_WithMatchingRate_ReturnsResult()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 80, DateTime.Today));

            Assert.Equal(1.25, _manager.Convert(
                new Rate("RUB", "USD", 80, DateTime.Today), 100, "RUB", "USD"), 10);
        }

        [Fact]
        public void Convert_NullConverter_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => _manager.Convert(null, 100, "RUB", "USD"));
        }

        [Fact]
        public void Convert_InactiveRate_Throws()
        {
            var r = new Rate("RUB", "USD", 80, DateTime.Today, isActive: false);

            var ex = Assert.Throws<Exception>(
                () => _manager.Convert(r, 100, "RUB", "USD"));
            Assert.Contains("неактивен", ex.Message);
        }

        [Fact]
        public void Convert_WrongPairForConverter_Throws()
        {
            var r = new Rate("RUB", "USD", 80, DateTime.Today);

            var ex = Assert.Throws<Exception>(
                () => _manager.Convert(r, 100, "EUR", "USD"));
            Assert.Contains("работает только с парой", ex.Message);
        }


        [Fact]
        public void LoadFromFile_MissingFile_ThrowsFileNotFound()
        {
            Assert.Throws<FileNotFoundException>(
                () => _manager.LoadFromFile("нет_такого_файла.txt"));
        }

        [Fact]
        public void LoadFromFile_ValidMixedFile_LoadsBothTypes()
        {
            File.WriteAllLines(_tempFile, new[]
            {
                "# комментарий",
                "",
                "ЦБ RUB USD 90 2026.01.01 true",
                "ЦБРФ EUR RUB 100,5 2026.01.02 false",
                "\"Обменник 1\" RUB USD 91,5 2026.01.03 true",
                "\"Обменник 2\" EUR USD 1,1 2026.01.04 false",
            });

            var (cb, exch, errors) = _manager.LoadFromFile(_tempFile);

            Assert.Equal(2, cb);
            Assert.Equal(2, exch);
            Assert.Empty(errors);
            Assert.Equal(2, _manager.CbCount);
            Assert.Equal(2, _manager.ExchangerCount);
            Assert.False(_manager.GetCbRates()[1].IsActive);
            Assert.Equal("Обменник 1", _manager.GetExchangers()[0].Name);
        }

        [Fact]
        public void LoadFromFile_InvariantDecimalPoint_AlsoWorks()
        {
            File.WriteAllLines(_tempFile, new[]
            {
                "CB RUB USD 90.5 2026.01.01 true",
            });

            var (cb, _, errors) = _manager.LoadFromFile(_tempFile);

            Assert.Equal(1, cb);
            Assert.Empty(errors);
            Assert.Equal(90.5, _manager.GetCbRates()[0].Course, 10);
        }

        [Fact]
        public void LoadFromFile_BadLines_CollectErrorsAndContinue()
        {
            File.WriteAllLines(_tempFile, new[]
            {
                "ЦБ RUB USD 90 2026.01.01 true",
                "ЦБ RUB USD abc 2026.01.01 true",
                "ЦБ RUB USD 90 2026-01-01 true",
                "ЦБ RUB USD 90",
                "ЦБ RUB USD 90 2026.01.01 true лишнее",
                "\"Обменник RUB USD 90 2026.01.01 true",
            });

            var (cb, exch, errors) = _manager.LoadFromFile(_tempFile);

            Assert.Equal(1, cb);
            Assert.Equal(0, exch);
            Assert.Equal(5, errors.Count);
            Assert.All(errors, e => Assert.StartsWith("Строка", e));
        }

        [Fact]
        public void LoadFromFile_EmptyFile_LoadsNothing()
        {
            File.WriteAllText(_tempFile, "");

            var (cb, exch, errors) = _manager.LoadFromFile(_tempFile);

            Assert.Equal(0, cb);
            Assert.Equal(0, exch);
            Assert.Empty(errors);
            Assert.True(_manager.IsEmpty());
        }


        [Fact]
        public void SaveThenLoad_RoundTrip_PreservesAllData()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 90.5, new DateTime(2026, 1, 1)));
            _manager.AddCbRate(new Rate("EUR", "RUB", 105.2, new DateTime(2026, 1, 2),
                                       isActive: false));
            _manager.AddExchanger(new Exchanger("RUB", "EUR",
                new DateTime(2026, 1, 3), "Тинькофф", 95.1, isActive: true));

            _manager.SaveToFile(_tempFile);
            var loaded = new RateManager();
            loaded.LoadFromFile(_tempFile);

            Assert.Equal(2, loaded.CbCount);
            Assert.Equal(1, loaded.ExchangerCount);

            var cb = loaded.GetCbRates();
            Assert.Equal("RUB", cb[0].From);
            Assert.Equal("USD", cb[0].To);
            Assert.Equal(90.5, cb[0].Course, 10);
            Assert.Equal(new DateTime(2026, 1, 1), cb[0].Date);
            Assert.True(cb[0].IsActive);
            Assert.False(cb[1].IsActive);

            var ex = loaded.GetExchangers()[0];
            Assert.Equal("Тинькофф", ex.Name);
            Assert.Equal("RUB", ex.From);
            Assert.Equal("EUR", ex.To);
            Assert.Equal(95.1, ex.OwnCourse, 10);
            Assert.Equal(new DateTime(2026, 1, 3), ex.Date);
            Assert.True(ex.IsActive);
        }

        [Fact]
        public void SaveToFile_CreatesReadableFile()
        {
            _manager.AddCbRate(new Rate("RUB", "USD", 90.5, new DateTime(2026, 1, 1)));

            _manager.SaveToFile(_tempFile);
            var content = File.ReadAllText(_tempFile);

            Assert.Contains("#", content);
            Assert.Contains("ЦБ RUB USD 90.5 2026.01.01 true", content);
        }
    }
}
