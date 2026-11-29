using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mss.Collections;
using Mss.Common;

namespace Mss.Tests
{
    [TestClass]
    public class BroadcastItemTests
    {
        [TestMethod]
        public void AutoSkipFromRotation_RotationEndingIn0000_IsAutoSkip()
        {
            Assert.IsTrue(BroadcastItem.AutoSkipFromRotation(4010000));
            Assert.IsTrue(BroadcastItem.AutoSkipFromRotation(10000));
            Assert.IsTrue(BroadcastItem.AutoSkipFromRotation(0));
        }

        [TestMethod]
        public void AutoSkipFromRotation_RotationEndingIn9999_IsNotAutoSkip()
        {
            Assert.AreEqual(9999, Constant.MaxRotation);
            Assert.IsFalse(BroadcastItem.AutoSkipFromRotation(4019999));
        }

        [TestMethod]
        public void AutoSkipFromRotation_OrdinaryRotations_AreNotAutoSkip()
        {
            Assert.IsFalse(BroadcastItem.AutoSkipFromRotation(4010001));
            Assert.IsFalse(BroadcastItem.AutoSkipFromRotation(4015000));
            Assert.IsFalse(BroadcastItem.AutoSkipFromRotation(4019998));
        }

        [TestMethod]
        public void CreateSkipBroadcastItem_IsRow1SkipWithNoVehicleRows()
        {
            BroadcastItem item = BroadcastItem.CreateSkipBroadcastItem(4010000);

            Assert.AreEqual("4010000F", item.Csn);
            Assert.AreEqual(BroadcastStatus.Skip, item.Status);
            Assert.AreEqual(0, item.VehicleRowCount);
            Assert.AreEqual(4010000, item.Sequence);
        }

        [TestMethod]
        public void CreateMissingBroadcastItem_IsRow1MissingWithNoVehicleRows()
        {
            BroadcastItem item = BroadcastItem.CreateMissingBroadcastItem(4010001);

            Assert.AreEqual("4010001F", item.Csn);
            Assert.AreEqual(BroadcastStatus.Missing, item.Status);
            Assert.AreEqual(0, item.VehicleRowCount);
            Assert.AreEqual(4010001, item.Sequence);
        }
    }
}
