using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    public enum WorldFeatureKind
    {
        Settlement, Road, Railway, Waterway, Bridge, Building,
        IndustrialSite, Quarry, LoadingSite, DeliverySite, Landmark, Other
    }

    public enum WorldFeatureConfidence { Unverified, Probable, Verified, Excluded }

    [Serializable]
    public sealed class WorldMapFeature
    {
        [SerializeField] private string sourceDataset;
        [SerializeField] private string sourceId;
        [SerializeField] private WorldFeatureKind kind;
        [SerializeField] private string nameArabic;
        [SerializeField] private string nameEnglish;
        [SerializeField] private string[] alternateNames = Array.Empty<string>();
        [SerializeField] private double latitude;
        [SerializeField] private double longitude;
        [SerializeField] private double elevationMetres;
        [SerializeField] private WorldFeatureConfidence confidence;
        [SerializeField] private string sourceUrl;
        [SerializeField] private string sourceLicence;
        [SerializeField] private string retrievalDateIso;
        [SerializeField, TextArea(2, 8)] private string originalTagsJson;

        public string SourceDataset => sourceDataset;
        public string SourceId => sourceId;
        public WorldFeatureKind Kind => kind;
        public string NameArabic => nameArabic;
        public string NameEnglish => nameEnglish;
        public IReadOnlyList<string> AlternateNames => alternateNames;
        public double Latitude => latitude;
        public double Longitude => longitude;
        public double ElevationMetres => elevationMetres;
        public WorldFeatureConfidence Confidence => confidence;
        public string SourceUrl => sourceUrl;
        public string SourceLicence => sourceLicence;
        public string RetrievalDateIso => retrievalDateIso;
        public string OriginalTagsJson => originalTagsJson;

        public string GetDisplayName(bool preferArabic) => preferArabic
            ? (!string.IsNullOrWhiteSpace(nameArabic) ? nameArabic : nameEnglish)
            : (!string.IsNullOrWhiteSpace(nameEnglish) ? nameEnglish : nameArabic);
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/World/Map Feature Catalog", fileName = "WorldMapFeatureCatalog")]
    public sealed class WorldMapFeatureCatalog : ScriptableObject
    {
        [SerializeField] private WorldMapFeature[] features = Array.Empty<WorldMapFeature>();
        public IReadOnlyList<WorldMapFeature> Features => features;
        public int FeatureCount => features != null ? features.Length : 0;

        public WorldMapFeature FindBySourceId(string dataset, string sourceId)
        {
            if (string.IsNullOrWhiteSpace(dataset) || string.IsNullOrWhiteSpace(sourceId) || features == null)
                return null;
            for (int i = 0; i < features.Length; i++)
            {
                WorldMapFeature feature = features[i];
                if (feature != null &&
                    string.Equals(feature.SourceDataset, dataset, StringComparison.Ordinal) &&
                    string.Equals(feature.SourceId, sourceId, StringComparison.Ordinal))
                    return feature;
            }
            return null;
        }

        public bool TryGetWorldPosition(int featureIndex, WorldGeographicReference reference,
            out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (reference == null || features == null || featureIndex < 0 || featureIndex >= features.Length)
                return false;
            WorldMapFeature feature = features[featureIndex];
            return feature != null && reference.TryToWorldPosition(
                feature.Latitude, feature.Longitude, feature.ElevationMetres, out worldPosition);
        }

        public bool Validate(out List<string> errors)
        {
            errors = new List<string>();
            if (features == null || features.Length == 0)
            {
                errors.Add("The map feature catalog is empty.");
                return false;
            }

            var sourceKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < features.Length; i++)
            {
                WorldMapFeature feature = features[i];
                if (feature == null)
                {
                    errors.Add("Feature at index " + i + " is null.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(feature.SourceDataset))
                    errors.Add("Feature at index " + i + " has no source dataset.");
                if (string.IsNullOrWhiteSpace(feature.SourceId))
                    errors.Add("Feature at index " + i + " has no source ID.");
                if (string.IsNullOrWhiteSpace(feature.NameArabic) &&
                    string.IsNullOrWhiteSpace(feature.NameEnglish) &&
                    (feature.AlternateNames == null || feature.AlternateNames.Count == 0))
                    errors.Add("Feature at index " + i + " has no recorded name.");
                if (feature.Latitude < -90d || feature.Latitude > 90d ||
                    feature.Longitude < -180d || feature.Longitude > 180d ||
                    double.IsNaN(feature.Latitude) || double.IsInfinity(feature.Latitude) ||
                    double.IsNaN(feature.Longitude) || double.IsInfinity(feature.Longitude))
                    errors.Add("Feature at index " + i + " has invalid coordinates.");
                if (!double.IsNaN(feature.ElevationMetres) && !double.IsInfinity(feature.ElevationMetres))
                {
                    // Elevation may be negative; only non-finite values are invalid.
                }
                else
                    errors.Add("Feature at index " + i + " has invalid elevation.");

                if (!Enum.IsDefined(typeof(WorldFeatureKind), feature.Kind))
                    errors.Add("Feature at index " + i + " has an unknown feature kind.");
                if (!Enum.IsDefined(typeof(WorldFeatureConfidence), feature.Confidence))
                    errors.Add("Feature at index " + i + " has an unknown confidence value.");
                if (string.IsNullOrWhiteSpace(feature.SourceLicence))
                    errors.Add("Feature at index " + i + " has no source licence.");
                if (string.IsNullOrWhiteSpace(feature.SourceUrl))
                    errors.Add("Feature at index " + i + " has no source URL.");
                if (string.IsNullOrWhiteSpace(feature.RetrievalDateIso))
                    errors.Add("Feature at index " + i + " has no retrieval date.");

                string key = feature.SourceDataset + "\\u001f" + feature.SourceId;
                if (!sourceKeys.Add(key))
                    errors.Add("Duplicate source feature key: " + key + ".");
            }
            return errors.Count == 0;
        }
    }
}
