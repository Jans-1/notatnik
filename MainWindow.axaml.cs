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

        string raw = File.ReadAllText(_notesPath, Utf8NoBom).Replace("\r\n", "\n");
        string[] lines = raw.Split('\n');

        NoteItem? current = null;
        List<string> bodyLines = new();

        void FlushCurrent()
        {
            if (current is null)
            {
                return;
            }

            while (bodyLines.Count > 0 && string.IsNullOrEmpty(bodyLines[^1]))
            {
                bodyLines.RemoveAt(bodyLines.Count - 1);
            }

            current.Content = string.Join("\n", bodyLines);
            _notes.Add(current);
            bodyLines.Clear();
        }

        foreach (string line in lines)
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                FlushCurrent();

                string header = line[3..];
                string[] parts = header.Split(" — ", 2, StringSplitOptions.None);
                current = new NoteItem
                {
                    Timestamp = parts.Length == 2 ? parts[0].Trim() : string.Empty,
                    Title = parts.Length == 2 ? parts[1].Trim() : header.Trim()
                };
            }
            else if (current is not null)
            {
                bodyLines.Add(line);
            }
        }

        FlushCurrent();
        RefreshList();
    }

    private static string FormatNotes(IEnumerable<NoteItem> notes)
    {
        return string.Join(
            "\n\n",
            notes.Select(n => string.IsNullOrEmpty(n.Content)
                ? $"## {n.Timestamp} — {n.Title}"
                : $"## {n.Timestamp} — {n.Title}\n{n.Content}")) + "\n";
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        string title = TitleBox.Text?.Trim() ?? string.Empty;
        string content = (ContentBox.Text ?? string.Empty).Replace("\r\n", "\n").TrimEnd();

        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        LoadNotes();

        _notes.Insert(0, new NoteItem
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            Title = string.IsNullOrWhiteSpace(title) ? "Bez tytułu" : title,
            Content = content
        });

        string output = FormatNotes(_notes);
        try
        {
            File.WriteAllText(_notesPath, output, Utf8NoBom);
            StatusText.Text = "Zapisano";
            TitleBox.Text = string.Empty;
            ContentBox.Text = string.Empty;
            RefreshList();
        }
        catch (Exception ex)
        {
            _notes.RemoveAt(0);
            StatusText.Text = $"Nie udało się zapisać: {ex.Message}";
        }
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
            .Select(n => $"{n.Timestamp} — {n.Title}")
            .ToArray();
    }
}
