using HeavyHaulers.Vehicle;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    public sealed class MarketPriceSystemTests
    {
        [Test]
        public void ImportedProductPriceIncludesExchangeRateAndLandedCosts()
        {
            var snapshot = new MarketPriceSnapshot
            {
                localCurrencyCode = "SDG",
                currencyRates = new[]
                {
                    new MarketCurrencyRate { currencyCode = "USD", rateType = "parallel-market-sell", localUnitsPerCurrencyUnit = 12000d }
                }
            };
            var quote = new MarketProductQuote
            {
                productId = "sample-imported-tyre",
                sourceCurrencyCode = "USD",
                exchangeRateType = "parallel-market-sell",
                sourceName = "Test supplier",
                priceUnit = "tyre",
                sourceUnitPriceMinor = 10000L,
                sourceMinorUnitsPerMajor = 100,
                shippingPercent = 10d,
                customsPercent = 15d,
                localFeesPercent = 5d,
                availabilityFactor = 1d,
                retailMarginPercent = 10d
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out long price, out string error), Is.True, error);
            Assert.That(price, Is.EqualTo(1753290L));
        }

        [Test]
        public void ProductMustSelectTheCorrectRateLaneWhenSeveralRatesExist()
        {
            var snapshot = new MarketPriceSnapshot
            {
                localCurrencyCode = "SDG",
                currencyRates = new[]
                {
                    new MarketCurrencyRate { currencyCode = "USD", rateType = "parallel-market-sell", localUnitsPerCurrencyUnit = 12000d },
                    new MarketCurrencyRate { currencyCode = "USD", rateType = "bank-sell", localUnitsPerCurrencyUnit = 9000d }
                }
            };
            var quote = new MarketProductQuote
            {
                productId = "bank-imported-part",
                sourceCurrencyCode = "USD",
                exchangeRateType = "bank-sell",
                sourceName = "Test supplier",
                priceUnit = "part",
                sourceUnitPriceMinor = 10000L,
                sourceMinorUnitsPerMajor = 100
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out long price, out string error), Is.True, error);
            Assert.That(price, Is.EqualTo(900000L));
        }

        [Test]
        public void ImportedQuoteCannotSilentlyChooseAnExchangeRateLane()
        {
            var snapshot = new MarketPriceSnapshot
            {
                localCurrencyCode = "SDG",
                currencyRates = new[]
                {
                    new MarketCurrencyRate { currencyCode = "USD", rateType = "parallel-market-sell", localUnitsPerCurrencyUnit = 12000d }
                }
            };
            var quote = new MarketProductQuote
            {
                productId = "untyped-imported-part",
                sourceCurrencyCode = "USD",
                sourceName = "Test supplier",
                priceUnit = "part",
                sourceUnitPriceMinor = 10000L,
                sourceMinorUnitsPerMajor = 100
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out _, out string error), Is.False);
            Assert.That(error, Does.Contain("explicit exchange-rate type"));
        }

        [Test]
        public void LocalCurrencyQuoteDoesNotRequireAnExchangeRate()
        {
            var snapshot = new MarketPriceSnapshot { localCurrencyCode = "SDG" };
            var quote = new MarketProductQuote
            {
                productId = "local-service",
                sourceCurrencyCode = "SDG",
                sourceName = "Test local supplier",
                priceUnit = "service",
                sourceUnitPriceMinor = 2500L,
                sourceMinorUnitsPerMajor = 1,
                retailMarginPercent = 0d
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out long price, out string error), Is.True, error);
            Assert.That(price, Is.EqualTo(2500L));
        }

        [Test]
        public void MissingExchangeRateRejectsImportedQuoteInsteadOfGuessing()
        {
            var snapshot = new MarketPriceSnapshot { localCurrencyCode = "SDG" };
            var quote = new MarketProductQuote
            {
                productId = "unknown-currency-part",
                sourceCurrencyCode = "EUR",
                exchangeRateType = "parallel-market-sell",
                sourceName = "Test supplier",
                priceUnit = "part",
                sourceUnitPriceMinor = 10000L,
                sourceMinorUnitsPerMajor = 100
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out long price, out string error), Is.False);
            Assert.That(price, Is.EqualTo(0L));
            Assert.That(error, Does.Contain("No valid exchange rate"));
        }

        [Test]
        public void InvalidNegativeOrNonFiniteCostFactorsAreRejected()
        {
            var snapshot = new MarketPriceSnapshot
            {
                localCurrencyCode = "SDG",
                currencyRates = new[] { new MarketCurrencyRate { currencyCode = "USD", rateType = "parallel-market-sell", localUnitsPerCurrencyUnit = 1000d } }
            };
            var quote = new MarketProductQuote
            {
                productId = "invalid-quote",
                sourceCurrencyCode = "USD",
                exchangeRateType = "parallel-market-sell",
                sourceName = "Test supplier",
                priceUnit = "part",
                sourceUnitPriceMinor = 100L,
                shippingPercent = double.NaN
            };

            Assert.That(MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out _, out _), Is.False);
        }

        [Test]
        public void DailyPriceChangeIsBoundedInBothDirections()
        {
            Assert.That(MarketPriceEngine.TryApplyDailyChangeLimit(1000L, 1600L, 20d, out long increase, out string increaseError), Is.True, increaseError);
            Assert.That(increase, Is.EqualTo(1200L));

            Assert.That(MarketPriceEngine.TryApplyDailyChangeLimit(1000L, 400L, 20d, out long decrease, out string decreaseError), Is.True, decreaseError);
            Assert.That(decrease, Is.EqualTo(800L));
        }

        [Test]
        public void SnapshotFreshnessRejectsStaleAndFarFutureData()
        {
            const long now = 1800000000L;
            var fresh = new MarketPriceSnapshot { capturedAtUnixSeconds = now - 3600L };
            var stale = new MarketPriceSnapshot { capturedAtUnixSeconds = now - 300000L };
            var future = new MarketPriceSnapshot { capturedAtUnixSeconds = now + 3600L };

            Assert.That(MarketPriceEngine.IsSnapshotFresh(fresh, now, 259200L), Is.True);
            Assert.That(MarketPriceEngine.IsSnapshotFresh(stale, now, 259200L), Is.False);
            Assert.That(MarketPriceEngine.IsSnapshotFresh(future, now, 259200L), Is.False);
        }
    }
}
