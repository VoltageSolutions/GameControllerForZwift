using GameControllerForZwift.Core;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.Startup;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels.Setup
{
    /// <summary>A controller whose buttons a test holds and lets go.</summary>
    internal sealed class PressableController
    {
        public PressableController(string name = "Xbox Series X Controller", ControllerKind kind = ControllerKind.Xbox)
        {
            Controller = Substitute.For<IController>();
            Controller.Name.Returns(name);
            Controller.Kind.Returns(kind);
            Controller.VendorId.Returns((ushort)0x045E);
            Controller.ProductId.Returns((ushort)0x0B13);
            Controller.ReadData().Returns(_ => Data);
        }

        public IController Controller { get; }

        public ControllerData Data { get; set; } = new();
    }

    internal sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 9, 3, 7, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }

    /// <summary>First run over fakes: controllers, Zwift, the network start, and the settings file in a temp folder.</summary>
    internal sealed class SetupTestContext : IDisposable
    {
        private readonly ConfigurationTestContext _context = new();
        private readonly List<IController> _connected = [];

        public SetupTestContext(params PressableController[] controllers)
        {
            _connected.AddRange(controllers.Select(c => c.Controller));
            _context.DataIntegrator.GetControllers().Returns(_ => _connected.ToList());
            Controllers = new ControllerSetupViewModel(_context.DataIntegrator, _context.ProfileService, _context.Store,
                _context.Settings, _context.Dialogs, _context.Matcher);
            Zwift = new ZwiftStatus(Connection);
            Network = new NetworkStartup(() =>
            {
                NetworkStarts++;
                return Task.CompletedTask;
            }, NullLogger<NetworkStartup>.Instance);
            Flow = new SetupFlowViewModel(Controllers, Zwift, Network, _context.Dialogs, Navigation, Time, OpenedUris.Add);
            Shell = new MainWindowViewModel(Navigation, Zwift);
            FirstRun = new FirstRun(_context.Settings, Network, Flow, Shell);
        }

        public ConfigurationTestContext Configuration => _context;

        public ControllerSetupViewModel Controllers { get; }

        public IZwiftConnection Connection { get; } = Substitute.For<IZwiftConnection>();

        public ZwiftStatus Zwift { get; }

        public INavigationService Navigation { get; } = Substitute.For<INavigationService>();

        public NetworkStartup Network { get; }

        public int NetworkStarts { get; private set; }

        public ManualTime Time { get; } = new();

        public List<string> OpenedUris { get; } = [];

        public SetupFlowViewModel Flow { get; }

        public MainWindowViewModel Shell { get; }

        public FirstRun FirstRun { get; }

        public T Step<T>() where T : SetupStepViewModel => Assert.IsType<T>(Flow.Current);

        public void SetZwift(bool connected)
        {
            Connection.ConnectionChanged += Raise.Event<EventHandler<bool>>(Connection, connected);
        }

        /// <summary>Presses a button and lets it go, the way the poll sees it.</summary>
        public void Press(PressableController controller, Action<ControllerData> press)
        {
            controller.Data = new ControllerData();
            Flow.Poll();
            var data = new ControllerData();
            press(data);
            controller.Data = data;
            Flow.Poll();
            controller.Data = new ControllerData();
            Flow.Poll();
        }

        public void Connect(PressableController controller)
        {
            _connected.Add(controller.Controller);
            Controllers.DetectControllers();
        }

        public void Disconnect(PressableController controller)
        {
            _connected.Remove(controller.Controller);
            Controllers.DetectControllers();
        }

        public void MapBumperToShiftUp() =>
            Controllers.ShoulderFunctionMappings.First(m => m.SelectedInput == ControllerInput.RightBumper).SelectedZwiftFunction = ZwiftFunction.ShiftUp;

        /// <summary>Starts first run and opens Connect controller, which Get started opens from Welcome.</summary>
        public void StartAtConnect()
        {
            Flow.Start();
            Step<WelcomeStepViewModel>().GetStartedCommand.Execute(null);
        }

        /// <summary>Walks from the first screen to Try a shift.</summary>
        public void WalkToTryShift(PressableController controller)
        {
            StartAtConnect();
            Press(controller, d => d.LeftBumper = true);
            Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
            Step<PairZwiftStepViewModel>().ContinueCommand.Execute(null);
        }

        public void Dispose()
        {
            Flow.Dispose();
            _context.Dispose();
        }
    }
}
