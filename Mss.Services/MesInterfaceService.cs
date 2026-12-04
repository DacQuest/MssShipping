using DacQuest.DFX.Core;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.Messaging;
using DacQuest.DFX.Core.Services;
using DacQuest.DFX.Core.Strings;
using DacQuest.DFX.Core.SystemEvents;
using Mss.Collections;
using Mss.Common;
using Mss.Data;
using Mss.Data.Pocos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mss.Services
{
    public class MesInterfaceService : XService
    {

        private const int _commandFetchBroadcast = FirstCustomCommand + 1;
        private const int _commandFetchHoldCodes = FirstCustomCommand + 2;
        private const int _commandProcessPalletStatusChanges = FirstCustomCommand + 3;
        private const int _commandUpdateBroadcastCoverage = FirstCustomCommand + 4;

        private MesInterfaceServiceParameterSetWrapper _parameters;

        private Storage _storage;
        private AssignmentPit _assignmentPit;
        private LowerPit _lowerPit;
        private UpperPit _upperPit;
        private SystemSettings _systemSettings;
        private Broadcast _broadcast;
        private HoldCodes _holdCodes;
        private LowerRecircBuffer _lowerRecircBuffer;
        private UpperRecircBuffer _upperRecircBuffer;
        private SlugA _slugA;
        private SlugB _slugB;

        protected DataLayer DataLayer
        {
            get; private set;
        }

        private long _broadcastTimerID = 0;
        private long _holdCodesTimerID = 0;
        private long _statusChangeTimerID = 0;
        private long _broadcastCoverageTimerID = 0;

        protected override bool OnStart()
        {

            DataLayer = DataLayer.Create(
                out _storage,
                out _assignmentPit,
                out _lowerPit,
                out _upperPit,
                out _systemSettings,
                out _broadcast,
                out _holdCodes,
                out _lowerRecircBuffer,
                out _upperRecircBuffer,
                out _slugA,
                out _slugB);

            // There is no need to call SetServiceStatus() when overriding
            RegisterCustomCommand(_commandFetchBroadcast, "Fetch Broadcast Now");
            RegisterCustomCommand(_commandFetchHoldCodes, "Fetch Hold Codes Now");
            RegisterCustomCommand(_commandProcessPalletStatusChanges, "Process Status Changes Now");
            RegisterCustomCommand(_commandUpdateBroadcastCoverage, "Update Broadcast Coverage Now");

            if (_parameters.FetchBroadcastOnStartUp)
            {
                _FetchBroadcast();
            }
            if (_parameters.FetchHoldCodesOnStartUp)
            {
                _FetchHoldCodes();
            }
            if (_parameters.ProcessPalletStatusChangesOnStartUp)
            {
                _ProcessPalletStatusChanges();
            }
            if (_parameters.UpdateBroadcastCoverageOnStartUp)
            {
                _UpdateBroadcastCoverage();
            }

            _StartAllPolling();

            return true;
        }

        protected override int OnStop()
        {
            // There is no need to call SetServiceStatus() when overriding
            _StopAllPolling();
            return ExitCode;
        }

        protected override bool ProcessParameters(XConfigurationParameterSet parameters)
        {
            _parameters = (MesInterfaceServiceParameterSetWrapper)parameters;
            return true;
        }

        private void _StartAllPolling()
        {
            _StartBroadcastPollingTimer();
            _StartHoldCodesPollingTimer();
            _StartStatusChangePollingTimer();
            _StartBroadcastCoverageTimer();
        }

        private void _StopAllPolling()
        {
            _StopBroadcastPollingTimer();
            _StopHoldCodesPollingTimer();
            _StopStatusChangePollingTimer();
            _StopBroadcastCoverageTimer();
        }

        protected override void OnCustomCommand(int customCommand)
        {
            // Remember to call SetServiceStatus() as necessary when overriding
            switch (customCommand)
            {
                case _commandFetchBroadcast:
                    _StopBroadcastPollingTimer();
                    _FetchBroadcast();
                    _StartBroadcastPollingTimer();
                    break;
                case _commandFetchHoldCodes:
                    _StopHoldCodesPollingTimer();
                    _FetchHoldCodes();
                    _StartHoldCodesPollingTimer();
                    break;
                case _commandProcessPalletStatusChanges:
                    _StopStatusChangePollingTimer();
                    _ProcessPalletStatusChanges();
                    _StartStatusChangePollingTimer();
                    break;
                case _commandUpdateBroadcastCoverage:
                    _StopBroadcastCoverageTimer();
                    _UpdateBroadcastCoverage();
                    _StartBroadcastCoverageTimer();
                    break;
            }
        }

        private void _StartBroadcastPollingTimer()
        {
            _StopBroadcastPollingTimer();
            if (_parameters.BroadcastPollingPeriodSeconds > 0)
            {
                _broadcastTimerID = StartTimer(_BroadcastPollingTimer_Expired, _parameters.BroadcastPollingPeriodSeconds * 1000, null);
            }
        }

        private void _StopBroadcastPollingTimer()
        {
            if (_broadcastTimerID > 0)
            {
                StopTimer(_broadcastTimerID);
                _broadcastTimerID = 0;
            }
        }

        private void _BroadcastPollingTimer_Expired(XTimerEventArgs e)
        {
            _broadcastTimerID = 0;
            _FetchBroadcast();
            _StartBroadcastPollingTimer();
        }

        private void _FetchBroadcast()
        {
            try
            {
                int maxBroadcastNumbersToFetch = Constant.LoadSize;

                // GetItem() locks SystemSettings
                SystemSettingsItem systemSettingsItem = _systemSettings.GetItem();

                if (!MesInterface.TryFetchBroadcast(
                    maxBroadcastNumbersToFetch,
                    systemSettingsItem.LastCsnReleased,
                    systemSettingsItem.LargestRotationReceived,
                    out List<BroadcastItem> broadcastItems,
                    out List<BroadcastQueue> rejectedQueueItems,
                    out List<KeyValuePair<BroadcastQueue, List<string>>> receivedQueueItems))
                {
                    // Nothing was marked processed, so the rows are fetched again next poll.
                    XSystemEvent.Publish(
                        $"{ConfigurationItem.Name}.{nameof(_FetchBroadcast)}",
                        XSystemEventLevel.Error,
                        "Failed to fetch Broadcast from MES");
                    return;
                }
                HashSet<string> storedCsns = DataLayer.ReceiveBroadcast(broadcastItems);
                // Only now mark the queue rows processed: if anything above failed, they
                // are fetched again on the next poll instead of being lost. Mark only the
                // rows rejected for good and the rows whose broadcasts were all stored; the
                // rest (Broadcast collection full) are fetched again on a later poll
                // (LapShipping audit S12).
                List<BroadcastQueue> queueItemsToMark = rejectedQueueItems
                    .Concat(Broadcast.SelectFullyStored(receivedQueueItems, storedCsns))
                    .ToList();
                if (!MesInterface.TryMarkBroadcastQueueProcessed(queueItemsToMark))
                {
                    XSystemEvent.Publish(
                        $"{ConfigurationItem.Name}.{nameof(_FetchBroadcast)}",
                        XSystemEventLevel.Warning,
                        $"{queueItemsToMark.Count} MES broadcast queue row(s) could not be marked processed. They will be fetched again; unreleased CSNs are overwritten with the same data.");
                }
            }
            catch (Exception x)
            {
                x.PublishSystemEvent(nameof(_FetchBroadcast));
            }
        }

        private void _StartHoldCodesPollingTimer()
        {
            _StopHoldCodesPollingTimer();
            if (_parameters.HoldCodesPollingPeriodSeconds > 0)
            {
                _holdCodesTimerID = StartTimer(
                    _HoldCodesPollingTimer_Expired,
                    _parameters.HoldCodesPollingPeriodSeconds * 1000, null);
            }
        }

        private void _StopHoldCodesPollingTimer()
        {
            if (_holdCodesTimerID > 0)
            {
                StopTimer(_holdCodesTimerID);
                _holdCodesTimerID = 0;
            }
        }

        private void _HoldCodesPollingTimer_Expired(XTimerEventArgs e)
        {
            _holdCodesTimerID = 0;
            _FetchHoldCodes();
            _StartHoldCodesPollingTimer();
        }

        private void _FetchHoldCodes()
        {
            try
            {
                if (!MesInterface.TryFetchHoldCodes(out List<HoldCodeItem> holdCodes))
                {
                    XSystemEvent.Publish(
                        $"{ConfigurationItem.Name}.{nameof(_FetchHoldCodes)}",
                        XSystemEventLevel.Warning,
                        "Failed to fetch Hold Codes from MES");
                }
                DataLayer.ReceiveHoldCodes(holdCodes);
            }
            catch (Exception x)
            {
                x.PublishSystemEvent($"{ConfigurationItem.Name}.{nameof(_FetchHoldCodes)}");
            }
        }

        private void _StartStatusChangePollingTimer()
        {
            _StopStatusChangePollingTimer();
            if (_parameters.StatusChangePollingPeriodSeconds > 0)
            {
                _statusChangeTimerID = StartTimer(
                    _StatusChangePollingTimer_Expired,
                    _parameters.StatusChangePollingPeriodSeconds * 1000, null);
            }
        }

        private void _StopStatusChangePollingTimer()
        {
            if (_statusChangeTimerID > 0)
            {
                StopTimer(_statusChangeTimerID);
                _statusChangeTimerID = 0;
            }
        }

        private void _StatusChangePollingTimer_Expired(XTimerEventArgs e)
        {
            _statusChangeTimerID = 0;
            _ProcessPalletStatusChanges();
            _StartStatusChangePollingTimer();
        }

        // Requests applied to storage/PIT whose Processed/Error write-back to MES hasn't succeeded
        // yet, by QueueID. They are retried on each poll and never applied again
        // (ported from LapShipping audit S10).
        private readonly Dictionary<int, StatusChangeQueue> _unconfirmedRequests =
            new Dictionary<int, StatusChangeQueue>();

        private void _ProcessPalletStatusChanges()
        {
            // Unguarded, one throw here halted the whole service: broadcast, hold-code and
            // status-change polling all stopped (audit S1, missed in the first port).
            string context = $"{ConfigurationItem.Name}.{nameof(_ProcessPalletStatusChanges)}";
            _ = Utils.TryRun(
                context,
                () =>
                {
                    if (!MesInterface.TryFetchPendingStatusChangeRequests(
                        out IEnumerable<StatusChangeQueue> pendingRequests))
                    {
                        // The fetch failed (already logged). Keep the unconfirmed requests:
                        // treating this as "nothing pending" would forget them, and they would
                        // be applied again when MES returns them, still unprocessed.
                        return;
                    }

                    // Anything MES no longer lists as pending was handled some other way; forget it.
                    HashSet<int> pendingIDs = new HashSet<int>(pendingRequests.Select(r => r.QueueID));
                    foreach (int queueID in _unconfirmedRequests.Keys.Where(id => !pendingIDs.Contains(id)).ToList())
                    {
                        _unconfirmedRequests.Remove(queueID);
                    }

                    // Apply only requests not applied before.
                    List<StatusChangeQueue> fresh = pendingRequests
                        .Where(r => !_unconfirmedRequests.ContainsKey(r.QueueID))
                        .ToList();
                    if (fresh.Count > 0)
                    {
                        DataLayer.ProcessStatusChangeRequests(fresh);   // sets Processed / Error / ProcessedOn
                        foreach (StatusChangeQueue request in fresh)
                        {
                            _unconfirmedRequests[request.QueueID] = request;
                        }
                    }

                    if (_unconfirmedRequests.Count == 0)
                    {
                        return;
                    }
                    if (MesInterface.UpdateProcessedStatusChangeRequests(_unconfirmedRequests.Values.ToList()))
                    {
                        _unconfirmedRequests.Clear();
                    }
                    else
                    {
                        XSystemEvent.Publish(
                            context,
                            XSystemEventLevel.Warning,
                            $"{_unconfirmedRequests.Count} processed status change request(s) could not be written back to MES. Will retry on the next poll without re-applying them.");
                    }
                });
        }

        private void _StartBroadcastCoverageTimer()
        {
            _StopBroadcastCoverageTimer();
            if (_parameters.BroadcastCoverageTimerPeriodSeconds > 0)
            {
                _broadcastCoverageTimerID = StartTimer(
                    _BroadcastCoverageTimer_Expired,
                    _parameters.BroadcastCoverageTimerPeriodSeconds * 1000, null);
            }
        }

        private void _StopBroadcastCoverageTimer()
        {
            if (_broadcastCoverageTimerID > 0)
            {
                StopTimer(_broadcastCoverageTimerID);
                _broadcastCoverageTimerID = 0;
            }
        }

        private void _BroadcastCoverageTimer_Expired(XTimerEventArgs e)
        {
            _broadcastCoverageTimerID = 0;
            _UpdateBroadcastCoverage();
            _StartBroadcastCoverageTimer();
        }

        private void _UpdateBroadcastCoverage()
        {
            _ = Utils.TryRun(
                $"{ConfigurationItem.Name}.{nameof(_UpdateBroadcastCoverage)}",
                () => DataLayer.WriteBroadcastCoverage());
        }


//         private void _FetchSkus()
//         {
//             if (!MesQuery.FetchSkus(out List<SkuItem> skus))
//             {
//                 XSystemEvent.Publish(
//                     $"{ConfigurationItem.Name}._FetchSkus()",
//                     XSystemEventLevel.Warning,
//                     "Failed to fetch SKUs from MES");
//                 return;
//             }
// 
//             bool oldInhibitSetting = false;
//             _skus.Lock();
//             try
//             {
//                 oldInhibitSetting = _skus.InhibitChangeNotifications;
//                 _skus.InhibitChangeNotifications = true;
//                 _skus.RemoveAll();
//                 for (int index = 0;index < skus.Count;index++)
//                 {
//                     SkuItem sku = skus[index];
//                     _skus[sku.Sku] = sku;
//                 }
//             }
//             finally
//             {
//                 _skus.InhibitChangeNotifications = oldInhibitSetting;
//                 _skus.Touch();
//                 _skus.Unlock();
//             }
//         }

//         private void _FetchBroadcast()
//         {
//             bool oldFrontInhibitSetting = false;
//             bool oldRearInhibitSetting = false;
//             try
//             {
//                 _frontBroadcast.Lock();
//                 _rearBroadcast.Lock();
//                 _systemSettings.Lock();
//                 oldFrontInhibitSetting = _frontBroadcast.InhibitChangeNotifications;
//                 oldRearInhibitSetting = _rearBroadcast.InhibitChangeNotifications;
//                 _frontBroadcast.InhibitChangeNotifications = true;
//                 _rearBroadcast.InhibitChangeNotifications = true;
//                 _frontBroadcast.PurgeOldBroadcast();
//                 _rearBroadcast.PurgeOldBroadcast();
// 
//                 int largestBroadcastReceived = _systemSettings.LargestBroadcastNumberReceived;
//                 if (!MesQuery.FetchBroadcast(
//                     _frontBroadcast.AvailableCapacity,
//                     _systemSettings.LastRearBroadcastNumberReleased,
//                     ref largestBroadcastReceived,
//                     out List<BroadcastItem> broadcastItems))
//                 {
//                     return;
//                 }
//                 if (broadcastItems.Count() == 0)
//                 {
//                     return;
//                 }
//                 foreach (BroadcastItem broadcastItem in broadcastItems)
//                 {
//                     if (broadcastItem.VehicleRow == VehicleRow.Row1)
//                     {
//                         _frontBroadcast.Update(broadcastItem.Csn, broadcastItem);
//                     }
//                     else
//                     {
//                         _rearBroadcast.Update(broadcastItem.Csn, broadcastItem);
//                     }
//                 }
//                 _systemSettings.LargestBroadcastNumberReceived = largestBroadcastReceived;
//             }
//             finally
//             {
//                 _rearBroadcast.InhibitChangeNotifications = oldRearInhibitSetting;
//                 _frontBroadcast.InhibitChangeNotifications = oldFrontInhibitSetting;
//                 _rearBroadcast.Touch();
//                 _frontBroadcast.Touch();
//                 _systemSettings.Unlock();
//                 _rearBroadcast.Unlock();
//                 _frontBroadcast.Unlock();
//             }
//         }

        protected override void DoDispose()
        {
            if (DataLayer != null)
            {
                DataLayer.Dispose();
                DataLayer = null;
            }

            base.DoDispose();
        }
    }
}
