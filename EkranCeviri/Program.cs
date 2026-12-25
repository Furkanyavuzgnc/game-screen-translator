using System.Drawing.Imaging;

namespace EkranCeviri;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var single = new Mutex(true, "EkranCeviri.SingleInstance", out bool first);
        ApplicationConfiguration.Initialize();
        if (!first)
        {
            MessageBox.Show("Ekran Çeviri zaten açık. Saatin yanındaki simgeye bak.", "Ekran Çeviri");
            return;
        }
        Application.Run(new TrayApp());
    }
}

/// <summary>Lives next to the clock, listens for the shortcut and opens the selection screen.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private sealed record Engines(ScreenReader Reader, TranslationService Service);

    private sealed class HotkeyWindow : NativeWindow
    {
        public event Action? Pressed;
        public HotkeyWindow() => CreateHandle(new CreateParams());
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WmHotkey) Pressed?.Invoke();
            base.WndProc(ref m);
        }
    }

    private readonly NotifyIcon _tray;
    private readonly HotkeyWindow _window = new();
    private readonly ToolStripMenuItem _pause = new("Duraklat") { CheckOnClick = true };
    private readonly Task<Engines> _engines;
    private Settings _settings = Settings.Load();
    private SelectionForm? _selection;
    private SettingsForm? _settingsForm;

    public TrayApp()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Şimdi çevir", null, async (_, _) => { await Task.Delay(250); Capture(); });
        menu.Items.Add(_pause);
        menu.Items.Add("Ayarlar…", null, (_, _) => OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (_, _) => ExitThread());
        _tray = new NotifyIcon { Icon = new Icon(Resources.Open("app.ico"), SystemInformation.SmallIconSize), ContextMenuStrip = menu, Visible = true };
        _tray.DoubleClick += (_, _) => OpenSettings();
        _pause.CheckedChanged += (_, _) => { if (_pause.Checked) Unlisten(); else if (!Listen(_settings.Key)) KeyTaken(); Describe(); };
        _window.Pressed += Capture;

        _engines = Task.Run(() => new Engines(new ScreenReader(), new TranslationService(
            new MarianTranslator(Resources.Read("model.entr.intgemm.alphas.bin"), Resources.Read("vocab.entr.spm")),
            new EnglishDictionary(Resources.Open("en-tr.tsv.gz")), new MyMemoryClient())));

        Describe();
        if (Listen(_settings.Key)) Notify($"Hazır. Oyunda {Settings.NameOf(_settings.Key)} tuşuna bas.");
        else KeyTaken();
    }

    private void Describe() => _tray.Text = _pause.Checked ? "Ekran Çeviri (duraklatıldı)" : $"Ekran Çeviri – tuş: {Settings.NameOf(_settings.Key)}";
    private void Notify(string text) => _tray.ShowBalloonTip(4000, "Ekran Çeviri", text, ToolTipIcon.None);
    private void KeyTaken() => Notify($"{Settings.NameOf(_settings.Key)} tuşunu başka bir program kullanıyor. Ayarlardan başka bir tuş seç.");

    private bool Listen(Keys key)
    {
        uint modifiers = (key.HasFlag(Keys.Alt) ? 1u : 0) | (key.HasFlag(Keys.Control) ? 2u : 0) | (key.HasFlag(Keys.Shift) ? 4u : 0);
        Unlisten();
        return Native.RegisterHotKey(_window.Handle, 1, modifiers | Native.NoRepeat, (uint)(key & Keys.KeyCode));
    }

    private void Unlisten() => Native.UnregisterHotKey(_window.Handle, 1);

    private void Capture()
    {
        if (_selection != null || _settingsForm != null) return;
        var game = Native.GetForegroundWindow();
        var screen = game != IntPtr.Zero ? Screen.FromHandle(game) : Screen.FromPoint(Cursor.Position);
        var bounds = screen.Bounds;
        var picture = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
        try { using var g = Graphics.FromImage(picture); g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size); }
        catch (System.ComponentModel.Win32Exception) { picture.Dispose(); Notify("Ekran görüntüsü alınamadı."); return; }

        ResultForm? result = null;
        var selection = _selection = new SelectionForm(picture, bounds);
        selection.Selected += async area =>
        {
            var crop = selection.Crop(area);
            Engines engines;
            try { engines = await _engines; }
            catch (Exception e) { crop.Dispose(); selection.Close(); Notify("Program parçaları yüklenemedi: " + e.Message); return; }
            if (selection.IsDisposed) { crop.Dispose(); return; }
            if (result == null)
            {
                result = new ResultForm(engines.Service, _settings);
                // Closing the result returns to the game. Deferred, because closing the owner also closes this window.
                result.FormClosed += (_, _) => { if (selection.IsHandleCreated) selection.BeginInvoke(selection.Close); };
            }
            if (!result.Visible) result.Show(selection);
            area.Offset(bounds.Location);
            result.PlaceBeside(area, screen.WorkingArea);
            await result.ReadAndTranslateAsync(engines.Reader, crop);
        };
        selection.FormClosed += (_, _) =>
        {
            _selection = null;
            if (game != IntPtr.Zero) Native.SetForegroundWindow(game);
        };
        selection.Show();
    }

    private void OpenSettings()
    {
        if (_settingsForm != null) { _settingsForm.Activate(); return; }
        if (_selection != null) return;
        Unlisten(); // so that the current key can be pressed while choosing a new one
        _settingsForm = new SettingsForm(_settings, changed =>
        {
            if (!Listen(changed.Key)) return false;
            Unlisten();
            _settings = changed;
            try { changed.Save(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Notify("Ayarlar kaydedilemedi: " + e.Message); }
            return true;
        });
        _settingsForm.FormClosed += (_, _) =>
        {
            _settingsForm = null;
            if (!_pause.Checked && !Listen(_settings.Key)) KeyTaken();
            Describe();
        };
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    protected override void ExitThreadCore()
    {
        Unlisten();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
