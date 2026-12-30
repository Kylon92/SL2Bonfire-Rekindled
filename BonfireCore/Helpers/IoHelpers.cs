namespace BonfireCore.Helpers;

internal static class IoHelpers
{
    internal static bool IsSafeName(string name) =>
        name.Length is > 0 and <= 200 && name == name.Trim() &&
        !name.StartsWith('.') && !name.EndsWith('.') &&
        name.All(c => char.IsLetterOrDigit(c) || " _-.".Contains(c));

    // Write everything first. Keep the previous workspace for recovery.
    internal static void SaveDirectory(string destination, Action<string> write)
    {
        var staging = destination + ".tmp-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try
        {
            write(staging);
            var previous = destination + ".backup-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");
            var exists = Directory.Exists(destination);
            if (exists) Directory.Move(destination, previous);
            try
            {
                Directory.Move(staging, destination);
            }
            catch
            {
                if (exists) Directory.Move(previous, destination);
                throw;
            }
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        }
    }
}
