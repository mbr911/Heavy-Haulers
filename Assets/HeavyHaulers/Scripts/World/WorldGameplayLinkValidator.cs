using System;
using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using UnityEngine;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Cross-checks the shared IDs used by streamed world regions, roads, work sites and contracts.
    /// </summary>
    public static class WorldGameplayLinkValidator
    {
        public static List<string> Validate(
            WorldChunkCatalog chunks,
            WorldRegionCatalog regions,
            RoadNetworkCatalog roads,
            IReadOnlyList<WorldWorkSiteIdentity> workSites,
            IReadOnlyList<DeliveryContractDefinition> contracts,
            ISet<string> deliveryZoneSiteIds = null,
            ISet<PayloadMaterialType> suppliedMaterialTypes = null)
        {
            var issues = new List<string>();

            if (chunks == null)
                issues.Add("World chunk catalog is missing.");
            else if (!chunks.Validate(out List<string> chunkIssues))
                AddPrefixed(issues, "World chunks", chunkIssues);

            if (regions == null)
                issues.Add("World region catalog is missing.");
            else if (!regions.Validate(out List<string> regionIssues))
                AddPrefixed(issues, "World regions", regionIssues);

            if (roads == null)
                issues.Add("Road network catalog is missing.");
            else
            {
                AddPrefixed(issues, "Road network", roads.Validate());
                if (regions != null)
                {
                    for (int i = 0; i < roads.Routes.Count; i++)
                    {
                        RoadRouteDefinition route = roads.Routes[i];
                        if (route == null) continue;
                        if (regions.FindRegion(route.StartRegionId) == null)
                            issues.Add("Road route '" + route.RouteId + "' references missing start region '" + route.StartRegionId + "'.");
                        if (regions.FindRegion(route.EndRegionId) == null)
                            issues.Add("Road route '" + route.RouteId + "' references missing end region '" + route.EndRegionId + "'.");
                    }
                }
            }

            var sitesById = new Dictionary<string, WorldWorkSiteIdentity>(StringComparer.OrdinalIgnoreCase);
            if (workSites != null)
            {
                for (int i = 0; i < workSites.Count; i++)
                {
                    WorldWorkSiteIdentity site = workSites[i];
                    if (site == null)
                    {
                        issues.Add("Work-site entry " + i + " is missing.");
                        continue;
                    }

                    if (!site.Validate(out string siteError))
                        issues.Add("Work site '" + site.name + "': " + siteError);
                    if (!string.IsNullOrWhiteSpace(site.SiteId))
                    {
                        if (sitesById.ContainsKey(site.SiteId))
                            issues.Add("Duplicate work-site ID: " + site.SiteId + ".");
                        else
                            sitesById.Add(site.SiteId, site);
                    }

                    if (regions != null && regions.FindRegion(site.RegionId) == null)
                        issues.Add("Work site '" + site.SiteId + "' references missing region '" + site.RegionId + "'.");
                    if (roads != null)
                    {
                        WorldWorkSiteRoadAccess roadAccess =
                            site.GetComponentInChildren<WorldWorkSiteRoadAccess>(true);
                        if (roadAccess == null)
                        {
                            issues.Add("Work site '" + site.SiteId + "' has no road-access link.");
                        }
                        else if (!roadAccess.ValidateAgainst(roads, out string roadAccessError))
                        {
                            issues.Add("Work site '" + site.SiteId + "' road access: " + roadAccessError);
                        }
                    }
                }
            }

            if (contracts != null)
            {
                var contractIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < contracts.Count; i++)
                {
                    DeliveryContractDefinition contract = contracts[i];
                    if (contract == null)
                    {
                        issues.Add("Delivery contract entry " + i + " is missing.");
                        continue;
                    }

                    if (!contract.Validate(out string contractError))
                    {
                        issues.Add("Contract '" + contract.name + "': " + contractError);
                        continue;
                    }

                    if (!contractIds.Add(contract.ContractId))
                        issues.Add("Duplicate delivery contract ID: " + contract.ContractId + ".");

                    if (!sitesById.TryGetValue(contract.DeliverySiteId, out WorldWorkSiteIdentity destination))
                    {
                        issues.Add("Contract '" + contract.ContractId + "' targets missing work site '" + contract.DeliverySiteId + "'.");
                        continue;
                    }

                    if (!destination.AcceptsContractDeliveries)
                        issues.Add("Contract '" + contract.ContractId + "' targets work site '" +
                            destination.SiteId + "' which is not marked as a delivery destination.");
                    if (deliveryZoneSiteIds != null && !deliveryZoneSiteIds.Contains(destination.SiteId))
                        issues.Add("Contract '" + contract.ContractId + "' has no physical ContractDeliveryZone at destination '" +
                            destination.SiteId + "'.");
                    if (suppliedMaterialTypes != null && !suppliedMaterialTypes.Contains(contract.RequiredMaterial))
                        issues.Add("Contract '" + contract.ContractId + "' requires material '" +
                            contract.RequiredMaterial + "' but no linked supplier station provides it.");
                }
            }

            return issues;
        }

        private static void AddPrefixed(List<string> destination, string prefix, List<string> source)
        {
            for (int i = 0; i < source.Count; i++)
                destination.Add(prefix + ": " + source[i]);
        }
    }
}
