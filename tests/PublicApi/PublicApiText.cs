using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace ShellIcons.Tests;

/* Writes an assembly's public API as text, compared with tests/PublicApi/<assembly>.txt. The thousands of
   generated icons are left out: one sample stands for all of them. To accept a change, run the tests with
   UPDATE_PUBLIC_API=1 and commit the new text. */
internal static class PublicApiText
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private static readonly string[] Samples = ["Heart", "PhHeart", "HeartIcon", "None"];
    private static readonly string[] Dispatchers = ["Icon", "ShellIcon", "PhosphorIcon"];

    public static void Verify(Assembly assembly)
    {
        var path = Path.Combine(Folder(), assembly.GetName().Name + ".txt");
        var actual = Describe(assembly);

        if (Environment.GetEnvironmentVariable("UPDATE_PUBLIC_API") == "1") File.WriteAllText(path, actual);

        var expected = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : "";
        var added = actual.Split('\n').Except(expected.Split('\n')).Select(l => "+ " + l.Trim());
        var removed = expected.Split('\n').Except(actual.Split('\n')).Select(l => "- " + l.Trim());
        Assert.True(actual == expected,
            $"The public API of {assembly.GetName().Name} changed. If that's intended, run the tests with UPDATE_PUBLIC_API=1 and commit the result.\n{string.Join("\n", removed.Concat(added))}");
    }

    // Found from the output folder, because CI builds rewrite source paths.
    private static string Folder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ShellIcons.slnx"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("The repository folder wasn't found."), "tests", "PublicApi");
    }

    private static string Describe(Assembly assembly)
    {
        var text = new StringBuilder();
        foreach (var type in assembly.GetExportedTypes().Where(t => !IsGeneratedIcon(t)).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            text.Append(Header(type)).Append('\n');
            foreach (var line in Members(type).Distinct().Order(StringComparer.Ordinal)) text.Append("    ").Append(line).Append('\n');
            text.Append('\n');
        }
        return text.ToString();
    }

    private static bool IsGeneratedIcon(Type type) =>
        type is { IsSealed: true, IsAbstract: false } && !Dispatchers.Contains(type.Name) && !Samples.Contains(type.Name)
        && Bases(type).Any(b => b.Assembly.GetName().Name!.StartsWith("ShellIcons", StringComparison.Ordinal));

    private static IEnumerable<Type> Bases(Type type)
    {
        for (var b = type.BaseType; b is not null; b = b.BaseType) yield return b;
    }

    private static string Header(Type type)
    {
        var kind = type.IsEnum ? "enum" : type.IsInterface ? "interface" : type.IsValueType ? "struct" : typeof(Delegate).IsAssignableFrom(type) ? "delegate" : "class";
        var modifier = kind != "class" ? "" : type is { IsAbstract: true, IsSealed: true } ? "static " : type.IsAbstract ? "abstract " : type.IsSealed ? "sealed " : "";
        var parent = type.BaseType is null || type.BaseType == typeof(object) || kind != "class" ? "" : " : " + Name(type.BaseType);
        return $"{modifier}{kind} {type.Namespace}.{Name(type)}{parent}";
    }

    private static IEnumerable<string> Members(Type type)
    {
        if (type.IsEnum)
        {
            var names = Enum.GetNames(type);
            foreach (var name in names.Length > 100 ? names.Where(n => Samples.Contains(n)) : names)
                yield return $"{name} = {Convert.ToInt64(Enum.Parse(type, name), CultureInfo.InvariantCulture)}";
            yield break;
        }

        foreach (var c in type.GetConstructors(Declared).Where(c => !c.IsStatic && Visible(c)))
            yield return $"{Access(c)} {Name(type)}({Parameters(c)})";
        foreach (var f in type.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly))
            yield return $"{(f.IsPublic ? "public" : "protected")} {(f.IsLiteral ? "const " : f.IsStatic ? "static " : "")}{Name(f.FieldType)} {f.Name}";
        foreach (var p in type.GetProperties(Declared))
        {
            MethodInfo? get = p.GetMethod is { } g && Visible(g) ? g : null, set = p.SetMethod is { } s && Visible(s) ? s : null;
            if ((get ?? set) is not { } first) continue;
            var init = set?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;
            var attributes = string.Concat(p.GetCustomAttributes().Select(a => a.GetType().Name).Where(n => n is "ParameterAttribute" or "EditorRequiredAttribute").Order().Select(n => $"[{n[..^9]}] "));
            yield return $"{attributes}{Access(first)} {Modifier(first)}{Name(p.PropertyType)} {p.Name} {{ {(get is null ? "" : "get; ")}{(set is null ? "" : init ? "init; " : "set; ")}}}";
        }
        // The Blazor Icon factory has a method per icon.
        foreach (var m in type.GetMethods(Declared).Where(m => !m.IsSpecialName && Visible(m) && !m.Name.StartsWith('<')))
        {
            if (type is { IsAbstract: true, IsSealed: true } && m.ReturnType.Name == "RenderFragment" && !Samples.Contains(m.Name)) continue;
            yield return $"{Access(m)} {Modifier(m)}{Name(m.ReturnType)} {m.Name}{(m.IsGenericMethod ? $"<{string.Join(", ", m.GetGenericArguments().Select(Name))}>" : "")}({Parameters(m)})";
        }
    }

    private static bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;

    private static string Access(MethodBase m) => m.IsPublic ? "public" : "protected";

    private static string Modifier(MethodInfo m) =>
        m.IsStatic ? "static " : m.IsAbstract ? "abstract " : m.GetBaseDefinition() != m ? "override " : m is { IsVirtual: true, IsFinal: false } ? "virtual " : "";

    private static string Parameters(MethodBase m) => string.Join(", ", m.GetParameters().Select(p =>
        $"{(p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : "")}{Name(p.ParameterType)} {p.Name}{(p.HasDefaultValue ? " = " + (p.DefaultValue is null ? "null" : Convert.ToString(p.DefaultValue, CultureInfo.InvariantCulture)) : "")}"));

    private static string Name(Type type)
    {
        if (type.IsByRef) return Name(type.GetElementType()!);
        if (type.IsArray) return Name(type.GetElementType()!) + "[]";
        if (Nullable.GetUnderlyingType(type) is { } inner) return Name(inner) + "?";
        if (type == typeof(void)) return "void";
        return type.IsGenericType ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>" : type.Name;
    }
}
