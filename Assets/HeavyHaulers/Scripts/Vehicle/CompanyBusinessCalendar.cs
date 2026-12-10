using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Advances company payroll from gameplay time, without requiring the management dashboard to be open.
    /// The day length is a provisional prototype setting and should be balanced with the final game clock.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class CompanyBusinessCalendar : MonoBehaviour
    {
        [SerializeField, Min(60f)] private float secondsPerBusinessDay = 3600f;

        private CompanyBusinessSystem businessSystem;
        private float elapsedSeconds;
        private string lastLoggedError;

        public long CurrentBusinessDay => businessSystem == null ? 0L : businessSystem.BusinessDay;
        public float DayProgress => secondsPerBusinessDay <= 0f
            ? 0f : Mathf.Clamp01(elapsedSeconds / secondsPerBusinessDay);

        public event Action<long, long, long> BusinessDayAdvanced;

        private void Start()
        {
            businessSystem = CompanyBusinessSystem.Instance;
        }

        private void Update()
        {
            if (businessSystem == null)
                businessSystem = CompanyBusinessSystem.Instance;

            if (businessSystem == null || !businessSystem.IsInitialized || Time.deltaTime <= 0f)
                return;

            if (!TryAdvanceElapsedSeconds(Time.deltaTime, out _, out string error))
            {
                if (!string.Equals(lastLoggedError, error, StringComparison.Ordinal))
                {
                    Debug.LogWarning("[CompanyCalendar] " + error, this);
                    lastLoggedError = error;
                }
                return;
            }

            lastLoggedError = null;
        }

        public bool TryAdvanceElapsedSeconds(float deltaSeconds, out int daysAdvanced, out string error)
        {
            daysAdvanced = 0;
            error = string.Empty;

            if (businessSystem == null || !businessSystem.IsInitialized)
            {
                error = "Company business data is not initialized; calendar time is waiting.";
                return false;
            }

            if (!TryCalculateElapsed(elapsedSeconds, deltaSeconds, secondsPerBusinessDay,
                out int dueDays, out float remainder))
            {
                error = "Calendar elapsed time or configured business-day duration is invalid.";
                return false;
            }

            double accumulatedSeconds = (double)elapsedSeconds + deltaSeconds;
            for (int i = 0; i < dueDays; i++)
            {
                if (businessSystem.BusinessDay == long.MaxValue)
                {
                    elapsedSeconds = (float)(accumulatedSeconds - daysAdvanced * (double)secondsPerBusinessDay);
                    error = "Company business-day counter is exhausted.";
                    return false;
                }

                long nextDay = businessSystem.BusinessDay + 1L;
                if (!businessSystem.TryAdvanceBusinessDay(nextDay,
                    out long payrollPaid, out long payrollOutstanding, out error))
                {
                    elapsedSeconds = (float)(accumulatedSeconds - daysAdvanced * (double)secondsPerBusinessDay);
                    if (string.IsNullOrEmpty(error))
                        error = "Company payroll could not be committed; the calendar will retry.";
                    return false;
                }

                daysAdvanced++;
                BusinessDayAdvanced?.Invoke(nextDay, payrollPaid, payrollOutstanding);
            }

            elapsedSeconds = remainder;
            return true;
        }

        public static bool TryCalculateElapsed(
            float currentElapsedSeconds,
            float deltaSeconds,
            float dayDurationSeconds,
            out int completedDays,
            out float remainderSeconds)
        {
            completedDays = 0;
            remainderSeconds = currentElapsedSeconds;

            if (!IsFinite(currentElapsedSeconds) || !IsFinite(deltaSeconds) ||
                !IsFinite(dayDurationSeconds) || currentElapsedSeconds < 0f ||
                deltaSeconds < 0f || dayDurationSeconds < 60f)
                return false;

            double total = (double)currentElapsedSeconds + deltaSeconds;
            double days = Math.Floor(total / dayDurationSeconds);
            if (double.IsNaN(days) || double.IsInfinity(days) || days > int.MaxValue)
                return false;

            double remainder = total - days * dayDurationSeconds;
            if (remainder < 0d || remainder >= dayDurationSeconds + 0.001d)
                return false;

            completedDays = (int)days;
            remainderSeconds = (float)Math.Max(0d, remainder);
            return IsFinite(remainderSeconds);
        }

        private void OnValidate()
        {
            secondsPerBusinessDay = IsFinite(secondsPerBusinessDay)
                ? Mathf.Clamp(secondsPerBusinessDay, 60f, 86400f)
                : 3600f;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
