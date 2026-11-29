using System;
using DacQuest.DFX.UnitTestHelper;
using Mss.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mss.Tests
{
    /// <summary>
    /// Utils.TryRun and Utils.RunCommand, which keep a handler's exception from halting its
    /// service thread. Publishing a system event needs a running DFX application, so the
    /// private statics are called through reflection with a stand-in for the event.
    /// </summary>
    [TestClass]
    public class UtilsTests
    {
        #region _TryRun

        [TestMethod]
        public void TryRun_NoException_RunsActionAndReturnsTrue()
        {
            bool ran = false;
            Exception logged = null;

            bool result = _TryRun(() => ran = true, x => logged = x);

            Assert.IsTrue(result);
            Assert.IsTrue(ran);
            Assert.IsNull(logged);
        }

        [TestMethod]
        public void TryRun_Exception_LogsItAndReturnsFalse()
        {
            InvalidOperationException thrown = new InvalidOperationException("test");
            Exception logged = null;

            bool result = _TryRun(() => throw thrown, x => logged = x);

            Assert.IsFalse(result);
            Assert.AreSame(thrown, logged);
        }

        #endregion

        #region _RunCommand

        [TestMethod]
        public void RunCommand_Succeeds_ReturnsCommandErrorAndPublishesEvent()
        {
            bool published = false;

            string error = _RunCommand(
                (out string commandError) =>
                {
                    commandError = null;
                    return true;
                },
                () => published = true);

            Assert.IsNull(error);
            Assert.IsTrue(published);
        }

        [TestMethod]
        public void RunCommand_Fails_ReturnsCommandErrorAndPublishesNothing()
        {
            bool published = false;

            string error = _RunCommand(
                (out string commandError) =>
                {
                    commandError = "Not allowed";
                    return false;
                },
                () => published = true);

            Assert.AreEqual("Not allowed", error);
            Assert.IsFalse(published);
        }

        [TestMethod]
        public void RunCommand_Throws_ReturnsExceptionErrorTextAndPublishesNothing()
        {
            bool published = false;

            string error = _RunCommand(
                (out string commandError) => throw new InvalidOperationException("test"),
                () => published = true);

            Assert.AreEqual(Utils.ExceptionErrorText, error);
            Assert.IsFalse(published);
        }

        #endregion

        private static bool _TryRun(Action action, Action<Exception> onException)
        {
            return (bool)XUnitTestHelper.CallStaticMethod(typeof(Utils), "_TryRun", action, onException);
        }

        // Runs _RunCommand with _TryRun as its guard, logging to nowhere.
        private static string _RunCommand(TryCommand command, Action onSuccess)
        {
            Func<Action, bool> tryRun = action => _TryRun(action, x => { });
            return (string)XUnitTestHelper.CallStaticMethod(typeof(Utils), "_RunCommand", command, onSuccess, tryRun);
        }
    }
}
