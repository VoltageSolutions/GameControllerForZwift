using System.Windows;
using System.Windows.Automation.Peers;

namespace GameControllerForZwift.UI.WPF.Views.Setup
{
    /// <summary>Tells screen readers that a live region changed (UX-A-025).</summary>
    internal static class LiveRegion
    {
        public static void Announce(UIElement element)
        {
            AutomationPeer? peer = UIElementAutomationPeer.FromElement(element) ?? UIElementAutomationPeer.CreatePeerForElement(element);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
