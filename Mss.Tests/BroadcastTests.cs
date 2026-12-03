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
