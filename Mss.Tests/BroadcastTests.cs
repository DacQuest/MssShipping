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
    }
}
