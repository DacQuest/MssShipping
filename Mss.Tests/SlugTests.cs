using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mss.Collections;
using Mss.Common;

namespace Mss.Tests
{
    /// <summary>
    /// The closed-load rule auto-accept uses: a load an operator closed (and didn't reopen) is
    /// never auto-accepted (ported from LapShipping audit S10).
    /// </summary>
    [TestClass]
    public class SlugTests
    {
        [TestMethod]
        public void IsClosedLoad_Cleared_False()
        {
            List<LoadItem> loadItems = _CreateLoad(
                LoadItemStatus.Invalid,
                LoadItemStatus.Invalid,
                LoadItemStatus.Invalid);

            Assert.IsFalse(Slug.IsClosedLoad(loadItems));
        }

        [TestMethod]
        public void IsClosedLoad_ReleasedWithWaiting_False()
        {
            List<LoadItem> loadItems = _CreateLoad(
                LoadItemStatus.Done,
                LoadItemStatus.Pending,
                LoadItemStatus.Waiting);

            Assert.IsFalse(Slug.IsClosedLoad(loadItems));
        }

        [TestMethod]
        public void IsClosedLoad_AllDone_False()
        {
            List<LoadItem> loadItems = _CreateLoad(
                LoadItemStatus.Done,
                LoadItemStatus.Done,
                LoadItemStatus.Done);

            Assert.IsFalse(Slug.IsClosedLoad(loadItems));
        }

        [TestMethod]
        public void IsClosedLoad_DoneAndClosed_True()
        {
            List<LoadItem> loadItems = _CreateLoad(
                LoadItemStatus.Done,
                LoadItemStatus.Done,
                LoadItemStatus.Invalid);

            Assert.IsTrue(Slug.IsClosedLoad(loadItems));
        }

        [TestMethod]
        public void IsClosedLoad_InProgressAndClosed_True()
        {
            List<LoadItem> loadItems = _CreateLoad(
                LoadItemStatus.Done,
                LoadItemStatus.Sequenced,
                LoadItemStatus.Invalid);

            Assert.IsTrue(Slug.IsClosedLoad(loadItems));
        }

        private static List<LoadItem> _CreateLoad(params LoadItemStatus[] statuses)
        {
            return statuses
                .Select(s => new LoadItem { Status = s })
                .ToList();
        }
    }
}
