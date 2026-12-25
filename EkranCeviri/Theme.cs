namespace EkranCeviri;

internal static class Theme
{
    public static readonly Color Back = Color.FromArgb(28, 30, 36), Field = Color.FromArgb(40, 43, 51), Text = Color.FromArgb(238, 238, 240),
        Muted = Color.FromArgb(160, 165, 175), Accent = Color.FromArgb(76, 160, 245), Error = Color.FromArgb(255, 150, 130);

    public static Label Caption(string text) => new() { Text = text, AutoSize = true, ForeColor = Muted, Margin = new(0, 8, 0, 3) };

    public static Button Button(string text)
    {
        var b = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Text, Padding = new(8, 2, 8, 2) };
        b.FlatAppearance.BorderColor = Color.FromArgb(80, 85, 98);
        return b;
    }
}
