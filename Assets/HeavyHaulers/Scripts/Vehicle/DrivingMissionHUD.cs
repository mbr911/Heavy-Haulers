using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Keeps the active contract line and delivered-volume progress fixed while the speed dial moves.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingMissionHUD : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private CompanySaveSystem saveSystem;
        [SerializeField] private Text missionText;
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;

        private float nextRefresh;

        private void Awake()
        {
            if (contractBoard == null)
                contractBoard = FindFirstObjectByType<CompanyContractBoard>();
            if (saveSystem == null)
                saveSystem = FindFirstObjectByType<CompanySaveSystem>();
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 0.2f;
            Refresh();
        }

        public void Configure(CompanyContractBoard board, CompanySaveSystem save)
        {
            contractBoard = board;
            saveSystem = save;
            Refresh();
        }

        private void Refresh()
        {
            DeliveryContractDefinition contract = contractBoard == null ? null : contractBoard.ActiveContract;
            if (contract == null)
            {
                if (missionText != null) missionText.text = "—";
                if (progressText != null) progressText.text = "—";
                if (progressFill != null) progressFill.fillAmount = 0f;
                return;
            }

            float required = Mathf.Max(0f, contract.RequiredVolumeCubicMetres);
            float delivered = saveSystem == null ? 0f :
                Mathf.Max(0f, saveSystem.ActiveContractDeliveredVolumeCubicMetres);
            float progress = required <= 0.001f ? 0f : Mathf.Clamp01(delivered / required);
            if (missionText != null)
                missionText.text = PlayerTextLocalization.Display(contract.DisplayName);
            if (progressText != null)
                progressText.text = delivered.ToString("0.0") + " / " + required.ToString("0.0") + " m³";
            if (progressFill != null)
                progressFill.fillAmount = progress;
        }
    }
}