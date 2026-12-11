using UnityEngine;
using UnityEngine.InputSystem;

namespace HeavyHaulers.Vehicle
{
    [RequireComponent(typeof(TruckVehicleController))]
    public sealed class PrototypeKeyboardInput : MonoBehaviour
    {
        private TruckVehicleController truck;
        private int selectedGear = 1;
        private bool keyboardPedalsWereActive;
        private bool keyboardSteeringWasActive;

        private void Awake()
        {
            truck = GetComponent<TruckVehicleController>();
        }

        private void Update()
        {
            if (Keyboard.current == null || truck == null)
                return;

            Keyboard keyboard = Keyboard.current;
            float throttle = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f;
            float brake = keyboard.spaceKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f;
            float steering = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                             (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);

            // Only write pedal controls while keyboard pedals are in use.
            // Otherwise this component would overwrite touch-slider input with zero every frame.
            bool keyboardPedalsActive = throttle > 0f || brake > 0f;
            if (keyboardPedalsActive || keyboardPedalsWereActive)
                truck.SetControls(throttle, brake);
            keyboardPedalsWereActive = keyboardPedalsActive;

            bool keyboardSteeringActive = steering != 0f;
            if (keyboardSteeringActive || keyboardSteeringWasActive)
                truck.SetSteering(steering);
            keyboardSteeringWasActive = keyboardSteeringActive;
            truck.SetHandbrake(keyboard.sKey.isPressed);

            bool gearRequested = false;
            if (keyboard.eKey.wasPressedThisFrame)
            {
                selectedGear = Mathf.Min(truck.Profile.forwardGears, selectedGear + 1);
                gearRequested = true;
            }
            if (keyboard.qKey.wasPressedThisFrame)
            {
                selectedGear = Mathf.Max(1, selectedGear - 1);
                gearRequested = true;
            }
            if (keyboard.rKey.wasPressedThisFrame)
            {
                selectedGear = -1;
                gearRequested = true;
            }
            if (keyboard.nKey.wasPressedThisFrame)
            {
                selectedGear = 0;
                gearRequested = true;
            }
            if (keyboard.fKey.wasPressedThisFrame)
            {
                selectedGear = 1;
                gearRequested = true;
            }

            // Request a shift only on a fresh gear-key press, never once per frame.
            if (gearRequested && selectedGear != truck.CurrentGear && !truck.TrySetGear(selectedGear))
                selectedGear = truck.CurrentGear;
        }
    }
}