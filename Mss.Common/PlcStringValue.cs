namespace Mss.Common
{
    /// <summary>
    /// Checks a value typed for a manual PLC tag write, so PlcTagWriteForm doesn't write an empty
    /// or whitespace-only value by accident (an empty string is written only through its check box)
    /// and asks before writing a value with leading or trailing whitespace.
    /// </summary>
    public static class PlcStringValue
    {
        public static PlcStringValueKind Classify(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return PlcStringValueKind.Empty;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                return PlcStringValueKind.WhitespaceOnly;
            }
            return text.Trim().Length != text.Length
                ? PlcStringValueKind.PaddedWithWhitespace
                : PlcStringValueKind.Normal;
        }
    }
}
