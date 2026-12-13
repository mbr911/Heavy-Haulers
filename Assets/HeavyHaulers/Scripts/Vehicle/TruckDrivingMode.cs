namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Player interaction mode. This never changes the truck's installed gearbox.
    /// </summary>
    public enum TruckDrivingMode
    {
        Realistic = 0,
        Easy = 1
    }

    /// <summary>
    /// Shift strategy used only while EASY driving mode is active.
    /// </summary>
    public enum EasyDriveProfile
    {
        Economy = 0,
        HighPerformance = 1
    }
}
