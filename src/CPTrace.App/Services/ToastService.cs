using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CPTrace.App.Services;

public enum ToastKind
{
    Success,
    Info,
    Error,
}

/// <summary>
/// In-window toast shown bottom-right of the content area (MainWindow.xaml). Used for export
/// results, where it offers Open / Show in folder for the saved file.
/// </summary>
public sealed partial class ToastService : ObservableObject
{
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromSeconds(7) };

    [ObservableProperty]
    private bool _isVisible;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private ToastKind _kind;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile))]
    private string? _filePath;

    public bool HasFile => FilePath is not null;

    public ToastService()
    {
        _hideTimer.Tick += (_, _) => Dismiss();
    }

    public void Show(string title, string message, ToastKind kind = ToastKind.Info, string? filePath = null)
    {
        Title = title;
        Message = message;
        Kind = kind;
        FilePath = filePath;
        IsVisible = true;
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    [RelayCommand]
    private void Dismiss()
    {
        _hideTimer.Stop();
        IsVisible = false;
    }

    [RelayCommand]
    private void OpenFile()
    {
        if (FilePath is not null && File.Exists(FilePath))
        {
            Process.Start(new ProcessStartInfo(FilePath) { UseShellExecute = true });
        }

        Dismiss();
    }

    [RelayCommand]
    private void ShowInFolder()
    {
        if (FilePath is not null && File.Exists(FilePath))
        {
            Process.Start("explorer.exe", $"/select,\"{FilePath}\"");
        }

        Dismiss();
    }
}
