using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Specialized;
using TradingPractice.Core.Integration;
using System.Globalization;
using TradingPractice.Core.Models;
using System.Windows.Input;
using TradingPractice.Wpf.Commands;
using TradingPractice.Core.Validation;
using TradingPractice.Wpf.Localization;

namespace TradingPractice.Wpf.ViewModels
{
    public class MainWindowViewModel : ViewModelBase, IDisposable
    {

        private readonly OrderValidator _orderValidator;
        private readonly LocalizationManager _localizationManager;
        private readonly IOfflineTradingEnvironment _offlineEnvironment;
        private readonly IUiDispatcher _uiDispatcher;
        private readonly HashSet<string> _submitting = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _cancelling = new HashSet<string>(StringComparer.Ordinal);
        private long _lastCommandSequence;
        private bool _disposed;
        private string _replayCsvPath = string.Empty;
        private double _replayAdvanceMilliseconds;
        private bool _isReplayBusy;
        private string _replayErrorMessage = string.Empty;
        private readonly RelayCommand _loadReplayCommand;
        private readonly RelayCommand _startReplayCommand;
        private readonly RelayCommand _advanceReplayCommand;
        private readonly RelayCommand _restartPracticeCommand;
        private Guid _tradingSessionGeneration = Guid.NewGuid();
        private EventHandler<OrderReportEventArgs> _sessionReportHandler;
        private bool _isRestartingPractice;
        private string _practiceRestartErrorMessage = string.Empty;
        private int _nextOrderId = 1;
        private string _statusMessageKey = "Status_Ready";
        private object[] _statusMessageArguments = new object[0];
        private string _statusMessageOverride;
        private string _symbol = "2330";
        private string _priceText = "100";
        private string _quantityText = "1";
        private OrderSide _selectedSide = OrderSide.Buy;
        private Order _selectedOrder;
        private readonly RelayCommand _submitCommand;
        private readonly RelayCommand _cancelCommand;
        private readonly RelayCommand _sendOrderCommand;
        private CultureInfo _selectedCulture;
        private TutorialSession _tutorialSession;
        private PracticeAttempt _practiceAttempt;
        private readonly RelayCommand _beginPracticeCommand;
        private bool _teachingEnabled;
        private Guid? _activeTeachingGeneration;
        private readonly RelayCommand _restartTeachingScenarioCommand;
        private string _teachingErrorKey;
        private string _teachingErrorDetail;

        public IReadOnlyList<TutorialScenarioDefinition> AvailableScenarios => TutorialScenarioDefinition.All;

        public TutorialScenarioDefinition SelectedScenario
        {
            get { return _tutorialSession?.Definition; }
            set
            {
                if (_isRestartingPractice) return;
                Guid tradingGeneration = _tradingSessionGeneration;
                UpdateTeachingInput(() =>
                {
                    if (tradingGeneration != _tradingSessionGeneration || !CanSelectScenario
                        || ReferenceEquals(SelectedScenario, value)) return;
                    _tutorialSession = value == null ? null : new TutorialSession(value);
                    _teachingErrorKey = null;
                    _teachingErrorDetail = null;
                    OnPropertyChanged(nameof(SelectedScenario));
                    OnPropertyChanged(nameof(TeachingProgress));
                    RaiseTeachingPresentation();
                    _restartTeachingScenarioCommand.RaiseCanExecuteChanged();
                    _beginPracticeCommand.RaiseCanExecuteChanged();
                });
            }
        }

        // Selection describes the next attempt; completed evidence keeps its original definition.
        private TutorialScenarioDefinition CurrentScenario => _practiceAttempt?.Definition ?? SelectedScenario;
        public bool CanSelectScenario => !_disposed && !_isRestartingPractice
            && (!IsPracticeActive || TeachingProgress.IsCompleted);

        /// <summary>False never disables observation. During practice, using hints forfeits independent eligibility.</summary>
        public bool TeachingEnabled
        {
            get { return _teachingEnabled; }
            set
            {
                if (_isRestartingPractice) return;
                var attempt = _practiceAttempt;
                Guid tradingGeneration = _tradingSessionGeneration;
                UpdateTeachingInput(() =>
                {
                    if (_isRestartingPractice || tradingGeneration != _tradingSessionGeneration
                        || !ReferenceEquals(attempt, _practiceAttempt) || _teachingEnabled == value) return;
                    // Commit qualification before notifying presentation observers. Completed
                    // attempts are closed; viewing help afterwards never rewrites their result.
                    attempt?.SetHintsEnabled(attempt.Generation, value);
                    _teachingEnabled = value;
                    OnPropertyChanged(nameof(TeachingEnabled));
                    RaisePracticePresentation();
                });
            }
        }

        public TutorialProgress TeachingProgress => _practiceAttempt?.Progress ?? _tutorialSession?.Progress;
        public ICommand RestartTeachingScenarioCommand => _restartTeachingScenarioCommand;
        public ICommand BeginPracticeCommand => _beginPracticeCommand;
        public bool IsPracticeActive => _practiceAttempt != null;
        public bool PracticeHasUsedHints => _practiceAttempt?.HasUsedHints ?? false;
        public bool IsIndependentPracticeEligible => _practiceAttempt?.IsIndependentEligible ?? false;
        public PracticeCompletionKind PracticeCompletion => _practiceAttempt?.CompletionKind ?? PracticeCompletionKind.NotCompleted;
        public string PracticeStatusText => TeachingText(!IsPracticeActive ? "Practice_StatusGeneral"
            : PracticeCompletion == PracticeCompletionKind.Independent ? "Practice_StatusIndependentComplete"
            : PracticeCompletion == PracticeCompletionKind.Guided ? "Practice_StatusGuidedComplete"
            : PracticeHasUsedHints ? "Practice_StatusGuided" : "Practice_StatusIndependent");
        public string PracticeTaskText => !HasFixedPracticeFixture ? TeachingGoalText
            : TeachingText("Practice_TaskParameters", CurrentScenario.Symbol,
                TeachingText("Enum_OrderSide_" + CurrentScenario.Side.Value), CurrentScenario.Price,
                CurrentScenario.Quantity, CurrentScenario.FilledQuantity,
                CurrentScenario.Quantity - CurrentScenario.FilledQuantity);

        public string PracticeOutcomeText
        {
            get
            {
                if (!IsPracticeActive || !HasFixedPracticeFixture || TeachingProgress.IsCompleted) return "";
                var progress = TeachingProgress;
                string id = progress.LastReport?.ClientOrderId ?? progress.LastCommandResult?.ClientOrderId;
                var order = Orders.FirstOrDefault(item => string.Equals(item.ClientOrderId, id, StringComparison.Ordinal));
                bool terminal = order != null && (order.Status == OrderStatus.Cancelled
                    || order.Status == OrderStatus.Filled || order.Status == OrderStatus.Rejected);
                bool retry = IsReplayCompleted || (terminal && progress.CurrentStep != TutorialStepKind.AwaitPostCancellationTick);
                bool differentFill = order != null && order.FilledQuantity > 0
                    && order.FilledQuantity != CurrentScenario.FilledQuantity;
                if (!retry && !differentFill) return "";
                // Read the applied projection: tutorial evidence may intentionally reject an off-target cancellation.
                string text = order == null ? TeachingText("Practice_NoVerifiedOutcome")
                    : TeachingText("Practice_ActualOutcome", order.ClientOrderId, order.FilledQuantity,
                        order.CancelledQuantity, order.UnfilledQuantity, order.ActiveRemainingQuantity,
                        CurrentScenario.FilledQuantity, CurrentScenario.Quantity - CurrentScenario.FilledQuantity);
                return retry ? text + Environment.NewLine + TeachingText("Practice_RetryOutcome") : text;
            }
        }

        private void RaisePracticePresentation()
        {
            OnPropertyChanged(nameof(CanSelectScenario));
            _beginPracticeCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(PracticeStatusText));
            OnPropertyChanged(nameof(IsPracticeActive));
            OnPropertyChanged(nameof(PracticeHasUsedHints));
            OnPropertyChanged(nameof(IsIndependentPracticeEligible));
            OnPropertyChanged(nameof(PracticeCompletion));
        }

        // These strings only project captured outcomes. They never validate or advance a scenario.
        private string TeachingText(string key, params object[] values) =>
            string.Format(_localizationManager.CurrentCulture, _localizationManager.GetString(key), values);

        public string TeachingGoalText => TeachingText(CurrentScenario?.NameKey ?? "Teaching_SelectScenario");
        public string TeachingProgressText => TeachingText("Teaching_Progress",
            TeachingProgress?.CompletedStepCount ?? 0, CurrentScenario?.Steps.Count ?? 0);
        public string TeachingNextText
        {
            get
            {
                if (IsPracticeActive && TeachingProgress != null)
                {
                    switch (TeachingProgress.CurrentStep)
                    {
                        case TutorialStepKind.AwaitValidDraft:
                            if (HasFixedPracticeFixture) return TeachingText("Workspace_NextDraft");
                            break;
                        case TutorialStepKind.AwaitAcceptance: return TeachingText("Workspace_NextAccept");
                        case TutorialStepKind.AwaitPartialFill: return TeachingText("Workspace_NextFill");
                        case TutorialStepKind.AwaitCancellation: return TeachingText("Workspace_NextCancel");
                        case TutorialStepKind.AwaitPostCancellationTick: return TeachingText("Workspace_NextAfterCancel");
                    }
                }
                return TeachingText(TeachingProgress == null ? "Teaching_SelectScenario"
                    : TeachingProgress.CurrentStep == TutorialStepKind.AwaitValidDraft && HasFixedPracticeFixture
                        ? "Teaching_NextFixedDraft" : "Teaching_Next_" + TeachingProgress.CurrentStep);
            }
        }
        public string TeachingErrorText => _teachingErrorKey != null ? TeachingText(_teachingErrorKey)
            : _teachingErrorDetail != null ? TeachingText("Teaching_CoreError", _teachingErrorDetail)
            : TeachingText("Teaching_NoError");
        public string TeachingResultText
        {
            get
            {
                var progress = TeachingProgress;
                if (progress?.LastReport != null)
                {
                    var report = progress.LastReport;
                    string result = TeachingText("Teaching_Report", report.EventSequence,
                        TeachingText("Enum_OrderStatus_" + report.Status), report.CumulativeFilledQuantity,
                        report.CancelledQuantity, report.UnfilledQuantity, report.ActiveRemainingQuantity);
                    if (progress.LastAdvance != null)
                        result += Environment.NewLine + TeachingText("Teaching_Advance", progress.LastAdvance.ProcessedTickCount);
                    return result;
                }
                if (progress?.LastCommandResult != null)
                    return TeachingText(progress.LastCommandResult.IsAccepted ? "Teaching_CommandWaiting" : "Teaching_CommandRejected");
                return TeachingText(progress != null && progress.CompletedStepCount > 0
                    ? "Teaching_DraftCreated" : "Teaching_NoOutcome");
            }
        }

        /// <summary>Explain the actual command gates, including in general mode; never change them.</summary>
        public string DisabledActionReasons => BuildDisabledActionReasons(true);
        public string PrimaryActionReasons => BuildDisabledActionReasons(false);

        private string BuildDisabledActionReasons(bool includeDiagnostics)
        {
                var reasons = new List<string>();
                Action<bool, string, string> add = (enabled, action, reason) =>
                { if (!enabled) reasons.Add(TeachingText("Teaching_DisabledAction", TeachingText(action), TeachingText(reason))); };
                string unavailable = _disposed ? "Teaching_Disposed" : _offlineEnvironment == null ? "Teaching_NoEnvironment"
                    : _isReplayBusy || _isRestartingPractice ? "Teaching_Busy" : null;
                bool pending = _submitting.Count != 0 || _cancelling.Count != 0;
                var order = SelectedOrder;
                string selection = order == null || (_offlineEnvironment != null && !Orders.Contains(order))
                    ? "Teaching_SelectOrder" : null;
                bool sending = order != null && _submitting.Contains(order.ClientOrderId);
                bool cancelling = order != null && _cancelling.Contains(order.ClientOrderId);
                add(CanSubmitOrder(), "Button_SubmitOrder", _isRestartingPractice ? "Teaching_Busy" : "Teaching_InputRequired");
                add(CanRestartPractice(), includeDiagnostics ? "Button_RestartPractice" : "Workspace_Restart", _offlineEnvironment == null ? "Teaching_NoEnvironment"
                    : _disposed ? "Teaching_Disposed" : _isRestartingPractice ? "Teaching_Busy" : "Teaching_PathRequired");
                if (includeDiagnostics) add(CanLoadReplay(), "Button_LoadReplay", unavailable ?? (IsPracticeActive ? "Teaching_PracticeActive"
                    : Orders.Count > 0 ? "Teaching_ExistingOrders"
                    : pending ? "Teaching_WaitReport" : "Teaching_PathRequired"));
                add(CanSendSelectedOrder(), "Button_SendSelected", selection ?? (_offlineEnvironment == null
                        ? "Teaching_PendingOnly" : unavailable ?? (!IsReplayLoaded ? "Teaching_LoadFirst"
                        : IsReplayStarted ? "Teaching_AlreadyStarted" : sending ? "Teaching_WaitReport" : "Teaching_PendingOnly")));
                add(CanCancelSelectedOrder(), "Button_CancelSelected", selection ?? (_offlineEnvironment == null
                    ? "Teaching_PendingOnly" : unavailable ?? (sending || cancelling ? "Teaching_WaitReport"
                    : order.Status == OrderStatus.Submitted || order.Status == OrderStatus.PartiallyFilled
                        ? "Teaching_CoreIdRequired" : "Teaching_CancelState")));
                if (includeDiagnostics) add(CanStartReplay(), "Button_StartReplay", unavailable ?? (!IsReplayLoaded ? "Teaching_LoadFirst"
                    : IsReplayStarted ? "Teaching_AlreadyStarted" : pending ? "Teaching_WaitReport" : "Teaching_AcceptedRequired"));
                if (includeDiagnostics) add(CanAdvanceReplay(), "Button_AdvanceReplay", unavailable ?? (!IsReplayStarted ? "Teaching_StartFirst"
                    : IsReplayCompleted ? "Teaching_ReplayComplete" : "Teaching_InvalidElapsed"));
                return string.Join(Environment.NewLine, reasons);
        }

        private void RaiseTeachingPresentation()
        {
            OnPropertyChanged(nameof(PracticeStatusText));
            OnPropertyChanged(nameof(PracticeTaskText));
            OnPropertyChanged(nameof(PracticeOutcomeText));
            OnPropertyChanged(nameof(TeachingGoalText));
            OnPropertyChanged(nameof(TeachingProgressText));
            OnPropertyChanged(nameof(TeachingNextText));
            OnPropertyChanged(nameof(TeachingResultText));
            OnPropertyChanged(nameof(TeachingErrorText));
            OnPropertyChanged(nameof(DisabledActionReasons));
            OnPropertyChanged(nameof(PrimaryActionReasons));
        }

        private void NotifyDisabledReasonsIfChanged(string previous)
        {
            if (!string.Equals(previous, DisabledActionReasons, StringComparison.Ordinal))
                UpdateTeachingInput(() => { OnPropertyChanged(nameof(DisabledActionReasons)); OnPropertyChanged(nameof(PrimaryActionReasons)); });
        }

        private void RecordTeachingInputError(Guid generation, string resourceKey)
        {
            UpdateTeachingInput(() =>
            {
                if (TeachingProgress == null || TeachingProgress.Generation != generation) return;
                _teachingErrorKey = resourceKey;
                _teachingErrorDetail = null;
                RaiseTeachingPresentation();
            });
        }

        public ICommand ClearCommand { get; }

        public string ReplayCsvPath
        {
            get { return _replayCsvPath; }
            set
            {
                UpdateReplayInput(() =>
                {
                    if (SetProperty(ref _replayCsvPath, value, nameof(ReplayCsvPath)))
                        RaiseReplayCommandAvailability();
                });
            }
        }

        public double ReplayAdvanceMilliseconds
        {
            get { return _replayAdvanceMilliseconds; }
            set
            {
                if (_isRestartingPractice) return;
                UpdateSessionInput(() =>
                {
                    if (SetProperty(ref _replayAdvanceMilliseconds, value, nameof(ReplayAdvanceMilliseconds)))
                        RaiseReplayCommandAvailability();
                });
            }
        }

        public bool IsReplayLoaded { get; private set; }
        public bool IsReplayStarted { get; private set; }
        public bool IsReplayCompleted { get; private set; }
        public DateTimeOffset? ReplayVirtualTimeUtc { get; private set; }
        public string ReplayErrorMessage => _replayErrorMessage;
        public ICommand LoadReplayCommand => _loadReplayCommand;
        public ICommand StartReplayCommand => _startReplayCommand;
        public ICommand AdvanceReplayCommand => _advanceReplayCommand;
        public ICommand RestartPracticeCommand => _restartPracticeCommand;
        public string PracticeRestartErrorMessage => _practiceRestartErrorMessage;

        public string StatusMessage
        {
            get
            {
                if (_statusMessageKey == null)
                {
                    return _statusMessageOverride ?? string.Empty;
                }

                string template = _localizationManager.GetString(_statusMessageKey);

                try
                {
                    return string.Format(
                        _localizationManager.CurrentCulture,
                        template,
                        _statusMessageArguments);
                }
                catch (FormatException)
                {
                    return template;
                }
            }
            set
            {
                if (_statusMessageKey == null
                    && string.Equals(_statusMessageOverride, value, StringComparison.Ordinal))
                {
                    return;
                }

                _statusMessageKey = null;
                _statusMessageArguments = new object[0];
                _statusMessageOverride = value;
                OnPropertyChanged();
            }
        }

        public string Symbol
        {
            get
            {
                return _symbol;
            }
            set
            {
                if (_isRestartingPractice) return;
                string previousReasons = DisabledActionReasons;
                if (SetProperty(ref _symbol, value))
                {
                    _submitCommand?.RaiseCanExecuteChanged();
                    NotifyDisabledReasonsIfChanged(previousReasons);
                }
            }
        }

        public string PriceText
        {
            get
            {
                return _priceText;
            }
            set
            {
                if (_isRestartingPractice) return;
                string previousReasons = DisabledActionReasons;
                if (SetProperty(ref _priceText, value))
                {
                    _submitCommand?.RaiseCanExecuteChanged();
                    NotifyDisabledReasonsIfChanged(previousReasons);
                }
            }
        }

        public string QuantityText
        {
            get
            {
                return _quantityText;
            }
            set
            {
                if (_isRestartingPractice) return;
                string previousReasons = DisabledActionReasons;
                if (SetProperty(ref _quantityText, value))
                {
                    _submitCommand?.RaiseCanExecuteChanged();
                    NotifyDisabledReasonsIfChanged(previousReasons);
                }
            }
        }

        public OrderSide SelectedSide
        {
            get
            {
                return _selectedSide;
            }
            set
            {
                if (_isRestartingPractice) return;
                SetProperty(ref _selectedSide, value);
            }
        }

        public ICommand SubmitCommand
        {
            get
            {
                return _submitCommand;
            }
        }

        public Order SelectedOrder
        {
            get
            {
                return _selectedOrder;
            }
            set
            {
                if (_isRestartingPractice) return;
                if (SetProperty(ref _selectedOrder, value))
                {
                    _cancelCommand?.RaiseCanExecuteChanged();
                    _sendOrderCommand?.RaiseCanExecuteChanged();
                    UpdateTeachingInput(RaiseTeachingPresentation);
                }
            }
        }

        public ICommand CancelCommand
        {
            get
            {
                return _cancelCommand;
            }
        }

        public ICommand SendOrderCommand
        {
            get
            {
                return _sendOrderCommand;
            }
        }

        public OrderSide[] AvailableSides { get; }
        public CultureInfo[] AvailableCultures { get; }
        public ObservableCollection<Order> Orders { get; }

        public CultureInfo SelectedCulture
        {
            get
            {
                return _selectedCulture;
            }
            set
            {
                if (value == null
                    || (_selectedCulture != null
                        && string.Equals(
                            _selectedCulture.Name,
                            value.Name,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }

                _localizationManager.ChangeCulture(value.Name);
                _selectedCulture = _localizationManager.CurrentCulture;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusMessage));
                UpdateTeachingInput(RaiseTeachingPresentation);
            }
        }

        public MainWindowViewModel() : this(null, null, true) { }

        public MainWindowViewModel(IOfflineTradingEnvironment environment, IUiDispatcher uiDispatcher)
            : this(environment ?? throw new ArgumentNullException(nameof(environment)),
                uiDispatcher ?? throw new ArgumentNullException(nameof(uiDispatcher)), true) { }

        private MainWindowViewModel(IOfflineTradingEnvironment environment, IUiDispatcher uiDispatcher, bool initialize)
        {
            _offlineEnvironment = environment;
            _uiDispatcher = uiDispatcher;
            Orders = new ObservableCollection<Order>();
            AvailableSides = (OrderSide[])Enum.GetValues(typeof(OrderSide));
            AvailableCultures = LocalizationManager.SupportedCultures;
            _localizationManager = LocalizationManager.Current;
            _selectedCulture = _localizationManager.CurrentCulture;
            _orderValidator = new OrderValidator();
            _restartTeachingScenarioCommand = new RelayCommand(
                () => UpdateTeachingInput(RestartTeachingScenario),
                () => !_disposed && !IsPracticeActive && _tutorialSession != null);
            _beginPracticeCommand = new RelayCommand(() =>
            {
                if (CanBeginPractice()) PostOfflineCommand(() => RestartPractice(true));
            }, CanBeginPractice);
            _submitCommand = new RelayCommand(SubmitOrder, CanSubmitOrder);
            _cancelCommand = new RelayCommand(CancelSelectedOrder, CanCancelSelectedOrder);
            _sendOrderCommand = new RelayCommand(SendSelectedOrder, CanSendSelectedOrder);
            _loadReplayCommand = new RelayCommand(() => QueueReplayCommand(LoadReplay), CanLoadReplay);
            _startReplayCommand = new RelayCommand(() => QueueReplayCommand(StartReplay), CanStartReplay);
            _advanceReplayCommand = new RelayCommand(() => QueueReplayCommand(AdvanceReplay), CanAdvanceReplay);
            _restartPracticeCommand = new RelayCommand(() =>
            {
                if (CanRestartPractice()) PostOfflineCommand(() => RestartPractice(false));
            }, CanRestartPractice);
            ClearCommand = new RelayCommand(ClearInputs);
            if (_offlineEnvironment != null)
            {
                SubscribeToSessionReports();
                Orders.CollectionChanged += OnOfflineOrdersChanged;
            }
        }

        

        private void ClearInputs()
        {
            if (_isRestartingPractice) return;
            Symbol       = string.Empty;
            PriceText    = "0";
            QuantityText = "0";
            SelectedSide  = OrderSide.Buy;
            StatusMessage = string.Empty;
        }

        private void SubmitOrder()
        {
            if (_isRestartingPractice) return;
            Guid generation = CaptureTeachingGeneration();
            string normalizedSymbol =
                (Symbol ?? string.Empty).Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(normalizedSymbol))
            {
                RecordTeachingInputError(generation, "Status_SymbolRequired");
                SetStatusMessage("Status_SymbolRequired");
                return;
            }

            decimal price;

            if (!decimal.TryParse(PriceText, out price))
            {
                RecordTeachingInputError(generation, "Status_PriceFormatInvalid");
                SetStatusMessage("Status_PriceFormatInvalid");
                return;
            }

            int quantity;

            if (!int.TryParse(QuantityText, out quantity))
            {
                RecordTeachingInputError(generation, "Status_QuantityFormatInvalid");
                SetStatusMessage("Status_QuantityFormatInvalid");
                return;
            }
            SubmitOrderRequest request = new SubmitOrderRequest
            {
                Symbol = normalizedSymbol,
                Side = SelectedSide,
                Price = price,
                Quantity = quantity
            };

            OrderValidationError validationError =  _orderValidator.Validate(request);

            if (validationError != OrderValidationError.None)
            {
                RecordTeachingInputError(generation, GetValidationMessageKey(validationError));
                UpdateTeachingInput(() => ObserveTeaching(generation,
                    session => session.ObserveDraft(generation, validationError, null),
                    attempt => attempt.ObserveDraft(generation, validationError, null)));
                SetStatusMessage(GetValidationMessageKey(validationError));

                return;
            }

            Order order = new Order
            {
                OrderId = _nextOrderId,
                CreatedAt = DateTime.Now,
                Symbol = request.Symbol,
                Side = request.Side,
                Price = request.Price,
                Quantity = request.Quantity,
                Status = OrderStatus.Pending
            };

            Orders.Add(order);
            RecordTeachingInputError(generation, null);
            UpdateTeachingInput(() => ObserveTeaching(generation,
                session => session.ObserveDraft(generation, validationError, order),
                attempt => attempt.ObserveDraft(generation, validationError, order)));

            Symbol = normalizedSymbol;

            ClearInputs();

            SetStatusMessage("Status_OrderCreated", order.OrderId);
            
            _nextOrderId++;

        }

        private bool CanSubmitOrder()
        {
            return !_isRestartingPractice && !string.IsNullOrWhiteSpace(Symbol)
                && !string.IsNullOrWhiteSpace(PriceText)
                && !string.IsNullOrWhiteSpace(QuantityText);
        }

        private bool CanCancelSelectedOrder()
        {
            if (_offlineEnvironment != null)
            {
                return CanCancelOfflineOrder(SelectedOrder);
            }
            return SelectedOrder != null
                && SelectedOrder.Status == OrderStatus.Pending;
        }

        private void CancelSelectedOrder()
        {
            Order selectedOrder = SelectedOrder;

            if (_offlineEnvironment != null)
            {
                PostOfflineCommand(() => CancelOfflineOrder(selectedOrder));
                return;
            }

            if (selectedOrder == null || !selectedOrder.TryCancel())
            {
                return;
            }

            _cancelCommand.RaiseCanExecuteChanged();
            _sendOrderCommand.RaiseCanExecuteChanged();
            SetStatusMessage("Status_OrderCancelled", selectedOrder.OrderId);
            UpdateTeachingInput(RaiseTeachingPresentation);
        }

        private bool CanSendSelectedOrder()
        {
            if (_offlineEnvironment != null)
            {
                return CanSendOfflineOrder(SelectedOrder);
            }
            return SelectedOrder != null
                && SelectedOrder.Status == OrderStatus.Pending;
        }

        private void SendSelectedOrder()
        {
            Order selectedOrder = SelectedOrder;

            if (_offlineEnvironment != null)
            {
                PostOfflineCommand(() => SendOfflineOrder(selectedOrder));
                return;
            }

            if (selectedOrder == null || !selectedOrder.TrySubmit())
            {
                return;
            }

            _sendOrderCommand.RaiseCanExecuteChanged();
            _cancelCommand.RaiseCanExecuteChanged();
            SetStatusMessage("Status_OrderSubmitted", selectedOrder.OrderId);
            UpdateTeachingInput(RaiseTeachingPresentation);
        }

        private bool CanSendOfflineOrder(Order order)
        {
            // Scenario targets determine progress, not trading eligibility.
            return _offlineEnvironment != null && !_disposed && !_isRestartingPractice && order != null && Orders.Contains(order)
                && IsReplayLoaded && !IsReplayStarted && !_isReplayBusy
                && order.Status == OrderStatus.Pending
                && !_submitting.Contains(order.ClientOrderId);
        }

        private bool CanCancelOfflineOrder(Order order)
        {
            if (_disposed || _isRestartingPractice || _isReplayBusy || order == null || !Orders.Contains(order)
                || _submitting.Contains(order.ClientOrderId)
                || _cancelling.Contains(order.ClientOrderId)) return false;

            return order.Status == OrderStatus.Pending
                || ((order.Status == OrderStatus.Submitted || order.Status == OrderStatus.PartiallyFilled)
                    && !string.IsNullOrEmpty(order.CoreOrderId));
        }

        private void SendOfflineOrder(Order order)
        {
            // RelayCommand.Execute can be called even when CanExecute is false.
            if (!CanSendOfflineOrder(order)) return;
            var command = new SubmitLimitOrderCommand(order.ClientOrderId, order.Symbol,
                order.Side, order.Price, order.Quantity, NextCommandSequence());
            _submitting.Add(command.ClientOrderId);
            RaiseOrderCommandAvailability();
            ExecuteOfflineCommand(() => _offlineEnvironment.SubmitLimitOrder(command),
                _submitting, command.ClientOrderId);
        }

        private void CancelOfflineOrder(Order order)
        {
            if (!CanCancelOfflineOrder(order)) return;
            if (order.Status == OrderStatus.Pending)
            {
                if (order.TryCancel())
                {
                    RaiseOrderCommandAvailability();
                    SetStatusMessage("Status_OrderCancelled", order.OrderId);
                }
                return;
            }

            var command = new CancelOrderCommand(order.ClientOrderId, order.CoreOrderId,
                NextCommandSequence());
            _cancelling.Add(command.ClientOrderId);
            RaiseOrderCommandAvailability();
            ExecuteOfflineCommand(() => _offlineEnvironment.CancelOrder(command),
                _cancelling, command.ClientOrderId);
        }

        private long NextCommandSequence()
        {
            _lastCommandSequence = checked(_lastCommandSequence + 1);
            return _lastCommandSequence;
        }

        private void ExecuteOfflineCommand(Func<OrderCommandResult> execute,
            HashSet<string> pending, string clientOrderId)
        {
            Guid generation = CaptureTeachingGeneration();
            Guid tradingGeneration = _tradingSessionGeneration;
            try
            {
                OrderCommandResult result = execute();
                PostSessionAction(tradingGeneration, () =>
                {
                    ObserveTeaching(generation, session => session.ObserveCommandResult(generation, result),
                        attempt => attempt.ObserveCommandResult(generation, result));
                    // Queued reports from this call are processed before its rejection.
                    // Cancellation rejection is a result, NOT a Rejected order report.
                    if (!result.IsAccepted)
                        CompleteRejectedCommand(pending, clientOrderId, result.ErrorCode + ": " + result.ErrorMessage);
                });
                // Success alone must not clear an operation awaiting an order report.
            }
            catch (InvalidOperationException exception)
            {
                PostSessionAction(tradingGeneration, () => CompleteRejectedCommand(pending, clientOrderId, exception.Message));
            }
            catch (ArgumentException exception)
            {
                PostSessionAction(tradingGeneration, () => CompleteRejectedCommand(pending, clientOrderId, exception.Message));
            }
        }

        private void CompleteRejectedCommand(HashSet<string> pending, string clientOrderId, string message)
        {
            pending.Remove(clientOrderId);
            StatusMessage = message;
            RaiseOrderCommandAvailability();
            QueuePracticeReplay();
        }

        private void SubscribeToSessionReports()
        {
            Guid tradingGeneration = _tradingSessionGeneration;
            _sessionReportHandler = (sender, args) => OnOrderReported(args, tradingGeneration);
            _offlineEnvironment.OrderReported += _sessionReportHandler;
        }

        private void OnOrderReported(OrderReportEventArgs args, Guid tradingGeneration)
        {
            // Do not inspect the UI collection, selection or pending sets on the source thread.
            OrderReport report = args.Report;
            Guid generation = CaptureTeachingGeneration();
            PostSessionAction(tradingGeneration, () => ApplyOfflineReport(report, generation));
        }

        private void ApplyOfflineReport(OrderReport report, Guid generation)
        {
            foreach (Order order in Orders)
            {
                if (!string.Equals(order.ClientOrderId, report.ClientOrderId, StringComparison.Ordinal))
                    continue;
                if (!order.TryApplyReport(report)) return;
                // Observe each successful projection before the next report can overwrite it.
                // Use the captured generation even if a property observer requested a restart.
                ObserveTeaching(generation, session => session.ObserveReport(generation, report, order),
                    attempt => attempt.ObserveReport(generation, report, order));

                if (report.Kind == OrderReportKind.Accepted || report.Kind == OrderReportKind.Rejected)
                    _submitting.Remove(report.ClientOrderId);
                if (report.Kind == OrderReportKind.Cancelled || report.Status == OrderStatus.Filled)
                    _cancelling.Remove(report.ClientOrderId);

                if (IsPracticeActive && HasFixedPracticeFixture)
                {
                    if (report.Kind == OrderReportKind.Accepted && !_practiceAutoInitialConsumed)
                        _practiceAutoStartRequested = true;
                    if (report.Kind == OrderReportKind.Cancelled && !_practiceAutoCancelConsumed)
                        _practiceAutoCancelRequested = true;
                }

                if (report.Kind == OrderReportKind.Accepted)
                    SetStatusMessage("Status_OrderSubmitted", order.OrderId);
                else if (report.Kind == OrderReportKind.Cancelled)
                    SetStatusMessage("Status_OrderCancelled", order.OrderId);
                else if (report.Kind == OrderReportKind.Rejected)
                    StatusMessage = report.ErrorCode + ": " + report.ErrorMessage;
                RaiseOrderCommandAvailability();
                QueuePracticeReplay();
                return;
            }
        }

        private void RaiseOrderCommandAvailability()
        {
            _sendOrderCommand.RaiseCanExecuteChanged();
            _cancelCommand.RaiseCanExecuteChanged();
            RaiseReplayCommandAvailability();
        }

        private void UpdateReplayInput(Action update)
        {
            if (_isRestartingPractice) return;
            if (_offlineEnvironment == null) update();
            else PostSessionAction(_tradingSessionGeneration, () =>
            {
                if (!_isRestartingPractice) update();
            });
        }

        private void UpdateSessionInput(Action update)
        {
            if (_offlineEnvironment == null) update();
            else PostSessionAction(_tradingSessionGeneration, update);
        }

        private void QueueReplayCommand(Action action)
        {
            if (_offlineEnvironment != null) PostOfflineCommand(action);
        }

        private bool CanLoadReplay()
        {
            return _offlineEnvironment != null && !_disposed && !IsPracticeActive && !_isRestartingPractice && !_isReplayBusy
                && Orders.Count == 0 && _submitting.Count == 0 && _cancelling.Count == 0
                && !string.IsNullOrWhiteSpace(ReplayCsvPath);
        }

        private bool CanStartReplay()
        {
            if (_offlineEnvironment == null || _disposed || _isRestartingPractice || _isReplayBusy
                || !IsReplayLoaded || IsReplayStarted
                || _submitting.Count != 0 || _cancelling.Count != 0) return false;
            foreach (Order order in Orders)
            {
                if (order.Status == OrderStatus.Submitted && order.LastAppliedEventSequence > 0
                    && !string.IsNullOrEmpty(order.CoreOrderId)) return true;
            }
            return false;
        }

        private bool CanAdvanceReplay()
        {
            TimeSpan elapsed;
            return _offlineEnvironment != null && !_disposed && !_isRestartingPractice && !_isReplayBusy
                && IsReplayStarted && !IsReplayCompleted && TryGetReplayElapsed(out elapsed);
        }

        private bool TryGetReplayElapsed(out TimeSpan elapsed)
        {
            elapsed = TimeSpan.Zero;
            double milliseconds = ReplayAdvanceMilliseconds;
            if (milliseconds < 0 || double.IsNaN(milliseconds) || double.IsInfinity(milliseconds))
                return false;
            try
            {
                elapsed = TimeSpan.FromMilliseconds(milliseconds);
                return true;
            }
            catch (OverflowException) { return false; }
        }

        private void LoadReplay()
        {
            if (!CanLoadReplay()) return;
            _isReplayBusy = true;
            RaiseOrderCommandAvailability();
            try { _offlineEnvironment.LoadReplay(ReplayCsvPath); }
            catch (Exception exception)
            {
                FailReplayOperation(exception);
                return;
            }
            _submitting.Clear();
            _cancelling.Clear();
            CompleteReplayOperation(true, false, false, null);
        }

        private void StartReplay()
        {
            if (!CanStartReplay()) return;
            _isReplayBusy = true;
            RaiseOrderCommandAvailability();
            try { _offlineEnvironment.StartReplay(); }
            catch (Exception exception)
            {
                FailReplayOperation(exception);
                return;
            }
            CompleteReplayOperation(true, true, false, ReplayVirtualTimeUtc);
        }

        private void AdvanceReplay()
        {
            TimeSpan elapsed;
            if (!CanAdvanceReplay() || !TryGetReplayElapsed(out elapsed)) return;
            AdvanceReplay(elapsed);
        }

        private void AdvanceReplay(TimeSpan elapsed)
        {
            if (_disposed || _isRestartingPractice || _isReplayBusy || !IsReplayStarted || IsReplayCompleted) return;
            Guid generation = CaptureTeachingGeneration();
            Guid tradingGeneration = _tradingSessionGeneration;
            _isReplayBusy = true;
            RaiseOrderCommandAvailability();
            ReplayAdvanceResult result;
            try
            {
                result = _offlineEnvironment.Advance(elapsed);
                if (result == null) throw new InvalidOperationException(
                    _localizationManager.GetString("Error_ReplayProgressMissing"));
            }
            catch (Exception exception)
            {
                // Preserve progress; already emitted order reports remain authoritative.
                PostSessionAction(tradingGeneration, () => FailReplayOperation(exception));
                return;
            }
            // Apply the reports queued by Advance before exposing its final progress.
            PostSessionAction(tradingGeneration, () =>
            {
                foreach (Order order in Orders)
                {
                    if (ObserveTeaching(generation, session => session.ObserveAdvance(generation, result, order),
                        attempt => attempt.ObserveAdvance(generation, result, order))) break;
                }
                CompleteReplayOperation(true, true, result.IsCompleted, result.VirtualTimeUtc);
            });
        }

        private void CompleteReplayOperation(bool loaded, bool started, bool completed,
            DateTimeOffset? virtualTimeUtc)
        {
            IsReplayLoaded = loaded;
            IsReplayStarted = started;
            IsReplayCompleted = completed;
            ReplayVirtualTimeUtc = virtualTimeUtc;
            _replayErrorMessage = string.Empty;
            _isReplayBusy = false;
            // All fields are committed before any binding observer is notified.
            OnPropertyChanged(nameof(IsReplayLoaded));
            OnPropertyChanged(nameof(IsReplayStarted));
            OnPropertyChanged(nameof(IsReplayCompleted));
            OnPropertyChanged(nameof(ReplayVirtualTimeUtc));
            OnPropertyChanged(nameof(ReplayErrorMessage));
            StatusMessage = string.Empty;
            RaiseOrderCommandAvailability();
            QueuePracticeReplay();
        }

        private void FailReplayOperation(Exception exception)
        {
            // Do not retry an automatic action after an environment failure.
            _practiceAutoStartRequested = false;
            _practiceAutoCancelRequested = false;
            _isReplayBusy = false;
            _replayErrorMessage = exception.Message;
            OnPropertyChanged(nameof(ReplayErrorMessage));
            StatusMessage = exception.Message;
            RaiseOrderCommandAvailability();
        }

        private void RaiseReplayCommandAvailability()
        {
            OnPropertyChanged(nameof(CanSelectScenario));
            _loadReplayCommand.RaiseCanExecuteChanged();
            _startReplayCommand.RaiseCanExecuteChanged();
            _advanceReplayCommand.RaiseCanExecuteChanged();
            _restartPracticeCommand.RaiseCanExecuteChanged();
            _beginPracticeCommand.RaiseCanExecuteChanged();
            _restartTeachingScenarioCommand.RaiseCanExecuteChanged();
            RaiseTeachingPresentation();
        }

        private void OnOfflineOrdersChanged(object sender, NotifyCollectionChangedEventArgs args)
        {
            PostOfflineAction(RaiseOrderCommandAvailability);
        }

        private void PostOfflineAction(Action action)
        {
            if (_disposed) return;
            _uiDispatcher.Post(() =>
            {
                if (!_disposed) action();
            });
        }

        private void PostSessionAction(Guid generation, Action action)
        {
            PostOfflineAction(() =>
            {
                if (generation == _tradingSessionGeneration) action();
            });
        }

        private void UpdateTeachingInput(Action action)
        {
            if (_disposed) return;
            if (_offlineEnvironment == null) action(); // legacy local commands already run on their owning UI
            else PostOfflineAction(action);
        }

        private bool CanRestartPractice()
        {
            // Calls are queued, never made from an environment callback. A returned Advance
            // may still have a pending UI completion: reset is allowed to invalidate that work.
            return _offlineEnvironment != null && !_disposed && !_isRestartingPractice
                && ((IsPracticeActive && HasFixedPracticeFixture) || !string.IsNullOrWhiteSpace(ReplayCsvPath));
        }

        private bool HasFixedPracticeFixture => CurrentScenario == TutorialScenarioDefinition.PartialFillCancel;

        private bool _practiceAutoQueued;
        private bool _practiceAutoStartRequested;
        private bool _practiceAutoInitialConsumed;
        private bool _practiceAutoCancelRequested;
        private bool _practiceAutoCancelConsumed;

        private void QueuePracticeReplay()
        {
            if (!IsPracticeActive || !HasFixedPracticeFixture || _disposed || _isRestartingPractice
                || _practiceAutoQueued || (!_practiceAutoStartRequested && !_practiceAutoCancelRequested)) return;
            _practiceAutoQueued = true;
            Guid generation = _tradingSessionGeneration;
            PostSessionAction(generation, () =>
            {
                _practiceAutoQueued = false;
                if (!IsPracticeActive || !HasFixedPracticeFixture || _isRestartingPractice || _isReplayBusy
                    || _submitting.Count != 0 || _cancelling.Count != 0) return;
                if (_practiceAutoStartRequested)
                {
                    _practiceAutoStartRequested = false;
                    _practiceAutoInitialConsumed = true;
                    if (!IsReplayStarted) StartReplay();
                    if (generation == _tradingSessionGeneration && IsReplayStarted && !IsReplayCompleted
                        && string.IsNullOrEmpty(ReplayErrorMessage)) AdvanceReplay(TimeSpan.Zero);
                    return;
                }
                if (_practiceAutoCancelRequested && IsReplayStarted)
                {
                    // One follow-up tick for this fixed two-tick fixture, not one second per cancelled order.
                    _practiceAutoCancelRequested = false;
                    _practiceAutoCancelConsumed = true;
                    if (!IsReplayCompleted) AdvanceReplay(TimeSpan.FromMilliseconds(1000));
                }
            });
        }

        private bool CanBeginPractice() => _offlineEnvironment != null && !_disposed && !_isRestartingPractice
            && (!IsPracticeActive || TeachingProgress.IsCompleted) && SelectedScenario != null
            && (SelectedScenario == TutorialScenarioDefinition.PartialFillCancel || !string.IsNullOrWhiteSpace(ReplayCsvPath));

        private void RestartPractice(bool begin)
        {
            if (begin ? !CanBeginPractice() : !CanRestartPractice()) return;
            var definition = begin ? SelectedScenario : CurrentScenario;
            string path = (begin || IsPracticeActive) && definition == TutorialScenarioDefinition.PartialFillCancel
                ? System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv")
                : ReplayCsvPath;
            bool hints = TeachingEnabled;
            _isRestartingPractice = true;
            _submitCommand.RaiseCanExecuteChanged();
            RaiseOrderCommandAvailability();
            try
            {
                try { _offlineEnvironment.LoadReplay(path); }
                catch (Exception exception)
                {
                    // The environment guarantees failed load leaves its old session intact.
                    // Keep all previous evidence and pending operations, including replay errors.
                    _practiceRestartErrorMessage = exception.Message;
                    OnPropertyChanged(nameof(PracticeRestartErrorMessage));
                    return;
                }

                _offlineEnvironment.OrderReported -= _sessionReportHandler;
                _tradingSessionGeneration = Guid.NewGuid();
                SubscribeToSessionReports();
                _submitting.Clear();
                _cancelling.Clear();
                _nextOrderId = 1;
                _lastCommandSequence = 0;
                _practiceAutoQueued = false;
                _practiceAutoStartRequested = false;
                _practiceAutoInitialConsumed = false;
                _practiceAutoCancelRequested = false;
                _practiceAutoCancelConsumed = false;
                _replayCsvPath = path;
                _selectedOrder = null;
                _symbol = string.Empty;
                _priceText = "0";
                _quantityText = "0";
                _selectedSide = OrderSide.Buy;
                _replayAdvanceMilliseconds = 0;
                IsReplayLoaded = true;
                IsReplayStarted = false;
                IsReplayCompleted = false;
                ReplayVirtualTimeUtc = null;
                _replayErrorMessage = string.Empty;
                _practiceRestartErrorMessage = string.Empty;
                _isReplayBusy = false;
                if (begin || IsPracticeActive)
                {
                    _practiceAttempt = new PracticeAttempt(definition, hints);
                    _tutorialSession = new TutorialSession(definition);
                }
                else _tutorialSession?.Restart();
                // Availability observers may create a new draft after the guard is released.
                // That work belongs to the new teaching session, not this queued reset command.
                _activeTeachingGeneration = TeachingProgress?.Generation;
                _teachingErrorKey = null;
                _teachingErrorDetail = null;
                _statusMessageKey = "Status_PracticeRestarted";
                _statusMessageArguments = new object[0];
                _statusMessageOverride = null;

                // Commit backing state before the first observable notification. The guard
                // also blocks synchronous command/setter reentry from CollectionChanged.
                Orders.Clear();
                OnPropertyChanged(nameof(SelectedOrder));
                OnPropertyChanged(nameof(SelectedScenario));
                OnPropertyChanged(nameof(ReplayCsvPath));
                OnPropertyChanged(nameof(Symbol));
                OnPropertyChanged(nameof(PriceText));
                OnPropertyChanged(nameof(QuantityText));
                OnPropertyChanged(nameof(SelectedSide));
                OnPropertyChanged(nameof(ReplayAdvanceMilliseconds));
                OnPropertyChanged(nameof(IsReplayLoaded));
                OnPropertyChanged(nameof(IsReplayStarted));
                OnPropertyChanged(nameof(IsReplayCompleted));
                OnPropertyChanged(nameof(ReplayVirtualTimeUtc));
                OnPropertyChanged(nameof(ReplayErrorMessage));
                OnPropertyChanged(nameof(PracticeRestartErrorMessage));
                OnPropertyChanged(nameof(TeachingProgress));
                RaisePracticePresentation();
                OnPropertyChanged(nameof(StatusMessage));
                RaiseTeachingPresentation();
            }
            finally
            {
                _isRestartingPractice = false;
                _submitCommand.RaiseCanExecuteChanged();
                RaiseOrderCommandAvailability();
            }
        }

        private void RestartTeachingScenario()
        {
            if (_disposed || IsPracticeActive || _tutorialSession == null) return;
            // Teaching-only restart: keep orders, pending commands, inputs and replay untouched.
            // It does not restart the market fixture; a full practice restart is a separate operation.
            _tutorialSession.Restart();
            _teachingErrorKey = null;
            _teachingErrorDetail = null;
            OnPropertyChanged(nameof(TeachingProgress));
            RaiseTeachingPresentation();
        }

        private Guid CaptureTeachingGeneration() =>
            _activeTeachingGeneration ?? (TeachingProgress?.Generation ?? Guid.Empty);

        private bool ObserveTeaching(Guid generation, Func<TutorialSession, bool> observe,
            Func<PracticeAttempt, bool> observeAttempt)
        {
            if (_disposed || TeachingProgress == null || TeachingProgress.Generation != generation) return false;
            var before = TeachingProgress;
            if (!(_practiceAttempt == null ? observe(_tutorialSession) : observeAttempt(_practiceAttempt))) return false;
            var after = TeachingProgress;
            if (!ReferenceEquals(before.LastReport, after.LastReport) && after.LastReport != null)
            {
                _teachingErrorKey = null;
                _teachingErrorDetail = after.LastReport.Kind == OrderReportKind.Rejected
                    ? after.LastReport.ErrorCode + ": " + after.LastReport.ErrorMessage : null;
            }
            else if (!ReferenceEquals(before.LastCommandResult, after.LastCommandResult) && after.LastCommandResult != null)
            {
                _teachingErrorKey = null;
                _teachingErrorDetail = after.LastCommandResult.IsAccepted ? null
                    : after.LastCommandResult.ErrorCode + ": " + after.LastCommandResult.ErrorMessage;
            }
            OnPropertyChanged(nameof(TeachingProgress));
            RaisePracticePresentation();
            RaiseTeachingPresentation();
            return true;
        }

        private void PostOfflineCommand(Action action)
        {
            if (_isRestartingPractice) return;
            Guid generation = CaptureTeachingGeneration();
            Guid tradingGeneration = _tradingSessionGeneration;
            PostSessionAction(tradingGeneration, () =>
            {
                // A command queued before restart still trades normally. Its synchronous reports
                // and deferred result, however, must remain evidence of the original generation.
                Guid? previous = _activeTeachingGeneration;
                _activeTeachingGeneration = generation;
                try { action(); }
                finally { _activeTeachingGeneration = previous; }
            });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_offlineEnvironment != null)
            {
                _offlineEnvironment.OrderReported -= _sessionReportHandler;
                Orders.CollectionChanged -= OnOfflineOrdersChanged;
            }
        }

        private static string GetValidationMessageKey(OrderValidationError validationError)
        {
            switch (validationError)
            {
                case OrderValidationError.SymbolRequired:
                    return "Status_SymbolRequired";

                case OrderValidationError.PriceMustBePositive:
                    return "Status_PriceMustBePositive";

                case OrderValidationError.QuantityMustBePositive:
                    return "Status_QuantityMustBePositive";

                case OrderValidationError.SideInvalid:
                    return "Status_SideInvalid";

                case OrderValidationError.None:
                    return string.Empty;

                default:
                    return "Status_UnknownValidationError";
            }
        }

        private void SetStatusMessage(string resourceKey, params object[] arguments)
        {
            _statusMessageKey = resourceKey;
            _statusMessageArguments = arguments ?? new object[0];
            _statusMessageOverride = null;
            OnPropertyChanged(nameof(StatusMessage));
        }
    }
}
