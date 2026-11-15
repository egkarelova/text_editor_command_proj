using System;
using System.Collections.Generic;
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

namespace TextEditor.App.Views;

public partial class DocumentPickerWindow : Window
{
    public Guid? SelectedDocumentId { get; private set; }

    public DocumentPickerWindow(IReadOnlyList<Document> documents)
    {
        InitializeComponent();
        DocumentList.ItemsSource = documents;
        if (documents.Count > 0) DocumentList.SelectedIndex = 0;
    }

    private void Open_Click(object sender, RoutedEventArgs e) => Confirm();
    private void DocumentList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => Confirm();

    private void Confirm()
    {
        if (DocumentList.SelectedItem is Document doc)
        {
            SelectedDocumentId = doc.Id;
            DialogResult = true;
        }
    }
}