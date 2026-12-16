namespace GameControllerForZwift.Core.Configurations
{
    /// <summary>Where the mini overlay's top left corner was last left on the screen (SCR-OVL-012).</summary>
    /// <param name="Left">The distance from the left edge of the virtual screen, in device-independent pixels.</param>
    /// <param name="Top">The distance from the top edge of the virtual screen, in device-independent pixels.</param>
    public sealed record OverlayPosition(double Left, double Top);
}
