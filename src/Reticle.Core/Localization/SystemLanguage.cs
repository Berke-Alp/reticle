using System.Runtime.InteropServices;

namespace Reticle.Core.Localization;

public static partial class SystemLanguage
{
    /// <summary>Windows'un diline en uygun desteklenen dil. InvariantGlobalization açık olduğu için CultureInfo bunu vermez.</summary>
    public static unsafe string Detect()
    {
        const int maxLength = 85;
        var name = stackalloc char[maxLength];
        var length = GetUserDefaultLocaleName(name, maxLength);
        return Strings.Detect(length > 0 ? new string(name, 0, length - 1) : "");
    }

    [LibraryImport("kernel32")]
    private static unsafe partial int GetUserDefaultLocaleName(char* name, int length);
}
