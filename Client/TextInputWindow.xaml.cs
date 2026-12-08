namespace Client;

using System.Windows;

public partial class TextInputWindow : Window
{
    public string Value => ValueBox.Text.Trim();
    public TextInputWindow(string title, string initialValue = "")
    {
        InitializeComponent();
        Title = title;
        ValueBox.Text = initialValue;
        Loaded += (_, _) => { ValueBox.Focus(); ValueBox.SelectAll(); };
    }
    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Value)) { MessageBox.Show("Введите название."); return; }
        DialogResult = true;
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
