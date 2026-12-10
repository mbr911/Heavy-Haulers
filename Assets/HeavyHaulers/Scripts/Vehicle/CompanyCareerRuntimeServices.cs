using System;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Publishes the authoritative career services to streamed work-site objects.
    /// </summary>
    public static class CompanyCareerRuntimeServices
    {
        public static CompanySaveSystem CareerSave { get; private set; }
        public static CompanyContractBoard ContractBoard { get; private set; }

        public static event Action ServicesChanged;

        public static void Configure(CompanySaveSystem careerSave, CompanyContractBoard contractBoard)
        {
            if (CareerSave == careerSave && ContractBoard == contractBoard)
                return;

            CareerSave = careerSave;
            ContractBoard = contractBoard;
            ServicesChanged?.Invoke();
        }
    }
}
