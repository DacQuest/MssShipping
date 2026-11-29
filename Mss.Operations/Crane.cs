using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DacQuest.DFX.Core;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.Messaging;
using DacQuest.DFX.Core.Strings;
using DacQuest.DFX.Core.SystemEvents;
using DacQuest.DFX.Devices;
using DacQuest.DFX.Devices.Tags;
using DacQuest.DFX.Operations;
using Mss.Collections;
using Mss.Common;
using Mss.Data;

namespace Mss.Operations
{
    public class Crane : XSimpleOperation
    {
        // Crane Errors and Faults
        public const int CraneFaultResponse = -1;
        public const int LocationFullErrorResponse = -2;
        public const int LocationEmptyErrorResponse = -3;
        public const int InvalidLocationErrorResponse = -4;

        public delegate bool PickFunc(
            out int getCommand,
            out string extendedState,
            out object extra);
        protected class PickFunction
        {
            public PickFunction(CraneFunction craneFunction, PickFunc pickFunc)
            {
                CraneFunction = craneFunction;
                PickFunc = pickFunc;
            }
            public CraneFunction CraneFunction
            {
                get; private set;
            }
            public PickFunc PickFunc
            {
                get; private set;
            }
        }
        protected List<PickFunction> PickFunctionPriority { get; private set; } = new List<PickFunction>();

        private CraneParameterSetWrapper _parameters;
        private bool _startup = true;
        private Levels _previousStoreLevel = Levels.None;

        // The inbound pallet ID a Store GET found missing (-3) at each level. Stores from that
        // level wait until the conveyor reports a different pallet ID or none, instead of
        // retrying the same empty GET at once (ported from LapShipping f7b9064).
        private string _lowerInboundEmptyPalletID = string.Empty;
        private string _upperInboundEmptyPalletID = string.Empty;
        private Levels _purgeLevel = Levels.None;

        public OperationCode OperationCode
        {
            get
            {
                switch (_parameters.CraneNumber)
                {
                    case CraneNumber.Crane1:
                        return OperationCode.CR1;
                    case CraneNumber.Crane2:
                        return OperationCode.CR2;
                    case CraneNumber.Crane3:
                        return OperationCode.CR3;
                    case CraneNumber.Crane4:
                        return OperationCode.CR4;
                    default:
                        return OperationCode.Unknown;
                }
            }
        }

        protected string Stack1RequestName = "Stack 1 Request";
        protected bool Stack1Request
        {
            get => GetVariable<bool>(Stack1RequestName);
            set => SetVariable(Stack1RequestName, value);
        }

        protected string Stack2RequestName = "Stack 2 Request";
        protected bool Stack2Request
        {
            get => GetVariable<bool>(Stack2RequestName);
            set => SetVariable(Stack2RequestName, value);
        }

        protected string PickedStack1CountName = "Picked Stack 1 Count";
        protected int PickedStack1Count
        {
            get => GetVariable<int>(PickedStack1CountName);
            set => SetVariable(PickedStack1CountName, value);
        }

        protected string PickedStack2CountName = "Picked Stack 2 Count";
        protected int PickedStack2Count
        {
            get => GetVariable<int>(PickedStack2CountName);
            set => SetVariable(PickedStack2CountName, value);
        }

        public CraneNumber CraneNumber => _parameters.CraneNumber;

        protected string CraneModeName = "Crane Mode";
        protected CraneMode CraneMode
        {
            get => GetVariable<CraneMode>(CraneModeName);
            set => SetVariable(CraneModeName, value);
        }

        protected string PalletIDName = "Pallet ID";
        protected string PalletID
        {
            get => GetVariable<string>(PalletIDName);
            set => SetVariable(PalletIDName, value);
        }

        protected string PalletOnCraneName = "Pallet On Crane";
        protected bool PalletOnCrane
        {
            get => GetVariable<bool>(PalletOnCraneName);
            set => SetVariable(PalletOnCraneName, value);
        }

        protected string LowerInboundPalletIDName = "Lower Inbound Pallet ID";
        protected string LowerInboundPalletID
        {
            get => GetVariable<string>(LowerInboundPalletIDName);
            set => SetVariable(LowerInboundPalletIDName, value);
        }

        protected string UpperInboundPalletIDName = "Upper Inbound Pallet ID";
        protected string UpperInboundPalletID
        {
            get => GetVariable<string>(UpperInboundPalletIDName);
            set => SetVariable(UpperInboundPalletIDName, value);
        }

        protected string LowerOutboundClearName = "Lower Outbound Clear";
        protected bool LowerOutboundClear
        {
            get => GetVariable<bool>(LowerOutboundClearName);
            set => SetVariable(LowerOutboundClearName, value);
        }

        protected string UpperOutboundClearName = "Upper Outbound Clear";
        protected bool UpperOutboundClear
        {
            get => GetVariable<bool>(UpperOutboundClearName);
            set => SetVariable(UpperOutboundClearName, value);
        }

        protected string CurrentCraneFunctionName = "Current Crane Function";
        protected CraneFunction CurrentCraneFunction
        {
            get => GetVariable<CraneFunction>(CurrentCraneFunctionName);
            set => SetVariable(CurrentCraneFunctionName, value);
        }

        protected string LastCraneFunctionName = "Last Crane Function";
        protected CraneFunction LastCraneFunction
        {
            get => GetVariable<CraneFunction>(LastCraneFunctionName);
            set => SetVariable(LastCraneFunctionName, value);
        }

        protected readonly string GetCommandName = "Cached Get Command";
        protected int GetCommand
        {
            get => GetVariable<int>(GetCommandName);
            set => SetVariable(GetCommandName, value);
        }

        protected readonly string PutCommandName = "Cached Put Command";
        protected int PutCommand
        {
            get => GetVariable<int>(PutCommandName);
            set => SetVariable(PutCommandName, value);
        }

        protected readonly string CraneCommandName = "Current Crane Command";
        protected int CraneCommand
        {
            get => GetVariable<int>(CraneCommandName);
            set => SetVariable(CraneCommandName, value);
        }

        protected readonly string SemiAutoGetLocationName = "Semi Auto Get Location";
        protected int SemiAutoGetLocation
        {
            get => GetVariable<int>(SemiAutoGetLocationName);
            set => SetVariable(SemiAutoGetLocationName, value);
        }

        protected readonly string SemiAutoPutLocationName = "Semi Auto Put Location";
        protected int SemiAutoPutLocation
        {
            get => GetVariable<int>(SemiAutoPutLocationName);
            set => SetVariable(SemiAutoPutLocationName, value);
        }

        protected string CurrentPalletName = "Pallet";
        protected PalletItem CurrentPallet { get; set; }

        protected string CurrentLoadItemName = "Load Item";
        protected LoadItem CurrentLoadItem { get; set; }

        private Storage _storage;
        private AssignmentPit _assignmentPit;
        private LowerPit _lowerPit;
        private UpperPit _upperPit;
        private SystemSettings _systemSettings;
        private Broadcast _broadcast;
        private HoldCodes _holdCodes;
        private LowerRecircBuffer _lowerRecirc;
        private UpperRecircBuffer _upperRecirc;
        private SlugA _slugA;
        private SlugB _slugB;

        protected DataLayer DataLayer
        {
            get; private set;
        }

        protected bool AutoMode => CraneMode == CraneMode.Auto;
        protected bool SemiAutoMode => CraneMode == CraneMode.SemiAuto;
        protected bool ManualMode => CraneMode == CraneMode.Manual;

        public int InboundLocation(Levels level)
        {
            return level == Levels.Lower
                ? LowerInboundLocation
                : UpperInboundLocation;
        }

        public int OutboundLocation(Levels level)
        {
            return level == Levels.Lower
                ? LowerOutboundLocation
                : UpperOutboundLocation;
        }

        public int LowerInboundLocation
        {
            get
            {
                switch (CraneNumber)
                {
                    case CraneNumber.Crane1:
                        return Constant.Crane1LowerInboundLocation;
                    case CraneNumber.Crane2:
                        return Constant.Crane2LowerInboundLocation;
                    case CraneNumber.Crane3:
                        return Constant.Crane3LowerInboundLocation;
                    case CraneNumber.Crane4:
                        return Constant.Crane4LowerInboundLocation;
                }
                return 0;
            }
        }

        public int UpperInboundLocation
        {
            get
            {
                switch (CraneNumber)
                {
                    case CraneNumber.Crane1:
                        return Constant.Crane1UpperInboundLocation;
                    case CraneNumber.Crane2:
                        return Constant.Crane2UpperInboundLocation;
                    case CraneNumber.Crane3:
                        return Constant.Crane3UpperInboundLocation;
                    case CraneNumber.Crane4:
                        return Constant.Crane4UpperInboundLocation;
                }
                return 0;
            }
        }

        public int LowerOutboundLocation
        {
            get
            {
                switch (CraneNumber)
                {
                    case CraneNumber.Crane1:
                        return Constant.Crane1LowerOutboundLocation;
                    case CraneNumber.Crane2:
                        return Constant.Crane2LowerOutboundLocation;
                    case CraneNumber.Crane3:
                        return Constant.Crane3LowerOutboundLocation;
                    case CraneNumber.Crane4:
                        return Constant.Crane4LowerOutboundLocation;
                }
                return 0;
            }
        }

        public int UpperOutboundLocation
        {
            get
            {
                switch (CraneNumber)
                {
                    case CraneNumber.Crane1:
                        return Constant.Crane1UpperOutboundLocation;
                    case CraneNumber.Crane2:
                        return Constant.Crane2UpperOutboundLocation;
                    case CraneNumber.Crane3:
                        return Constant.Crane3UpperOutboundLocation;
                    case CraneNumber.Crane4:
                        return Constant.Crane4UpperOutboundLocation;
                }
                return 0;
            }
        }

        public override void FaultForUnresponsiveDependencyService(string unresponsiveDependencyServiceName)
            => TelemetrySetCraneFaulted($"Dependency {unresponsiveDependencyServiceName} not responsive.");

//         protected override void FaultOnSharedCollectionOpenFailure(string sharedCollectionName)
//             => TelemetrySetCraneFaulted($"Failed to open {sharedCollectionName}.");

        protected string TelemetryEnabledName = "Telemetry Enabled";
        protected bool TelemetryEnabled
        {
            get => GetVariable<bool>(TelemetryEnabledName);
            set => SetVariable(TelemetryEnabledName, value);
        }

        protected void TelemetrySetCurrentState(string newState)
        {
            PublishCraneStateTelemetry(newState);
            SetCurrentState(newState);
        }

        protected void TelemetrySetCurrentState(string newState, int delayMilliseconds)
        {
            PublishCraneStateTelemetry(newState);
            SetCurrentState(newState, delayMilliseconds);
        }

        protected void TelemetrySetCurrentState(string newState, string extendedState)
        {
            PublishCraneStateTelemetry(newState);
            SetCurrentState(newState, extendedState);
        }

        protected void TelemetrySetCurrentState(
            string newState,
            string extendedState,
            int delayMilliseconds)
        {
            PublishCraneStateTelemetry(newState);
            SetCurrentState(newState, extendedState, delayMilliseconds);
        }

        protected void PublishCraneStateTelemetry(string newState)
        {
            if (TelemetryEnabled)
            {
                XSystemEvent.Publish(
                    ConfigurationItem.Name,
                    XSystemEventLevel.Telemetry,
                    $"*** Crane State: {newState}");
            }
        }

        protected void PublishToCraneTelemetry(string name, object newValue)
        {
            if (TelemetryEnabled)
            {
                XSystemEvent.Publish(
                    ConfigurationItem.Name,
                    XSystemEventLevel.Telemetry,
                    $"==> {name}: {newValue}");
            }
        }

        protected void PublishFromCraneTelemetry(string name, object newValue)
        {
            if (TelemetryEnabled)
            {
                XSystemEvent.Publish(
                    ConfigurationItem.Name,
                    XSystemEventLevel.Telemetry,
                    $"<== {name}: {newValue}");
            }
        }

        protected void WritePlc(string tagRoleName, object value)
            => WriteTag(Constant.PlcRoleName, tagRoleName, value);

        protected XTagData ReadPlc(string tagRoleName)
            => ReadTag(Constant.PlcRoleName, tagRoleName, true);

        protected void StartPlcTagCapture(
            string tagRoleName,
            XTagDataEventHandler handler,
            XTagDataCaptureUpdateMode updateMode)
                => StartTagDataCapture(Constant.PlcRoleName, tagRoleName, handler, updateMode);

        protected void RegisterPickMethods(CraneFunction[] pickFunctionPriority)
        {
            foreach (CraneFunction craneFunction in pickFunctionPriority)
            {
                switch (craneFunction)
                {
                    case CraneFunction.Audit:
                        PickFunctionPriority.Add(new PickFunction(craneFunction, TryAuditPick));
                        break;
                    case CraneFunction.LoadPick:
                        PickFunctionPriority.Add(new PickFunction(craneFunction, TryLoadPick));
                        break;
                    case CraneFunction.PurgePick:
                        PickFunctionPriority.Add(new PickFunction(craneFunction, TryPurgePick));
                        break;
                    case CraneFunction.Stack1Pick:
                        PickFunctionPriority.Add(new PickFunction(craneFunction, TryFrontStackPick));
                        break;
                    case CraneFunction.Stack2Pick:
                        PickFunctionPriority.Add(new PickFunction(craneFunction, TryRearStackPick));
                        break;
                    default:
                        break;
                }
            }
        }

        //==================================================================================

        #region General Overrides

        protected override void ProcessParameters(XConfigurationParameterSet parameters)
        {
            _parameters = (CraneParameterSetWrapper)parameters;

            RegisterPickMethods(_parameters.PickFunctionPriority);
        }

        protected override void RegisterCustomStates()
        {
            base.RegisterCustomStates();
            RegisterState(MonitoringSemiAutoState, "Monitoring Semi-Auto", MonitoringSemiAutoStateHandler);
            RegisterState(AwaitingCraneAutoState, "Awaiting Crane Auto", AwaitingCraneAutoStateHandler, true);
            RegisterState(RecoveringOnboardPalletState, "Recovering On-board Pallet", RecoveringOnboardPalletStateHandler);
            RegisterState(AwaitingGetTaskState, "Awaiting Get Task", AwaitingGetTaskStateHandler, true);
            RegisterState(AwaitingGetCompletedState, "Awaiting Get Completed", AwaitingGetCompletedStateHandler);
            RegisterState(AwaitingPalletReadyOnStartupState, "Awaiting Pallet Ready on Crane", AwaitingPalletReadyOnStartupStateHandler);
            RegisterState(AssigningPutTaskState, "Assigning Put Task", AssigningPutTaskStateHandler);
            RegisterState(AwaitingPutCompletedState, "Awaiting Put Completed", AwaitingPutCompletedStateHandler);
        }

        protected override void ResetOperationVariables()
        {
            // Always call this base class when overriding
            base.ResetOperationVariables();

            _purgeLevel = Levels.None;

            GetCommand = Constant.NoCraneCommand;
            PutCommand = Constant.NoCraneCommand;
            CurrentPallet = null;
            CurrentLoadItem = null;

            // These are not normal Operation Variables
            // but this is a good place to reset them

            if (CurrentCraneFunction != CraneFunction.None)
            {
                LastCraneFunction = CurrentCraneFunction;
            }
            CurrentCraneFunction = CraneFunction.None;
            WaitingStateName = string.Empty;
        }

        protected override void DoStart()
        {
            _startup = true;
            _purgeLevel = Levels.None;

            CraneMode = CraneMode.Manual;
            PalletID = Constant.NoPalletID;
            PalletOnCrane = false;
            LowerInboundPalletID = string.Empty;
            UpperInboundPalletID = string.Empty;
            LowerOutboundClear = false;
            UpperOutboundClear = false;
            CurrentCraneFunction = CraneFunction.None;
            LastCraneFunction = CraneFunction.None;
            GetCommand = Constant.NoCraneCommand;
            PutCommand = Constant.NoCraneCommand;
            CraneCommand = Constant.NoCraneCommand;

            CurrentPallet = null;
            CurrentLoadItem = null;
            WaitingStateName = string.Empty;
            SemiAutoGetLocation = Constant.NoSemiAutoLocation;
            SemiAutoPutLocation = Constant.NoSemiAutoLocation;

            DataLayer = DataLayer.Create(
                out _storage,
                out _assignmentPit,
                out _lowerPit,
                out _upperPit,
                out _systemSettings,
                out _broadcast,
                out _holdCodes,
                out _lowerRecirc,
                out _upperRecirc,
                out _slugA,
                out _slugB);

            _systemSettings.SetCraneMode(CraneNumber, CraneMode);

            TelemetryEnabled = _systemSettings.CanGenerateCraneTelemetry(CraneNumber);

            ClearCraneFaultInPlc();

            XTagData tagData = ReadPlc(Constant.PalletIDRoleName);
            if (tagData.TryGetTagValue(out string palletID)
                && palletID.ValidPalletID())
            {
                PalletID = palletID;
            }
            StartPlcTagCapture(
                Constant.PalletIDRoleName,
                _PalletID_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            tagData = ReadPlc(Constant.PalletOnCraneRoleName);
            if (tagData.TryGetTagValue(out bool palletOnCrane))
            {
                PalletOnCrane = palletOnCrane;
            }
            StartPlcTagCapture(
               Constant.PalletOnCraneRoleName,
               _PalletOnCrane_TagValueChanged,
               XTagDataCaptureUpdateMode.OnChange);

            tagData = ReadPlc(Constant.LowerInboundPalletIDRoleName);
            if (tagData.TryGetTagValue(out string inboundPalletID))
            {
                LowerInboundPalletID = inboundPalletID;
            }
            StartPlcTagCapture(
               Constant.LowerInboundPalletIDRoleName,
               _LowerInboundPalletID_TagValueChanged,
               XTagDataCaptureUpdateMode.OnRefresh);

            tagData = ReadPlc(Constant.UpperInboundPalletIDRoleName);
            if (tagData.TryGetTagValue(out inboundPalletID))
            {
                UpperInboundPalletID = inboundPalletID;
            }
            StartPlcTagCapture(
               Constant.UpperInboundPalletIDRoleName,
               _UpperInboundPalletID_TagValueChanged,
               XTagDataCaptureUpdateMode.OnRefresh);

            tagData = ReadPlc(Constant.LowerOutboundClearRoleName);
            if (tagData.TryGetTagValue(out bool clear))
            {
                LowerOutboundClear = clear;
            }
            StartPlcTagCapture(
               Constant.LowerOutboundClearRoleName,
               _LowerOutboundClear_TagValueChanged,
               XTagDataCaptureUpdateMode.OnChange);

            tagData = ReadPlc(Constant.UpperOutboundClearRoleName);
            if (tagData.TryGetTagValue(out clear))
            {
                UpperOutboundClear = clear;
            }
            StartPlcTagCapture(
               Constant.UpperOutboundClearRoleName,
               _UpperOutboundClear_TagValueChanged,
               XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
                Constant.CraneCommandRoleName,
                _CraneCommand_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            tagData = ReadPlc(Constant.CraneModeRoleName);
            if (tagData.TryGetTagValue(out int mode))
            {
                CraneMode = (CraneMode)mode;
                _systemSettings.SetCraneMode(CraneNumber, CraneMode);
            }
            StartPlcTagCapture(
                Constant.CraneModeRoleName,
                _CraneMode_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
                Constant.CraneSemiAutoGetLocationRoleName,
                _SemiAutoGetLocation_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
                Constant.CraneSemiAutoPutLocationRoleName,
                _SemiAutoPutLocation_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
                Constant.CraneStack1PickRequestRoleName,
                _Stack1PickRequest_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
               Constant.CraneStack2PickRequestRoleName,
               _Stack2PickRequest_TagValueChanged,
               XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
                Constant.CranePickedStack1CountRoleName,
                _PickedStack1Count_TagValueChanged,
                XTagDataCaptureUpdateMode.OnChange);

            StartPlcTagCapture(
               Constant.CranePickedStack2CountRoleName,
               _PickedStack2Count_TagValueChanged,
               XTagDataCaptureUpdateMode.OnChange);

            _storage.DataItemChanged += _Storage_DataItemChanged;
            _lowerPit.DataItemChanged += _LowerPit_DataItemChanged;
            _upperPit.DataItemChanged += _UpperPit_DataItemChanged;
            _systemSettings.DataItemChanged += _SystemSettings_DataItemChanged;
//             _broadcast.DataItemChanged += _Broadcast_DataItemChanged;
            _slugA.DataItemChanged += _SlugA_DataItemChanged;
            _slugB.DataItemChanged += _SlugB_DataItemChanged;

            // Always call this base class when overriding
            base.DoStart();
        }

        protected override void DoStop()
        {
            if (_storage != null)
            {
                _storage.DataItemChanged -= _Storage_DataItemChanged;
            }
            if (_lowerPit != null)
            {
                _lowerPit.DataItemChanged -= _LowerPit_DataItemChanged;
            }
            if (_upperPit != null)
            {
                _upperPit.DataItemChanged -= _UpperPit_DataItemChanged;
            }
            if (_systemSettings != null)
            {
                _systemSettings.DataItemChanged -= _SystemSettings_DataItemChanged;
            }
            if (_slugA != null)
            {
                _slugA.DataItemChanged -= _SlugA_DataItemChanged;
            }
            if (_slugB != null)
            {
                _slugB.DataItemChanged -= _SlugB_DataItemChanged;
            }

            StopAllTagDataCapture(Constant.PlcRoleName);
            _systemSettings.SetCraneMode(CraneNumber, CraneMode.Manual);

            base.DoStop();
        }

        protected override void BuildStateDetails()
        {
            base.BuildStateDetails();

            RemoveStateDetail(CurrentPalletName, false);
            RemoveStateDetail(CurrentLoadItemName, false);

            if (CurrentLoadItem != null)
            {
                SetStateDetail(
                    CurrentLoadItemName,
                    CurrentLoadItem.GetStateDetails(Constant.OperationDetailsLeadingSpaceCount),
                    false);
            }
            else if (CurrentPallet != null)
            {
                SetStateDetail(
                    CurrentPalletName,
                    CurrentPallet.GetStateDetails(Constant.OperationDetailsLeadingSpaceCount),
                    false);
            }
        }

        protected override void DoRewind()
        {
            SetExtendedState(string.Empty, true);

            if (!AutoMode)
            {
                if (SemiAutoMode)
                {
                    TelemetrySetCurrentState(MonitoringSemiAutoState);
                }
                else // ManualMode
                {
                    WaitingStateName = string.Empty;
                    TelemetrySetCurrentState(AwaitingCraneAutoState);
                }
                return;
            }

            if (_startup)
            {
                XTagData tagData = ReadPlc(Constant.PalletOnCraneRoleName);
                if (tagData != null && tagData.Quality == XTagQuality.Good)
                {
                    if (tagData.TryGetTagValue(out bool palletOnCrane))
                    {
                        PalletOnCrane = palletOnCrane;
                    }
                }
                tagData = ReadPlc(Constant.PalletIDRoleName);
                if (tagData != null && tagData.Quality == XTagQuality.Good)
                {
                    if (tagData.TryGetTagValue(out string palletID))
                    {
                        PalletID = palletID;
                    }
                }
                if (PalletPartlyReadyOnCrane)
                {
                    TelemetrySetCurrentState(AwaitingPalletReadyOnStartupState);
                    return;
                }
                else if (PalletReadyOnCrane)
                {
                    TelemetrySetCurrentState(RecoveringOnboardPalletState);
                    return;
                }
            }
            _startup = false;
            TelemetrySetCurrentState(AwaitingGetTaskState);
        }

        #endregion

        //==================================================================================

        protected bool CheckForFault(string fault)
        {
            if (fault.IsNullOrWhiteSpace())
            {
                return false;
            }
            TelemetrySetCraneFaulted(fault);
            return true;
        }
        protected void ClearCraneFault()
        {
            PublishToCraneTelemetry($"Clear Fault Condition ({CraneCommand})", 0);
            CraneCommand = Constant.NoCraneCommand;
            WritePlc(
                Constant.CraneCommandRoleName,
                Constant.NoCraneCommand);
        }

        protected void TelemetrySetCraneFaulted(string fault)
        {
            SetFaulted(fault);
            PublishCraneStateTelemetry("Faulted!");
            WritePlc(
                Constant.SoftwareFaultRoleName,
                true);
            PublishToCraneTelemetry($"Set Software Fault Condition", true.ToString());
        }

        protected void ClearCraneFaultInPlc()
        {
            WritePlc(
                Constant.SoftwareFaultRoleName,
                false);
            PublishToCraneTelemetry($"Clear Software Fault Condition", false.ToString());
        }

        protected bool FetchPitPallet(
            Levels level,
            string palletID,
            out PalletItem palletItem,
            out string fault)
        {
            if (DataLayer.TryGetPitItem(level, palletID, out PitItem pitItem))
            {
                palletItem = pitItem.Pallet;
                fault = string.Empty;
                return true;
            }
            return QueryMesPallet(
                palletID,
                out palletItem,
                out fault);
        }

        protected bool QueryMesPallet(
            string palletID,
            out PalletItem palletItem,
            out string fault)
        {
            return MesInterface.TryFetchPalletItem(
                OperationCode,
                palletID,
                out palletItem,
                out fault);
        }

        //==================================================================================

        #region AwaitingPalletReadyOnStartupState

        protected readonly string AwaitingPalletReadyOnStartupState = "AwaitingPalletReady";

        protected virtual void AwaitingPalletReadyOnStartupStateHandler()
        {
            if (PalletReadyOnCrane)
            {
                TelemetrySetCurrentState(RecoveringOnboardPalletState);
            }
        }

        protected bool PalletReadyOnCrane => ValidPalletID && PalletOnCrane;

        protected bool PalletPartlyReadyOnCrane => (ValidPalletID && !PalletOnCrane)
            || (!ValidPalletID && PalletOnCrane);

        protected bool ValidPalletID => PalletID.ValidPalletID();

//         protected bool NoReadPalletID => PalletID == Constant.NoRead;

//         protected bool ValidInboundPalletID => InboundPalletID.Valid() && !LostInboundPalletID;

//         protected bool LostInboundPalletID => PalletID == Constant.LostPalletID;

        //         protected void DoPalletReady()
        //         {
        //             // override for each Crane Operation derived class
        //         }

        #endregion

        //==================================================================================

        #region RecoveringOnboardPalletState

        protected readonly string RecoveringOnboardPalletState = "RecoveringOnboardPallet";

        protected virtual void RecoveringOnboardPalletStateHandler()
        {
            _startup = false;
            int recoveredPutLocation = Constant.NoCraneCommand;

            if (!QueryMesPallet(PalletID, out PalletItem mesPalletItem, out string fault))
            {
                TelemetrySetCraneFaulted(fault);
                return;
            }

            if (mesPalletItem.IsStack)
            {
                DataLayer.ClearStorageBinByPalletID(PalletID);
                DataLayer.RemovePitPallet(PalletID);
                CurrentPallet = mesPalletItem;
                CurrentCraneFunction = CraneFunction.Store;
            }
            else if (DataLayer.TryGetRecoveryLoadItem(
                PalletID,
                out LoadItem loadItem))
            {
                DataLayer.ClearStorageBinByPalletID(PalletID);
                ClearCraneFault();
                CurrentLoadItem = loadItem;
                CurrentPallet = loadItem.Pallet;
                CurrentCraneFunction = CraneFunction.LoadPick;
            }
            else if (DataLayer.TryCleanUpPitPalletOnCrane(
                PalletID,
                out PalletItem palletItem,
                out BinItem binItem,
                out CraneFunction craneFunction))
            {
                if (binItem == null)
                {
                    CurrentPallet = palletItem;
                }
                else
                {
                    GetCommand = binItem.BinStatus == BinStatus.PutAllocated
                        ? UpperInboundLocation
                        : binItem.Location;
                    CurrentPallet = binItem.Pallet;
                    if (binItem.BinStatus == BinStatus.PutAllocated)
                    {
                        recoveredPutLocation = binItem.Location;
                    }
                }
                ClearCraneFault();
                CurrentCraneFunction = craneFunction;
            }
            else
            {
                ClearGetLocationError();
                CurrentPallet = mesPalletItem;
                CurrentCraneFunction = CraneFunction.Audit;
            }

            ClearExtendedState(true);

            PalletEventTracker.Capture(
                PalletID,
                CurrentPallet,
                OperationCode,
                PalletEvent.RecoveringPalletOnStartUp);

            // The pallet's bin is already PutAllocated to it: send the PUT to that bin, as LAP
            // does (ported from LapShipping audit B9). Assigning a new PUT instead left the
            // allocated bin behind, holding the pallet's data, until CleanUpAllocatedBins took
            // it offline for audit.
            if (recoveredPutLocation != Constant.NoCraneCommand)
            {
                TelemetrySetCurrentState(
                    AwaitingPutCompletedState,
                    $"(RECOVERED)  Putting Pallet {CurrentPallet.PalletID} to {recoveredPutLocation}");
                SendPutCommand(recoveredPutLocation);
                return;
            }

            if (DoGetCompleted())
            {
                TelemetrySetCurrentState(AssigningPutTaskState);
            }
        }

        #endregion

        //==================================================================================

        #region AwaitingCraneAutoState

        protected readonly string AwaitingCraneAutoState = "AwaitingCraneAuto";
        public string WaitingStateName { get; protected set; } = string.Empty;

        protected virtual void AwaitingCraneAutoStateHandler()
        {
            XTagData tagData = ReadPlc(Constant.CraneModeRoleName);
            if (tagData.TryGetTagValue(out int mode))
            {
                CraneMode = (CraneMode)mode;
                _systemSettings.SetCraneMode(CraneNumber, CraneMode);
            }

            if (AutoMode)
            {
                if (!string.IsNullOrWhiteSpace(WaitingStateName))
                {
                    TelemetrySetCurrentState(WaitingStateName);
                    WaitingStateName = string.Empty;
                }
                else
                {
                    SetRewind(250);
                }
            }
            else if (SemiAutoMode)
            {
                TelemetrySetCurrentState(MonitoringSemiAutoState);
                WaitingStateName = string.Empty;
            }
        }

        protected void TelemetrySetAwaitingCraneAutoState()
        {
            string currentStateName = CurrentState.Name;
            if (currentStateName != MonitoringSemiAutoState
                && currentStateName != DfxRewind)
            {
                WaitingStateName = CurrentState.Name;
            }
            TelemetrySetCurrentState(AwaitingCraneAutoState);
        }

        #endregion

        //==================================================================================

        #region MonitoringSemiAuto State

        protected readonly string MonitoringSemiAutoState = "MonitoringSemiAuto";

        protected virtual void MonitoringSemiAutoStateHandler()
        {
            if (!SemiAutoMode)
            {
                TelemetrySetAwaitingCraneAutoState();
                return;
            }
            if (SemiAutoGetCompleted)
            {
                _ProcessSemiAutoGet();
            }
            else if (SemiAutoPutCompleted)
            {
                _ProcessSemiAutoPut();
            }
        }

        protected bool SemiAutoGetCompleted =>
            SemiAutoMode
            && SemiAutoGetLocation != Constant.NoSemiAutoLocation
            && SemiAutoPutLocation == Constant.NoSemiAutoLocation
            && PalletReadyOnCrane;

        protected bool SemiAutoPutCompleted =>
            SemiAutoMode
            && SemiAutoGetLocation == Constant.NoSemiAutoLocation
            && SemiAutoPutLocation != Constant.NoSemiAutoLocation
            && !PalletOnCrane
            && !ValidPalletID;

        private void _ProcessSemiAutoGet()
        {
            if (SemiAutoGetLocation == LowerInboundLocation
                || SemiAutoGetLocation == UpperInboundLocation)
            {
                Levels level = SemiAutoGetLocation == UpperInboundLocation
                    ? Levels.Upper
                    : Levels.Lower;
                if (!FetchPitPallet(
                    level,
                    PalletID,
                    out PalletItem palletItem,
                    out string fault))
                {
                    TelemetrySetCraneFaulted(fault);
                    return;
                }
                CurrentPallet = palletItem;
            }
            else
            {
                if (!DataLayer.ProcessSemiAutoGet(SemiAutoGetLocation, out PalletItem palletItem))
                {
                    string fault = $"Invalid Semi Auto Get Location {SemiAutoGetLocation} received";
                    XSystemEvent.Publish(
                        ConfigurationItem.Name,
                        XSystemEventLevel.Error,
                        fault);
                    TelemetrySetCraneFaulted(fault);
                    return;
                }
                if (palletItem.Status == PalletStatus.Invalid
                    || palletItem.Sku.IsNullOrWhiteSpace()
                    || palletItem.PalletID != PalletID)
                {
                    if (!QueryMesPallet(
                        PalletID,
                        out palletItem,
                        out _))
                    {
                        string fault = $"Unknown Pallet ID {PalletID} received from Crane in Semi-Auto Mode";
                        XSystemEvent.Publish(
                            ConfigurationItem.Name,
                            XSystemEventLevel.Error,
                            fault);
                        TelemetrySetCraneFaulted(fault);
                        return;
                    }
                }
                CurrentPallet = palletItem;
                SetExtendedState(
                    $"Pallet {CurrentPallet.PalletID} from location {SemiAutoGetLocation} on board",
                    true);
                PublishStateDetails();
                DataLayer.CompleteStorageGetByLocation(SemiAutoGetLocation);
            }
        }

        private void _ProcessSemiAutoPut()
        {
            if (CurrentPallet == null)
            {
                // The pallet came on board before this operation knew about it (started or
                // rewound in Semi-Auto with a pallet on the crane), so there is nothing to record
                // (ported from LapShipping f7b9064).
                XSystemEvent.Publish(
                    ConfigurationItem.Name,
                    XSystemEventLevel.Warning,
                    $"Semi-Auto PUT to location {SemiAutoPutLocation} completed for an unknown pallet. Storage was not updated; correct the location by hand.");
            }
            else if (SemiAutoPutLocation != LowerOutboundLocation
                && SemiAutoPutLocation != UpperOutboundLocation)
            {
                DataLayer.DoSemiAutoPutByLocation(CurrentPallet, SemiAutoPutLocation);
                DataLayer.RemovePitPallet(CurrentPallet.PalletID);
                SetRewind(500);
            }
            // Always reset: the tag handler ignores 0, so a location left set here would block
            // every later Semi-Auto GET (SemiAutoGetCompleted needs no PUT location).
            SemiAutoPutLocation = Constant.NoSemiAutoLocation;
            ClearExtendedState(true);
            CurrentPallet = null;
            PublishStateDetails();
        }

        #endregion

        //==================================================================================

        #region AwaitingGetTaskState

        protected readonly string AwaitingGetTaskState = "AwaitingGetTask";

        protected virtual void AwaitingGetTaskStateHandler()
        {
            if (!AutoMode)
            {
                TelemetrySetAwaitingCraneAutoState();
                return;
            }
            // A command sent with the deck occupied is a PUT (PLC spec), so a pallet left on the
            // deck (a pick abandoned through SemiAuto, say) would be put wherever the GET chose.
            // Recover it through the start-up path instead, before the clean-up below would roll
            // back its Picking position (ported from LapShipping audit S6). DoRewind re-reads both
            // tags, so an empty deck comes straight back here.
            if (PalletOnCrane || ValidPalletID)
            {
                _startup = true;
                SetRewind();
                return;
            }
            DataLayer.CleanUpAllocatedBins(CraneNumber);
            if (DoAwaitingGetTask(out int getCommand, out string extendedState))
            {
                TelemetrySetCurrentState(AwaitingGetCompletedState, extendedState);
                SendGetCommand(getCommand);
            }
        }

        protected bool DoAwaitingGetTask(out int getCommand, out string extendedState)
        {
            getCommand = Constant.NoCraneCommand;
            extendedState = string.Empty;

            bool success = false;
            if (LastCraneFunction == CraneFunction.Store)
            {
                if (_systemSettings.CanPrioritizeAuditPicks(CraneNumber))
                {
                    success = TryAuditPick(out getCommand, out extendedState, out _);
                }
                if (!success)
                {
                    foreach (PickFunction pickFunction in PickFunctionPriority)
                    {
                        if (pickFunction.PickFunc(out getCommand, out extendedState, out object extra))
                        {
                            success = true;
                            break;
                        }
                    }
                }
                if (!success)
                {
                    if (!TryStore(out getCommand, out extendedState, out string fault))
                    {
                        if (CheckForFault(fault))
                        {
                            return false;
                        }
                        success = false;
                    }
                    else
                    {
                        success = true;
                    }
                }
                if (!success)
                {
                    if (DataLayer.TryCompactStorage(CraneNumber))
                    {
                        StartStateTimer(0);
                    }
                }
            }
            else // not Store
            {
                if (_systemSettings.CanPrioritizeAuditPicks(CraneNumber))
                {
                    success = TryAuditPick(out getCommand, out extendedState, out _);
                }
                if (!success)
                {
                    if (!TryStore(out getCommand, out extendedState, out string fault))
                    {
                        if (CheckForFault(fault))
                        {
                            return false;
                        }
                        success = false;
                    }
                    else
                    {
                        success = true;
                    }
                }
                if (!success)
                {
                    foreach (PickFunction pickFunction in PickFunctionPriority)
                    {
                        if (pickFunction.PickFunc(out getCommand, out extendedState, out object extra))
                        {
                            success = true;
                            break;
                        }
                    }
                }
                if (!success)
                {
                    if (DataLayer.TryCompactStorage(CraneNumber))
                    {
                        StartStateTimer(0);
                    }
                }
            }
            return success;
        }

        protected void ClearGetLocationError()
        {
            GetCommand = Constant.NoCraneCommand;
            ClearCraneFault();
        }

        protected void SendGetCommand(int getCommand)
        {
            PalletEventTracker.Capture(
                PalletID,
                CurrentPallet,
                OperationCode,
                PalletEvent.GetSent,
                getCommand);

            GetCommand = getCommand;
            WritePlc(
                Constant.CraneCommandRoleName,
                getCommand);
            PublishToCraneTelemetry("GetLocation", getCommand);
        }

        protected bool TryStore(
            out int getCommand,
            out string extendedState,
            out string fault)
        {
            getCommand = Constant.NoCraneCommand;
            extendedState = string.Empty;
            fault = string.Empty;
            if (!_HasStorablePallet(Levels.Lower)
                && !_HasStorablePallet(Levels.Upper))
            {
                return false;
            }
            getCommand = _GetStoreGetCommand(out Levels level, out string inboundPalletID);
//             if (DataLayer.CanDoStore(
//                 OperationCode,
//                 CraneNumber,
//                 level,
//                 inboundPalletID,
//                 out fault))
//             {
//                 if (CheckForFault(fault))
//                 {
//                     TelemetrySetCraneFaulted(fault);
//                 }
//                 return false;
//             }
//             CurrentCraneFunction = CraneFunction.Store;
//             _previousStoreLevel = level;
//             extendedState = $"({Constant.PalletTypeStore})  Getting Pallet {inboundPalletID} from {level.ToText()} Inbound ({getCommand})";
//             return true;
            if (DataLayer.CanDoStore(
                OperationCode,
                CraneNumber,
                level,
                inboundPalletID,
                out fault))
            {
                CurrentCraneFunction = CraneFunction.Store;
                _previousStoreLevel = level;
                extendedState = $"({Constant.PalletTypeStore})  Getting Pallet {inboundPalletID} from {level.ToText()} Inbound ({getCommand})";
                return true;
            }
            getCommand = Constant.NoCraneCommand;
            return false;
        }

        private int _GetStoreGetCommand(
            out Levels level,
            out string inboundPalletID)
        {
            // Pallet is guaranteed to be at one of the Inbound Levels
            if (_previousStoreLevel == Levels.Lower )
            {
                if (_HasStorablePallet(Levels.Upper))
                {
                    inboundPalletID = UpperInboundPalletID;
                    level = Levels.Upper;
                    return UpperInboundLocation;
                }
                else //if (LowerInboundPalletID.ValidPalletID())
                {
                    inboundPalletID = LowerInboundPalletID;
                    level = Levels.Lower;
                    return LowerInboundLocation;
                }
            }
            else
            {
                if (_HasStorablePallet(Levels.Lower))
                {
                    inboundPalletID = LowerInboundPalletID;
                    level = Levels.Lower;
                    return LowerInboundLocation;
                }
                else //if (UpperInboundPalletID.ValidPalletID())
                {
                    inboundPalletID = UpperInboundPalletID;
                    level = Levels.Upper;
                    return UpperInboundLocation;
                }
            }
        }

        // A level's inbound pallet can be stored: it has a valid pallet ID, and not the one a
        // Store GET just found missing there (-3).
        private bool _HasStorablePallet(Levels level)
        {
            string inboundPalletID = level == Levels.Lower
                ? LowerInboundPalletID
                : UpperInboundPalletID;
            string emptyPalletID = level == Levels.Lower
                ? _lowerInboundEmptyPalletID
                : _upperInboundEmptyPalletID;
            return inboundPalletID.ValidPalletID() && inboundPalletID != emptyPalletID;
        }

        private bool _IsConveyorLocation(int location)
            => location == LowerInboundLocation
                || location == UpperInboundLocation
                || location == LowerOutboundLocation
                || location == UpperOutboundLocation;

        protected bool TryAuditPick(
            out int getCommand,
            out string extendedState,
            out object extra)
        {
            extra = null;
            if (!DataLayer.TryAuditPick(
                CraneNumber,
                out PalletItem palletItem,
                out getCommand,
                out extendedState))
            {
                return false;
            }
            CurrentPallet = palletItem;
            CurrentCraneFunction = CraneFunction.Audit;
            return true;
        }

        protected bool TryPurgePick(
            out int getCommand,
            out string extendedState,
            out object extra)
        {
            extra = null;
            if (!DataLayer.TryPurgePick(
                CraneNumber,
                LowerOutboundClear,
                UpperOutboundClear,
                out _purgeLevel,
                out PalletItem palletItem,
                out getCommand,
                out extendedState))
            {
                return false;
            }
            CurrentCraneFunction = CraneFunction.PurgePick;
            CurrentLoadItem = null;
            CurrentPallet = palletItem;
            return true;
        }

        protected bool TryFrontStackPick(
            out int getCommand,
            out string extendedState,
            out object extra)
        {
            extra = null;

            if (!Stack1Request)
            {
                getCommand = Constant.NoCraneCommand;
                extendedState = string.Empty;
                return false;
            }

            if (!DataLayer.TryFrontStackPick(
                CraneNumber,
                UpperOutboundClear,
                out PalletItem palletItem,
                out getCommand,
                out extendedState))
            {
                return false;
            }
            CurrentCraneFunction = CraneFunction.Stack1Pick;
            CurrentLoadItem = null;
            CurrentPallet = palletItem;
            return true;
        }

        protected bool TryRearStackPick(
            out int getCommand,
            out string extendedState,
            out object extra)
        {
            extra = null;

            if (!Stack2Request)
            {
                getCommand = Constant.NoCraneCommand;
                extendedState = string.Empty;
                return false;
            }

            if (!DataLayer.TryRearStackPick(
                CraneNumber,
                UpperOutboundClear,
                out PalletItem palletItem,
                out getCommand,
                out extendedState))
            {
                return false;
            }
            CurrentCraneFunction = CraneFunction.Stack2Pick;
            CurrentLoadItem = null;
            CurrentPallet = palletItem;
            return true;
        }

        protected bool TryLoadPick(
            out int getCommand,
            out string extendedState,
            out object extra)
        {
            extra = null;
            if (!DataLayer.TryLoadPick(
                CraneNumber,
                LowerOutboundClear,
                UpperOutboundClear,
                out LoadItem currentLoadItem,
                out getCommand,
                out extendedState))
            {
                return false;
            }
            CurrentCraneFunction = CraneFunction.LoadPick;
            CurrentLoadItem = currentLoadItem;
            CurrentPallet = currentLoadItem.Pallet;
            return true;
        }

        #endregion

        //==================================================================================

        #region AwaitingGetCompletedState

        protected readonly string AwaitingGetCompletedState = "AwaitingGetCompleted";

        protected virtual void AwaitingGetCompletedStateHandler()
        {
            if (InvalidLocationError)
            {
                PalletEventTracker.Capture(
                    PalletID,
                    CurrentPallet,
                    OperationCode,
                    PalletEvent.InvalidLocationError,
                    GetCommand);

                // A conveyor isn't a storage bin: LocationToNodeIndex gives a negative index for it
                // (out of range on Crane 1, another crane's bin on Cranes 2 to 4), so fault instead
                // of disabling a bin (ported from LapShipping f7b9064).
                if (_IsConveyorLocation(GetCommand))
                {
                    int conveyorLocation = GetCommand;
                    ClearGetLocationError();
                    TelemetrySetCraneFaulted($"Crane reported Invalid Location for conveyor location {conveyorLocation}. Check the PLC.");
                    return;
                }

                XSystemEvent.Publish(
                    CraneNumber.ToText(),
                    XSystemEventLevel.Error,
                    $"{GetCommand} is an Invalid Location! Setting to Offline/Disabled.");
                DataLayer.SetStorageLocationToOfflineDisabled(CraneNumber, GetCommand);
                CurrentCraneFunction = CraneFunction.None;
                ClearGetLocationError();
                ClearExtendedState(true);
                SetRewind();
            }
            else if (LocationEmptyError)
            {
                PalletEventTracker.Capture(
                    PalletID,
                    CurrentPallet,
                    OperationCode,
                    PalletEvent.LocationEmptyError,
                    GetCommand);

                switch (CurrentCraneFunction)
                {
                    case CraneFunction.LoadPick:
                        DataLayer.RollBackLoadPick(CurrentPallet.PalletID, false);
                        DataLayer.ClearStorageBinByLocation(GetCommand);
                        break;
                    case CraneFunction.PurgePick:
                    case CraneFunction.Stack1Pick:
                    case CraneFunction.Stack2Pick:
                    case CraneFunction.Audit:
                        DataLayer.ClearStorageBinByLocation(GetCommand);
                        break;
                    case CraneFunction.Store:
                        string emptyLevel;
                        if (GetCommand == LowerInboundLocation)
                        {
                            _lowerInboundEmptyPalletID = LowerInboundPalletID;
                            emptyLevel = Levels.Lower.ToText();
                        }
                        else
                        {
                            _upperInboundEmptyPalletID = UpperInboundPalletID;
                            emptyLevel = Levels.Upper.ToText();
                        }
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Warning,
                            $"Received Location Empty Error for '{CurrentCraneFunction.ToText()}' Crane Operation. Rewinding Operation. No Stores from the {emptyLevel} Inbound until it reports a different pallet.");
                        break;
                    case CraneFunction.None:
                    default:
                        TelemetrySetCraneFaulted($"Received Location Empty Error for '{CurrentCraneFunction.ToText()}' Crane Operation");
                        return;
                }
                CurrentCraneFunction = CraneFunction.None;
                ClearGetLocationError();
                ClearExtendedState(true);
                SetRewind();
            }
            else if (GetCompleted)
            {
                ClearExtendedState(true);
                if (CurrentPallet != null)
                {
                    PalletEventTracker.Capture(
                        PalletID,
                        CurrentPallet,
                        OperationCode,
                        PalletEvent.GetCompleted,
                        GetCommand);
                }

                if (DoGetCompleted())
                {
                    TelemetrySetCurrentState(AssigningPutTaskState);
                }
            }
            else if (CraneCommand < Constant.NoCraneCommand)
            {
                // A reply with no meaning for a GET (-2 Location Full, or an unknown code). Nothing
                // else would wake this state again, so fault instead of waiting for ever (ported
                // from LapShipping audit S6).
                int response = CraneCommand;
                int location = GetCommand;
                ClearGetLocationError();
                TelemetrySetCraneFaulted($"Unexpected crane response {response} while waiting for a GET from location {location}");
            }
        }

        protected bool LocationEmptyError => CraneCommand == LocationEmptyErrorResponse;

        protected bool InvalidLocationError => CraneCommand == InvalidLocationErrorResponse;

        protected bool GetCompleted =>
            CraneCommand == Constant.NoCraneCommand
            && PalletReadyOnCrane;

        protected virtual bool DoGetCompleted()
        {
            PalletItem palletItem;
            string fault;
            switch (CurrentCraneFunction)
            {
                case CraneFunction.Store:
                    Levels level = GetCommand % 2 == 0
                        ? Levels.Upper
                        : Levels.Lower;
                    if (!FetchPitPallet(level, PalletID, out palletItem, out fault))
                    {
                        TelemetrySetCraneFaulted(fault);
                        return false;
                    }
                    CurrentPallet = palletItem;
                    DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                    break;
                case CraneFunction.Audit:
                    if (_systemSettings.ForcePalletDataMesQueryOnAudit
                        || CurrentPallet == null
                        || (CurrentPallet != null && CurrentPallet.PalletID != PalletID))
                    {
                        if (!QueryMesPallet(PalletID, out palletItem, out fault))
                        {
                            TelemetrySetCraneFaulted(fault);
                            return false;
                        }
                        if (CurrentPallet != null && CurrentPallet.PalletID == PalletID)
                        {
                            // Preserve important data points
                            if (palletItem.Comment.IsNullOrWhiteSpace())
                            {
                                palletItem.Comment = CurrentPallet.Comment;
                            }
                            if (palletItem.Status != PalletStatus.Hold
                                && palletItem.Status != PalletStatus.Purge
                                && (CurrentPallet.Status == PalletStatus.Hold
                                    || CurrentPallet.Status == PalletStatus.Purge))
                            {
                                palletItem.Status = CurrentPallet.Status;
                            }
                        }
                        CurrentPallet = palletItem;
                    }
                    DataLayer.CompleteStorageGetByLocation(GetCommand);
                    DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                    break;
                case CraneFunction.PurgePick:
                    if (PalletID != CurrentPallet.PalletID)
                    {
                        DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                        DataLayer.FlagAsDuplicate(PalletID);
                        if (!QueryMesPallet(PalletID, out palletItem, out fault))
                        {
                            TelemetrySetCraneFaulted(fault);
                            return false;
                        }
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            $"Actual {Constant.PalletTypePurge} Pallet ID {PalletID} did not match Inventory Pallet ID {CurrentPallet.PalletID} for Location {GetCommand}. Restoring pallet with correct data.");
                        CurrentPallet = palletItem;
                        CurrentCraneFunction = CraneFunction.Store;
                        PublishStateDetails();
                    }
                    DataLayer.CompleteStorageGetByLocation(GetCommand);
                    break;
                case CraneFunction.Stack1Pick:
                case CraneFunction.Stack2Pick:
                    if (PalletID != CurrentPallet.PalletID)
                    {
                        DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                        DataLayer.FlagAsDuplicate(PalletID);
                        if (!QueryMesPallet(PalletID, out palletItem, out fault))
                        {
                            TelemetrySetCraneFaulted(fault);
                            return false;
                        }
                        string palletType = CurrentCraneFunction == CraneFunction.Stack1Pick
                            ? Constant.PalletTypeStack1
                            : Constant.PalletTypeStack2;
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            $"Actual {palletType} Pallet ID {PalletID} did not match Inventory Pallet ID {CurrentPallet.PalletID} for Location {GetCommand}. Restoring pallet with correct data.");
                        CurrentPallet = palletItem;
                        CurrentCraneFunction = CraneFunction.Store;
                        PublishStateDetails();
                    }
                    else
                    {
                        string tagRoleName;
                        int pickCount;
                        if (CurrentCraneFunction == CraneFunction.Stack1Pick)
                        {
                            tagRoleName = Constant.CranePickedStack1CountRoleName;
                            pickCount = PickedStack1Count;
                        }
                        else
                        {
                            tagRoleName = Constant.CranePickedStack2CountRoleName;
                            pickCount = PickedStack2Count;
                        }
                        WritePlc(tagRoleName, ++pickCount);
                    }
                    DataLayer.CompleteStorageGetByLocation(GetCommand);
                    break;
                case CraneFunction.LoadPick:
                    if (!QueryMesPallet(PalletID, out palletItem, out fault))
                    {
                        TelemetrySetCraneFaulted(fault);
                        return false;
                    }
                    if (PalletID != CurrentPallet.PalletID)
                    {
                        DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                        DataLayer.FlagAsDuplicate(PalletID);
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            $"Actual {Constant.PalletTypeLoad} Pallet ID {PalletID} did not match Inventory Pallet ID {CurrentPallet.PalletID} for Location {GetCommand}. Restored pallet with correct data and Rolled Back Pick.");
                        DataLayer.RollBackLoadPick(CurrentPallet.PalletID, true);
                        CurrentPallet = palletItem;
                        CurrentCraneFunction = CraneFunction.Store;
                        PublishStateDetails();
                    }
                    else if (CurrentPallet.Sku != palletItem.Sku)
                    {
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            $"Actual {Constant.PalletTypeLoad} Pallet SKU {palletItem.Sku} did not match Inventory Pallet SKU {CurrentPallet.Sku} for Location {GetCommand}. Restored pallet with correct data and Rolled Back Pick.");
                        CurrentPallet = palletItem;
                        DataLayer.RollBackLoadPick(PalletID, true);
                        CurrentCraneFunction = CraneFunction.Store;
                        PublishStateDetails();
                    }
                    DataLayer.CompleteStorageGetByLocation(GetCommand);
                    break;
                case CraneFunction.None:
                default:
                    TelemetrySetCraneFaulted($"GET Completed with Current Crane Function of '{CurrentCraneFunction.ToText()}'");
                    return false;
            }
            DataLayer.RemovePitPallet(PalletID);
            return true;
        }

        #endregion

        //==================================================================================

        #region AssigningPutTaskState

        protected readonly string AssigningPutTaskState = "AssigningPutTask";

        protected virtual void AssigningPutTaskStateHandler()
        {
            if (!AutoMode)
            {
                TelemetrySetAwaitingCraneAutoState();
                return;
            }
            if (GetCompleted) // Check needed for On-board Pallet Recovery
            {
                if (DoAssigningPutTask(out int putCommand, out string extendedState))
                {
                    TelemetrySetCurrentState(AwaitingPutCompletedState, extendedState);
                    SendPutCommand(putCommand);
                }
            }
        }

        protected void SendPutCommand(int putCommand)
        {
            PalletEventTracker.Capture(
                PalletID,
                CurrentPallet,
                OperationCode,
                PalletEvent.PutSent,
                putCommand);

            PutCommand = putCommand;
            WritePlc(
                Constant.CraneCommandRoleName,
                putCommand);
            PublishToCraneTelemetry("PutLocation", putCommand);
        }

        protected virtual bool DoAssigningPutTask(out int putCommand, out string extendedState)
        {
            extendedState = string.Empty;
            putCommand = Constant.NoCraneCommand;
            switch (CurrentCraneFunction)
            {
                case CraneFunction.Store:
                case CraneFunction.Audit:
                    DataLayer.CompleteStorageGetByLocation(GetCommand);
                    if (CurrentPallet != null
                        && !CurrentPallet.IsStack
                        && CurrentPallet.Status == PalletStatus.OK
                        && DataLayer.TryAssignHotJobAtCrane(
                            CraneNumber,
                            LowerOutboundClear,
                            UpperOutboundClear,
                            CurrentPallet,
                            out LoadItem loadItem))
                    {
                        DataLayer.RemovePitPallet(CurrentPallet.PalletID);
                        CurrentCraneFunction = CraneFunction.LoadPick;
                        CurrentLoadItem = loadItem;
                        CurrentPallet = CurrentLoadItem.Pallet;
                        putCommand = OutboundLocation(CurrentLoadItem.SlugLevel);
                        extendedState = $"({Constant.PalletTypeHotJob})  Putting Hot Job Pallet {CurrentPallet.PalletID} to {CurrentLoadItem.SlugLevel.ToText()} Outbound ({putCommand})";
                        PublishStateDetails();
                    }
                    else if (CurrentPallet != null
                        && CurrentPallet.IsStack
                        && DataLayer.TryAllocateStorageStackPut(
                            CraneNumber,
                            CurrentPallet,
                            out BinItem binItem))
                    {
                        putCommand = binItem.Location;
                        string palletType = CurrentCraneFunction == CraneFunction.Store
                            ? Constant.PalletTypeStore
                            : Constant.PalletTypeAudit;
                        extendedState = $"({palletType})  Putting Stack {CurrentPallet.PalletID} to {putCommand}";
                    }
                    else if (CurrentPallet != null
                        && DataLayer.TryAllocateStoragePut(
                            CraneNumber,
                            CurrentPallet,
                            out binItem))
                    {
                        putCommand = binItem.Location;
                        string palletType = CurrentCraneFunction == CraneFunction.Store
                            ? Constant.PalletTypeStore
                            : Constant.PalletTypeAudit;
                        extendedState = $"({palletType})  Putting Pallet {CurrentPallet.PalletID} to {putCommand}";
                    }
                    else
                    {
                        string fault = $"There is no available destination for Pallet {PalletID}.";
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            fault + " Operation faulted!");
                        TelemetrySetCraneFaulted(fault);
                        return false;
                    }
                    break;
                case CraneFunction.PurgePick:
                    putCommand = OutboundLocation(_purgeLevel);
                    extendedState = $"({Constant.PalletTypePurge})  Putting Pallet {CurrentPallet.PalletID} to {_purgeLevel.ToText()} Outbound ({putCommand})";
                    break;
                case CraneFunction.Stack1Pick:
                    putCommand = OutboundLocation(Levels.Upper);
                    extendedState = $"({Constant.PalletTypeStack1})  Putting Front Stack {CurrentPallet.PalletID} to Upper Outbound ({putCommand})";
                    break;
                case CraneFunction.Stack2Pick:
                    putCommand = OutboundLocation(Levels.Upper);
                    extendedState = $"({Constant.PalletTypeStack2})  Putting Rear Stack {CurrentPallet.PalletID} to Upper Outbound ({putCommand})";
                    break;
                case CraneFunction.LoadPick:
                    putCommand = OutboundLocation(CurrentLoadItem.SlugLevel);
                    extendedState = $"({Constant.PalletTypeLoad})  Putting Pallet {CurrentPallet.PalletID} to {CurrentLoadItem.SlugLevel.ToText()} Outbound ({putCommand})";
                    break;
                case CraneFunction.None:
                default:
                    TelemetrySetCraneFaulted($"Crane cannot assign PUT task when Current Function is {CurrentCraneFunction.ToText()}");
                    return false;
            }
            return true;
        }

        #endregion

        //==================================================================================

        #region AwaitingPutCompletedState

        protected readonly string AwaitingPutCompletedState = "AwaitingPutCompleted";

        protected virtual void AwaitingPutCompletedStateHandler()
        {
            if (InvalidLocationError)
            {
                PalletEventTracker.Capture(
                    PalletID,
                    CurrentPallet,
                    OperationCode,
                    PalletEvent.InvalidLocationError,
                    PutCommand);

                if (_IsConveyorLocation(PutCommand))
                {
                    int conveyorLocation = PutCommand;
                    ClearPutLocationError();
                    TelemetrySetCraneFaulted($"Crane reported Invalid Location for conveyor location {conveyorLocation}. Check the PLC.");
                    return;
                }

                XSystemEvent.Publish(
                    CraneNumber.ToText(),
                    XSystemEventLevel.Error,
                    $"{PutCommand} is an Invalid Location!");
                DataLayer.SetStorageLocationToOfflineDisabled(CraneNumber, PutCommand);
                ClearPutLocationError();
                ClearExtendedState(true);
                TelemetrySetCurrentState(AssigningPutTaskState);
                return;
            }
            else if (LocationFullError)
            {
                PalletEventTracker.Capture(
                    PalletID,
                    CurrentPallet,
                    OperationCode,
                    PalletEvent.LocationFullError,
                    PutCommand);

                switch (CurrentCraneFunction)
                {
                    case CraneFunction.None:
                    case CraneFunction.LoadPick:
                    case CraneFunction.PurgePick:
                    case CraneFunction.Stack1Pick:
                    case CraneFunction.Stack2Pick:
                        ClearPutLocationError();
                        TelemetrySetCraneFaulted($"Received Location Full Error during PUT of {CurrentCraneFunction.ToText()} to Location {PutCommand}");
                        break;
                    case CraneFunction.Store:
                    case CraneFunction.Audit:
                        DataLayer.ClearStorageBinByLocation(PutCommand, true);
                        ClearPutLocationError();
                        ClearExtendedState(true);
                        TelemetrySetCurrentState(AssigningPutTaskState);
                        break;
                }
            }
            else if (PutCompleted)
            {
                PalletEventTracker.Capture(
                    PalletID,
                    CurrentPallet,
                    OperationCode,
                    PalletEvent.PutCompleted,
                    PutCommand);

                DoPutCompleted();
                SetRewind();
            }
            else if (CraneCommand < Constant.NoCraneCommand)
            {
                // A reply with no meaning for a PUT (-3 Location Empty, or an unknown code). Nothing
                // else would wake this state again, so fault instead of waiting for ever (ported
                // from LapShipping audit S6).
                int response = CraneCommand;
                int location = PutCommand;
                ClearPutLocationError();
                TelemetrySetCraneFaulted($"Unexpected crane response {response} while waiting for a PUT to location {location}");
            }
        }

        protected void ClearPutLocationError()
        {
            PutCommand = Constant.NoCraneCommand;
            ClearCraneFault();
        }

        protected bool LocationFullError => CraneCommand == LocationFullErrorResponse;

        protected bool PalletUnloadedFromCrane => !PalletID.ValidPalletID() && !PalletOnCrane;

        protected bool PutCompleted => CraneCommand == Constant.NoCraneCommand
            && PalletUnloadedFromCrane;

        protected virtual void DoPutCompleted()
        {
            switch (CurrentCraneFunction)
            {
                case CraneFunction.Store:
                case CraneFunction.Audit:
                    DataLayer.CompleteStoragePutByLocation(PutCommand);
                    DataLayer.FlagAsDuplicate(CurrentPallet.PalletID);
                    break;
                case CraneFunction.LoadPick:
                    if (!DataLayer.TrySetPicked(
                        CurrentPallet.PalletID,
                        out string fault))
                    {
                        XSystemEvent.Publish(
                            CraneNumber.ToText(),
                            XSystemEventLevel.Error,
                            fault);
                        TelemetrySetCraneFaulted(fault);
                        return;
                    }
                    break;
                case CraneFunction.PurgePick:
                    DataLayer.SetPitPallet(
                        _LevelFromOutboundLocation(PutCommand),
                        CurrentPallet,
                        PitCode.Purge);
                    break;
                case CraneFunction.Stack1Pick:
                case CraneFunction.Stack2Pick:
                    DataLayer.SetPitPallet(
                        Levels.Upper,
                        CurrentPallet,
                        PitCode.Stack);
                    break;
                case CraneFunction.None:
                default:
                    TelemetrySetCraneFaulted($"Received Put Completed for Current Crane Operation '{CurrentCraneFunction.ToText()}'");
                    break;
            }
        }

        private Levels _LevelFromOutboundLocation(int outboundLocation)
        {
            switch (outboundLocation)
            {
                case Constant.Crane1LowerOutboundLocation:
                case Constant.Crane2LowerOutboundLocation:
                case Constant.Crane3LowerOutboundLocation:
                case Constant.Crane4LowerOutboundLocation:
                    return Levels.Lower;
                case Constant.Crane1UpperOutboundLocation:
                case Constant.Crane2UpperOutboundLocation:
                case Constant.Crane3UpperOutboundLocation:
                case Constant.Crane4UpperOutboundLocation:
                    return Levels.Upper;
            }
            return Levels.None;
        }

        #endregion

        //==================================================================================

        private void _CraneMode_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int mode))
            {
                if ((CraneMode)mode == CraneMode)
                {
                    return;
                }
                CraneMode previousCraneMode = CraneMode;
                CraneMode = (CraneMode)mode;
                _systemSettings.SetCraneMode(CraneNumber, CraneMode);

                PublishFromCraneTelemetry("CraneMode", $"{previousCraneMode.ToText()}=>{CraneMode.ToText()}");

                string currentStateName = CurrentState.Name;
                if (previousCraneMode == CraneMode.Manual
                    && currentStateName == AwaitingCraneAutoState)
                {
                    RunCurrentStateHandler();
                }
                else if (previousCraneMode == CraneMode.Auto
                    && ManualMode)
                {
                    TelemetrySetAwaitingCraneAutoState();
                }
                else if (previousCraneMode == CraneMode.SemiAuto
                    && ManualMode)
                {
                    TelemetrySetAwaitingCraneAutoState();
                }
            }
        }

        private void _CraneCommand_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int craneCommand))
            {
                if (CraneCommand != craneCommand)
                {
                    PublishFromCraneTelemetry("CraneCommand", craneCommand);
                }
                CraneCommand = craneCommand;
                string currentStateName = CurrentState.Name;
                if (CraneCommand == CraneFaultResponse)
                {
                    ClearCraneFault();
                    TelemetrySetCraneFaulted($"Received Crane Fault Response ({CraneFaultResponse}) from Crane");
                }
                else if (CraneCommand <= Constant.NoCraneCommand // No command OR LocationFull (-2) OR LocationEmpty (-3) OR InvalidLocation (-4)
                    && (currentStateName == AwaitingGetCompletedState
                        || currentStateName == AwaitingPutCompletedState))
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _PalletID_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out string palletID))
            {
                if (PalletID != palletID.ToUpper())
                {
                    PublishFromCraneTelemetry("PalletID", palletID);
                }
                PalletID = palletID.ToUpper();
                string currentStateName = CurrentState.Name;
                if ((currentStateName == AwaitingGetCompletedState && PalletReadyOnCrane)
                    || (currentStateName == AwaitingPutCompletedState && PalletUnloadedFromCrane)
                    || (currentStateName == AwaitingPalletReadyOnStartupState && PalletReadyOnCrane)
                    || currentStateName == MonitoringSemiAutoState)
                {
                    RunCurrentStateHandler();
                }
                else if (currentStateName == AwaitingPalletReadyOnStartupState
                    && PalletUnloadedFromCrane)
                {
                    _startup = false;
                    TelemetrySetCurrentState(AwaitingGetTaskState);
                }
            }
        }

        private void _PalletOnCrane_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out bool palletOnCrane))
            {
                if (PalletOnCrane != palletOnCrane)
                {
                    PublishFromCraneTelemetry("PalletOnCrane", palletOnCrane.ToString());
                }
                PalletOnCrane = palletOnCrane;
                string currentStateName = CurrentState.Name;
                if ((currentStateName == AwaitingGetCompletedState && PalletReadyOnCrane)
                    || (currentStateName == AwaitingPutCompletedState && PalletUnloadedFromCrane)
                    || (currentStateName == AwaitingPalletReadyOnStartupState && PalletReadyOnCrane)
                    || currentStateName == MonitoringSemiAutoState)
                {
                    RunCurrentStateHandler();
                }
                else if (currentStateName == AwaitingPalletReadyOnStartupState
                    && PalletUnloadedFromCrane)
                {
                    _startup = false;
                    TelemetrySetCurrentState(AwaitingGetTaskState);
                }
            }
        }

        private void _LowerInboundPalletID_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out string inboundPalletID))
            {
                if (LowerInboundPalletID != inboundPalletID)
                {
                    PublishFromCraneTelemetry("LowerInboundPalletID", inboundPalletID);
                }
                LowerInboundPalletID = inboundPalletID;
                if (inboundPalletID != _lowerInboundEmptyPalletID)
                {
                    _lowerInboundEmptyPalletID = string.Empty;
                }
                if (CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _UpperInboundPalletID_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out string inboundPalletID))
            {
                if (UpperInboundPalletID != inboundPalletID)
                {
                    PublishFromCraneTelemetry("UpperInboundPalletID", inboundPalletID);
                }
                UpperInboundPalletID = inboundPalletID;
                if (inboundPalletID != _upperInboundEmptyPalletID)
                {
                    _upperInboundEmptyPalletID = string.Empty;
                }
                if (CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _LowerOutboundClear_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out bool outboundClear))
            {
                if (LowerOutboundClear != outboundClear)
                {
                    PublishFromCraneTelemetry("LowerOutboundClear", outboundClear.ToString());
                }
                LowerOutboundClear = outboundClear;
                if (CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _UpperOutboundClear_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out bool outboundClear))
            {
                if (UpperOutboundClear != outboundClear)
                {
                    PublishFromCraneTelemetry("UpperOutboundClear", outboundClear.ToString());
                }
                UpperOutboundClear = outboundClear;
                if (CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _SemiAutoGetLocation_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int getLocation))
            {
                if (SemiAutoGetLocation != getLocation)
                {
                    PublishFromCraneTelemetry("SemiAutoGetLocation", getLocation);
                }
                SemiAutoGetLocation = getLocation;
                if (CurrentState.Name == MonitoringSemiAutoState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _SemiAutoPutLocation_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int putLocation))
            {
                if (SemiAutoPutLocation != putLocation)
                {
                    PublishFromCraneTelemetry("SemiAutoPutLocation", putLocation);
                }
                if (putLocation > Constant.NoSemiAutoLocation)
                {
                    SemiAutoPutLocation = putLocation;
                }
                if (CurrentState.Name == MonitoringSemiAutoState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _Stack1PickRequest_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int request))
            {
                Stack1Request = request != 0;
                if (Stack1Request
                    && CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _Stack2PickRequest_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int request))
            {
                Stack2Request = request != 0;
                if (Stack2Request
                    && CurrentState.Name == AwaitingGetTaskState)
                {
                    RunCurrentStateHandler();
                }
            }
        }

        private void _PickedStack1Count_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int count))
            {
                PickedStack1Count = count;
            }
        }

        private void _PickedStack2Count_TagValueChanged(object sender, XTagDataEventArgs e)
        {
            if (e.TagData.TryGetTagValue(out int count))
            {
                PickedStack2Count = count;
            }
        }

        //==================================================================================

        private void _SystemSettings_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            TelemetryEnabled = _systemSettings.CanGenerateCraneTelemetry(CraneNumber);

            string currentStateName = CurrentState.Name;
            if (currentStateName == AwaitingGetTaskState
                || currentStateName == AssigningPutTaskState)
            {
                RunCurrentStateHandler();
            }
        }

        private void _Storage_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            string currentStateName = CurrentState.Name;
            if (currentStateName == AwaitingGetTaskState
                || currentStateName == AssigningPutTaskState)
            {
                RunCurrentStateHandler();
            }
        }

        private void _LowerPit_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            if (CurrentState.Name == AwaitingGetTaskState)
            {
                RunCurrentStateHandler();
            }
        }

        private void _UpperPit_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            if (CurrentState.Name == AwaitingGetTaskState)
            {
                RunCurrentStateHandler();
            }
        }

//         private void _Broadcast_DataItemChanged(object sender, XDataItemChangedEventArgs e)
//         {
//             if (CurrentState.Name == AwaitingGetTaskState)
//             {
//                 RunCurrentStateHandler();
//             }
//         }

        private void _SlugA_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            if (CurrentState.Name == AwaitingGetTaskState)
            {
                RunCurrentStateHandler();
            }
        }

        private void _SlugB_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            if (CurrentState.Name == AwaitingGetTaskState)
            {
                RunCurrentStateHandler();
            }
        }

        protected override void DoDispose()
        {
            if (_storage != null)
            {
                _storage.DataItemChanged -= _Storage_DataItemChanged;
            }
            if (_lowerPit != null)
            {
                _lowerPit.DataItemChanged -= _LowerPit_DataItemChanged;
            }
            if (_upperPit != null)
            {
                _upperPit.DataItemChanged -= _UpperPit_DataItemChanged;
            }
            if (_systemSettings != null)
            {
                _systemSettings.DataItemChanged -= _SystemSettings_DataItemChanged;
            }
//             if (_broadcast != null)
//             {
//                 _broadcast.DataItemChanged -= _Broadcast_DataItemChanged;
//             }
            if (_slugA != null)
            {
                _slugA.DataItemChanged -= _SlugA_DataItemChanged;
            }
            if (_slugB != null)
            {
                _slugB.DataItemChanged -= _SlugB_DataItemChanged;
            }

            DataLayer.Dispose();
            DataLayer = null;

            base.DoDispose();
        }

    }
}
