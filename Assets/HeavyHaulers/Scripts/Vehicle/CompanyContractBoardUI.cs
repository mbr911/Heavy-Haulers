using System;
using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Builds a lightweight contract board from configured contract definitions.
    /// The prefab must contain a legacy Unity UI Text child.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanyContractBoardUI : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private Transform contractListRoot;
        [SerializeField] private Button contractButtonPrefab;
        [SerializeField] private Button cancelContractButton;
        [SerializeField] private Text activeContractText;
        [SerializeField] private Text statusText;
        [Header("Delivery receipt")]
        [SerializeField] private GameObject deliveryReceiptPanel;
        [SerializeField] private GameObject deliveryFailurePanel;
        [SerializeField] private Text deliveryFailureText;
        [SerializeField] private Button retryDeliveryButton;
        [SerializeField] private Text deliveryTitleText;
        [SerializeField] private Text deliveryVolumeText;
        [SerializeField] private Text deliveryRewardText;
        [SerializeField] private Text deliveryBalanceText;
        [SerializeField] private Button nextContractButton;
        [SerializeField] private Button returnToHubButton;
        [Header("Navigation")]
        [SerializeField] private RoadNavigationTracker navigationTracker;
        [SerializeField] private string loadingRouteId = "atbara-loading-target";

        private readonly List<GameObject> spawnedRows = new List<GameObject>();

        public event Action NextContractRequested;
        public event Action DeliveryReceiptShown;
        public event Action ReturnToHubRequested;

        private void OnEnable()
        {
            if (contractBoard != null)
            {
                contractBoard.ContractAccepted += HandleContractChanged;
                contractBoard.ContractCompleted += HandleContractCompleted;
                contractBoard.DeliveryReceiptCommitted += HandleDeliveryReceiptCommitted;
                contractBoard.DeliveryCompletionFailed += HandleDeliveryCompletionFailed;
            }

            if (cancelContractButton != null)
                cancelContractButton.onClick.AddListener(CancelActiveContract);
            if (nextContractButton != null)
                nextContractButton.onClick.AddListener(RequestNextContract);
            if (returnToHubButton != null)
                returnToHubButton.onClick.AddListener(RequestReturnToHub);
            if (retryDeliveryButton != null)
                retryDeliveryButton.onClick.AddListener(RetryDeliveryCompletion);
            if (deliveryReceiptPanel != null)
                deliveryReceiptPanel.SetActive(false);
            if (deliveryFailurePanel != null)
                deliveryFailurePanel.SetActive(false);
            PlayerTextLocalization.Set(nextContractButton == null ? null : nextContractButton.GetComponentInChildren<Text>(), "Next contract");
            PlayerTextLocalization.Set(returnToHubButton == null ? null : returnToHubButton.GetComponentInChildren<Text>(), "Back to hub");

            Refresh();
        }

        private void OnDisable()
        {
            if (contractBoard != null)
            {
                contractBoard.ContractAccepted -= HandleContractChanged;
                contractBoard.ContractCompleted -= HandleContractCompleted;
                contractBoard.DeliveryReceiptCommitted -= HandleDeliveryReceiptCommitted;
                contractBoard.DeliveryCompletionFailed -= HandleDeliveryCompletionFailed;
            }

            if (cancelContractButton != null)
                cancelContractButton.onClick.RemoveListener(CancelActiveContract);
            if (nextContractButton != null)
                nextContractButton.onClick.RemoveListener(RequestNextContract);
            if (returnToHubButton != null)
                returnToHubButton.onClick.RemoveListener(RequestReturnToHub);
            if (retryDeliveryButton != null)
                retryDeliveryButton.onClick.RemoveListener(RetryDeliveryCompletion);
        }

        public void Refresh()
        {
            if (contractListRoot == null || contractButtonPrefab == null || contractBoard == null)
                return;

            ClearContractRows();
            DeliveryContractDefinition active = contractBoard.ActiveContract;
            CompanySaveSystem save = contractBoard.CareerSave;
            bool careerReady = save != null && save.IsInitialized;
            bool hasActiveContract = contractBoard.HasActiveContract;
            bool canAccept = careerReady && !hasActiveContract;

            if (hasActiveContract)
                SetText(statusText, "Finish current contract first before accepting another.");

            if (contractBoard.AvailableContracts != null)
            {
                foreach (DeliveryContractDefinition definition in contractBoard.AvailableContracts)
                {
                    if (definition == null)
                        continue;

                    string contractId = definition.ContractId;
                    bool completed = careerReady && ContainsCompleted(save, contractId);
                    bool selected = active != null &&
                        string.Equals(active.ContractId, contractId, StringComparison.OrdinalIgnoreCase);

                    Button row = Instantiate(contractButtonPrefab, contractListRoot);
                    spawnedRows.Add(row.gameObject);
                    row.interactable = canAccept && !completed;
                    Text label = row.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        string state = completed ? "COMPLETED" : selected ? "ACTIVE" : "AVAILABLE";
                        PlayerTextLocalization.Set(label, "{0} | {1} | {2} m3 | Reward {3} SDG | {4}",
                            definition.DisplayName,
                            definition.RequiredMaterial.ToString(),
                            definition.RequiredVolumeCubicMetres.ToString("0.##"),
                            definition.RewardFunds.ToString("N0"),
                            state);
                    }

                    row.onClick.AddListener(() => AcceptContract(contractId));
                }
            }

            if (cancelContractButton != null)
                cancelContractButton.interactable = hasActiveContract && careerReady;

            if (active == null)
            {
                SetText(activeContractText, !careerReady
                    ? "Load or create a company career to use contracts."
                    : hasActiveContract
                        ? "The saved active contract is missing from the catalog. Cancel it to continue."
                        : "No active contract.");
                return;
            }

            float delivered = save == null ? 0f : save.ActiveContractDeliveredVolumeCubicMetres;
            float remaining = Mathf.Max(0f, active.RequiredVolumeCubicMetres - delivered);
            PlayerTextLocalization.Set(activeContractText, "contract.active.details",
                active.DisplayName,
                active.DeliverySiteId,
                active.RequiredMaterial.ToString(),
                delivered.ToString("0.00"),
                active.RequiredVolumeCubicMetres.ToString("0.00"),
                remaining.ToString("0.00"));
        }

        public void AcceptContract(string contractId)
        {
            if (contractBoard == null)
                return;

            if (contractBoard.TryAccept(contractId, out string error))
            {
                SetText(statusText, "Contract accepted.");
                // SetDestination takes a route id, not a world position.
                if (navigationTracker == null)
                    navigationTracker = FindFirstObjectByType<RoadNavigationTracker>();
                if (navigationTracker != null)
                    navigationTracker.SetDestination(loadingRouteId);
            }
            else
                SetText(statusText, error);

            Refresh();
        }

        public void CancelActiveContract()
        {
            if (contractBoard == null)
                return;

            if (contractBoard.CancelActiveContract(out string error))
                SetText(statusText, "Active contract cancelled.");
            else
                SetText(statusText, error);

            Refresh();
        }

        private void HandleContractChanged(DeliveryContractDefinition definition)
        {
            if (definition == null)
                SetText(statusText, string.Empty);
            else
                SetText(statusText, "Accepted: {0}", definition.DisplayName);
            Refresh();
        }

        private void HandleContractCompleted(DeliveryContractDefinition definition)
        {
            if (definition == null)
                SetText(statusText, "Contract completed.");
            else
                SetText(statusText, "Completed: {0}", definition.DisplayName);
            Refresh();
        }

        private void HandleDeliveryReceiptCommitted(
            DeliveryContractDefinition definition, float deliveredVolume, long balanceAfterCommit)
        {
            if (definition == null)
                return;

            if (deliveryFailurePanel != null)
                deliveryFailurePanel.SetActive(false);
            if (deliveryReceiptPanel != null)
                deliveryReceiptPanel.SetActive(true);

            PlayerTextLocalization.Set(deliveryTitleText, "Delivered");
            PlayerTextLocalization.Set(deliveryVolumeText, "Delivered amount: {0} / {1} m3",
                deliveredVolume.ToString("0.00"),
                definition.RequiredVolumeCubicMetres.ToString("0.00"));
            PlayerTextLocalization.Set(deliveryRewardText, "Reward: +{0}",
                definition.RewardFunds.ToString("N0"));
            PlayerTextLocalization.Set(deliveryBalanceText, "New balance: {0}",
                balanceAfterCommit.ToString("N0"));
            DeliveryReceiptShown?.Invoke();
        }

        private void HandleDeliveryCompletionFailed(string error)
        {
            if (deliveryReceiptPanel != null)
                deliveryReceiptPanel.SetActive(false);
            if (deliveryFailurePanel != null)
                deliveryFailurePanel.SetActive(true);
            PlayerTextLocalization.Set(deliveryFailureText, "delivery.completion.failed", error);
            if (retryDeliveryButton != null)
                PlayerTextLocalization.Set(retryDeliveryButton.GetComponentInChildren<Text>(), "Retry delivery save");
        }

        private void RetryDeliveryCompletion()
        {
            if (contractBoard == null)
                return;

            if (deliveryFailureText != null)
                PlayerTextLocalization.Set(deliveryFailureText, "Retrying delivery completion...");
            if (retryDeliveryButton != null)
                retryDeliveryButton.interactable = false;

            bool committed = contractBoard.RetryLastDeliveryCompletion(out string error);
            if (retryDeliveryButton != null)
                retryDeliveryButton.interactable = true;
            if (!committed && deliveryFailurePanel != null)
                deliveryFailurePanel.SetActive(true);
        }

        private void RequestNextContract()
        {
            if (deliveryReceiptPanel != null)
                deliveryReceiptPanel.SetActive(false);
            NextContractRequested?.Invoke();
        }

        private void RequestReturnToHub()
        {
            if (deliveryReceiptPanel != null)
                deliveryReceiptPanel.SetActive(false);
            ReturnToHubRequested?.Invoke();
        }

        private void ClearContractRows()
        {
            // Destroy only rows spawned by Refresh; static title/buttons share this root.
            for (int i = spawnedRows.Count - 1; i >= 0; i--)
            {
                if (spawnedRows[i] != null)
                    Destroy(spawnedRows[i]);
            }
            spawnedRows.Clear();
        }

        private static bool ContainsCompleted(CompanySaveSystem save, string contractId)
        {
            if (save == null || string.IsNullOrWhiteSpace(contractId))
                return false;

            foreach (string completedId in save.CompletedContractIds)
            {
                if (string.Equals(completedId, contractId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static void SetText(Text target, string value, params object[] arguments)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value, arguments);
        }
    }
}