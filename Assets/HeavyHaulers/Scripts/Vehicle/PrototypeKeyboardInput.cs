using UnityEngine;
using UnityEngine.InputSystem;

namespace HeavyHaulers.Vehicle
{
    [RequireComponent(typeof(TruckVehicleController))]
    public sealed class PrototypeKeyboardInput : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumGear = 5;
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
            float brake = keyboard.spaceKey.isPressed || keyboard.sKey.isPressed ? 1f : 0f;
            truck.SetControls(throttle, brake);

            if (keyboard.eKey.wasPressedThisFrame)
                selectedGear = Mathf.Min(maximumGear, selectedGear + 1);
            if (keyboard.qKey.wasPressedThisFrame)
                selectedGear = Mathf.Max(-1, selectedGear - 1);
            if (keyboard.nKey.wasPressedThisFrame)
                selectedGear = 0;

            truck.SetGear(selectedGear);
        }
    }
}
