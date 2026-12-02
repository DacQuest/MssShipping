using Mss.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mss.Tests
{
    /// <summary>
    /// PlcStringValue.Classify, which decides how PlcTagWriteForm treats a typed String value:
    /// empty and whitespace-only are refused, padded values need confirmation.
    /// </summary>
    [TestClass]
    public class PlcStringValueTests
    {
        [TestMethod]
        public void Classify_Null_IsEmpty()
        {
            Assert.AreEqual(PlcStringValueKind.Empty, PlcStringValue.Classify(null));
        }

        [TestMethod]
        public void Classify_EmptyString_IsEmpty()
        {
            Assert.AreEqual(PlcStringValueKind.Empty, PlcStringValue.Classify(string.Empty));
        }

        [DataTestMethod]
        [DataRow(" ")]
        [DataRow("     ")]
        [DataRow("\t ")]
        public void Classify_OnlyWhitespace_IsWhitespaceOnly(string text)
        {
            Assert.AreEqual(PlcStringValueKind.WhitespaceOnly, PlcStringValue.Classify(text));
        }

        [DataTestMethod]
        [DataRow(" T1234")]
        [DataRow("T1234 ")]
        [DataRow("  T1234  ")]
        [DataRow("\tT1234")]
        public void Classify_LeadingOrTrailingWhitespace_IsPadded(string text)
        {
            Assert.AreEqual(PlcStringValueKind.PaddedWithWhitespace, PlcStringValue.Classify(text));
        }

        [DataTestMethod]
        [DataRow("T1234")]
        [DataRow("T 1234")]
        [DataRow("0")]
        public void Classify_NoLeadingOrTrailingWhitespace_IsNormal(string text)
        {
            Assert.AreEqual(PlcStringValueKind.Normal, PlcStringValue.Classify(text));
        }
    }
}
