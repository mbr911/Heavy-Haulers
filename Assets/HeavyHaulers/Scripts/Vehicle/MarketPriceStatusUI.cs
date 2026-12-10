using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class MarketPriceStatusUI : MonoBehaviour
    {
        [SerializeField] private MarketPriceFeedClient marketFeed;
        [SerializeField] private RateSudanCsvAdapter rateSudanAdapter;
        [SerializeField] private string selectedProductId;
        [SerializeField] private Text marketStatusText;
        [SerializeField] private Text selectedPriceText;
        [SerializeField] private Button refreshButton;

        private void Awake()
        {
            if (marketFeed == null)
                marketFeed = MarketPriceFeedClient.Instance;
            if (rateSudanAdapter == null)
                rateSudanAdapter = RateSudanCsvAdapter.Instance;
        }

        private void OnEnable()
        {
            if (marketFeed != null)
                marketFeed.SnapshotUpdated += HandleSnapshotUpdated;
            if (refreshButton != null)
                refreshButton.onClick.AddListener(RequestRefresh);
            RefreshView();
        }

        private void OnDisable()
        {
            if (marketFeed != null)
                marketFeed.SnapshotUpdated -= HandleSnapshotUpdated;
            if (refreshButton != null)
                refreshButton.onClick.RemoveListener(RequestRefresh);
        }

        public void ConfigureProduct(string productId)
        {
            selectedProductId = productId;
            RefreshView();
        }

        public void RefreshView()
        {
            if (marketFeed == null)
            {
                SetText(marketStatusText, "Market data service is unavailable.");
                SetText(selectedPriceText, "No current market quote.");
                if (refreshButton != null)
                    refreshButton.interactable = false;
                return;
            }

            if (refreshButton != null)
                refreshButton.interactable = true;

            MarketPriceSnapshot snapshot = marketFeed.CurrentSnapshot;
            bool cachedSnapshotStale = snapshot != null &&
                !MarketPriceEngine.IsSnapshotFresh(
                    snapshot, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 72L * 60L * 60L);
            string cacheState = snapshot == null ? "No verified data" :
                marketFeed.IsUsingCachedSnapshot
                    ? cachedSnapshotStale ? "Offline/cache (stale)" : "Offline/cache"
                    : "Online/latest";
            if (snapshot == null)
            {
                SetText(marketStatusText, cacheState + " | " + marketFeed.LastRefreshMessage);
                SetText(selectedPriceText, "No verified market price is available.");
                return;
            }

            string capturedAt = DateTimeOffset.FromUnixTimeSeconds(snapshot.capturedAtUnixSeconds)
                .ToLocalTime().ToString("dd MMM yyyy HH:mm");
            SetText(marketStatusText,
                cacheState + " | Last market snapshot: " + capturedAt + " | " + marketFeed.LastRefreshMessage);

            if (string.IsNullOrWhiteSpace(selectedProductId) ||
                !marketFeed.TryGetProductPrice(selectedProductId, out long currentPrice))
            {
                SetText(selectedPriceText, "No verified price for this item.");
                return;
            }

            if (marketFeed.TryGetLatestPriceChange(
                selectedProductId, out long previousPrice, out long historyPrice, out double changePercent))
            {
                string direction = changePercent > 0.0001d ? "up" :
                    changePercent < -0.0001d ? "down" : "unchanged";
                string sourceLabel = marketFeed.TryGetProductQuote(selectedProductId, out MarketProductQuote quote)
                    ? " | Source: " + quote.sourceName + " (" + quote.sourceLocation + ")"
                    : string.Empty;
                string observedLabel = marketFeed.TryGetProductQuote(selectedProductId, out quote)
                    ? " | Observed: " + DateTimeOffset.FromUnixTimeSeconds(quote.observedAtUnixSeconds)
                        .ToLocalTime().ToString("dd MMM yyyy")
                    : string.Empty;
                SetText(selectedPriceText,
                    "Current: " + historyPrice.ToString("N0") + " SDG | Previous: " +
                    previousPrice.ToString("N0") + " SDG | " + direction + " " +
                    Math.Abs(changePercent).ToString("0.0") + "%" + sourceLabel + observedLabel);
            }
            else
            {
                SetText(selectedPriceText,
                    "Current: " + currentPrice.ToString("N0") + " SDG | Price history is building.");
            }
        }

        public void RequestRefresh()
        {
            if (marketFeed == null)
                return;
            marketFeed.RefreshNow();
            if (rateSudanAdapter != null)
                rateSudanAdapter.RefreshNow();
            SetText(marketStatusText, "Market refresh requested. " + marketFeed.LastRefreshMessage);
        }

        private void HandleSnapshotUpdated(MarketPriceSnapshot snapshot)
        {
            RefreshView();
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value);
        }
    }
}
