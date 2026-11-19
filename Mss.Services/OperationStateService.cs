using System;
using System.Collections.Generic;
using DacQuest.DFX.Core;
using DacQuest.DFX.Core.Messaging;
using DacQuest.DFX.Core.Services;
using DacQuest.DFX.Core.SystemEvents;
using DacQuest.DFX.Operations;
using Mss.Data;
using Mss.Data.Pocos;

namespace Mss.Services
{
    // Captures the XOperationStateMessageData published by the XOperationService(s)
    // and writes the operation state (the same information shown by the
    // XOperationView) to the OperationState table in the Archive database.
    public class OperationStateService : XService
    {
        private HashSet<string> _existingOperationNames
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        protected override bool OnStart()
        {
            // There is no need to call SetServiceStatus() when overriding
            if (!base.OnStart())
            {
                return false;
            }

            if (!OperationStateArchive.TryFetchOperationNames(out HashSet<string> operationNames))
            {
                XSystemEvent.Publish(
                    $"{ConfigurationItem.Name}.{nameof(OnStart)}",
                    XSystemEventLevel.Error,
                    "Failed to read existing records from the OperationState table.");
                return false;
            }
            _existingOperationNames = operationNames;

            SetExtendedServiceStatus($"Existing operation records: {_existingOperationNames.Count}");

            return true;
        }

        protected override int OnStop()
        {
            // There is no need to call SetServiceStatus() when overriding
            _existingOperationNames.Clear();
            return base.OnStop();
        }

        protected override void AutoSubscribe()
        {
            string topic = String.Format(
                "{0}/*",
                XOperationStateMessageData.OperationStateMessageTopic);
            Subscribe(topic, _OperationState_OnMessage, XMessageScopes.All);

            // base class MUST be called if this override is used
            base.AutoSubscribe();

            // AutoSubscribe() runs after OnStart(), so the subscription is
            // active before the current state of every operation is requested
            _RequestOperationStates();
        }

        private void _RequestOperationStates()
        {
            XMessaging.Publish(
                XOperationStateMessageData.OperationStateRequestMessageTopic,
                null,
                XMessageScopes.All,
                null);
        }

        private void _OperationState_OnMessage(object sender, XMessageEventArgs e)
        {
            if (!(e.MessageData is XOperationStateMessageData message)
                || String.IsNullOrEmpty(message.OperationName))
            {
                return;
            }

            OperationState operationState = new OperationState
            {
                OperationName = message.OperationName,
                FriendlyName = message.FriendlyName ?? String.Empty,
                Status = message.StatusText ?? String.Empty,
                State = message.State ?? String.Empty,
                ExtendedState = message.ExtendedState ?? String.Empty,
                Details = message.DetailsAsString ?? String.Empty,
                UpdatedOn = DateTime.Now
            };

            if (_existingOperationNames.Contains(operationState.OperationName))
            {
                _UpdateOperationStateRecord(operationState);
            }
            else
            {
                _CreateOperationStateRecord(operationState);
            }
        }

        private void _CreateOperationStateRecord(OperationState operationState)
        {
            if (!OperationStateArchive.TryInsertOperationState(operationState))
            {
                XSystemEvent.Publish(
                    $"{ConfigurationItem.Name}.{nameof(_CreateOperationStateRecord)}",
                    XSystemEventLevel.Error,
                    $"Failed to create the OperationState record for '{operationState.OperationName}'.");
                return;
            }
            // Added only after the record exists, so a failed insert is retried
            // on the next message for this operation
            _existingOperationNames.Add(operationState.OperationName);
        }

        private void _UpdateOperationStateRecord(OperationState operationState)
        {
            if (OperationStateArchive.TryUpdateOperationState(operationState))
            {
                return;
            }
            // The update failed or matched no record (e.g., the record was deleted
            // while the service was running), so create the record again
            _existingOperationNames.Remove(operationState.OperationName);
            _CreateOperationStateRecord(operationState);
        }

    }
}
