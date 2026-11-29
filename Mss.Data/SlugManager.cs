using DacQuest.DFX.Core;
using Mss.Collections;
using Mss.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mss.Data
{
    internal class SlugManager
    {
        private SlugA _slugA;
        private SlugB _slugB;

        internal SlugManager(SlugA slugA, SlugB slugB)
        {
            XArgumentChecker.ThrowIfNull(slugA, nameof(slugA));
            XArgumentChecker.ThrowIfNull(slugB, nameof(slugB));

            _slugA = slugA;
            _slugB = slugB;
        }

        internal void Lock()
        {
            _slugA.Lock();
            _slugB.Lock();
        }

        internal void Unlock()
        {
            _slugB.Unlock();
            _slugA.Unlock();
        }

        public bool GetTargetSlugForBroadcastRelease(
            SystemSettingsItem systemSettingsItem,
            out Slug targetSlug)
        {
            Lock();
            try
            {
                targetSlug = null;
                bool slugAReady = _slugA.Cleared && systemSettingsItem.SlugAEnabled;
                bool slugBReady = _slugB.Cleared && systemSettingsItem.SlugBEnabled;

                if (_slugA.HasOpenLoad)
                {
                    if (!systemSettingsItem.SlugAEnabled)
                    {
                        return false;
                    }
                    targetSlug = _slugA;
                }
                else if (_slugB.HasOpenLoad)
                {
                    if (!systemSettingsItem.SlugBEnabled)
                    {
                        return false;
                    }
                    targetSlug = _slugB;
                }
                else if (slugAReady && slugBReady)
                {
                    targetSlug = systemSettingsItem.PreferredSlug == SlugLetter.A
                        ? _slugA
                        : (Slug)_slugB;
                }
                else if (slugAReady)
                {
                    targetSlug = _slugA;
                }
                else if (slugBReady)
                {
                    targetSlug = _slugB;
                }
                return targetSlug != null;
            }
            finally
            {
                Unlock();
            }
        }

        internal bool TryGetSlugByPalletID(
            string palletID,
            out Slug slug,
            out LoadItem loadItem)
        {
            try
            {
                Lock();
                if (_slugA.TryFindByPalletID(palletID, out loadItem))
                {
                    slug = _slugA;
                    return true;
                }
                else if (_slugB.TryFindByPalletID(palletID, out loadItem))
                {
                    slug = _slugB;
                    return true;
                }
                slug = null;
                loadItem = null;
                return false;
            }
            finally
            {
                Unlock();
            }
        }

        internal bool TryGetSlugByLetter(SlugLetter letter, out Slug slug)
        {
            slug = null;
            if (letter == SlugLetter.None)
            {
                return false;
            }
            if (letter == SlugLetter.A)
            {
                slug = _slugA;
            }
            else if (letter == SlugLetter.B)
            {
                slug = _slugB;
            }
            return slug != null;
        }

        internal bool TryGetPrimarySlugForPick(
            SystemSettingsItem systemSettingsItem,
            out Slug primarySlug,
            out Slug secondarySlug)
        {
            if (!TryGetPrimarySlugForPick(
                systemSettingsItem,
                out primarySlug))
            {
                secondarySlug = null;
                return false;
            }
            secondarySlug = GetOtherSlug(primarySlug);
            return true;
        }

        internal bool TryGetPrimarySlugForPick(
            SystemSettingsItem systemSettingsItem,
            out Slug primarySlug)
        {
            return _TryGetPrimarySlug(
                systemSettingsItem,
                l => l.Status == LoadItemStatus.Pickable,
                out primarySlug);
        }

        internal bool TryGetPrimarySlugForShortages(
            SystemSettingsItem systemSettingsItem,
            out Slug primarySlug,
            out Slug secondarySlug)
        {
            if (!TryGetPrimarySlugForShortages(
                systemSettingsItem,
                out primarySlug))
            {
                secondarySlug = null;
                return false;
            }
            secondarySlug = GetOtherSlug(primarySlug);
            return true;
        }

        internal bool TryGetPrimarySlugForShortages(
            SystemSettingsItem systemSettingsItem,
            out Slug primarySlug)
        {
            return _TryGetPrimarySlug(
                systemSettingsItem,
                l => l.Status == LoadItemStatus.Pending
                    || l.Status == LoadItemStatus.Pickable,
                out primarySlug);
        }

        /// <summary>
        /// The slug to work on first. SlugAOnly / SlugBOnly never use the other slug. SlugA, SlugB
        /// and SmallerLoadNumber only decide which slug goes first when both have work; when only
        /// one slug has work, that slug is used.
        /// </summary>
        private bool _TryGetPrimarySlug(
            SystemSettingsItem systemSettingsItem,
            Func<LoadItem, bool> isWork,
            out Slug primarySlug)
        {
            Lock();
            try
            {
                SlugPickPriority slugPickPriority = systemSettingsItem.SlugPickPriority;
                if (slugPickPriority == SlugPickPriority.Balanced)
                {
                    return _GetBalancedPrimarySlug(out primarySlug);
                }
                bool slugAHasWork = slugPickPriority != SlugPickPriority.SlugBOnly
                    && _slugA.Any(isWork);
                bool slugBHasWork = slugPickPriority != SlugPickPriority.SlugAOnly
                    && _slugB.Any(isWork);
                primarySlug = slugAHasWork && slugBHasWork
                    ? _GetPreferredSlug(systemSettingsItem)
                    : slugAHasWork
                        ? _slugA
                        : slugBHasWork
                            ? (Slug)_slugB
                            : null;
                return primarySlug != null;
            }
            finally
            {
                Unlock();
            }
        }

        /// <summary>
        /// Which slug goes first when both have work (priority is SlugA, SlugB or SmallerLoadNumber).
        /// </summary>
        private Slug _GetPreferredSlug(SystemSettingsItem systemSettingsItem)
        {
            switch (systemSettingsItem.SlugPickPriority)
            {
                case SlugPickPriority.SlugA:
                    return _slugA;
                case SlugPickPriority.SlugB:
                    return _slugB;
                default:   // SmallerLoadNumber
                    return systemSettingsItem.SlugALoadNumber < systemSettingsItem.SlugBLoadNumber
                        ? _slugA
                        : (Slug)_slugB;
            }
        }

        internal Slug GetOtherSlug(Slug slug) => slug == _slugA ? _slugB : (Slug)_slugA;

        private bool _GetBalancedPrimarySlug(out Slug primarySlug)
        {
            bool excludeSlugA = _slugA.AllPickingOrGreater;
            bool excludeSlugB = _slugB.AllPickingOrGreater;

            if (excludeSlugA && excludeSlugB)
            {
                primarySlug = null;
            }
            else if (excludeSlugA)
            {
                primarySlug = _slugB;
            }
            else if (excludeSlugB)
            {
                primarySlug = _slugA;
            }
            else
            {
                int workToDoA = _slugA.WorkToDoCount;
                int workToDoB = _slugB.WorkToDoCount;
                primarySlug = workToDoA < workToDoB ? _slugB : (Slug)_slugA;
            }
            return primarySlug != null;
        }

        internal void SetNextPickable(
            LoadItem loadItem,
            Slug thisSlug)
        {
            Lock();
            try
            {
                int nextIndex = Constant.NextInLaneLoadIndex[loadItem.NodeIndex];
                if (nextIndex == Constant.AfterLast)
                {
                    return;
                }
                LoadItem nextLoadItem = thisSlug[nextIndex];
                if (nextLoadItem.Status == LoadItemStatus.Pending)
                {
                    nextLoadItem.Status = LoadItemStatus.Pickable;
                    thisSlug[nextLoadItem.NodeIndex] = nextLoadItem;
                }
            }
            finally
            {
                Unlock();
            }
        }

        internal void GetPickableLoadItems(
            Slug primarySlug,
            Slug secondarySlug,
            out List<LoadItem> primaryPickableItems,
            out List<LoadItem> secondaryPickableItems)
        {
            Lock();
            try
            {
                primaryPickableItems = primarySlug
                    .GetLoadInPickSearchOrder()
                    .Where(l => l.Status == LoadItemStatus.Pickable)
                    .ToList();
                secondaryPickableItems = secondarySlug
                    .GetLoadInPickSearchOrder()
                    .Where(l => l.Status == LoadItemStatus.Pickable)
                    .ToList();
            }
            finally
            {
                Unlock();
            }
        }

        internal void RollbackPick(string palletID)
        {
            try
            {
                Lock();
                if (TryGetSlugByPalletID(palletID, out Slug slug, out _))
                {
                    slug.RollbackPick(palletID);
                }
            }
            finally
            {
                Unlock();
            }
        }

    }
}
