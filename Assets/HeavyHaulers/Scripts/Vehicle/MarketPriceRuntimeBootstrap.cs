using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public static class MarketPriceRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureMarketDataServices()
        {
            if (MarketPriceFeedClient.Instance != null)
                return;

            var serviceRoot = new GameObject("HeavyHaulers Market Data");
            Object.DontDestroyOnLoad(serviceRoot);

            MarketPriceFeedClient marketFeed = serviceRoot.AddComponent<MarketPriceFeedClient>();
            RateSudanCsvAdapter rateAdapter = serviceRoot.AddComponent<RateSudanCsvAdapter>();
            rateAdapter.ConfigureMarketFeed(marketFeed);
        }
    }
}
