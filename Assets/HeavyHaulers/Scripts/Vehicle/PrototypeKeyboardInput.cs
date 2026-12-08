using UnityEngine;
using UnityEngine.InputSystem;

namespace HeavyHaulers.Vehicle
{
    [RequireComponent(typeof(TruckVehicleController))]
    public sealed class PrototypeKeyboardInput : MonoBehaviour
    {
        private TruckVehicleController truck;
        private int selectedGear = 1;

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
            truck.SetControls(throttle, brake);
            truck.SetSteering(steering);
            truck.SetHandbrake(keyboard.sKey.isPressed);

            if (keyboard.eKey.wasPressedThisFrame)
                selectedGear = Mathf.Min(truck.Profile.forwardGears, selectedGear + 1);
            if (keyboard.qKey.wasPressedThisFrame)
                selectedGear = Mathf.Max(1, selectedGear - 1);
            if (keyboard.rKey.wasPressedThisFrame)
                selectedGear = -1;
            if (keyboard.nKey.wasPressedThisFrame)
                selectedGear = 0;
            if (keyboard.fKey.wasPressedThisFrame)
                selectedGear = 1;

            if (truck.TrySetGear(selectedGear))
                return;

            selectedGear = truck.CurrentGear;
        }
    }
}