# KonsolMetin

.NET 8 ile geliştirilmiş, terminalde çalışan Türkçe bir metin düzenleyicisi. Projedeki bileşenler arasında düzenleyici durumu, klavye girdisi, metin çizimi, dosya işlemleri, arama ve geri alma yönetimi bulunur.

## Gereksinimler

- .NET 8 SDK
- Windows x64

## Çalıştırma

Proje kök dizininde:

```powershell
dotnet run --project .\KonsolMetin.csproj
```

Çalıştırılabilir Windows x64 çıktısını oluşturmak için:

```powershell
dotnet build .\KonsolMetin.csproj -c Release
```

Program terminalde çalışır. Kullanım sırasında pencerenin en az 80 sütun ve 30 satır olması önerilir.
