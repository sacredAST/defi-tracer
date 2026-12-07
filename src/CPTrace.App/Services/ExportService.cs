using System.IO;
using CPTrace.Core.Export;
using Microsoft.Win32;

namespace CPTrace.App.Services;

/// <summary>
/// Shared Save-As flow for every exportable table: dated default file name, the chosen format,
/// then a toast with Open / Show in folder (or the error, if writing failed).
/// </summary>
public sealed class ExportService
{
    private readonly ToastService _toast;

    public ExportService(ToastService toast)
    {
        _toast = toast;
    }

    public void Export<T>(ExportFormat format, ExportDataset<T> dataset, string displayName)
    {
        var dialog = new SaveFileDialog
        {
            Title = $"Export {displayName}",
            FileName = DataExporter.SuggestedFileName(dataset.Dataset, format, DateTime.Now),
            DefaultExt = DataExporter.Extension(format),
            Filter = DataExporter.FileFilter(format),
            AddExtension = true,
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            DataExporter.Export(dialog.FileName, format, dataset);
            _toast.Show(
                "Export complete",
                $"{dataset.Rows.Count:N0} {displayName} saved to {Path.GetFileName(dialog.FileName)}",
                ToastKind.Success,
                dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _toast.Show("Export failed", ex.Message, ToastKind.Error);
        }
    }
}
