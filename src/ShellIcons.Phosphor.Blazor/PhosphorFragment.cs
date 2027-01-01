using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace ShellIcons.Phosphor;

// Shared body of the generated PhIcon.* methods. Passes only what was given, so defaults still apply to the rest.
internal static class PhosphorFragment
{
    public static RenderFragment Create<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>(
        PhosphorWeight? weight,
        string size,
        string? cssClass,
        string? title,
        IReadOnlyDictionary<string, object>? additionalAttributes)
        where T : PhosphorIconBase => builder =>
    {
        builder.OpenComponent<T>(0);
        if (weight is not null) builder.AddAttribute(1, nameof(PhosphorIconBase.Weight), weight.Value);
        if (size != "24") builder.AddAttribute(2, nameof(SvgIcon.Size), size);
        if (cssClass is not null) builder.AddAttribute(3, nameof(SvgIcon.Class), cssClass);
        if (title is not null) builder.AddAttribute(4, nameof(SvgIcon.Title), title);
        if (additionalAttributes is not null) builder.AddMultipleAttributes(5, additionalAttributes);
        builder.CloseComponent();
    };
}
