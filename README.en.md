[Türkçe](README.md) | **English**

# Ekran Çeviri (Screen Translator)

Reads text from your game screen and translates it, with the meaning of each word listed below. No installation, account or payment.

![Translation window](docs/ornek.png)

The program's menus are in Turkish. This guide gives the English meaning of every button you need.

## Install

You need Windows 10 or 11 (64-bit) and nothing else.

1. Open the [download page](../../releases/latest) and download **EkranCeviri.exe** (about 93 MB).
2. Put it in any folder and double-click it.
3. Windows may show "Windows protected your PC", because the program has no paid publisher signature. If you downloaded it from this page, you can open it with **More info → Run anyway**.
4. A blue **Ç** icon appears next to the clock. If you can't see it, click the **^** arrow.

The program does not start with Windows. Open it yourself before you play.

## First-time setup

The program translates into Turkish by default. To change that:

1. Right-click the **Ç** icon and choose **Ayarlar…** (Settings).
2. Pick your language in the first box. Language names are in Turkish: English is **İngilizce**, German is **Almanca**, French is **Fransızca**, Spanish is **İspanyolca**.
3. Click **Kaydet** (Save).

![Settings window](docs/ayarlar.png)

| In the window | Meaning |
|---|---|
| Hangi dile çevrilsin? | Translate into |
| Oyunun dili | Language of the game |
| Otomatik algıla | Detect automatically |
| Çeviri tuşu | Translation key |
| Değiştir | Change: click it, then press the key you want |
| Kaydet / Vazgeç | Save / Cancel |

## Use

1. In the game, press the key to the left of <kbd>1</kbd> (<kbd>"</kbd> on Turkish keyboards, usually <kbd>`</kbd> on US keyboards). The screen freezes.
2. Drag a rectangle around the text with the mouse.
3. Read the translation (**Çeviri**) and the words (**Kelimeler**).
4. Press <kbd>Esc</kbd> to return to the game.

If the text was read wrongly, correct it in the **Okunan metin** (text read) box. The translation updates by itself.

> Only the picture freezes; the game keeps running behind it. Pause the game first in action scenes.

Right-click menu of the **Ç** icon:

| Item | Meaning |
|---|---|
| Şimdi çevir | Translate now |
| Duraklat | Pause |
| Ayarlar… | Settings |
| Çıkış | Exit |

While the program is running, the translation key does not type anything elsewhere. Choose **Duraklat** when you need the key.

## Languages

| Translation | Where it happens | Limit |
|---|---|---|
| English → Turkish | On your computer, offline | None |
| All others | Online, through MyMemory | 5,000 characters a day |

The program can only read languages written in the Latin alphabet from the screen, such as English, German, French and Spanish. It can translate into Russian, Arabic, Japanese and others, but cannot read them from the screen.

Translation is automatic. Idioms and some word meanings can be wrong.

## Troubleshooting

| Problem | Solution |
|---|---|
| The screen is black | Choose "Borderless window" in the game's display settings. |
| The key does nothing | Check that the **Ç** icon is next to the clock and **Duraklat** is not ticked. Otherwise choose another key. |
| The game runs as administrator and the key does nothing | Right-click EkranCeviri.exe and run it as administrator too. |
| "Yazı bulunamadı" (no text found) | Select a slightly larger area. |
| Online translation does not arrive | Check your internet connection. If the daily limit is used up, try the next day. |

Check the rules of competitive online games before using it there; some may not allow programs that work with the screen.

## Privacy

- Screenshots and text are never written to disk.
- For English → Turkish, the text never leaves your computer.
- For other languages, the text you select (not the picture) is sent to [MyMemory](https://mymemory.translated.net/).
- Only the settings (`%APPDATA%\EkranCeviri`) and the program's own runtime files (`%TEMP%\.net\EkranCeviri`) are written to disk.

To remove the program, choose **Çıkış**, then delete the exe and those two folders.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run this in the project folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\yayinla.ps1
```

Result: `yayin\EkranCeviri.exe`

## License

[GPL-3.0](LICENSE). Models, dictionary and libraries used: [THIRD-PARTY.md](THIRD-PARTY.md)
