**Türkçe** | [English](README.en.md)

# Ekran Çeviri

Oyundaki yazıyı ekrandan okuyup çevirir, altında da kelimelerin anlamlarını tek tek gösterir. Kurulum, hesap ve ücret yok.

![Çeviri penceresi](docs/ornek.png)

## Kurulum

Windows 10 veya 11 (64 bit) yeterli. Başka bir şey kurman gerekmez.

1. [İndirme sayfasını](../../releases/latest) aç ve **EkranCeviri.exe** dosyasını indir (yaklaşık 93 MB).
2. Dosyayı istediğin klasöre koy ve çift tıkla.
3. Windows "Bilgisayarınızı korudu" uyarısı gösterebilir, çünkü programın ücretli bir yayıncı imzası yok. Dosyayı bu sayfadan indirdiysen **Ek bilgi → Yine de çalıştır** ile açabilirsin.
4. Saatin yanında mavi **Ç** simgesi çıkar. Göremiyorsan **^** okuna bas.

Program Windows ile birlikte açılmaz. Oynamadan önce sen açarsın.

## Kullanım

1. Oyunda <kbd>"</kbd> tuşuna bas (<kbd>1</kbd> tuşunun solundaki tuş). Ekran donar.
2. Yazıyı fareyle dikdörtgen içine al.
3. Çeviriyi ve kelimeleri oku.
4. <kbd>Esc</kbd> ile oyuna dön.

Yazı yanlış okunduysa **Okunan metin** kutusunda düzelt; çeviri kendiliğinden yenilenir.

> Donan şey ekrandaki görüntüdür, oyun arkada çalışmaya devam eder. Hareketli sahnelerde önce oyunu duraklat.

## Ayarlar

**Ç** simgesine sağ tıkla ve **Ayarlar…** seç.

![Ayarlar penceresi](docs/ayarlar.png)

- **Hangi dile çevrilsin?** Çevirinin dili.
- **Oyunun dili:** Genelde "Otomatik algıla" yeterli. Dil yanlış algılanırsa buradan seç.
- **Çeviri tuşu:** **Değiştir**'e bas, sonra kullanmak istediğin tuşa bas.

Bitince **Kaydet**'e bas.

Program açıkken çeviri tuşu başka yerde yazı yazmaz. Tuşa ihtiyacın olduğunda sağ tık menüsünden **Duraklat**'ı seç. Kapatmak için **Çıkış**'ı seç.

## Diller

| Çeviri | Nerede yapılır | Sınır |
|---|---|---|
| İngilizce → Türkçe | Bilgisayarında, internetsiz | Yok |
| Diğer diller | İnternette, MyMemory servisinde | Günde 5.000 karakter |

Program ekrandan yalnızca Latin harfli dilleri okur: İngilizce, Almanca, Fransızca, İspanyolca gibi. Rusça, Arapça, Japonca gibi dillere çevirebilir ama bu yazıları ekrandan okuyamaz.

Çeviri otomatiktir. Deyimler ve bazı kelime anlamları yanlış çıkabilir.

## Sorun çözme

| Sorun | Çözüm |
|---|---|
| Ekran siyah çıkıyor | Oyunun görüntü ayarından "Kenarlıksız pencere" modunu seç. |
| Tuş çalışmıyor | Saatin yanında **Ç** simgesi var mı bak, **Duraklat** işaretliyse kaldır. Olmazsa başka bir tuş seç. |
| Oyun yönetici olarak çalışıyor ve tuş çalışmıyor | EkranCeviri.exe dosyasını da sağ tıklayıp yönetici olarak çalıştır. |
| Yazı bulunamadı | Alanı biraz daha geniş seç. |
| İngilizce dışında çeviri gelmiyor | İnternetini kontrol et. Günlük sınır dolduysa ertesi gün dene. |

Çevrimiçi rekabetçi oyunlarda kullanmadan önce oyunun kurallarına bak; ekranla çalışan programlara izin vermeyebilir.

## Gizlilik

- Ekran görüntüsü ve metin diske yazılmaz.
- İngilizce → Türkçe çeviride metin bilgisayarından çıkmaz.
- Diğer dillerde seçtiğin metin (görüntü değil) [MyMemory](https://mymemory.translated.net/) servisine gönderilir.
- Diske yalnızca ayarlar (`%APPDATA%\EkranCeviri`) ve programın kendi çalışma dosyaları (`%TEMP%\.net\EkranCeviri`) yazılır.

Programı kaldırmak için **Çıkış**'a bas, exe dosyasını ve bu iki klasörü sil.

## Kaynak koddan derleme

[.NET 10 SDK](https://dotnet.microsoft.com/download) kur, sonra proje klasöründe çalıştır:

```powershell
powershell -ExecutionPolicy Bypass -File .\yayinla.ps1
```

Sonuç: `yayin\EkranCeviri.exe`

## Lisans

[GPL-3.0](LICENSE). Kullanılan modeller, sözlük ve kütüphaneler: [THIRD-PARTY.md](THIRD-PARTY.md)
