namespace EkranCeviri;

public sealed class SettingsForm : Form
{
    private readonly ComboBox _target = Combo(Languages.Targets), _source = Combo(Languages.Sources);
    private readonly Label _key = new() { AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), Margin = new(0, 6, 12, 0) };
    private readonly Button _change = Theme.Button("Değiştir");
    private Keys _chosen;
    private bool _listening;

    public SettingsForm(Settings settings, Func<Settings, bool> apply)
    {
        Text = "Ekran Çeviri – Ayarlar";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(420, 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Back;
        ForeColor = Theme.Text;
        Icon = new Icon(Resources.Open("app.ico"));

        _chosen = settings.Key;
        _key.Text = Settings.NameOf(_chosen);
        _target.SelectedItem = Languages.Targets.First(l => l.Code == settings.Target);
        _source.SelectedItem = Languages.Sources.First(l => l.Code == settings.Source);

        var save = Theme.Button("Kaydet");
        save.BackColor = Color.FromArgb(38, 104, 178);
        var cancel = Theme.Button("Vazgeç");
        cancel.Click += (_, _) => Close();
        _change.Click += (_, _) => { _listening = true; _key.Text = "Bir tuşa bas…"; _change.Enabled = false; ActiveControl = null; };
        save.Click += (_, _) =>
        {
            if (Pick(_target, Languages.Targets) is not { } target || Pick(_source, Languages.Sources) is not { } source)
            {
                MessageBox.Show(this, "Listeden bir dil seç.", Text);
                return;
            }
            if (apply(new Settings { Target = target.Code, Source = source.Code, Key = _chosen })) Close();
            else MessageBox.Show(this, $"\"{Settings.NameOf(_chosen)}\" tuşunu başka bir program kullanıyor. Başka bir tuş seç.", Text);
        };

        var keyRow = new FlowLayoutPanel { AutoSize = true, Margin = new(0) };
        keyRow.Controls.AddRange([_key, _change]);
        var buttons = new FlowLayoutPanel { AutoSize = true, Margin = new(0, 14, 0, 0) };
        buttons.Controls.AddRange([save, cancel]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new(18, 8, 18, 12) };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.Controls.AddRange([Theme.Caption("Hangi dile çevrilsin? (yazarak arayabilirsin)"), _target, Theme.Caption("Oyunun dili"), _source,
            Theme.Caption("Çeviri tuşu"), keyRow,
            new Label
            {
                AutoSize = true, MaximumSize = new(380, 0), ForeColor = Theme.Muted, Margin = new(0, 12, 0, 0),
                Text = "Ekran görüntüsü ve metinler kaydedilmez. İngilizceden Türkçeye çeviri bu bilgisayarda yapılır; diğer dillerde seçtiğin metin MyMemory servisine gönderilir.",
            }, buttons]);
        Controls.Add(layout);
    }

    private static ComboBox Combo(Language[] items)
    {
        var c = new ComboBox { Dock = DockStyle.Top, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems, BackColor = Theme.Field, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat, MaxDropDownItems = 14 };
        c.Items.AddRange(items);
        return c;
    }

    private static Language? Pick(ComboBox c, Language[] items) =>
        c.SelectedItem as Language ?? items.FirstOrDefault(l => string.Compare(l.Name, c.Text.Trim(), true, new System.Globalization.CultureInfo("tr-TR")) == 0);

    protected override bool ProcessCmdKey(ref Message m, Keys keyData)
    {
        if (!_listening) return base.ProcessCmdKey(ref m, keyData);
        var code = keyData & Keys.KeyCode;
        if (code is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin) return true; // wait for the real key
        if (code != Keys.Escape) _chosen = keyData;
        _listening = false;
        _key.Text = Settings.NameOf(_chosen);
        _change.Enabled = true;
        return true;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.DarkTitle(this); }
}
