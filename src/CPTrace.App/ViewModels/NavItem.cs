using CommunityToolkit.Mvvm.ComponentModel;

namespace CPTrace.App.ViewModels;

/// <summary>One sidebar entry. Tag is the key MainViewModel routes on; Glyph is a Segoe MDL2 code point.</summary>
public sealed partial class NavItem : ObservableObject
{
    public NavItem(string tag, string label, string glyph)
    {
        Tag = tag;
        Label = label;
        Glyph = glyph;
    }

    public string Tag { get; }

    public string Label { get; }

    public string Glyph { get; }

    [ObservableProperty]
    private bool _isSelected;
}

public sealed record NavSection(string Title, IReadOnlyList<NavItem> Items);
