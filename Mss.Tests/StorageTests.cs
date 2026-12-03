using Mss.Collections;
using Mss.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mss.Tests
{
    /// <summary>
    /// Which bins the shortage calculation counts: the same ones a load pick can use, so an
    /// Audit bin doesn't count (LapShipping audit S12).
    /// </summary>
    [TestClass]
    public class StorageTests
    {
        [TestMethod]
        public void IsPickableForShortages_PickableOK_True()
        {
            BinItem binItem = _CreateBin(PalletStatus.OK);

            Assert.IsTrue(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_PickableReserved_True()
        {
            BinItem binItem = _CreateBin(PalletStatus.Reserved);

            Assert.IsTrue(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_Audit_False()
        {
            BinItem binItem = _CreateBin(PalletStatus.OK);
            binItem.Audit = true;

            Assert.IsFalse(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_Disabled_False()
        {
            BinItem binItem = _CreateBin(PalletStatus.OK);
            binItem.Disabled = true;

            Assert.IsFalse(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_NotUsable_False()
        {
            BinItem binItem = _CreateBin(PalletStatus.OK);
            binItem.NotUsable = true;

            Assert.IsFalse(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_GetAllocated_False()
        {
            BinItem binItem = _CreateBin(PalletStatus.OK);
            binItem.BinStatus = BinStatus.GetAllocated;

            Assert.IsFalse(Storage.IsPickableForShortages(binItem));
        }

        [TestMethod]
        public void IsPickableForShortages_Hold_False()
        {
            BinItem binItem = _CreateBin(PalletStatus.Hold);

            Assert.IsFalse(Storage.IsPickableForShortages(binItem));
        }

        private static BinItem _CreateBin(PalletStatus palletStatus)
        {
            PalletItem pallet = new PalletItem();
            pallet.Status = palletStatus;
            BinItem binItem = new BinItem();
            binItem.BinStatus = BinStatus.Pickable;
            binItem.Pallet = pallet;
            return binItem;
        }
    }
}
