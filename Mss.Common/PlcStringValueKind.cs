namespace Mss.Common
{
    /// <summary>
    /// What a value typed for a manual write to a String PLC tag looks like
    /// (<see cref="PlcStringValue.Classify"/>).
    /// </summary>
    public enum PlcStringValueKind
    {
        /// <summary>Nothing typed.</summary>
        Empty,

        /// <summary>Only whitespace; not written.</summary>
        WhitespaceOnly,

        /// <summary>Starts or ends with whitespace; written only after the user confirms.</summary>
        PaddedWithWhitespace,

        /// <summary>Written as typed.</summary>
        Normal
    }
}
