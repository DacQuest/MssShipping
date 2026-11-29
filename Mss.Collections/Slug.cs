using DacQuest.DFX.Core;
using DacQuest.DFX.Core.DataItems;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.SystemEvents;
using Mss.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mss.Collections
{
    public abstract class Slug : XSharedArray<LoadItem>
    {
        public abstract SlugLetter SlugLetter { get; }

        public void SafeClear()
        {
            SafeClear(false);
        }

        public void SafeClear(bool inhibitChangeNotifications)
        {
            _ = Lock();
            try
            {
                Clear(inhibitChangeNotifications);
                for (int nodeIndex = 0; nodeIndex < CollectionConfiguration.ItemCount; nodeIndex++)
                {
                    LoadItem loadItem = this[nodeIndex];
                    if (loadItem.SlugLetter != SlugLetter)
                    {
                        loadItem.SlugLetter = SlugLetter;
                        _ = SetAt(loadItem.NodeIndex, loadItem, inhibitChangeNotifications);
                    }
                }
            }
            finally
            {
                Unlock();
            }
        }

        public void ApplyInitialPickableStatuses()
        {
            _ = Lock();
            try
            {
                foreach (int nodeIndex in Constant.FirstNodeIndexesOfLanes)
                {
                    var loadItem = this[nodeIndex];
                    if (loadItem.Status == LoadItemStatus.Pending)
                    {
                        loadItem.Status = LoadItemStatus.Pickable;
                        this[nodeIndex] = loadItem;
                    }
                }
            }
            finally
            {
                Unlock();
            }
        }

        public bool IsNextInLaneToSequence(int nodeIndex)
        {
            if (nodeIndex < 0
                || nodeIndex >= Constant.PreviousInLaneLoadIndex.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(nodeIndex),
                    nodeIndex,
                    $"{SlugLetter.SlugDisplayName()}: Node Index {nodeIndex} is outside the {Constant.PreviousInLaneLoadIndex.Length} lane positions "
                    + $"(slug ItemCount is {CollectionConfiguration.ItemCount}).");
            }

            _ = Lock();
            try
            {
                int previousIndex = Constant.PreviousInLaneLoadIndex[nodeIndex];
                return previousIndex == Constant.BeforeFirst
                    || this[previousIndex].Status == LoadItemStatus.Sequenced
                    || this[previousIndex].Status == LoadItemStatus.Done;
            }
            finally
            {
                Unlock();
            }
        }

        public bool TryFindByPalletID(
            string palletID,
            out LoadItem loadItem)
        {
            if (!palletID.ValidPalletID())
            {
                loadItem = null;
                return false;
            }

            _ = Lock();
            try
            {
                loadItem = this.FirstOrDefault(l => l.Pallet.PalletID == palletID);
                return loadItem != null;
            }
            finally
            {
                Unlock();
            }
        }

        public bool AllPickingOrGreater
        {
            get
            {
                _ = Lock();
                try
                {
                    return this.All(l =>
                    {
                        LoadItemStatus status = l.Status;
                        return status == LoadItemStatus.Invalid
                            || status >= LoadItemStatus.Picking;
                    });
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public int WorkToDoCount
        {
            get
            {
                _ = Lock();
                try
                {
                    return this.Count(l =>
                    {
                        LoadItemStatus status = l.Status;
                        return status != LoadItemStatus.Invalid
                            && status >= LoadItemStatus.Waiting
                            && status <= LoadItemStatus.Pickable;
                    });
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public void RollbackPick(string palletID)
        {
            _ = Lock();
            try
            {
                if (!palletID.ValidPalletID()
                    || !TryFindByPalletID(palletID, out LoadItem loadItem))
                {
                    return;
                }
                if (loadItem.Status <= LoadItemStatus.Presequenced)
                {
                    loadItem.Status = LoadItemStatus.Pickable;
                    loadItem.Pallet = new PalletItem();
                    loadItem.Crane = CraneNumber.None;
                    loadItem.PickedOn = Constant.BeginningOfTime;
                    this[loadItem.NodeIndex] = loadItem;
                }
            }
            finally
            {
                Unlock();
            }
        }

        public void SetNextInLanePickable(int currentLoadItemIndex)
        {
            int nextIndex = Constant.NextInLaneLoadIndex[currentLoadItemIndex];
            if (nextIndex != Constant.AfterLast)
            {
                _ = Lock();
                LoadItem nextLoadItem = this[nextIndex];
                if (nextLoadItem.Status == LoadItemStatus.Pending)
                {
                    nextLoadItem.Status = LoadItemStatus.Pickable;
                    this[nextLoadItem.NodeIndex] = nextLoadItem;
                }
                Unlock();
            }
        }

        public List<LoadItem> GetLoadInPickSearchOrder()
        {
            _ = Lock();
            try
            {
                List<LoadItem> loadItems = new List<LoadItem>();
                for (int index = 0; index < CollectionConfiguration.ItemCount; index++)
                {
                    loadItems.Add(this[Constant.PickSearchOrder[index]]);
                }
                return loadItems;
            }
            finally
            {
                Unlock();
            }
        }

        public bool Cleared
        {
            get
            {
                _ = Lock();
                try
                {
                    return this.All(l => l.IsInvalid);
                }
                finally
                {
                    Unlock();
                }
            }
        }

        /// <summary>
        /// True when an operator has closed the load and not reopened it.
        /// </summary>
        public bool Closed
        {
            get
            {
                _ = Lock();
                try
                {
                    return IsClosedLoad(this);
                }
                finally
                {
                    Unlock();
                }
            }
        }

        /// <summary>
        /// A load is closed when it isn't cleared and any position is Invalid. A cleared slug is
        /// all Invalid, the first release sets every position it doesn't fill to Waiting, and
        /// only Close sets positions back to Invalid (Reopen returns them to Waiting).
        /// </summary>
        public static bool IsClosedLoad(IEnumerable<LoadItem> loadItems)
        {
            List<LoadItem> items = loadItems.ToList();
            return items.Any(l => l.IsInvalid)
                && !items.All(l => l.IsInvalid);
        }

        public int FirstWaitingNodeIndex
        {
            get
            {
                _ = Lock();
                try
                {
                    return this
                        .First(l => l.Status == LoadItemStatus.Waiting)
                        .NodeIndex;
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public int WaitingCount
        {
            get
            {
                _ = Lock();
                try
                {
                    return this.Count(l => l.Status == LoadItemStatus.Waiting);
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public bool HasOpenLoad => WaitingCount > 0;

        public bool LoadDone
        {
            get
            {
                _ = Lock();
                try
                {
                    return LevelDone(Levels.Upper)
                        && LevelDone(Levels.Lower);
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public bool LevelDone(Levels level)
        {
            _ = Lock();
            try
            {
                return level != Levels.None
                    && this
                        .Where(l => level == l.SlugLevel)
                        .All(l => l.IsDoneOrInvalid)
                    && !this
                        .All(l => l.IsInvalid);
            }
            finally
            {
                Unlock();
            }
        }

        public void SetLoadable()
        {
            _ = Lock();
            try
            {
                if (LoadDone)
                {
                    foreach (LoadItem loadItem in this)
                    {
                        if (loadItem.Status == LoadItemStatus.Done)
                        {
                            loadItem.Status = LoadItemStatus.Loadable;
                            _ = SetAt(loadItem.NodeIndex, loadItem, true);
                        }
                    }
                    Touch();
                }
            }
            finally
            {
                Unlock();
            }
        }

        public bool LoadLoadable
        {
            get
            {
                _ = Lock();
                try
                {
                    return this.All(l => l.Status == LoadItemStatus.Loadable || l.IsInvalid)
                        && !this.All(l => l.IsInvalid);
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public string SmallestCsnOnDoneLoad
        {
            get
            {
                _ = Lock();
                try
                {
                    LoadItem smallest = this
                        .Where(l => l.Status == LoadItemStatus.Done)
                        .OrderBy(l => l.Broadcast.Csn)
                        .FirstOrDefault();
                    if (smallest != null)
                    {
                        return smallest.Broadcast.Csn;
                    }
                    return "Error!";
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public string LargestCsnOnDoneLoad
        {
            get
            {
                _ = Lock();
                try
                {
                    LoadItem largest = this
                        .Where(l => l.Status == LoadItemStatus.Done)
                        .OrderBy(l => l.Broadcast.Csn)
                        .LastOrDefault();
                    if (largest != null)
                    {
                        return largest.Broadcast.Csn;
                    }
                    return "Error!";
                }
                finally
                {
                    Unlock();
                }
            }
        }

        public int DonePalletCount
        {
            get
            {
                _ = Lock();
                try
                {
                   return this.Count(l => l.Status == LoadItemStatus.Done);
                }
                finally
                {
                    Unlock();
                }
            }
        }

//         public void SetPickable(Levels levels)
//         {
//             Lock();
//             try
//             {
//                 bool touch = false;
//                 int maxAllocations = Constant.LevelSlugLaneCount + Constant.MaxPalletsPerRecirc;
//                 int alreadyAllocated = _GetAlreadyAllocatedCount(level);
//                 int completedLanes = _GetCompletedLaneCount(level);
//                 int availableAllocations = maxAllocations - alreadyAllocated - completedLanes;
// 
//                 if (availableAllocations > 0)
//                 {
//                     foreach (LoadItem loadItem in GetLoadInPickSearchOrder())
//                     {
//                         if (loadItem.Status == LoadItemStatus.Pending)
//                         {
//                             loadItem.Status = LoadItemStatus.Pickable;
//                             SetAt(loadItem.NodeIndex, loadItem, true);
//                             touch = true;
//                             if (--availableAllocations <= 0)
//                             {
//                                 break;
//                             }
//                         }
//                     }
//                     if (touch)
//                     {
//                         Touch();
//                     }
//                 }
//             }
//             finally
//             {
//                 Unlock();
//             }
//         }
// 
//         // Must be called from within Lock()
//         private int _GetAlreadyAllocatedCount()
//         {
//             return this
//                 .Count(l => l.Status >= LoadItemStatus.Pickable
//                     && l.Status <= LoadItemStatus.Presequenced);
//         }
// 
//         // Must be called from within Lock()
//         private int _GetCompletedLaneCount()
//         {
//             int count = 0;
//             foreach (int firstIndexInLane in Constant.FirstNodeIndexesOfLanes)
//             {
//                 List<LoadItemStatus> statuses = new List<LoadItemStatus>();
//                 int nextIndex = firstIndexInLane;
//                 while (nextIndex != Constant.AfterLast)
//                 {
//                     statuses.Add(this[nextIndex].Status);
//                     nextIndex = Constant.NextInLaneLoadIndex[nextIndex];
//                 }
//                 if (statuses.All(s => s >= LoadItemStatus.Sequenced || s == LoadItemStatus.Invalid))
//                 {
//                     count++;
//                 }
//             }
//             return count;
//         }

    }
}
