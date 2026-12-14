using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>One connected controller on Choose controller.</summary>
    public sealed partial class ControllerChoice(IController controller) : ObservableObject
    {
        public IController Controller { get; } = controller;

        public string Name => Controller.Name;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Detail))]
        private bool _isPicked;

        /// <summary>"Selected" under the picked controller, so color is not the only sign.</summary>
        public string Detail => IsPicked ? Localizer.Get("SetupChosen") : string.Empty;
    }

    /// <summary>Choose controller: shown when more than one is connected (SCR-SETUP-007 to SCR-SETUP-009).</summary>
    public sealed partial class ChooseStepViewModel : SetupStepViewModel
    {
        private readonly SetupFlowViewModel _flow;

        public ChooseStepViewModel(SetupFlowViewModel flow)
        {
            ArgumentNullException.ThrowIfNull(flow);
            _flow = flow;
            Rebuild();
            _flow.Controllers.Controllers.CollectionChanged += OnControllersChanged;
        }

        public override int StepNumber => 1;

        public ObservableCollection<ControllerChoice> Choices { get; } = [];

        public override void OnPress(IController controller, ControllerInput input) => Pick(controller);

        private bool CanContinue() => Choices.Any(c => c.IsPicked);

        [RelayCommand]
        private void Choose(ControllerChoice? choice)
        {
            if (choice is not null)
            {
                Pick(choice.Controller);
            }
        }

        [RelayCommand(CanExecute = nameof(CanContinue))]
        private void Continue()
        {
            _flow.Controllers.SelectedController = Choices.First(c => c.IsPicked).Controller;
            _flow.GoTo(new NetworkStepViewModel(_flow));
        }

        private void Pick(IController controller)
        {
            foreach (ControllerChoice choice in Choices)
            {
                choice.IsPicked = ReferenceEquals(choice.Controller, controller);
            }

            ContinueCommand.NotifyCanExecuteChanged();
        }

        private void Rebuild()
        {
            IController? picked = Choices.FirstOrDefault(c => c.IsPicked)?.Controller;
            Choices.Clear();
            foreach (IController controller in _flow.Controllers.Controllers)
            {
                Choices.Add(new ControllerChoice(controller) { IsPicked = ReferenceEquals(controller, picked) });
            }
        }

        private void OnControllersChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            Rebuild();
            ContinueCommand.NotifyCanExecuteChanged();
        }

        protected override void Release()
        {
            _flow.Controllers.Controllers.CollectionChanged -= OnControllersChanged;
            base.Release();
        }
    }
}
