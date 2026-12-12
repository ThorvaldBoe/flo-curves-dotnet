namespace FloCurves.Tests;

public sealed class WindowsOnlyFactAttribute : FactAttribute
{
    public WindowsOnlyFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "The exact nested-contour Rust oracle is currently available only for Windows.";
    }
}
