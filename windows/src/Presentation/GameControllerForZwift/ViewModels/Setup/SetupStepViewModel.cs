using CommunityToolkit.Mvvm.ComponentModel;
using GameControllerForZwift.Core.Controller;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>
    /// One first-run screen. A controller press only reaches <see cref="OnPress"/>, which finds or picks something. It
    /// never moves on or goes back (SCR-SETUP-030).
    /// </summary>
    public abstract class SetupStepViewModel : ObservableObject, IDisposable
    {
        /// <summary>The step of the two-step indicator: 1 for the controller, 2 for Zwift, 0 for a screen outside the steps (SCR-SETUP-031).</summary>
        public abstract int StepNumber { get; }

        /// <summary>A button went down on a controller.</summary>
        public virtual void OnPress(IController controller, ControllerInput input)
        {
        }

        /// <summary>Called on every poll, for values that change with time.</summary>
        public virtual void Tick()
        {
        }

        /// <summary>Called when the screen shows again after Back.</summary>
        public virtual void Returned()
        {
        }

        public void Dispose()
        {
            Release();
            GC.SuppressFinalize(this);
        }

        /// <summary>Stops listening to what outlives the screen.</summary>
        protected virtual void Release()
        {
        }
    }
}
