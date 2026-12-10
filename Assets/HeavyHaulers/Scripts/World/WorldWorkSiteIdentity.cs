using UnityEngine;

namespace HeavyHaulers.World
{
    public enum WorldWorkSiteKind
    {
        Supplier,
        Quarry,
        ConstructionSite,
        AsphaltPlant,
        Workshop,
        MaintenanceYard,
        DemolitionSite
    }

    /// <summary>
    /// Stable identity shared by a physical work site, its gameplay stations and world-region metadata.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldWorkSiteIdentity : MonoBehaviour
    {
        [SerializeField] private string siteId;
        [SerializeField] private string regionId;
        [SerializeField] private WorldWorkSiteKind kind;
        [SerializeField] private bool acceptsContractDeliveries;

        public string SiteId => siteId;
        public string RegionId => regionId;
        public WorldWorkSiteKind Kind => kind;
        public bool AcceptsContractDeliveries => acceptsContractDeliveries;

        public bool Validate(out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(siteId) || siteId != siteId.Trim())
                error = "Work-site ID is required and cannot contain surrounding whitespace.";
            else if (string.IsNullOrWhiteSpace(regionId) || regionId != regionId.Trim())
                error = "Work-site region ID is required and cannot contain surrounding whitespace.";
            else if (!System.Enum.IsDefined(typeof(WorldWorkSiteKind), kind))
                error = "Work-site kind is not a supported value.";
            return string.IsNullOrEmpty(error);
        }

        private void OnValidate()
        {
            if (siteId != null) siteId = siteId.Trim();
            if (regionId != null) regionId = regionId.Trim();
        }
    }
}
