using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using TextEditor.Core.Models;
using TextEditor.Core.Services;

namespace TextEditor.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IDocumentService _documents;
    private readonly IFileDialogService _dialogs;
    private readonly IDocumentFormatService _format;
    private readonly IThemeService _themes;
    private readonly ICurrentUserService _currentUser;

    public EditorViewModel Editor { get; }

    public MainViewModel(
        IDocumentService documents,
        IFileDialogService dialogs,
        IDocumentFormatService format,
        IThemeService themes,
        ICurrentUserService currentUser,
        EditorViewModel editor)
    {
        _documents = documents;
        _dialogs = dialogs;
        _format = format;
        _themes = themes;
        _currentUser = currentUser;
        Editor = editor;
        Editor.PropertyChanged += OnEditorPropertyChanged;
    }

    private void OnEditorPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(EditorViewModel.IsDirty)
                           or nameof(EditorViewModel.CurrentDocumentId))
        {
            SaveCommand.NotifyCanExecuteChanged();
        }
    }

    [ObservableProperty]
    private string _statusText = "Готово";

    // ================= File =================

    [RelayCommand]
    private async Task NewAsync()
    {
        if (!await ConfirmDiscardChangesAsync()) return;

        var title = await _documents.GenerateUniqueTitleAsync(
            _currentUser.UserId, "Без названия");

        var doc = new Document(
            Id: Guid.NewGuid(),
            UserId: _currentUser.UserId,
            Title: title,
            Format: DocumentFormat.Rtf,
            CreatedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            LastOpenedAt: null,
            IsFavorite: false,
            IsShared: _currentUser.IsGuest);

        Editor.LoadDocument(doc, Array.Empty<byte>());
        Editor.ForceClearCurrentDocumentId();   // Save создаст запись в БД
        StatusText = $"Новый документ: {title}";
    }


    [RelayCommand]
    private async Task OpenAsync()
    {
        if (!await ConfirmDiscardChangesAsync()) return;

        var accessible = await _documents.GetAccessibleAsync(_currentUser.UserId);
        if (accessible.Count == 0)
        {
            MessageBox.Show(
                "Нет доступных документов.",
                "Открыть", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var pickedId = _dialogs.PickDocument(accessible);
        if (pickedId is null) return;

        var doc = await _documents.OpenAsync(pickedId.Value);
        if (doc is null)
        {
            MessageBox.Show(
                "Документ не найден.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (doc.UserId != _currentUser.UserId && !doc.IsShared)
        {
            MessageBox.Show("Нет доступа к этому документу.",
                "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var content = await _documents.GetContentAsync(doc.Id) ?? Array.Empty<byte>();
        Editor.LoadDocument(doc, content);
        StatusText = $"Открыт: {doc.Title}";
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (Editor.CurrentDocumentId is null)
        {
            await SaveAsAsync();
            return;
        }

        await PersistCurrentAsync();
        StatusText = $"Сохранено: {Editor.DocumentTitle}";
    }

    private bool CanSave() => Editor.IsDirty;

    [RelayCommand]
    private async Task SaveAsAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[SaveAs] Content length: {Editor.DocumentContent?.Length ?? -1}");
            System.Diagnostics.Debug.WriteLine($"[SaveAs] CurrentDocumentId: {Editor.CurrentDocumentId}");

            var hasImages = Editor.ContainsImages();
            var path = _dialogs.PickSavePath(Editor.DocumentTitle, includeTxt: !hasImages);
            System.Diagnostics.Debug.WriteLine($"[SaveAs] Picked path: {path ?? "null"}");
            if (path is null) return;

            var format = DetectFormat(path);
            var content = Editor.DocumentContent ?? Array.Empty<byte>();
            await _format.ExportAsync(content, path, format);
            System.Diagnostics.Debug.WriteLine($"[SaveAs] Export OK");

            if (Editor.CurrentDocumentId is null)
            {
                var title = Path.GetFileNameWithoutExtension(path);
                if (Editor.DocumentTitle.StartsWith("Без названия", StringComparison.OrdinalIgnoreCase))
                {
                    var fromText = Editor.GetFirstLineOfText();
                    if (!string.IsNullOrWhiteSpace(fromText))
                        Editor.DocumentTitle = await _documents.GenerateUniqueTitleAsync(
                            _currentUser.UserId, fromText);
                }
                var created = await _documents.CreateNewAsync(_currentUser.UserId, title, format);
                Editor.LoadDocument(created, content);
                System.Diagnostics.Debug.WriteLine($"[SaveAs] CreateNew OK: {created.Id}");
            }

            await PersistCurrentAsync();
            Editor.MarkSaved(Editor.CurrentDocument!);
            StatusText = $"Сохранено как: {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SaveAs] ERROR: {ex}");
            MessageBox.Show($"Ошибка при сохранении: {ex.Message}",
                "Save As", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? _lastExportPath;

    private async Task SaveToFileAsync(string path, DocumentFormat format)
    {
        var content = Editor.DocumentContent ?? Array.Empty<byte>();
        await _format.ExportAsync(content, path, format);
        _lastExportPath = path;
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (string.IsNullOrEmpty(_lastExportPath))
        {
            await SaveAsAsync();   // первый раз — диалог
            return;
        }
        var format = DetectFormat(_lastExportPath);
        await SaveToFileAsync(_lastExportPath, format);
        StatusText = $"Экспортировано: {Path.GetFileName(_lastExportPath)}";
    }

    [RelayCommand]
    private async Task ExitAsync()
    {
        if (!await ConfirmDiscardChangesAsync()) return;
        Application.Current.Shutdown();
    }

    // ================= View =================

    [RelayCommand]
    private Task ApplyLightThemeAsync() => _themes.ApplyAsync("Light");

    [RelayCommand]
    private Task ApplyDarkThemeAsync() => _themes.ApplyAsync("Dark");

    // ================= Help =================

    [RelayCommand]
    private void ShowAbout()
    {
        var w = new Views.AboutWindow { Owner = Application.Current.MainWindow };
        w.ShowDialog();
    }

    // ================= Internals =================

    private async Task PersistCurrentAsync()
    {
        var doc = Editor.BuildDocumentForSave(_currentUser.UserId);
        var content = Editor.DocumentContent ?? Array.Empty<byte>();
        await _documents.SaveAsync(doc, content, _currentUser.UserId);
        Editor.MarkSaved(doc);
    }

    private async Task<bool> ConfirmDiscardChangesAsync()
    {
        if (!Editor.IsDirty) return true;

        var result = MessageBox.Show(
            "В текущем документе есть несохранённые изменения.\n\n" +
            "Сохранить перед продолжением?",
            "Несохранённые изменения",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Cancel) return false;
        if (result == MessageBoxResult.Yes)
        {
            await SaveAsync();
            return !Editor.IsDirty;   // если Save отменили — не продолжаем
        }
        return true;
    }

    [RelayCommand]
    private async Task ShowHistoryAsync()
    {
        if (Editor.CurrentDocumentId is null)
        {
            MessageBox.Show(
                "Сначала сохраните документ, чтобы у него появилась история версий.",
                "История версий", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var versions = await _documents.GetVersionsAsync(Editor.CurrentDocumentId.Value);
        if (versions.Count == 0)
        {
            MessageBox.Show(
                "История версий пуста. Она появится после следующего сохранения.",
                "История версий", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new Views.VersionHistoryWindow(
            Editor.CurrentDocumentId.Value,
            _documents,
            _currentUser.UserId)
        {
            Owner = Application.Current.MainWindow
        };

        if (window.ShowDialog() == true && window.RestoredContent is not null)
        {
            Editor.LoadDocument(Editor.CurrentDocument!, window.RestoredContent);
            StatusText = "Версия восстановлена";
        }
    }

    private static DocumentFormat DetectFormat(string path)
        => Path.GetExtension(path).Equals(".rtf", StringComparison.OrdinalIgnoreCase)
            ? DocumentFormat.Rtf
            : DocumentFormat.Txt;
}