using DacQuest.DFX.Core.Strings;
using DacQuest.DFX.Core;
using DacQuest.DFX.Core.SystemEvents;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mss.Common
{
    public static class Utils
    {

        public const string PalletIDValidatorName = "PalletIDValidator";
        public const string FrontPalletIDValidatorName = "Row1PalletIDValidator";
        public const string RearPalletIDValidatorName = "Row2PalletIDValidator";
        public static bool ValidPalletID(this string palletID)
            => XValueValidator.Validate(PalletIDValidatorName, palletID);

        public static bool ValidFrontPalletID(this string palletID)
            => XValueValidator.Validate(FrontPalletIDValidatorName, palletID);

        public static bool ValidRearPalletID(this string palletID)
            => XValueValidator.Validate(RearPalletIDValidatorName, palletID);

//         public static bool ValidJobID(this string jobID)
//             => !jobID.IsNullOrWhiteSpace();

        public static bool ValidTrailerNumber(this string trailerNumber)
        {
            return trailerNumber.Length == 2
                && trailerNumber.All(c => char.IsDigit(c));
        }

        public static bool ValidSku(this string sku) //??? USE XValueValidator?
            => !sku.IsNullOrWhiteSpace();

        public static bool IsStackSku(this string sku)
            => sku == Constant.StackSku1 || sku == Constant.StackSku2;

        public static int[] CreateIntArray(
            int first,
            int last,
            int increment)
        {
            return Enumerable
                .Range(0, ((last - first) / increment) + 1)
                .Select(i => first + (i * increment))
                .ToArray();
        }

        public static void FillDropDownListWithIntegers(
            ComboBox dropDown,
            int first,
            int last,
            int increment)
        {
            dropDown.Items.Clear();
            int[] integers = CreateIntArray(first, last, increment);
            dropDown.Items.AddRange(integers.Cast<object>().ToArray());
        }

        public static bool IsGreaterThan(this string strA, string strB, bool ignoreCase)
        {
            StringComparison comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Compare(strA, strB, comparison) > 0;
        }

        public static bool IsGreaterThanOrEqualTo(this string strA, string strB, bool ignoreCase)
        {
            StringComparison comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Compare(strA, strB, comparison) >= 0;
        }

        public static bool IsLessThan(this string strA, string strB, bool ignoreCase)
        {
            StringComparison comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Compare(strA, strB, comparison) < 0;
        }

        public static bool IsLessThanOrEqualTo(this string strA, string strB, bool ignoreCase)
        {
            StringComparison comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Compare(strA, strB, comparison) <= 0;
        }

        private static readonly Dictionary<int, int[]> _releasableCounts = new Dictionary<int, int[]>
        {
            { 54, new int[] { 54, 42, 27, 15 } },
            { 39, new int[] { 39, 27, 12 } },
            { 27, new int[] { 27, 15 } },
            { 12, new int[] { 12 } }
        };

        public static int[] GetReleasableCounts(int waitingCount) => _releasableCounts[waitingCount];

        public const string ExceptionErrorText = "Exception thrown. See System Events.";

        // Nothing in DFX catches an exception thrown by a message, timer or tag handler: it
        // ends the service thread, and every operation on that thread stops until someone
        // restarts the service. Handler bodies run through TryRun, which logs the exception
        // as a system event and returns false instead.
        public static bool TryRun(string context, Action action)
        {
            return _TryRun(action, x => x.PublishSystemEvent(context));
        }

        // Runs a command that a view is waiting on. On success, publishes the command's
        // system event. Returns the error text for the response: the command's own error,
        // or ExceptionErrorText if it threw, so the view always gets an answer.
        public static string RunCommand(string context, XSystemEvent systemEvent, TryCommand command)
        {
            return _RunCommand(command, () => systemEvent?.Publish(), action => TryRun(context, action));
        }

        // The logic of TryRun and RunCommand, with system events passed in so unit tests can
        // run them without a DFX application.
        private static bool _TryRun(Action action, Action<Exception> onException)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception x)
            {
                onException(x);
                return false;
            }
        }

        private static string _RunCommand(TryCommand command, Action onSuccess, Func<Action, bool> tryRun)
        {
            string error = null;
            bool completed = tryRun(() =>
            {
                if (command(out error))
                {
                    onSuccess();
                }
            });
            return completed ? error : ExceptionErrorText;
        }
    }
}
