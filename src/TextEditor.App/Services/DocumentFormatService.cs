using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;

using TextEditor.Core.Models;
using TextEditor.Core.Services;

namespace TextEditor.App.Services;

public sealed class DocumentFormatService : IDocumentFormatService
{
    public Task<byte[]> ImportAsync(string filePath, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл не найден.", filePath);

            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            var inFormat = ext switch
            {
                ".rtf" => DataFormats.Rtf,
                ".txt" => DataFormats.Text,
                _ => throw new NotSupportedException(
                    $"Неподдерживаемое расширение файла: «{ext}». Ожидается .rtf или .txt.")
            };

            var doc = new FlowDocument();
            using (var fs = File.OpenRead(filePath))
            {
                var range = new TextRange(doc.ContentStart, doc.ContentEnd);
                range.Load(fs, inFormat);
            }

            using var ms = new MemoryStream();
            var xamlRange = new TextRange(doc.ContentStart, doc.ContentEnd);
            xamlRange.Save(ms, DataFormats.XamlPackage);
            return ms.ToArray();
        }, ct);
    }

    public Task ExportAsync(
        byte[] xamlPackage,
        string filePath,
        DocumentFormat format,
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var doc = new FlowDocument();
            if (xamlPackage is { Length: > 0 })
            {
                using var input = new MemoryStream(xamlPackage);
                var range = new TextRange(doc.ContentStart, doc.ContentEnd);
                range.Load(input, DataFormats.XamlPackage);
            }

            string outFormat;
            if (format == DocumentFormat.Rtf)
            {
                outFormat = DataFormats.Rtf;
            }
            else // .txt
            {
                if (doc.ContainsImages())
                {
                    throw new InvalidOperationException(
                        "Документ содержит изображения и не может быть сохранён как .txt. " +
                        "Выберите .rtf или удалите изображения.");
                }
                outFormat = DataFormats.Text;
            }

            using var fs = File.Create(filePath);
            var outRange = new TextRange(doc.ContentStart, doc.ContentEnd);
            outRange.Save(fs, outFormat);
        }, ct);
    }
}