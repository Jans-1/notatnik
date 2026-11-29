using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private sealed class NoteItem
    {
        public string Timestamp { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    private readonly string _notesPath = Path.Combine(ResolveProjectDirectory(), "notatki.md");
    private readonly List<NoteItem> _notes = new();

    public MainWindow()
    {
        InitializeComponent();
        LoadNotes();
    }

    private static string ResolveProjectDirectory()
    {
        DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "notatnik.csproj")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    private void LoadNotes()
    {
        _notes.Clear();
        if (!File.Exists(_notesPath))
        {
            RefreshList();
            return;
        }

        string raw = File.ReadAllText(_notesPath, Utf8NoBom).Replace("\r\n", "\n").Trim();
        if (string.IsNullOrEmpty(raw))
        {
            RefreshList();
            return;
        }

        string[] blocks = raw.Split("\n\n---\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (string block in blocks)
        {
            string[] lines = block.Split('\n');
            if (lines.Length == 0 || !lines[0].StartsWith("## "))
            {
                continue;
            }

            string header = lines[0][3..];
            int sep = header.IndexOf(" - ", StringComparison.Ordinal);
            string timestamp = sep >= 0 ? header[..sep].Trim() : string.Empty;
            string title = sep >= 0 ? header[(sep + 3)..].Trim() : header.Trim();
            string content = lines.Length > 1 ? string.Join("\n", lines.Skip(1)) : string.Empty;

            _notes.Add(new NoteItem
            {
                Timestamp = timestamp,
                Title = title,
                Content = content
            });
        }

        RefreshList();
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        string title = TitleBox.Text?.Trim() ?? string.Empty;
        string content = (ContentBox.Text ?? string.Empty).Replace("\r\n", "\n").TrimEnd();

        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        _notes.Insert(0, new NoteItem
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Title = string.IsNullOrWhiteSpace(title) ? "Bez tytułu" : title,
            Content = content
        });

        string serialized = string.Join(
            "\n\n---\n\n",
            _notes.Select(n => $"## {n.Timestamp} - {n.Title}\n{n.Content}"));

        File.WriteAllText(_notesPath, serialized + "\n", Utf8NoBom);

        TitleBox.Text = string.Empty;
        ContentBox.Text = string.Empty;
        RefreshList();
    }

    private void OnNoteSelected(object? sender, SelectionChangedEventArgs e)
    {
        int index = NotesList.SelectedIndex;
        if (index < 0 || index >= _notes.Count)
        {
            return;
        }

        NoteItem note = _notes[index];
        TitleBox.Text = note.Title;
        ContentBox.Text = note.Content;
    }

    private void RefreshList()
    {
        NotesList.ItemsSource = _notes
            .Select(n => $"{n.Timestamp} - {n.Title}")
            .ToArray();
    }
}
