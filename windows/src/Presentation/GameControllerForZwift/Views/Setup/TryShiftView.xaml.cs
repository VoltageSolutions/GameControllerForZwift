using System.Windows.Controls;
using System.Windows.Data;

namespace GameControllerForZwift.UI.WPF.Views.Setup
{
    /// <summary>The first-run screen of the same name (docs/spec/screens/setup.md).</summary>
    public partial class TryShiftView : UserControl
    {
        public TryShiftView()
        {
            InitializeComponent();
        }

        // Screen readers announce the change.
        private void ZwiftStatusText_TargetUpdated(object? sender, DataTransferEventArgs e) => LiveRegion.Announce(ZwiftStatusText);

        // Screen readers announce the change.
        private void PressedText_TargetUpdated(object? sender, DataTransferEventArgs e) => LiveRegion.Announce(PressedText);
    }
}
