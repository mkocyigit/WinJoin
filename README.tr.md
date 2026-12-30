# WinJoin

[English](README.md) | **Türkçe**

WinJoin, Windows'ta seçtiğiniz pencereleri birleştirir: birini taşıdığınızda diğerleri de aralarındaki mesafeyi koruyarak gelir.

<img src="docs/screenshot.png" width="480" alt="WinJoin ana penceresi: masaüstü haritasında birleşik iki pencere ve açık pencere listesi">

## Özellikler

- İki veya daha fazla pencereyi birleştirme; aynı anda birden çok grup
- Yan yana veya alt alta dizme, ya da mevcut yerleşimi koruma (Serbest)
- Dizilen pencerelerin arasındaki mesafeyi piksel olarak seçme (0–200)
- Birlikte küçültme ve geri açma (kapatılabilir)
- Birine tıklayınca hepsini öne getirme (kapatılabilir)
- Pencere kapanınca gruptan otomatik çıkarma
- Pencerelerin yerini ve bağlantılarını gösteren canlı masaüstü haritası
- Sistem, açık ve koyu tema

Bir pencereyi yeniden boyutlandırmak diğerlerini oynatmaz; "Yan yana" veya "Alt alta" seçiliyse pencereler aynı boşlukla yeniden dizilir.

## Kullanım

1. Listeden en az iki pencere seçin.
2. **Birleştir**'e basın.
3. Pencerelerden birini taşıyın. Bağlantıyı çözmek için **Ayır**'a basın.

Yönetici olarak çalışan pencereleri birleştirmek için WinJoin'i de yönetici olarak başlatın. WinJoin'i kapattığınızda program ve bütün bağlantılar sonlanır; arka planda çalışmaya devam etmez.

Ayarlar `%AppData%\WinJoin\settings.json` dosyasında saklanır. WinJoin ağ bağlantısı kurmaz.

## Derleme

Windows 10 veya sonrası ile .NET 11 SDK veya daha yenisi gerekir.

```
dotnet run
```

Hedef bilgisayarda .NET kurulumu gerektirmeyen tek dosyalık sürüm:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Klasörler

| Klasör | İçerik |
|---|---|
| `Forms/` | Ana pencere |
| `Classes/` | Eşitleme motoru (`LinkEngine`), grup ve pencere sınıfları, ayarlar |
| `Controls/` | Canlı masaüstü haritası (`LayoutMap`) |
| `Modules/` | Win32 çağrıları (`Native`) ve açık pencere listesi (`WindowCatalog`) |
| `Themes/` | Renk paletleri ve denetim stilleri |
| `Assets/` | Uygulama simgesi |

## Katkı

[CONTRIBUTING.md](CONTRIBUTING.md) dosyasına bakın.

## Lisans

[MIT Lisansı](LICENSE) ile ücretsiz ve açık kaynaktır.
