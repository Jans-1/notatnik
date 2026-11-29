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
        public string Id { get; set; } = string.Empty;
        public string CreatedAt { get; set; } = string.Empty;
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
        string[] sections = raw.Split("\n---\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (string section in sections)
        {
            List<string> lines = section
                .Split('\n')
                .SkipWhile(l => string.IsNullOrWhiteSpace(l) || l.StartsWith("# ", StringComparison.Ordinal))
                .ToList();

            if (lines.Count == 0 || !lines[0].StartsWith("## ", StringComparison.Ordinal))
            {
                continue;
            }

            string title = lines[0][3..].Trim();
            string createdAt = string.Empty;
            string id = string.Empty;
            int bodyStart = 1;

            for (int i = 1; i < lines.Count; i++)
            {
                if (lines[i].StartsWith("- **Data:** ", StringComparison.Ordinal))
                {
                    createdAt = lines[i]["- **Data:** ".Length..].Trim();
                    bodyStart = i + 1;
                }
                else if (lines[i].StartsWith("- **ID:** ", StringComparison.Ordinal))
                {
                    id = lines[i]["- **ID:** ".Length..].Trim();
                    bodyStart = i + 1;
                }
                else if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    bodyStart = i + 1;
                    break;
                }
            }

            string content = string.Join("\n", lines.Skip(bodyStart)).TrimEnd();
            _notes.Add(new NoteItem
            {
                Id = id,
                CreatedAt = createdAt,
                Title = title,
                Content = content
            });
        }

        RefreshList();
    }

    private static string FormatNotes(IEnumerable<NoteItem> notes)
    {
        StringBuilder sb = new();
        sb.AppendLine("# Moje notatki");
        sb.AppendLine();

        bool first = true;
        foreach (NoteItem note in notes)
        {
            if (!first)
            {
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }

            sb.AppendLine($"## {note.Title}");
            sb.AppendLine($"- **Data:** {note.CreatedAt}");
            sb.AppendLine($"- **ID:** {note.Id}");
            sb.AppendLine();
            sb.AppendLine(note.Content);
            first = false;
        }

        return sb.ToString();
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
            Id = $"N-{_notes.Count + 1:000}",
            CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            Title = string.IsNullOrWhiteSpace(title) ? "Bez tytułu" : title,
            Content = content
        });

        File.WriteAllText(_notesPath, FormatNotes(_notes), Utf8NoBom);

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
            .Select(n => $"{n.CreatedAt} — {n.Title}")
            .ToArray();
    }
}
