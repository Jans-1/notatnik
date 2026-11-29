using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private sealed class NoteItem
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    private readonly string _notesPath = Path.Combine(AppContext.BaseDirectory, "notes.json");
    private readonly List<NoteItem> _notes = new();

    public MainWindow()
    {
        InitializeComponent();
        LoadNotes();
    }

    private void LoadNotes()
    {
        if (!File.Exists(_notesPath))
        {
            return;
        }

        string json = File.ReadAllText(_notesPath);
        List<NoteItem>? loaded = JsonSerializer.Deserialize<List<NoteItem>>(json);
        if (loaded is not null)
        {
            _notes.Clear();
            _notes.AddRange(loaded);
            RefreshList();
        }
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        string title = TitleBox.Text?.Trim() ?? string.Empty;
        string content = ContentBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        _notes.Add(new NoteItem
        {
            Title = string.IsNullOrWhiteSpace(title) ? "Bez tytułu" : title,
            Content = content,
            CreatedAt = DateTime.Now
        });

        string json = JsonSerializer.Serialize(_notes, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(_notesPath, json);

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
            .Select(n => $"{n.CreatedAt:yyyy-MM-dd HH:mm} — {n.Title}")
            .ToArray();
    }
}
