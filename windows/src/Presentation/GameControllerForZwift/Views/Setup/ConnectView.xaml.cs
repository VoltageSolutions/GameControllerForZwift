using System.Windows.Controls;
using System.Windows.Data;

namespace GameControllerForZwift.UI.WPF.Views.Setup
{
    /// <summary>The first-run screen of the same name (docs/spec/screens/setup.md).</summary>
    public partial class ConnectView : UserControl
    {
        public ConnectView()
        {
            InitializeComponent();
        }

        // Screen readers announce the change.
        private void PressedStatusText_TargetUpdated(object? sender, DataTransferEventArgs e) => LiveRegion.Announce(PressedStatusText);
    }
}
