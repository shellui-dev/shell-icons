namespace ShellIcons.Generator.Xaml;

internal static class StableValue
{
    /* FNV-1a of the member name. Compilers copy enum values into the calling assembly, so numbering icons
       in order would make a library built against one version show other icons with the next. Two names
       with the same value fail the build (duplicate switch cases). */
    public static int Of(string name)
    {
        var hash = 2166136261u;
        foreach (var c in name) hash = unchecked((hash ^ c) * 16777619u);
        return (int)(hash & 0x7FFFFFFF);
    }
}
