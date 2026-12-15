using UnityEngine;

namespace HeavyHaulers.UI
{
    /// <summary>
    /// Marks a generated element with its index inside
    /// Docs/UI_Reference/ui_layout_1920x1080.json so the Editor can measure it
    /// against the ground-truth rectangle without guessing by eye.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiReferenceLayoutMarker : MonoBehaviour
    {
        [SerializeField] private string screenId;
        [SerializeField] private int elementIndex;

        public string ScreenId => screenId;
        public int ElementIndex => elementIndex;

        public void Configure(string id, int index)
        {
            screenId = id;
            elementIndex = index;
        }
    }
}
