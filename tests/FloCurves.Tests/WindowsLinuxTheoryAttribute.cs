using Xunit;

namespace FloCurves.Tests;

public sealed class WindowsLinuxTheoryAttribute : TheoryAttribute
{
    public WindowsLinuxTheoryAttribute()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
            Skip = "The exact Rust oracle fixtures are available for Windows and Linux.";
    }
}
