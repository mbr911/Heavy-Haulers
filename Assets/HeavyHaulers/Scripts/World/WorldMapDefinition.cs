using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [CreateAssetMenu(menuName = "Heavy Haulers/World/Map Definition", fileName = "WorldMapDefinition")]
    public sealed class WorldMapDefinition : ScriptableObject
    {
        [SerializeField] private string mapId;
        [SerializeField] private string displayNameArabic;
        [SerializeField] private string displayNameEnglish;
        [SerializeField, TextArea(2, 6)] private string description;
        [SerializeField] private bool launchMap;
        [SerializeField] private bool playableOffline = true;
        [SerializeField] private Vector3 chunkWorldOrigin;
        [SerializeField] private WorldContentValidationProfile contentProfile;
        [SerializeField, TextArea(2, 6)] private string requiredAttribution;

        public string MapId => mapId;
        public string DisplayNameArabic => displayNameArabic;
        public string DisplayNameEnglish => displayNameEnglish;
        public string Description => description;
        public bool IsLaunchMap => launchMap;
        public bool PlayableOffline => playableOffline;
        public Vector3 ChunkWorldOrigin => chunkWorldOrigin;
        public WorldContentValidationProfile ContentProfile => contentProfile;
        public string RequiredAttribution => requiredAttribution;

        public string GetDisplayName(bool preferArabic) => preferArabic
            ? (!string.IsNullOrWhiteSpace(displayNameArabic) ? displayNameArabic : displayNameEnglish)
            : (!string.IsNullOrWhiteSpace(displayNameEnglish) ? displayNameEnglish : displayNameArabic);

        public List<string> Validate()
        {
            var issues = new List<string>();
            if (string.IsNullOrWhiteSpace(mapId))
                issues.Add("Map ID is empty.");
            if (string.IsNullOrWhiteSpace(displayNameArabic) &&
                string.IsNullOrWhiteSpace(displayNameEnglish))
                issues.Add("Map has no Arabic or English display name.");
            if (!IsFinite(chunkWorldOrigin))
                issues.Add("Map chunk origin contains a non-finite value.");
            if (contentProfile == null)
                issues.Add("Map content profile is not assigned.");
            else
                issues.AddRange(contentProfile.Validate());
            if (string.IsNullOrWhiteSpace(requiredAttribution))
                issues.Add("Map attribution text is missing.");
            if (launchMap && !playableOffline)
                issues.Add("The launch map must be playable offline.");
            return issues;
        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);
    }
}
