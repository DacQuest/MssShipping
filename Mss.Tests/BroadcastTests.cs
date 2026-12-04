using System.Collections.Generic;
using DacQuest.DFX.UnitTestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mss.Collections;
using Mss.Common;

namespace Mss.Tests
{
    /// <summary>
    /// The rules _InsertMissingBroadcasts uses to decide whether a rotation's broadcast records
    /// are kept or replaced with a placeholder. The private static helpers are called through
    /// reflection; the method itself works on the shared-memory collection.
    /// </summary>
    [TestClass]
    public class BroadcastTests
    {
        private const int AutoSkipRotation = 4010000;
        private const int NormalRotation = 4010001;

        #region _IsValidPlaceholder

        [TestMethod]
        public void IsValidPlaceholder_SkipOnAutoSkipRotation_IsValid()
        {
            BroadcastItem item = _MakeItem(AutoSkipRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Skip, 0);

            Assert.IsTrue(_IsValidPlaceholder(AutoSkipRotation, item));
        }

        [TestMethod]
        public void IsValidPlaceholder_SkipOnNormalRotation_IsValid()
        {
            BroadcastItem item = _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Skip, 0);

            Assert.IsTrue(_IsValidPlaceholder(NormalRotation, item));
        }

        [TestMethod]
        public void IsValidPlaceholder_MissingOnNormalRotation_IsValid()
        {
            BroadcastItem item = _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Missing, 0);

            Assert.IsTrue(_IsValidPlaceholder(NormalRotation, item));
        }

        [TestMethod]
        public void IsValidPlaceholder_MissingOnAutoSkipRotation_IsNotValid()
        {
            BroadcastItem item = _MakeItem(AutoSkipRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Missing, 0);

            Assert.IsFalse(_IsValidPlaceholder(AutoSkipRotation, item));
        }

        [TestMethod]
        public void IsValidPlaceholder_OKStatus_IsNotValid()
        {
            BroadcastItem item = _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 0);

            Assert.IsFalse(_IsValidPlaceholder(NormalRotation, item));
        }

        [TestMethod]
        public void IsValidPlaceholder_WithVehicleRows_IsNotValid()
        {
            BroadcastItem item = _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Skip, 1);

            Assert.IsFalse(_IsValidPlaceholder(NormalRotation, item));
        }

        #endregion

        #region _AreValidRotationItems

        [TestMethod]
        public void AreValidRotationItems_NoItems_IsNotValid()
        {
            Assert.IsFalse(_AreValidRotationItems(NormalRotation, new List<BroadcastItem>()));
        }

        [TestMethod]
        public void AreValidRotationItems_OneRowVehicle_IsValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            Assert.IsTrue(_AreValidRotationItems(NormalRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_Row2Only_IsNotValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 1)
            };

            Assert.IsFalse(_AreValidRotationItems(NormalRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_Row1OfTwoRowVehicleOnly_IsNotValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2)
            };

            Assert.IsFalse(_AreValidRotationItems(NormalRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_TwoRowVehicle_IsValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2)
            };

            Assert.IsTrue(_AreValidRotationItems(NormalRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_TooManyItems_IsNotValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2)
            };

            Assert.IsFalse(_AreValidRotationItems(NormalRotation, items));
        }

        /// <summary>
        /// The 4010000F case: a Skip placeholder on an x0000 rotation must be kept, not
        /// replaced with Missing (which stopped broadcast release).
        /// </summary>
        [TestMethod]
        public void AreValidRotationItems_SkipPlaceholderOnAutoSkipRotation_IsValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                BroadcastItem.CreateSkipBroadcastItem(AutoSkipRotation)
            };

            Assert.IsTrue(_AreValidRotationItems(AutoSkipRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_MissingPlaceholderOnAutoSkipRotation_IsNotValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                BroadcastItem.CreateMissingBroadcastItem(AutoSkipRotation)
            };

            Assert.IsFalse(_AreValidRotationItems(AutoSkipRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_MissingPlaceholderOnNormalRotation_IsValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                BroadcastItem.CreateMissingBroadcastItem(NormalRotation)
            };

            Assert.IsTrue(_AreValidRotationItems(NormalRotation, items));
        }

        [TestMethod]
        public void AreValidRotationItems_SkipPlaceholderOnNormalRotation_IsValid()
        {
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                BroadcastItem.CreateSkipBroadcastItem(NormalRotation)
            };

            Assert.IsTrue(_AreValidRotationItems(NormalRotation, items));
        }

        #endregion

        #region _IsGapFillable

        [TestMethod]
        public void IsGapFillable_GapEqualToCapacity_IsTrue()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);

            Assert.IsTrue(_IsGapFillable(lastCsnReleased, NormalRotation + 100, 100));
        }

        [TestMethod]
        public void IsGapFillable_GapLargerThanCapacity_IsFalse()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);

            Assert.IsFalse(_IsGapFillable(lastCsnReleased, NormalRotation + 101, 100));
        }

        [TestMethod]
        public void IsGapFillable_LargestReceivedBehindLastReleased_IsTrue()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);

            Assert.IsTrue(_IsGapFillable(lastCsnReleased, NormalRotation - 5, 100));
        }

        #endregion

        #region _FindRotationsNeedingPlaceholder

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_NoCurrentItems_ReturnsNone()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);

            List<int> rotations = _FindRotationsNeedingPlaceholder(
                new List<BroadcastItem>(),
                lastCsnReleased,
                NormalRotation + 5);

            Assert.AreEqual(0, rotations.Count);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_CompleteRotations_ReturnsNone()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation + 1, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation + 2, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 2);

            Assert.AreEqual(0, rotations.Count);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_RotationNotReceived_ReturnsIt()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1),
                _MakeItem(NormalRotation + 4, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 4);

            CollectionAssert.AreEqual(new List<int> { NormalRotation + 2, NormalRotation + 3 }, rotations);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_Row2Only_ReturnsIt()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation + 1, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 1);

            CollectionAssert.AreEqual(new List<int> { NormalRotation + 1 }, rotations);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_LastReleasedRow2WithoutRow1_ReturnsReleasedRotation()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow2CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 1);

            CollectionAssert.AreEqual(new List<int> { NormalRotation }, rotations);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_LastReleasedRow2WithRow1_ReturnsNone()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow2CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 1);

            Assert.AreEqual(0, rotations.Count);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_ItemsAfterLargestReceived_AreIgnored()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1),
                _MakeItem(NormalRotation + 3, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, NormalRotation + 1);

            Assert.AreEqual(0, rotations.Count);
        }

        [TestMethod]
        public void FindRotationsNeedingPlaceholder_GapAcrossAutoSkipRotation_ReturnsIt()
        {
            string lastCsnReleased = BroadcastItem.MakeCsn(AutoSkipRotation - 1, Constant.VehicleRow1CsnSuffix);
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(AutoSkipRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            List<int> rotations = _FindRotationsNeedingPlaceholder(items, lastCsnReleased, AutoSkipRotation + 1);

            CollectionAssert.AreEqual(new List<int> { AutoSkipRotation }, rotations);
        }

        #endregion

        #region _CreatePlaceholderBroadcastItem

        [TestMethod]
        public void CreatePlaceholderBroadcastItem_AutoSkipRotation_IsSkip()
        {
            BroadcastItem placeholder = _CreatePlaceholderBroadcastItem(AutoSkipRotation);

            Assert.AreEqual(BroadcastStatus.Skip, placeholder.Status);
            Assert.AreEqual(BroadcastItem.MakeCsn(AutoSkipRotation, Constant.VehicleRow1CsnSuffix), placeholder.Csn);
        }

        [TestMethod]
        public void CreatePlaceholderBroadcastItem_NormalRotation_IsMissing()
        {
            BroadcastItem placeholder = _CreatePlaceholderBroadcastItem(NormalRotation);

            Assert.AreEqual(BroadcastStatus.Missing, placeholder.Status);
            Assert.AreEqual(BroadcastItem.MakeCsn(NormalRotation, Constant.VehicleRow1CsnSuffix), placeholder.Csn);
        }

        #endregion

        #region StoreInOrder

        [TestMethod]
        public void StoreInOrder_AllFit_StoresAll()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 3);

            List<string> stored = Broadcast.StoreInOrder(items, b => true);

            CollectionAssert.AreEqual(_Csns(items), stored);
        }

        [TestMethod]
        public void StoreInOrder_ThirdDoesNotFit_StopsThere()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 5);
            List<string> tried = new List<string>();

            List<string> stored = Broadcast.StoreInOrder(
                items,
                b =>
                {
                    tried.Add(b.Csn);
                    return b.Csn != items[2].Csn;
                });

            CollectionAssert.AreEqual(new List<string> { items[0].Csn, items[1].Csn }, stored);
            CollectionAssert.AreEqual(new List<string> { items[0].Csn, items[1].Csn, items[2].Csn }, tried);
        }

        [TestMethod]
        public void StoreInOrder_FirstDoesNotFit_StoresNone()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 2);

            List<string> stored = Broadcast.StoreInOrder(items, b => false);

            Assert.AreEqual(0, stored.Count);
        }

        [TestMethod]
        public void StoreInOrder_NoItems_StoresNone()
        {
            List<string> stored = Broadcast.StoreInOrder(new List<BroadcastItem>(), b => true);

            Assert.AreEqual(0, stored.Count);
        }

        #endregion

        #region LargestStoredRotation

        [TestMethod]
        public void LargestStoredRotation_AllStored_IsLargestRotation()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 3);

            int largest = Broadcast.LargestStoredRotation(NormalRotation - 1, items, items.Count);

            Assert.AreEqual(NormalRotation + 2, largest);
        }

        [TestMethod]
        public void LargestStoredRotation_NoneStored_Unchanged()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 3);

            int largest = Broadcast.LargestStoredRotation(NormalRotation - 1, items, 0);

            Assert.AreEqual(NormalRotation - 1, largest);
        }

        [TestMethod]
        public void LargestStoredRotation_StoppedBetweenRotations_IsLastStoredRotation()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 3);

            int largest = Broadcast.LargestStoredRotation(NormalRotation - 1, items, 2);

            Assert.AreEqual(NormalRotation + 1, largest);
        }

        [TestMethod]
        public void LargestStoredRotation_Row2NotStored_RotationNotCounted()
        {
            // Rotation N in full, then N+1 Row 1 stored and its Row 2 not.
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 2),
                _MakeItem(NormalRotation + 1, Constant.VehicleRow2CsnSuffix, BroadcastStatus.OK, 2)
            };

            int largest = Broadcast.LargestStoredRotation(NormalRotation - 1, items, 3);

            Assert.AreEqual(NormalRotation, largest);
        }

        [TestMethod]
        public void LargestStoredRotation_PlaceholdersStoredRowNot_IsLastPlaceholder()
        {
            // Placeholders for N and N+1 (a gap), then the row for N+2, which didn't fit.
            List<BroadcastItem> items = new List<BroadcastItem>
            {
                _MakeItem(NormalRotation, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Missing, 0),
                _MakeItem(NormalRotation + 1, Constant.VehicleRow1CsnSuffix, BroadcastStatus.Missing, 0),
                _MakeItem(NormalRotation + 2, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1)
            };

            int largest = Broadcast.LargestStoredRotation(NormalRotation - 1, items, 2);

            Assert.AreEqual(NormalRotation + 1, largest);
        }

        [TestMethod]
        public void LargestStoredRotation_NeverGoesDown()
        {
            List<BroadcastItem> items = _MakeRotations(NormalRotation, 2);

            int largest = Broadcast.LargestStoredRotation(NormalRotation + 10, items, items.Count);

            Assert.AreEqual(NormalRotation + 10, largest);
        }

        #endregion

        #region SelectFullyStored

        [TestMethod]
        public void SelectFullyStored_KeepsOnlySourcesWithEveryCsnStored()
        {
            List<KeyValuePair<string, List<string>>> csnsBySource = new List<KeyValuePair<string, List<string>>>
            {
                new KeyValuePair<string, List<string>>("row1", new List<string> { "A1", "A2" }),
                new KeyValuePair<string, List<string>>("row2", new List<string> { "B1", "B2" }),
                new KeyValuePair<string, List<string>>("row3", new List<string> { "C1" })
            };
            HashSet<string> storedCsns = new HashSet<string> { "A1", "A2", "B1" };

            List<string> selected = Broadcast.SelectFullyStored(csnsBySource, storedCsns);

            CollectionAssert.AreEqual(new List<string> { "row1" }, selected);
        }

        [TestMethod]
        public void SelectFullyStored_NothingStored_SelectsNone()
        {
            List<KeyValuePair<string, List<string>>> csnsBySource = new List<KeyValuePair<string, List<string>>>
            {
                new KeyValuePair<string, List<string>>("row1", new List<string> { "A1" })
            };

            List<string> selected = Broadcast.SelectFullyStored(csnsBySource, new HashSet<string>());

            Assert.AreEqual(0, selected.Count);
        }

        #endregion

        // One single-row broadcast per rotation, from firstRotation up.
        private static List<BroadcastItem> _MakeRotations(int firstRotation, int count)
        {
            List<BroadcastItem> items = new List<BroadcastItem>();
            for (int i = 0; i < count; i++)
            {
                items.Add(_MakeItem(firstRotation + i, Constant.VehicleRow1CsnSuffix, BroadcastStatus.OK, 1));
            }
            return items;
        }

        private static List<string> _Csns(List<BroadcastItem> items)
        {
            List<string> csns = new List<string>();
            foreach (BroadcastItem item in items)
            {
                csns.Add(item.Csn);
            }
            return csns;
        }

        private static BroadcastItem _MakeItem(
            int rotation,
            string csnSuffix,
            BroadcastStatus status,
            int vehicleRowCount)
        {
            return new BroadcastItem
            {
                Csn = BroadcastItem.MakeCsn(rotation, csnSuffix),
                Status = status,
                VehicleRowCount = vehicleRowCount
            };
        }

        private static bool _IsValidPlaceholder(int rotation, BroadcastItem item)
        {
            return (bool)XUnitTestHelper.CallStaticMethod(
                typeof(Broadcast),
                "_IsValidPlaceholder",
                rotation,
                item);
        }

        private static bool _AreValidRotationItems(int rotation, List<BroadcastItem> items)
        {
            return (bool)XUnitTestHelper.CallStaticMethod(
                typeof(Broadcast),
                "_AreValidRotationItems",
                rotation,
                items);
        }

        private static bool _IsGapFillable(string lastCsnReleased, int largestRotationReceived, int capacity)
        {
            return (bool)XUnitTestHelper.CallStaticMethod(
                typeof(Broadcast),
                "_IsGapFillable",
                lastCsnReleased,
                largestRotationReceived,
                capacity);
        }

        private static List<int> _FindRotationsNeedingPlaceholder(
            List<BroadcastItem> currentItems,
            string lastCsnReleased,
            int largestRotationReceived)
        {
            return (List<int>)XUnitTestHelper.CallStaticMethod(
                typeof(Broadcast),
                "_FindRotationsNeedingPlaceholder",
                currentItems,
                lastCsnReleased,
                largestRotationReceived);
        }

        private static BroadcastItem _CreatePlaceholderBroadcastItem(int rotation)
        {
            return (BroadcastItem)XUnitTestHelper.CallStaticMethod(
                typeof(Broadcast),
                "_CreatePlaceholderBroadcastItem",
                rotation);
        }
    }
}
