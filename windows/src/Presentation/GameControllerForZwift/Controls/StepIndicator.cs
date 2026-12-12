using GameControllerForZwift.UI.WPF.Localization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace GameControllerForZwift.UI.WPF.Controls
{
    /// <summary>
    /// The StepIndicator component: the two steps of first run, "1 Controller" and "2 Zwift", with the current one marked
    /// and the finished one checked (SCR-SETUP-031). A screen reader reads it as "Setup, step N of 2" (SCR-SETUP-032).
    /// Its template is in Resources/Components.Steps.xaml.
    /// </summary>
    public class StepIndicator : Control
    {
        /// <summary>Identifies <see cref="CurrentStep"/>.</summary>
        public static readonly DependencyProperty CurrentStepProperty = DependencyProperty.Register(
            nameof(CurrentStep), typeof(int), typeof(StepIndicator), new PropertyMetadata(1));

        static StepIndicator()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(StepIndicator), new FrameworkPropertyMetadata(typeof(StepIndicator)));
        }

        /// <summary>Gets or sets the step that shows, 1 or 2.</summary>
        public int CurrentStep
        {
            get => (int)GetValue(CurrentStepProperty);
            set => SetValue(CurrentStepProperty, value);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new StepIndicatorAutomationPeer(this);

        private sealed class StepIndicatorAutomationPeer(StepIndicator owner) : FrameworkElementAutomationPeer(owner)
        {
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

            protected override string GetClassNameCore() => nameof(StepIndicator);

            protected override string GetNameCore() => Localizer.Format("SetupStepsName", owner.CurrentStep);
        }
    }
}
