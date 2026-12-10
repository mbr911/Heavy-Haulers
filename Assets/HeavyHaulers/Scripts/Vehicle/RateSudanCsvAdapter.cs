using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class RateSudanCsvAdapter : MonoBehaviour
    {
        private const int MaximumCsvBytes = 512 * 1024;
        private const long MaximumRateAgeSeconds = 72L * 60L * 60L;

        [SerializeField] private MarketPriceFeedClient marketFeed;
        [SerializeField] private string parallelMarketCsvUrl = "https://www.ratesudan.com/data/parallel.csv";
        [SerializeField] private string bankRatesCsvUrl = "https://www.ratesudan.com/data/banks.csv";
        [SerializeField, Min(1)] private int requestTimeoutSeconds = 12;
        [SerializeField, Min(1f)] private float refreshIntervalHours = 24f;

        public static RateSudanCsvAdapter Instance { get; private set; }
        public string LastRefreshMessage { get; private set; } = "Rate Sudan exchange rates have not been loaded.";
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
            if (marketFeed == null)
                marketFeed = MarketPriceFeedClient.Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ConfigureMarketFeed(MarketPriceFeedClient feed)
        {
            marketFeed = feed;
        }

        private void OnEnable()
        {
            if (refreshRoutine == null)
                refreshRoutine = StartCoroutine(RefreshLoop());
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
                RefreshNow();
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

        private IEnumerator RefreshLoop()
        {
            while (true)
            {
                if (!refreshInProgress)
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
                if (marketFeed == null)
                {
                    LastRefreshMessage = "Market price feed client is not assigned.";
                    yield break;
                }

                var rates = new List<MarketCurrencyRate>();
                string parallelError = string.Empty;
                string bankError = string.Empty;

                yield return FetchAndParse(
                    parallelMarketCsvUrl, "parallel-market", rates, value => parallelError = value);
                yield return FetchAndParse(
                    bankRatesCsvUrl, "bank", rates, value => bankError = value);

                if (rates.Count == 0)
                {
                    LastRefreshMessage = "No current Rate Sudan exchange rates were available. " +
                        parallelError + " " + bankError;
                    marketFeed.ReportSourceStatus("Rate Sudan refresh failed; the last valid cached rates remain active. " +
                        parallelError + " " + bankError);
                    yield break;
                }

                if (!marketFeed.TryMergeExchangeRates(rates.ToArray(), out string mergeError))
                {
                    LastRefreshMessage = "Rate Sudan data was rejected: " + mergeError;
                    marketFeed.ReportSourceStatus("Rate Sudan data was rejected; the last valid cached rates remain active. " + mergeError);
                    yield break;
                }

                LastRefreshMessage = "Rate Sudan rates refreshed. " +
                    (string.IsNullOrEmpty(parallelError) ? string.Empty : "Parallel market: " + parallelError + " ") +
                    (string.IsNullOrEmpty(bankError) ? string.Empty : "Bank rates: " + bankError);
                if (!string.IsNullOrEmpty(parallelError) || !string.IsNullOrEmpty(bankError))
                    marketFeed.ReportSourceStatus("Rate Sudan partially refreshed; unavailable rate lanes retain their last cached values. " +
                        parallelError + " " + bankError);
            }
            finally
            {
                refreshInProgress = false;
            }
        }

        private IEnumerator FetchAndParse(
            string url,
            string rateLanePrefix,
            List<MarketCurrencyRate> destination,
            Action<string> completed)
        {
            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out Uri endpoint) ||
                endpoint.Scheme != Uri.UriSchemeHttps)
            {
                completed("A valid HTTPS CSV URL is not configured.");
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequest.Get(endpoint.AbsoluteUri))
            {
                request.timeout = Mathf.Clamp(requestTimeoutSeconds, 1, 60);
                request.downloadHandler = new DownloadHandlerBuffer();
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    completed(request.error);
                    yield break;
                }

                if (request.downloadedBytes > MaximumCsvBytes)
                {
                    completed("CSV response exceeded the permitted size.");
                    yield break;
                }

                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (!TryParseCsvRates(
                    request.downloadHandler.text, rateLanePrefix, endpoint.AbsoluteUri,
                    now, out MarketCurrencyRate[] parsed, out string parseError))
                {
                    completed(parseError);
                    yield break;
                }

                destination.AddRange(parsed);
                completed(string.Empty);
            }
        }

        public static bool TryParseCsvRates(
            string csv,
            string rateLanePrefix,
            string sourceUrl,
            long nowUnixSeconds,
            out MarketCurrencyRate[] rates,
            out string error)
        {
            rates = Array.Empty<MarketCurrencyRate>();
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(csv) ||
                string.IsNullOrWhiteSpace(rateLanePrefix) ||
                !Uri.TryCreate(sourceUrl, UriKind.Absolute, out Uri uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                nowUnixSeconds <= 0L)
            {
                error = "CSV content, rate lane, HTTPS source URL and current time are required.";
                return false;
            }

            string[] lines = csv.Replace("\r", string.Empty).Split('\n');
            if (lines.Length < 2)
            {
                error = "CSV has no data rows.";
                return false;
            }

            List<string> headers = SplitCsvLine(lines[0]);
            int dateIndex = FindHeader(headers, "date", "ratedate", "observedat", "timestamp");
            int currencyIndex = FindHeader(headers, "currency", "currencycode", "code");
            int buyIndex = FindHeader(headers, "buy", "buyrate", "purchaserate");
            int sellIndex = FindHeader(headers, "sell", "sellrate", "sellingrate");
            if (dateIndex < 0 || currencyIndex < 0 || buyIndex < 0 || sellIndex < 0)
            {
                error = "CSV header must identify date, currency code, buy and sell columns.";
                return false;
            }

            var latestByCurrency = new Dictionary<string, ParsedRateRow>(StringComparer.OrdinalIgnoreCase);
            int maxIndex = Math.Max(Math.Max(dateIndex, currencyIndex), Math.Max(buyIndex, sellIndex));
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                List<string> fields = SplitCsvLine(lines[i]);
                if (fields.Count <= maxIndex)
                    continue;

                string currency = fields[currencyIndex].Trim().ToUpperInvariant();
                if (currency.Length != 3 ||
                    !TryParseObservationDate(fields[dateIndex], out long observedAt) ||
                    !IsObservationCurrent(observedAt, nowUnixSeconds) ||
                    !TryParsePositiveNumber(fields[buyIndex], out double buy) ||
                    !TryParsePositiveNumber(fields[sellIndex], out double sell))
                    continue;

                if (!latestByCurrency.TryGetValue(currency, out ParsedRateRow previous) ||
                    observedAt >= previous.observedAtUnixSeconds)
                {
                    latestByCurrency[currency] = new ParsedRateRow
                    {
                        currencyCode = currency,
                        observedAtUnixSeconds = observedAt,
                        buy = buy,
                        sell = sell
                    };
                }
            }

            if (latestByCurrency.Count == 0)
            {
                error = "CSV contains no valid exchange-rate rows within the 72-hour freshness window.";
                return false;
            }

            var output = new List<MarketCurrencyRate>(latestByCurrency.Count * 2);
            foreach (ParsedRateRow row in latestByCurrency.Values)
            {
                string sourceName = rateLanePrefix == "parallel-market"
                    ? "Rate Sudan parallel market"
                    : "Rate Sudan Sudanese bank rates";
                output.Add(new MarketCurrencyRate
                {
                    currencyCode = row.currencyCode,
                    rateType = rateLanePrefix + "-buy",
                    sourceName = sourceName,
                    sourceUrl = sourceUrl,
                    observedAtUnixSeconds = row.observedAtUnixSeconds,
                    localUnitsPerCurrencyUnit = row.buy
                });
                output.Add(new MarketCurrencyRate
                {
                    currencyCode = row.currencyCode,
                    rateType = rateLanePrefix + "-sell",
                    sourceName = sourceName,
                    sourceUrl = sourceUrl,
                    observedAtUnixSeconds = row.observedAtUnixSeconds,
                    localUnitsPerCurrencyUnit = row.sell
                });
            }

            rates = output.ToArray();
            return true;
        }

        private static bool IsObservationCurrent(long observedAt, long now)
        {
            long age = now - observedAt;
            return age >= -600L && age <= MaximumRateAgeSeconds;
        }

        private static bool TryParseObservationDate(string value, out long unixSeconds)
        {
            unixSeconds = 0L;
            value = value == null ? string.Empty : value.Trim();
            if (value.Length == 0)
                return false;

            if (value.IndexOf('Z') >= 0 || value.IndexOf('+') >= 0 ||
                (value.LastIndexOf('-') > 9))
            {
                if (!DateTimeOffset.TryParse(
                    value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset explicitOffset))
                    return false;
                unixSeconds = explicitOffset.ToUnixTimeSeconds();
                return true;
            }

            string[] formats =
            {
                "yyyy-MM-dd",
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-ddTHH:mm",
                "yyyy-MM-ddTHH:mm:ss"
            };
            if (!DateTime.TryParseExact(
                value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime localDate))
                return false;

            DateTime unspecified = DateTime.SpecifyKind(localDate, DateTimeKind.Unspecified);
            unixSeconds = new DateTimeOffset(unspecified, TimeSpan.FromHours(2)).ToUnixTimeSeconds();
            return true;
        }

        private static bool TryParsePositiveNumber(string value, out double number)
        {
            return double.TryParse(
                value == null ? string.Empty : value.Trim(),
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out number) &&
                !double.IsNaN(number) && !double.IsInfinity(number) && number > 0d;
        }

        private static int FindHeader(List<string> headers, params string[] candidates)
        {
            for (int i = 0; i < headers.Count; i++)
            {
                string normalized = NormalizeHeader(headers[i]);
                for (int j = 0; j < candidates.Length; j++)
                    if (normalized == candidates[j])
                        return i;
            }
            return -1;
        }

        private static string NormalizeHeader(string value)
        {
            var builder = new StringBuilder();
            if (value != null)
            {
                for (int i = 0; i < value.Length; i++)
                    if (char.IsLetterOrDigit(value[i]))
                        builder.Append(char.ToLowerInvariant(value[i]));
            }
            return builder.ToString();
        }

        private static List<string> SplitCsvLine(string line)
        {
            var fields = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < line.Length; i++)
            {
                char current = line[i];
                if (current == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (current == ',' && !quoted)
                {
                    fields.Add(field.ToString());
                    field.Length = 0;
                }
                else
                {
                    field.Append(current);
                }
            }

            fields.Add(field.ToString());
            return fields;
        }

        private struct ParsedRateRow
        {
            public string currencyCode;
            public long observedAtUnixSeconds;
            public double buy;
            public double sell;
        }
    }
}
