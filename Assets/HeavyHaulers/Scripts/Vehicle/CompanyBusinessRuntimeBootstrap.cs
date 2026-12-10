using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public static class CompanyBusinessRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureCompanyBusinessService()
        {
            CompanyBusinessSystem businessSystem = CompanyBusinessSystem.Instance;
            GameObject serviceRoot;

            if (businessSystem == null)
            {
                serviceRoot = new GameObject("HeavyHaulers Company Business");
                Object.DontDestroyOnLoad(serviceRoot);
                businessSystem = serviceRoot.AddComponent<CompanyBusinessSystem>();
            }
            else
            {
                serviceRoot = businessSystem.gameObject;
            }

            if (serviceRoot.GetComponent<CompanyBusinessCalendar>() == null)
                serviceRoot.AddComponent<CompanyBusinessCalendar>();
        }
    }
}
