using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

using TextEditor.Core.Models;
using TextEditor.Core.Services;

namespace TextEditor.App.Views;

public partial class VersionHistoryWindow : Window
{
    private readonly Guid _documentId;
    private readonly IDocumentService _service;
    private readonly Guid _userId;

    public byte[]? RestoredContent { get; private set; }

    public VersionHistoryWindow(Guid documentId, IDocumentService service, Guid userId)
    {
        InitializeComponent();
        _documentId = documentId;
        _service = service;
        _userId = userId;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        var versions = await _service.GetVersionsAsync(_documentId);
        VersionList.ItemsSource = versions;
        if (versions.Count > 0) VersionList.SelectedIndex = 0;
    }

    private async void VersionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (VersionList.SelectedItem is not DocumentVersion v)
        {
            RestoreButton.IsEnabled = false;
            return;
        }

        try
        {
            var content = await _service.GetVersionContentAsync(v.Id);
            var doc = new FlowDocument();
            if (content is { Length: > 0 })
            {
                using var ms = new MemoryStream(content);
                var range = new TextRange(doc.ContentStart, doc.ContentEnd);
                range.Load(ms, DataFormats.XamlPackage);
            }
            PreviewBox.Document = doc;
            RestoreButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить версию: {ex.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            RestoreButton.IsEnabled = false;
        }
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (VersionList.SelectedItem is not DocumentVersion v) return;

        var result = MessageBox.Show(
            $"Восстановить версию {v.VersionNumber} от {v.CreatedAt:dd.MM.yyyy HH:mm}?\n\n" +
            "Текущее содержимое будет сохранено как новая версия, чтобы восстановление можно было отменить.",
            "Восстановление версии",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            var restored = await _service.RestoreVersionAsync(_documentId, v.Id, _userId);
            if (restored is null)
            {
                MessageBox.Show("Не удалось восстановить версию.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            RestoredContent = restored;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось восстановить версию: {ex.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}