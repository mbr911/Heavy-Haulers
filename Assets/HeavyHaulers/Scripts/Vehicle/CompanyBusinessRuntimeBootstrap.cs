using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public static class CompanyBusinessRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureCompanyBusinessService()
        {
            if (CompanyBusinessSystem.Instance != null)
                return;

            var serviceRoot = new GameObject("HeavyHaulers Company Business");
            Object.DontDestroyOnLoad(serviceRoot);
            serviceRoot.AddComponent<CompanyBusinessSystem>();
        }
    }
}
