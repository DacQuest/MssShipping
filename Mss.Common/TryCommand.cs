namespace Mss.Common
{
    // A command run by Utils.RunCommand: returns true on success, with any error text in error.
    public delegate bool TryCommand(out string error);
}
