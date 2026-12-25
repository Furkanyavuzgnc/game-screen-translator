namespace EkranCeviri;

/// <summary>Shows the text that was read (editable), its translation and the meaning of every word.</summary>
public sealed class ResultForm : Form
{
    private readonly TranslationService _service;
    private readonly Settings _settings;
    private readonly Label _status = new() { AutoSize = true, ForeColor = Theme.Muted, Margin = new(0) };
    private readonly TextBox _source = Box(10.5f, false), _target = Box(13f, true);
    private readonly DataGridView _words = new();
    private readonly System.Windows.Forms.Timer _typing = new() { Interval = 700 };
    private CancellationTokenSource _work = new();
    private bool _filling;

    public ResultForm(TranslationService service, Settings settings)
    {
        (_service, _settings) = (service, settings);
        Text = "Ekran Çeviri";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(560, 600);
        MinimumSize = new Size(380, 400);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        BackColor = Theme.Back;
        ForeColor = Theme.Text;

        _words.Dock = DockStyle.Fill;
        _words.BackgroundColor = Theme.Field;
        _words.BorderStyle = BorderStyle.None;
        _words.GridColor = Theme.Back;
        _words.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _words.ColumnHeadersVisible = _words.RowHeadersVisible = false;
        _words.AllowUserToAddRows = _words.AllowUserToDeleteRows = _words.AllowUserToResizeRows = false;
        _words.ReadOnly = true;
        _words.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _words.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _words.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _words.DefaultCellStyle = new()
        {
            BackColor = Theme.Field, ForeColor = Theme.Text, SelectionBackColor = Theme.Field, SelectionForeColor = Theme.Text,
            WrapMode = DataGridViewTriState.True, Padding = new(6, 4, 6, 4),
        };
        _words.Columns.Add(new DataGridViewTextBoxColumn { FillWeight = 34, DefaultCellStyle = { ForeColor = Theme.Accent, SelectionForeColor = Theme.Accent } });
        _words.Columns.Add(new DataGridViewTextBoxColumn { FillWeight = 66 });

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new(14, 10, 14, 14) };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        void Row(Control c, SizeType type, float size) { layout.RowStyles.Add(new(type, size)); layout.Controls.Add(c); }
        Row(_status, SizeType.AutoSize, 0);
        Row(Theme.Caption("Okunan metin (yanlışsa düzelt, çeviri yenilenir)"), SizeType.AutoSize, 0);
        Row(_source, SizeType.Percent, 20);
        Row(Theme.Caption("Çeviri"), SizeType.AutoSize, 0);
        Row(_target, SizeType.Percent, 30);
        Row(Theme.Caption("Kelimeler"), SizeType.AutoSize, 0);
        Row(_words, SizeType.Percent, 50);
        Controls.Add(layout);

        _source.TextChanged += (_, _) => { if (!_filling) { _typing.Stop(); _typing.Start(); } };
        _typing.Tick += async (_, _) => { _typing.Stop(); await TranslateAsync(Restart()); };
    }

    private static TextBox Box(float size, bool readOnly) => new()
    {
        Multiline = true, Dock = DockStyle.Fill, ReadOnly = readOnly, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None,
        BackColor = Theme.Field, ForeColor = Theme.Text, Font = new Font("Segoe UI", size), Margin = new(0),
    };

    private CancellationToken Restart()
    {
        _work.Cancel();
        _work = new CancellationTokenSource();
        return _work.Token;
    }

    public async Task ReadAndTranslateAsync(ScreenReader reader, Bitmap picture)
    {
        using (picture)
        {
            var ct = Restart();
            _typing.Stop();
            Fill(""); _target.Text = ""; _words.Rows.Clear();
            Say("Yazı okunuyor…");
            try
            {
                Fill(await reader.ReadAsync(picture, ct));
                if (_source.TextLength == 0) { Say("Yazı bulunamadı. Alanı biraz daha geniş seçmeyi dene.", true); return; }
            }
            catch (OperationCanceledException) { return; }
            catch (Exception e) { if (!IsDisposed) Say("Yazı okunamadı: " + e.Message, true); return; }
            await TranslateAsync(ct);
        }
    }

    private async Task TranslateAsync(CancellationToken ct)
    {
        var text = _source.Text.ReplaceLineEndings("\n").Trim();
        _target.Text = ""; _words.Rows.Clear();
        if (text.Length == 0) { Say(""); return; }
        Say("Çevriliyor…");
        try
        {
            var t = await _service.TranslateAsync(text, _settings.Source, _settings.Target, ct);
            ct.ThrowIfCancellationRequested();
            _target.Text = t.Text.ReplaceLineEndings();
            var status = $"{Languages.NameOf(t.Source)} → {Languages.NameOf(_settings.Target)}   •   {(t.Online ? "internette çevrildi (MyMemory)" : "bu bilgisayarda çevrildi")}";
            Say(status);
            await foreach (var w in _service.WordsAsync(text, t, _settings.Target, ct))
            {
                ct.ThrowIfCancellationRequested();
                _words.Rows.Add(w.Word, w.Meaning);
            }
        }
        catch (OperationCanceledException) { }
        catch (TranslationException e) { if (!ct.IsCancellationRequested) Say(e.Message, true); }
        catch (Exception e) { if (!ct.IsCancellationRequested) Say("Çevrilemedi: " + e.Message, true); }
    }

    private void Fill(string text) { _filling = true; _source.Text = text.ReplaceLineEndings(); _filling = false; }

    private void Say(string text, bool error = false)
    {
        _status.MaximumSize = new(ClientSize.Width - Padding.Horizontal - 40, 0);
        _status.ForeColor = error ? Theme.Error : Theme.Muted;
        _status.Text = text;
    }

    /// <summary>Places the window next to the selection without covering it when there is room.</summary>
    public void PlaceBeside(Rectangle selection, Rectangle screen)
    {
        const int gap = 12;
        int x = Math.Clamp(selection.Left, screen.Left, Math.Max(screen.Left, screen.Right - Width));
        int y = Math.Clamp(selection.Top, screen.Top, Math.Max(screen.Top, screen.Bottom - Height));
        if (selection.Bottom + gap + Height <= screen.Bottom) y = selection.Bottom + gap;
        else if (selection.Top - gap - Height >= screen.Top) y = selection.Top - gap - Height;
        else if (selection.Right + gap + Width <= screen.Right) x = selection.Right + gap;
        else if (selection.Left - gap - Width >= screen.Left) x = selection.Left - gap - Width;
        else y = selection.Top - screen.Top > screen.Bottom - selection.Bottom ? screen.Top : Math.Max(screen.Top, screen.Bottom - Height);
        Location = new(x, y);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.DarkTitle(this); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); }
        base.OnKeyDown(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _work.Cancel();
        _typing.Dispose();
        base.OnFormClosed(e);
    }
}
