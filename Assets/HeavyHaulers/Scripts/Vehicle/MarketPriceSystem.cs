using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class MarketCurrencyRate
    {
        public string currencyCode;
        public string rateType;
        public string sourceName;
        public string sourceUrl;
        public long observedAtUnixSeconds;
        public double localUnitsPerCurrencyUnit;
    }

    [Serializable]
    public sealed class MarketProductQuote
    {
        public string productId;
        public string sourceCurrencyCode;
        public string exchangeRateType;
        public string sourceName;
        public string sourceUrl;
        public string sourceLocation;
        public string itemCondition;
        public string priceUnit;
        public long observedAtUnixSeconds;
        public long sourceUnitPriceMinor;
        public int sourceMinorUnitsPerMajor = 100;
        public double shippingPercent;
        public double customsPercent;
        public double localFeesPercent;
        public double availabilityFactor = 1d;
        public double retailMarginPercent;
    }

    [Serializable]
    public sealed class MarketPriceSnapshot
    {
        public int schemaVersion = 1;
        public long capturedAtUnixSeconds;
        public string localCurrencyCode = "SDG";
        public MarketCurrencyRate[] currencyRates = Array.Empty<MarketCurrencyRate>();
        public MarketProductQuote[] productQuotes = Array.Empty<MarketProductQuote>();
    }

    [Serializable]
    public sealed class MarketPriceHistoryEntry
    {
        public string productId;
        public long capturedAtUnixSeconds;
        public long localPriceFundUnits;
        public string sourceName;
        public string sourceCurrencyCode;
        public string exchangeRateType;
        public string sourceLocation;
        public string itemCondition;
        public string priceUnit;
    }

    [Serializable]
    public sealed class MarketPriceHistory
    {
        public int schemaVersion = 1;
        public MarketPriceHistoryEntry[] entries = Array.Empty<MarketPriceHistoryEntry>();
    }

    public static class MarketPriceEngine
    {
        public static bool TryCalculateLocalPrice(
            MarketPriceSnapshot snapshot,
            MarketProductQuote quote,
            out long localPriceFundUnits,
            out string error)
        {
            localPriceFundUnits = 0L;
            error = string.Empty;

            if (snapshot == null || quote == null)
            {
                error = "A market snapshot and product quote are required.";
                return false;
            }

            if (snapshot.schemaVersion != 1 ||
                string.IsNullOrWhiteSpace(snapshot.localCurrencyCode) ||
                string.IsNullOrWhiteSpace(quote.productId) ||
                string.IsNullOrWhiteSpace(quote.sourceCurrencyCode) ||
                string.IsNullOrWhiteSpace(quote.sourceName) ||
                string.IsNullOrWhiteSpace(quote.priceUnit))
            {
                error = "The market snapshot or product quote has an unsupported or incomplete schema.";
                return false;
            }

            if (quote.sourceUnitPriceMinor <= 0L ||
                quote.sourceMinorUnitsPerMajor <= 0 ||
                !IsFiniteNonNegative(quote.shippingPercent) ||
                !IsFiniteNonNegative(quote.customsPercent) ||
                !IsFiniteNonNegative(quote.localFeesPercent) ||
                !IsFinitePositive(quote.availabilityFactor) ||
                !IsFiniteNonNegative(quote.retailMarginPercent))
            {
                error = "The product quote contains an invalid price or cost factor.";
                return false;
            }

            double exchangeRate = 1d;
            if (!string.Equals(quote.sourceCurrencyCode, snapshot.localCurrencyCode, StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(quote.exchangeRateType))
                {
                    error = "An explicit exchange-rate type is required for imported products.";
                    return false;
                }

                MarketCurrencyRate matchingRate = null;
                if (snapshot.currencyRates != null)
                {
                    for (int i = 0; i < snapshot.currencyRates.Length; i++)
                    {
                        MarketCurrencyRate candidate = snapshot.currencyRates[i];
                        if (candidate != null &&
                            string.Equals(candidate.currencyCode, quote.sourceCurrencyCode, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(candidate.rateType, quote.exchangeRateType, StringComparison.OrdinalIgnoreCase))
                        {
                            matchingRate = candidate;
                            break;
                        }
                    }
                }

                if (matchingRate == null || !IsFinitePositive(matchingRate.localUnitsPerCurrencyUnit))
                {
                    error = "No valid exchange rate exists for " + quote.sourceCurrencyCode + ".";
                    return false;
                }

                exchangeRate = matchingRate.localUnitsPerCurrencyUnit;
            }

            double sourceMajorUnits = (double)quote.sourceUnitPriceMinor / quote.sourceMinorUnitsPerMajor;
            double landedCost = sourceMajorUnits * exchangeRate;
            landedCost *= 1d + quote.shippingPercent / 100d;
            landedCost *= 1d + quote.customsPercent / 100d;
            landedCost *= 1d + quote.localFeesPercent / 100d;
            landedCost *= quote.availabilityFactor;
            double retailPrice = landedCost * (1d + quote.retailMarginPercent / 100d);

            if (!IsFinitePositive(retailPrice) || retailPrice > long.MaxValue)
            {
                error = "The calculated local price is outside the supported company-fund range.";
                return false;
            }

            localPriceFundUnits = (long)Math.Ceiling(retailPrice);
            return localPriceFundUnits > 0L;
        }

        public static bool TryApplyDailyChangeLimit(
            long previousPrice,
            long calculatedPrice,
            double maximumDailyChangePercent,
            out long limitedPrice,
            out string error)
        {
            limitedPrice = 0L;
            error = string.Empty;

            if (previousPrice <= 0L || calculatedPrice <= 0L ||
                !IsFinitePositive(maximumDailyChangePercent) ||
                maximumDailyChangePercent > 100d)
            {
                error = "A valid previous price, calculated price and daily change limit are required.";
                return false;
            }

            double fraction = maximumDailyChangePercent / 100d;
            double minimum = previousPrice * (1d - fraction);
            double maximum = previousPrice * (1d + fraction);
            limitedPrice = (long)Math.Ceiling(Math.Max(minimum, Math.Min(maximum, calculatedPrice)));
            return true;
        }

        public static bool IsSnapshotFresh(MarketPriceSnapshot snapshot, long nowUnixSeconds, long maximumAgeSeconds)
        {
            if (snapshot == null || snapshot.capturedAtUnixSeconds <= 0L ||
                maximumAgeSeconds <= 0L || nowUnixSeconds <= 0L)
                return false;

            long age = nowUnixSeconds - snapshot.capturedAtUnixSeconds;
            return age >= -600L && age <= maximumAgeSeconds;
        }

        private static bool IsFinitePositive(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value > 0d;
        }

        private static bool IsFiniteNonNegative(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0d;
        }
    }

    [DisallowMultipleComponent]
    public sealed class MarketPriceFeedClient : MonoBehaviour
    {
        private const long MaximumSnapshotAgeSeconds = 72L * 60L * 60L;
        private const long MaximumProductQuoteAgeSeconds = 30L * 24L * 60L * 60L;
        private const long MaximumOfflineSnapshotAgeSeconds = 180L * 24L * 60L * 60L;
        private const int MaximumPayloadBytes = 512 * 1024;
        private const string CacheFileName = "market-price-snapshot.json";
        private const string HistoryFileName = "market-price-history.json";
        private const long HistoryRetentionSeconds = 180L * 24L * 60L * 60L;
        private const int MaximumHistoryEntries = 20000;

        [SerializeField] private string snapshotEndpointUrl;
        [SerializeField, Min(1)] private int requestTimeoutSeconds = 12;
        [SerializeField, Min(1f)] private float refreshIntervalHours = 24f;
        [SerializeField, Min(0f)] private float maximumDailyPriceChangePercent = 20f;

        public static MarketPriceFeedClient Instance { get; private set; }
        public MarketPriceSnapshot CurrentSnapshot { get; private set; }
        public bool IsUsingCachedSnapshot { get; private set; }
        public string LastRefreshMessage { get; private set; } = "Market prices have not been loaded.";
        public event Action<MarketPriceSnapshot> SnapshotUpdated;

        private Coroutine refreshRoutine;
        private bool refreshInProgress;
        private bool refreshRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnEnable()
        {
            LoadCachedSnapshot();
            if (refreshRoutine == null)
                refreshRoutine = StartCoroutine(RefreshLoop());
        }

        private void OnDisable()
        {
            if (refreshRoutine != null)
            {
                StopCoroutine(refreshRoutine);
                refreshRoutine = null;
            }
        }

        public void RefreshNow()
        {
            if (isActiveAndEnabled)
                refreshRequested = true;
        }

        public MarketPriceHistoryEntry[] GetProductPriceHistory(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
                return Array.Empty<MarketPriceHistoryEntry>();

            MarketPriceHistory history = LoadPriceHistory();
            if (history == null || history.entries == null)
                return Array.Empty<MarketPriceHistoryEntry>();

            var matches = new List<MarketPriceHistoryEntry>();
            for (int i = 0; i < history.entries.Length; i++)
            {
                MarketPriceHistoryEntry entry = history.entries[i];
                if (entry != null && string.Equals(entry.productId, productId, StringComparison.Ordinal))
                    matches.Add(entry);
            }

            matches.Sort((left, right) => left.capturedAtUnixSeconds.CompareTo(right.capturedAtUnixSeconds));
            return matches.ToArray();
        }

        public bool TryGetLatestPriceChange(
            string productId,
            out long previousPrice,
            out long currentPrice,
            out double changePercent)
        {
            previousPrice = 0L;
            currentPrice = 0L;
            changePercent = 0d;
            MarketPriceHistoryEntry[] entries = GetProductPriceHistory(productId);
            if (entries.Length < 2)
                return false;

            previousPrice = entries[entries.Length - 2].localPriceFundUnits;
            currentPrice = entries[entries.Length - 1].localPriceFundUnits;
            if (previousPrice <= 0L || currentPrice <= 0L)
                return false;

            changePercent = ((double)currentPrice - previousPrice) / previousPrice * 100d;
            return true;
        }

        public void ReportSourceStatus(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                LastRefreshMessage = message;
        }

        public bool TryMergeExchangeRates(MarketCurrencyRate[] incomingRates, out string error)
        {
            error = string.Empty;
            if (incomingRates == null || incomingRates.Length == 0)
            {
                error = "No current exchange-rate observations were supplied.";
                return false;
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var mergedRates = new List<MarketCurrencyRate>();
            if (CurrentSnapshot != null && CurrentSnapshot.currencyRates != null)
            {
                for (int i = 0; i < CurrentSnapshot.currencyRates.Length; i++)
                {
                    MarketCurrencyRate existing = CurrentSnapshot.currencyRates[i];
                    if (existing != null && MarketPriceEngine.IsSnapshotFresh(
                        new MarketPriceSnapshot { capturedAtUnixSeconds = existing.observedAtUnixSeconds },
                        now, MaximumSnapshotAgeSeconds))
                        mergedRates.Add(existing);
                }
            }

            for (int i = 0; i < incomingRates.Length; i++)
            {
                MarketCurrencyRate incoming = incomingRates[i];
                if (incoming == null)
                    continue;

                mergedRates.RemoveAll(existing =>
                    string.Equals(existing.currencyCode, incoming.currencyCode, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(existing.rateType, incoming.rateType, StringComparison.OrdinalIgnoreCase));
                mergedRates.Add(incoming);
            }

            var freshQuotes = new List<MarketProductQuote>();
            if (CurrentSnapshot != null && CurrentSnapshot.productQuotes != null)
            {
                for (int i = 0; i < CurrentSnapshot.productQuotes.Length; i++)
                {
                    MarketProductQuote quote = CurrentSnapshot.productQuotes[i];
                    if (quote != null && MarketPriceEngine.IsSnapshotFresh(
                        new MarketPriceSnapshot { capturedAtUnixSeconds = quote.observedAtUnixSeconds },
                        now, MaximumProductQuoteAgeSeconds))
                        freshQuotes.Add(CloneProductQuote(quote));
                }
            }

            var rateValidationSnapshot = new MarketPriceSnapshot
            {
                schemaVersion = 1,
                capturedAtUnixSeconds = now,
                localCurrencyCode = "SDG",
                currencyRates = mergedRates.ToArray(),
                productQuotes = Array.Empty<MarketProductQuote>()
            };
            freshQuotes.RemoveAll(quote =>
                !MarketPriceEngine.TryCalculateLocalPrice(rateValidationSnapshot, quote, out _, out _));

            var updated = new MarketPriceSnapshot
            {
                schemaVersion = 1,
                capturedAtUnixSeconds = now,
                localCurrencyCode = "SDG",
                currencyRates = mergedRates.ToArray(),
                productQuotes = freshQuotes.ToArray()
            };

            if (!ValidateSnapshot(updated, out error))
                return false;

            if (CurrentSnapshot != null)
                ApplyDailyCaps(CurrentSnapshot, updated);

            if (!TrySaveSnapshot(updated, out error))
                return false;

            bool historySaved = TryAppendPriceHistory(updated, out string historyError);
            CurrentSnapshot = updated;
            IsUsingCachedSnapshot = false;
            LastRefreshMessage = historySaved
                ? "Rate Sudan (ratesudan.com/data, CC BY 4.0) exchange rates updated; market prices recalculated."
                : "Exchange rates updated, but price history could not be saved: " + historyError;
            SnapshotUpdated?.Invoke(CurrentSnapshot);
            return true;
        }

        public bool TryGetProductQuote(string productId, out MarketProductQuote quote)
        {
            quote = null;
            if (CurrentSnapshot == null || string.IsNullOrWhiteSpace(productId) ||
                CurrentSnapshot.productQuotes == null)
                return false;

            for (int i = 0; i < CurrentSnapshot.productQuotes.Length; i++)
            {
                MarketProductQuote candidate = CurrentSnapshot.productQuotes[i];
                if (candidate != null && string.Equals(candidate.productId, productId, StringComparison.Ordinal))
                {
                    quote = candidate;
                    return true;
                }
            }

            return false;
        }

        public bool TryGetProductPrice(string productId, out long priceFundUnits)
        {
            priceFundUnits = 0L;
            if (CurrentSnapshot == null || string.IsNullOrWhiteSpace(productId) ||
                CurrentSnapshot.productQuotes == null)
                return false;

            for (int i = 0; i < CurrentSnapshot.productQuotes.Length; i++)
            {
                MarketProductQuote quote = CurrentSnapshot.productQuotes[i];
                if (quote == null || !string.Equals(quote.productId, productId, StringComparison.Ordinal))
                    continue;

                return MarketPriceEngine.TryCalculateLocalPrice(
                    CurrentSnapshot, quote, out priceFundUnits, out _);
            }

            return false;
        }

        private IEnumerator RefreshLoop()
        {
            while (true)
            {
                if (!string.IsNullOrWhiteSpace(snapshotEndpointUrl) && !refreshInProgress)
                    yield return RefreshOnce();

                float interval = Mathf.Max(1f, refreshIntervalHours) * 3600f;
                float elapsed = 0f;
                while (elapsed < interval)
                {
                    if (refreshRequested)
                    {
                        refreshRequested = false;
                        break;
                    }

                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        private IEnumerator RefreshOnce()
        {
            if (refreshInProgress)
                yield break;

            refreshInProgress = true;
            try
            {
                if (string.IsNullOrWhiteSpace(snapshotEndpointUrl) ||
                    !Uri.TryCreate(snapshotEndpointUrl, UriKind.Absolute, out Uri endpoint) ||
                    endpoint.Scheme != Uri.UriSchemeHttps)
                {
                    LastRefreshMessage = "Online market feed is not configured with a valid HTTPS endpoint; cached prices remain active.";
                    yield break;
                }

                using (UnityWebRequest request = UnityWebRequest.Get(endpoint.AbsoluteUri))
                {
                    request.timeout = Mathf.Clamp(requestTimeoutSeconds, 1, 60);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    yield return request.SendWebRequest();

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        LastRefreshMessage = "Market feed unavailable; cached prices remain active. " + request.error;
                        yield break;
                    }

                    if (request.downloadedBytes > MaximumPayloadBytes)
                    {
                        LastRefreshMessage = "Market feed response exceeded the permitted size; cached prices remain active.";
                        yield break;
                    }

                    MarketPriceSnapshot incoming = null;
                    string parseError = string.Empty;
                    try
                    {
                        incoming = JsonUtility.FromJson<MarketPriceSnapshot>(request.downloadHandler.text);
                    }
                    catch (Exception exception)
                    {
                        parseError = exception.Message;
                    }

                    if (!string.IsNullOrEmpty(parseError) || incoming == null)
                    {
                        LastRefreshMessage = "Market feed response could not be parsed: " + parseError;
                        yield break;
                    }

                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if (!MarketPriceEngine.IsSnapshotFresh(incoming, now, MaximumSnapshotAgeSeconds))
                    {
                        LastRefreshMessage = "Market feed snapshot is stale or has an invalid timestamp; cached prices remain active.";
                        yield break;
                    }

                    if (CurrentSnapshot != null && incoming.capturedAtUnixSeconds <= CurrentSnapshot.capturedAtUnixSeconds)
                    {
                        LastRefreshMessage = "Market feed did not provide a newer snapshot; cached prices remain active.";
                        yield break;
                    }

                    if (!ValidateSnapshot(incoming, out string validationError))
                    {
                        LastRefreshMessage = "Market feed snapshot rejected: " + validationError;
                        yield break;
                    }

                    if (CurrentSnapshot != null)
                        ApplyDailyCaps(CurrentSnapshot, incoming);

                    if (!TrySaveSnapshot(incoming, out string saveError))
                    {
                        LastRefreshMessage = "New market snapshot could not be cached: " + saveError;
                        yield break;
                    }

                    bool historySaved = TryAppendPriceHistory(incoming, out string historyError);
                    CurrentSnapshot = incoming;
                    IsUsingCachedSnapshot = false;
                    LastRefreshMessage = historySaved
                        ? "Market prices updated from the configured online source."
                        : "Market prices updated, but price history could not be saved: " + historyError;
                    SnapshotUpdated?.Invoke(CurrentSnapshot);
                }
            }
            finally
            {
                refreshInProgress = false;
            }
        }

        private void LoadCachedSnapshot()
        {
            string path = GetCachePath();
            TryLoadCachedSnapshotFile(path);
            if (CurrentSnapshot != null)
                return;

            string backupPath = path + ".bak";
            if (TryLoadCachedSnapshotFile(backupPath))
            {
                try
                {
                    File.Copy(backupPath, path, true);
                    LastRefreshMessage = "Recovered the last valid cached market snapshot from backup.";
                }
                catch (Exception exception)
                {
                    LastRefreshMessage = "Market snapshot backup loaded, but primary cache recovery failed: " + exception.Message;
                }
            }
        }

        private bool TryLoadCachedSnapshotFile(string path)
        {
            if (!File.Exists(path))
                return false;

            try
            {
                MarketPriceSnapshot cached = JsonUtility.FromJson<MarketPriceSnapshot>(File.ReadAllText(path));
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (!MarketPriceEngine.IsSnapshotFresh(cached, now, MaximumOfflineSnapshotAgeSeconds))
                {
                    LastRefreshMessage = "Cached market snapshot is older than the offline retention window.";
                    return false;
                }

                if (!ValidateSnapshot(cached, out string validationError, false))
                {
                    LastRefreshMessage = "Cached market snapshot is invalid: " + validationError;
                    return false;
                }

                CurrentSnapshot = cached;
                IsUsingCachedSnapshot = true;
                LastRefreshMessage = MarketPriceEngine.IsSnapshotFresh(cached, now, MaximumSnapshotAgeSeconds)
                    ? "Using the last valid cached market snapshot."
                    : "Using the last cached market snapshot; exchange rates may be stale while offline.";
                SnapshotUpdated?.Invoke(CurrentSnapshot);
                return true;
            }
            catch (Exception exception)
            {
                LastRefreshMessage = "Cached market snapshot could not be read: " + exception.Message;
                return false;
            }
        }

        private static bool ValidateSnapshot(MarketPriceSnapshot snapshot, out string error)
        {
            return ValidateSnapshot(snapshot, out error, true);
        }

        private static bool ValidateSnapshot(MarketPriceSnapshot snapshot, out string error, bool requireFreshObservations)
        {
            error = string.Empty;
            if (snapshot == null || snapshot.schemaVersion != 1 ||
                !string.Equals(snapshot.localCurrencyCode, "SDG", StringComparison.OrdinalIgnoreCase) ||
                snapshot.currencyRates == null || snapshot.productQuotes == null)
            {
                error = "Required snapshot fields are missing.";
                return false;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            for (int i = 0; i < snapshot.productQuotes.Length; i++)
            {
                MarketProductQuote quote = snapshot.productQuotes[i];
                if (quote == null || string.IsNullOrWhiteSpace(quote.productId) || !ids.Add(quote.productId) ||
                    string.IsNullOrWhiteSpace(quote.sourceName) ||
                    string.IsNullOrWhiteSpace(quote.sourceLocation) ||
                    string.IsNullOrWhiteSpace(quote.itemCondition) ||
                    string.IsNullOrWhiteSpace(quote.priceUnit) ||
                    !IsSecureSourceUrl(quote.sourceUrl) ||
                    (requireFreshObservations && !MarketPriceEngine.IsSnapshotFresh(
                        new MarketPriceSnapshot { capturedAtUnixSeconds = quote.observedAtUnixSeconds }, now, MaximumProductQuoteAgeSeconds)) ||
                    !MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out _, out error))
                {
                    if (string.IsNullOrEmpty(error))
                        error = "Product quotes need unique IDs, provenance, units and a recent observation timestamp.";
                    return false;
                }
            }

            for (int i = 0; i < snapshot.currencyRates.Length; i++)
            {
                MarketCurrencyRate rate = snapshot.currencyRates[i];
                if (rate == null || string.IsNullOrWhiteSpace(rate.currencyCode) ||
                    string.IsNullOrWhiteSpace(rate.rateType) || string.IsNullOrWhiteSpace(rate.sourceName) ||
                    !IsSecureSourceUrl(rate.sourceUrl) ||
                    (requireFreshObservations && !MarketPriceEngine.IsSnapshotFresh(
                        new MarketPriceSnapshot { capturedAtUnixSeconds = rate.observedAtUnixSeconds }, now, MaximumSnapshotAgeSeconds)) ||
                    double.IsNaN(rate.localUnitsPerCurrencyUnit) ||
                    double.IsInfinity(rate.localUnitsPerCurrencyUnit) || rate.localUnitsPerCurrencyUnit <= 0d)
                {
                    error = "Currency rates need a type, source, secure source URL, recent timestamp and positive finite value.";
                    return false;
                }
                for (int j = 0; j < i; j++)
                {
                    MarketCurrencyRate previous = snapshot.currencyRates[j];
                    if (string.Equals(previous.currencyCode, rate.currencyCode, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(previous.rateType, rate.rateType, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Duplicate currency/rate-type pair: " + rate.currencyCode + "/" + rate.rateType;
                        return false;
                    }
                }
            }

            return true;
        }

        private void ApplyDailyCaps(MarketPriceSnapshot previous, MarketPriceSnapshot incoming)
        {
            if (previous == null || incoming == null || previous.productQuotes == null ||
                incoming.productQuotes == null || maximumDailyPriceChangePercent <= 0f)
                return;

            double cap = Mathf.Clamp(maximumDailyPriceChangePercent, 0.1f, 100f);
            for (int i = 0; i < incoming.productQuotes.Length; i++)
            {
                MarketProductQuote nextQuote = incoming.productQuotes[i];
                if (nextQuote == null)
                    continue;

                MarketProductQuote previousQuote = Array.Find(
                    previous.productQuotes, item => item != null && item.productId == nextQuote.productId);
                if (previousQuote == null ||
                    !MarketPriceEngine.TryCalculateLocalPrice(previous, previousQuote, out long oldPrice, out _) ||
                    !MarketPriceEngine.TryCalculateLocalPrice(incoming, nextQuote, out long newPrice, out _))
                    continue;

                if (MarketPriceEngine.TryApplyDailyChangeLimit(oldPrice, newPrice, cap, out long cappedPrice, out _))
                {
                    // Keep the quote's source cost unchanged; convert the cap into an explicit availability factor.
                    double uncappedPrice = newPrice;
                    if (uncappedPrice > 0d && cappedPrice > 0L)
                        nextQuote.availabilityFactor *= cappedPrice / uncappedPrice;
                }
            }
        }

        private static bool TrySaveSnapshot(MarketPriceSnapshot snapshot, out string error)
        {
            error = string.Empty;
            string path = GetCachePath();
            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(snapshot, true));
                if (File.Exists(path))
                    File.Copy(path, backupPath, true);
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temporaryPath, path);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                try
                {
                    if (!File.Exists(path) && File.Exists(backupPath))
                        File.Copy(backupPath, path, true);
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch (Exception recoveryException)
                {
                    error += " Cache recovery failed: " + recoveryException.Message;
                }
                return false;
            }
        }

        private static MarketPriceHistory LoadPriceHistory()
        {
            string path = GetHistoryPath();
            if (!File.Exists(path))
                return new MarketPriceHistory();

            try
            {
                MarketPriceHistory history = JsonUtility.FromJson<MarketPriceHistory>(File.ReadAllText(path));
                return history != null && history.schemaVersion == 1
                    ? history
                    : new MarketPriceHistory();
            }
            catch (Exception)
            {
                return new MarketPriceHistory();
            }
        }

        private static bool TryAppendPriceHistory(MarketPriceSnapshot snapshot, out string error)
        {
            error = string.Empty;
            string path = GetHistoryPath();
            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            try
            {
                MarketPriceHistory history = LoadPriceHistory();
                var entries = new List<MarketPriceHistoryEntry>(
                    history.entries ?? Array.Empty<MarketPriceHistoryEntry>());
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                entries.RemoveAll(entry => entry == null ||
                    entry.capturedAtUnixSeconds < now - HistoryRetentionSeconds);

                if (snapshot.productQuotes != null)
                {
                    for (int i = 0; i < snapshot.productQuotes.Length; i++)
                    {
                        MarketProductQuote quote = snapshot.productQuotes[i];
                        if (quote == null ||
                            !MarketPriceEngine.TryCalculateLocalPrice(snapshot, quote, out long price, out _))
                            continue;

                        bool alreadyRecorded = entries.Exists(entry =>
                            entry.productId == quote.productId &&
                            entry.capturedAtUnixSeconds == snapshot.capturedAtUnixSeconds);
                        if (alreadyRecorded)
                            continue;

                        entries.Add(new MarketPriceHistoryEntry
                        {
                            productId = quote.productId,
                            capturedAtUnixSeconds = snapshot.capturedAtUnixSeconds,
                            localPriceFundUnits = price,
                            sourceName = quote.sourceName,
                            sourceCurrencyCode = quote.sourceCurrencyCode,
                            exchangeRateType = quote.exchangeRateType,
                            sourceLocation = quote.sourceLocation,
                            itemCondition = quote.itemCondition,
                            priceUnit = quote.priceUnit
                        });
                    }
                }

                entries.Sort((left, right) => left.capturedAtUnixSeconds.CompareTo(right.capturedAtUnixSeconds));
                if (entries.Count > MaximumHistoryEntries)
                    entries.RemoveRange(0, entries.Count - MaximumHistoryEntries);

                var updated = new MarketPriceHistory
                {
                    schemaVersion = 1,
                    entries = entries.ToArray()
                };

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(updated, true));
                if (File.Exists(path))
                    File.Copy(path, backupPath, true);
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temporaryPath, path);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                try
                {
                    if (!File.Exists(path) && File.Exists(backupPath))
                        File.Copy(backupPath, path, true);
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch (Exception recoveryException)
                {
                    error += " History recovery failed: " + recoveryException.Message;
                }
                return false;
            }
        }

        private static MarketProductQuote CloneProductQuote(MarketProductQuote source)
        {
            return new MarketProductQuote
            {
                productId = source.productId,
                sourceCurrencyCode = source.sourceCurrencyCode,
                exchangeRateType = source.exchangeRateType,
                sourceName = source.sourceName,
                sourceUrl = source.sourceUrl,
                sourceLocation = source.sourceLocation,
                itemCondition = source.itemCondition,
                priceUnit = source.priceUnit,
                observedAtUnixSeconds = source.observedAtUnixSeconds,
                sourceUnitPriceMinor = source.sourceUnitPriceMinor,
                sourceMinorUnitsPerMajor = source.sourceMinorUnitsPerMajor,
                shippingPercent = source.shippingPercent,
                customsPercent = source.customsPercent,
                localFeesPercent = source.localFeesPercent,
                availabilityFactor = source.availabilityFactor,
                retailMarginPercent = source.retailMarginPercent
            };
        }

        private static bool IsSecureSourceUrl(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri uri) &&
                uri.Scheme == Uri.UriSchemeHttps;
        }

        private static string GetCachePath()
        {
            return Path.Combine(Application.persistentDataPath, CacheFileName);
        }

        private static string GetHistoryPath()
        {
            return Path.Combine(Application.persistentDataPath, HistoryFileName);
        }
    }
}
