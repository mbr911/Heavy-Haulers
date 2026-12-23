using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// TEST_ONLY — temporary keyboard driving for editor testing (roads/map checks).
    /// Drives the existing HUD pedal sliders and steering through TruckTouchDrivingInput,
    /// so gearbox/clutch logic stays untouched. Not final controls.
    /// Delete this file (and its .meta) to remove it completely.
    /// Keys: W/Up throttle, S/Down brake, A/D or Left/Right steer, C clutch,
    /// Space handbrake (hold), E gear up, Q gear down, R reverse, F forward.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TestOnlyKeyboardDrivingInput : MonoBehaviour
    {
        private static bool created;

        private TruckTouchDrivingInput touchInput;
        private Slider throttleSlider;
        private Slider brakeSlider;
        private Slider clutchSlider;
        private float steeringValue;
        private bool logged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForTesting()
        {
            if (created || !Application.isPlaying)
                return;
            created = true;
            GameObject go = new GameObject("TEST_ONLY_KeyboardDrivingInput");
            DontDestroyOnLoad(go);
            go.AddComponent<TestOnlyKeyboardDrivingInput>();
        }

        private void OnDestroy()
        {
            created = false;
            ApplyPedals(0f, 0f, 0f);
            if (touchInput != null)
            {
                touchInput.ApplySteering(0f);
                if (touchInput.Vehicle != null)
                    touchInput.Vehicle.SetHandbrake(false);
            }
        }

        private void Update()
        {
            if (touchInput == null)
                ResolveInputs();
            if (touchInput == null || touchInput.Vehicle == null)
                return;

            if (!logged)
            {
                logged = true;
                Debug.Log("[TEST_ONLY] Keyboard driving active: W/S throttle/brake, A/D steer, " +
                          "C clutch, Space handbrake, E/Q gear up/down, R reverse, F forward. " +
                          "Delete TestOnlyKeyboardDrivingInput.cs to remove.", this);
            }

            float throttleTarget = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            float brakeTarget = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            float clutchTarget = Input.GetKey(KeyCode.C) ? 1f : 0f;

            float steeringTarget = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                steeringTarget = -1f;
            else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                steeringTarget = 1f;

            float delta = Time.unscaledDeltaTime;
            steeringValue = Mathf.MoveTowards(steeringValue, steeringTarget,
                (steeringTarget == 0f ? 3.5f : 2.5f) * delta);

            ApplyPedals(
                MoveTowards(throttleSlider != null ? throttleSlider.value : 0f, throttleTarget, delta),
                MoveTowards(brakeSlider != null ? brakeSlider.value : 0f, brakeTarget, delta),
                MoveTowards(clutchSlider != null ? clutchSlider.value : 0f, clutchTarget, delta));
            touchInput.ApplySteering(steeringValue);
            touchInput.Vehicle.SetHandbrake(Input.GetKey(KeyCode.Space));

            if (Input.GetKeyDown(KeyCode.E))
                touchInput.ShiftUp();
            if (Input.GetKeyDown(KeyCode.Q))
                touchInput.ShiftDown();
            if (Input.GetKeyDown(KeyCode.R))
                touchInput.SelectReverse();
            if (Input.GetKeyDown(KeyCode.F))
                touchInput.SelectForward();
        }

        private static float MoveTowards(float current, float target, float deltaTime)
        {
            return Mathf.MoveTowards(current, target, 2.5f * deltaTime);
        }

        private void ApplyPedals(float throttle, float brake, float clutch)
        {
            if (throttleSlider != null)
                throttleSlider.value = throttle;
            if (brakeSlider != null)
                brakeSlider.value = brake;
            if (clutchSlider != null)
                clutchSlider.value = clutch;
        }

        private void ResolveInputs()
        {
            touchInput = FindAnyObjectByType<TruckTouchDrivingInput>(FindObjectsInactive.Include);
            if (touchInput == null)
                return;

            foreach (Slider slider in FindObjectsByType<Slider>(FindObjectsInactive.Include))
            {
                if (slider.name == "Throttle")
                    throttleSlider = slider;
                else if (slider.name == "ServiceBrake")
                    brakeSlider = slider;
                else if (slider.name == "Clutch")
                    clutchSlider = slider;
            }
        }
    }
}
