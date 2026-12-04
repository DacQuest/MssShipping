using DacQuest.DFX.Core;
using DacQuest.DFX.Core.DataItems;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.Strings;
using DacQuest.DFX.Core.SystemEvents;
using Mss.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Mss.Collections
{
    public class Broadcast : XSharedDictionary<string, BroadcastItem>
    {
        private bool _gapErrorReported;

        protected override void RegisterCustomQueries()
        {
            RegisterCustomQuery(Constant.CurrentBroadcastQuery, _CurrentBroadcastQuery);
        }

        private bool _CurrentBroadcastQuery(ref List<XDataItem> list)
        {
            if (!Open(
                Constant.SystemSettingsName,
                out SystemSettings systemSettings))
            {
                XSystemEvent.Publish(
                    nameof (_CurrentBroadcastQuery),
                    XSystemEventLevel.Error,
                    $"Failed to open the {Constant.SystemSettingsName} collection");
                return false;
            }

            _ = systemSettings.Lock();
            string lastCsnReleased;
            int largestRotationReceived;
            try
            {
                lastCsnReleased = systemSettings.LastCsnReleased;
                largestRotationReceived = systemSettings.LargestRotationReceived;
            }
            finally
            {
                systemSettings.Unlock();
                systemSettings.Close();
            }

//             list = null;
//             _ = Lock();
//             try
//             {
//                 list = GetCurrentBroadcastItems(
//                     lastCsnReleased,
//                     largestRotationReceived).ToList<XDataItem>();
//             }
//             finally
//             {
//                 Unlock();
//             }
            list =  GetCurrentBroadcastItems(
                lastCsnReleased,
                largestRotationReceived).ToList<XDataItem>();
            return true;
        }

        public List<BroadcastItem> GetCurrentBroadcastItems(
            string lastCsnReleased,
            int largestRotationReceived)
        {
            bool touch = false;
            _ = Lock();
            try
            {
                touch = _InsertMissingBroadcasts(
                    lastCsnReleased,
                    largestRotationReceived);
                return _GetCurrentBroadcastItems(
                    lastCsnReleased,
                    largestRotationReceived);
            }
            finally
            {
                Unlock();
                if (touch)
                {
                    // Placeholders are written without per-item change notifications;
                    // one Touch refreshes every proxy instead
                    Touch();
                }
            }
        }

        /// <summary>
        /// Replaces every rotation after lastCsnReleased, up to largestRotationReceived, that has
        /// no valid broadcast records with a placeholder. Must be called from within a Lock().
        /// Returns true when the collection changed.
        /// </summary>
        private bool _InsertMissingBroadcasts(
            string lastCsnReleased,
            int largestRotationReceived)
        {
            if (!_IsGapFillable(lastCsnReleased, largestRotationReceived, ItemCount))
            {
                // Called often; report once until the gap can be filled again
                if (!_gapErrorReported)
                {
                    _gapErrorReported = true;
                    XSystemEvent.Publish(
                        nameof(GetCurrentBroadcastItems),
                        XSystemEventLevel.Error,
                        $"Last CSN Released {lastCsnReleased} is more than {ItemCount} rotations behind Largest Rotation Received {largestRotationReceived}. "
                        + "Missing broadcasts are not added until this is corrected.");
                }
                return false;
            }
            _gapErrorReported = false;

            List<BroadcastItem> currentItems = _GetCurrentBroadcastItems(
                lastCsnReleased,
                largestRotationReceived);
            List<int> rotations = _FindRotationsNeedingPlaceholder(
                currentItems,
                lastCsnReleased,
                largestRotationReceived);
            if (rotations.Count == 0)
            {
                return false;
            }

            bool changed = false;
            int placeholderCount = 0;
            foreach (int rotation in rotations)
            {
                List<BroadcastItem> rotationItems = currentItems
                    .Where(b => b.Sequence == rotation)
                    .OrderBy(b => b.Csn)
                    .ToList();
                foreach (BroadcastItem rotationItem in rotationItems)
                {
                    _ = Remove(rotationItem.Csn, true);
                    changed = true;
                }

                BroadcastItem placeholder = _CreatePlaceholderBroadcastItem(rotation);
                if (!Update(placeholder.Csn, placeholder, true))
                {
                    // The collection is full (Update has published why); the rest would fail too
                    XSystemEvent.Publish(
                        nameof(GetCurrentBroadcastItems),
                        XSystemEventLevel.Error,
                        $"Failed to add a {placeholder.Status} placeholder for rotation {rotation}; "
                        + $"{rotations.Count - placeholderCount} rotations were not repaired.");
                    break;
                }
                changed = true;
                placeholderCount++;

                if (rotationItems.Count > 0)
                {
                    // Received records are being thrown away; report each rotation
                    XSystemEvent.Publish(
                        nameof(GetCurrentBroadcastItems),
                        XSystemEventLevel.Warning,
                        $"Replaced incomplete rotation {rotation} ({string.Join(", ", rotationItems.Select(b => $"{b.Csn} {b.Status}"))}) "
                        + $"with a {placeholder.Status} placeholder.");
                }
            }
            if (placeholderCount > 0)
            {
                XSystemEvent.Publish(
                    nameof(GetCurrentBroadcastItems),
                    XSystemEventLevel.Warning,
                    $"Added {placeholderCount} placeholder broadcasts (rotations {rotations[0]} to {rotations[placeholderCount - 1]}) during secondary check.");
            }
            return changed;
        }

        /// <summary>
        /// A gap larger than the collection's capacity can't be filled with placeholders;
        /// it means LastCsnReleased or LargestRotationReceived is wrong (edited, or from another day).
        /// </summary>
        private static bool _IsGapFillable(
            string lastCsnReleased,
            int largestRotationReceived,
            int capacity)
        {
            return largestRotationReceived - BroadcastItem.SequenceFromCsn(lastCsnReleased) <= capacity;
        }

        /// <summary>
        /// Returns, in order, every rotation after lastCsnReleased, up to largestRotationReceived,
        /// whose records in currentItems aren't valid (see _AreValidRotationItems), plus the
        /// last released rotation when only its Row 2 (B) was released and its Row 1 (F) is missing.
        /// </summary>
        private static List<int> _FindRotationsNeedingPlaceholder(
            List<BroadcastItem> currentItems,
            string lastCsnReleased,
            int largestRotationReceived)
        {
            List<int> rotations = new List<int>();
            if (currentItems.Count == 0)
            {
                return rotations;
            }

            int lastRotationReleased = BroadcastItem.SequenceFromCsn(lastCsnReleased);
            if (lastCsnReleased.Right(1) == Constant.VehicleRow2CsnSuffix)
            {
                string matchingRow1Csn = BroadcastItem.MakeCsn(lastRotationReleased, Constant.VehicleRow1CsnSuffix);
                if (!currentItems.Any(b => b.Csn == matchingRow1Csn))
                {
                    rotations.Add(lastRotationReleased);
                }
            }

            ILookup<int, BroadcastItem> itemsByRotation = currentItems.ToLookup(b => b.Sequence);
            for (int rotation = lastRotationReleased + 1; rotation <= largestRotationReceived; rotation++)
            {
                List<BroadcastItem> rotationItems = itemsByRotation[rotation]
                    .OrderBy(b => b.Csn)
                    .ToList();
                if (!_AreValidRotationItems(rotation, rotationItems))
                {
                    rotations.Add(rotation);
                }
            }
            return rotations;
        }

        /// <summary>
        /// True when a rotation's items are a complete broadcast or a correct placeholder:
        /// Row 2 (B) and Row 1 (F) for a two-row vehicle, Row 1 alone for a one-row vehicle,
        /// or a single Row 1 Skip or Missing placeholder.
        /// </summary>
        private static bool _AreValidRotationItems(int rotation, List<BroadcastItem> items)
        {
            switch (items.Count)
            {
                case 1:
                    return items[0].IsFrontBroadcast
                        && (items[0].VehicleRowCount == 1
                            || _IsValidPlaceholder(rotation, items[0]));
                case 2:
                    return items[0].IsBackBroadcast
                        && items[1].IsFrontBroadcast;
                default:
                    return false;   // none, or too many
            }
        }

        /// <summary>
        /// A placeholder has no vehicle rows and is Skip or Missing. An auto-skip rotation
        /// (x0000, or above MaxRotation) must be Skip; Ford never sends it.
        /// </summary>
        private static bool _IsValidPlaceholder(int rotation, BroadcastItem item)
        {
            return item.VehicleRowCount == 0
                && (item.Status == BroadcastStatus.Skip
                    || (item.Status == BroadcastStatus.Missing
                        && !BroadcastItem.AutoSkipFromRotation(rotation)));
        }

        /// <summary>
        /// A Skip placeholder for an auto-skip rotation, otherwise a Missing placeholder.
        /// </summary>
        private static BroadcastItem _CreatePlaceholderBroadcastItem(int rotation)
        {
            return BroadcastItem.AutoSkipFromRotation(rotation)
                ? BroadcastItem.CreateSkipBroadcastItem(rotation)
                : BroadcastItem.CreateMissingBroadcastItem(rotation);
        }

//         private void _HandleMissingMatchingRow1Csn(string csn, string matchingRow1Csn)
//         {
//             _ = Remove(csn);
// 
//             int rotation = BroadcastItem.RotationFromCsn(csn);
//             BroadcastItem missingBroadcastItem = BroadcastItem.CreateMissingBroadcastItem(rotation);
//             this[missingBroadcastItem.Csn] = missingBroadcastItem;
//         }

        private List<BroadcastItem> _GetCurrentBroadcastItems(
            string lastCsnReleased,
            int largestRotationReceived)
        {
            _ = Lock();
            try
            {
                IEnumerable<BroadcastItem> broadcastItems = Values
                    .Where(b =>
                    {
                        return b.Csn.IsGreaterThan(lastCsnReleased, true)
                            && b.Sequence <= largestRotationReceived;
                    })
                    .OrderBy(b => b.Csn);
                return broadcastItems.ToList();
            }
            finally
            {
                Unlock();
            }
        }

        public List<BroadcastItem> GetReleasableItems(
            string lastCsnReleased,
            int largestBroadcastReceived)
        {
            return _GetReleasableItems(
                lastCsnReleased,
                largestBroadcastReceived);
        }

        private List<BroadcastItem> _GetReleasableItems(
            string lastCsnReleased,
            int largestBroadcastReceived)
        {
            _ = Lock();
            try
            {
                List<BroadcastItem> currentItems = GetCurrentBroadcastItems(
                    lastCsnReleased,
                    largestBroadcastReceived);
                List<BroadcastItem> releasableItems = new List<BroadcastItem>();
                foreach (BroadcastItem item in currentItems)
                {
                    BroadcastStatus status = item.Status;
                    if (status == BroadcastStatus.OK)
                    {
                        releasableItems.Add(item);
                    }
                    else if (status != BroadcastStatus.Skip)
                    {
                        break;
                    }
                }
                return releasableItems;
            }
            finally
            {
                Unlock();
            }
        }

        public int ReleasableBroadcastItemCount(
            string lastCsnReleased,
            int largestBroadcastReceived)
        {
            return _GetReleasableItems(
                lastCsnReleased,
                largestBroadcastReceived).Count;
        }

        /// <summary>
        /// Stores the items in order with <paramref name="tryStore"/> and stops at the first
        /// one that isn't stored (the collection is full), so nothing after it is stored
        /// either. Returns the CSNs stored (LapShipping audit S12).
        /// </summary>
        public static List<string> StoreInOrder(
            IEnumerable<BroadcastItem> broadcastItems,
            Func<BroadcastItem, bool> tryStore)
        {
            List<string> storedCsns = new List<string>();
            foreach (BroadcastItem broadcastItem in broadcastItems)
            {
                if (!tryStore(broadcastItem))
                {
                    break;
                }
                storedCsns.Add(broadcastItem.Csn);
            }
            return storedCsns;
        }

        /// <summary>
        /// The Largest Rotation Received after the first <paramref name="storedCount"/> of
        /// <paramref name="broadcastItems"/> were stored: the larger of
        /// <paramref name="largestRotationReceived"/> and every stored rotation none of whose
        /// items in the batch was left unstored. A rotation with Row 1 stored and Row 2 not
        /// stays above it, because _InsertMissingBroadcasts would replace that incomplete
        /// rotation with a placeholder; it is completed when MES sends it again
        /// (LapShipping audit S12).
        /// </summary>
        public static int LargestStoredRotation(
            int largestRotationReceived,
            IList<BroadcastItem> broadcastItems,
            int storedCount)
        {
            HashSet<int> unstoredRotations = new HashSet<int>(
                broadcastItems
                    .Skip(storedCount)
                    .Select(b => b.Sequence));
            int largestRotation = largestRotationReceived;
            foreach (BroadcastItem broadcastItem in broadcastItems.Take(storedCount))
            {
                int rotation = broadcastItem.Sequence;
                if (rotation > largestRotation
                    && !unstoredRotations.Contains(rotation))
                {
                    largestRotation = rotation;
                }
            }
            return largestRotation;
        }

        /// <summary>
        /// The sources (MES queue rows) whose CSNs were all stored. A source with any CSN not
        /// stored is left out, so it is fetched again (LapShipping audit S12).
        /// </summary>
        public static List<T> SelectFullyStored<T>(
            IEnumerable<KeyValuePair<T, List<string>>> csnsBySource,
            ICollection<string> storedCsns)
        {
            return csnsBySource
                .Where(s => s.Value.All(storedCsns.Contains))
                .Select(s => s.Key)
                .ToList();
        }

        public void PurgeOldBroadcast(ref bool touch)
        {
            _ = Lock();
//             bool oldSetting = InhibitChangeNotifications;
//             InhibitChangeNotifications = true;
//             bool touch = false;
            try
            {
                int activeCount = this.Where(b => b.Value.Active).Count();
                if (activeCount >= (int)(ItemCount * 0.94F)) // allows for at least 108 records
                {
                    int countToPurge = activeCount - (int)(ItemCount * 0.8F);
                    IEnumerable<BroadcastItem> listToPurge = Values
                        .Where(b =>
                        {
                            return b.Status == BroadcastStatus.Shipped
                                || b.Status == BroadcastStatus.Skip;
                        })
                        .OrderBy(b => b.ReceivedOn)
                        .Take(countToPurge);
                    foreach (BroadcastItem broadcastItem in listToPurge)
                    {
                        _ = Remove(broadcastItem.Csn, true);
                        touch = true;
                    }
                }
            }
            catch (Exception x)
            {
                x.PublishSystemEvent(nameof (PurgeOldBroadcast));
            }
            finally
            {
//                 InhibitChangeNotifications = oldSetting;
//                 if (touch)
//                 {
//                     Touch();
//                 }
                Unlock();
            }
        }

    }
}
