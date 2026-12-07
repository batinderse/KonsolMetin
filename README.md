# KonsolMetin (Mini Notepad++)

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=flat&logo=windows&logoColor=white)

.NET 8 ve C# ile geliştirilmiş, terminal üzerinde çalışan Türkçe bir metin düzenleyicisi. Harici bir TUI kütüphanesi kullanmadan doğrudan konsol tamponu üzerinde çizim, klavye işleme, arama ve geri alma mekanizmalarını uygular.

## Özellikler ve Mimari

Uygulama modüler bir yapıya sahiptir:

- **Düzenleyici Çekirdeği (`EditorCore`):** Metin tamponu, imleç konumu ve düzenleme işlemleri
- **Özel Ekran Çizici (`Renderer`):** Konsol penceresinde satır numaraları, metin alanı ve durum çubuğu çizimi
- **Klavye Girdi İşleyici (`InputHandler`):** Kısayollar ve özel tuş kombinasyonlarının yönetimi (`Ctrl+C` dahil ham girdi desteği)
- **Geri Alma Yığını (`UndoStack`):** Yapılan düzenlemeleri adım adım geri alma desteği
- **Arama Motoru (`SearchEngine`):** Metin içi arama ve eşleşme vurgulama
- **Dosya Yöneticisi (`FileManager`):** UTF-8 ve `tr-TR` kültürüyle dosya açma ve kaydetme

## Gereksinimler

- .NET 8 SDK
- Windows x64 (önerilen minimum terminal boyutu: 80 sütun x 30 satır)

## Çalıştırma

Proje kök dizininde:

```powershell
dotnet run --project .\KonsolMetin.csproj
```

Release derlemesi oluşturmak için:

```powershell
dotnet build .\KonsolMetin.csproj -c Release
```
