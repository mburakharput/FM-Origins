<p align="center">
  <img src="src/FMOrigins/Assets/app-logo.png" alt="FM Origins Logo" width="96" height="96" />
</p>

<h1 align="center">FM Origins</h1>

<p align="center">
  <strong>Windows için .NET 8 ve Avalonia UI ile geliştirilmiş Football Manager 26 / 27 çift vatandaşlık, köken keşfi ve millî takım uygunluğu yönetim uygulaması.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
  <img src="https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white" alt="C# 12" />
  <img src="https://img.shields.io/badge/Avalonia%20UI-11-8B44AC" alt="Avalonia UI 11" />
  <img src="https://img.shields.io/badge/SQLite-003B57?logo=sqlite&logoColor=white" alt="SQLite" />
  <img src="https://img.shields.io/badge/Platform-Windows%20x64-0078D6?logo=windows&logoColor=white" alt="Windows x64" />
  <img src="https://img.shields.io/badge/License-MIT-indigo" alt="MIT License" />
</p>

<p align="center">
  <a href="README.md"><strong>Türkçe</strong></a> · <a href="README.en.md">English</a>
</p>

---

**Kaynak sürüm:** `1.8.0` (`Directory.Build.props`)  
**Platform:** Windows x64, .NET 8, Avalonia UI 11  
**Uygulama adı:** FM Origins *(eski adıyla FM Köken Editörü)*  
**Kaynak depo:** https://github.com/mburakharput/FM-Origins  

---

## Öne Çıkan Özellikler

- **Modern Çift Tema & Çoklu Sürüm (`FM26` / `FM27`) Arayüzü:** Koyu / Açık tema ve **`FM26` / `FM27`** hedef sürüm seçici (ikisi de kalıcı olarak kaydedilir), responsive düzen, sürüklenebilir yan panel ve **Epic Games / Steam / Game Pass** platform logolu seçim (**Epic Games** varsayılan).
- **Geniş İçe Aktarma & Sürükle-Bırak:** `.csv`, **FM Genie Scout `.txt` / `.html`**, `.xml` ve `.sqlite3` dosyalarını otomatik kodlama algılama (`UTF-8`, `UTF-16 LE/BE`, `Windows-1254`) ile içe alır.
- **161k+ Oyuncu İçin Hızlı Arama & Sayfalama:** Normalleştirilmiş SQLite indeksleri (`name_norm`, `nations_norm`, `caps`, `is_regen`), **`×`** temizleme düğmesi, **`Ctrl+F`** / **`Esc`** / **`Ctrl+C`** kısayolları ve **`← Önceki` / `Sonraki →`** sayfalama.
- **Akıllı Köken Tespiti & Çoklu Kaynak Taraması:** İsim/soyadı kalıplarından olası eksik 2. vatandaşlık adaylarını (ör. *Ahmet Aslan · Avusturya → Türkiye*) otomatik işaretler; **Wikidata**, **EN/TR Wikipedia** ve yedek **Transfermarkt** taraması ile 7 günlük SQLite önbelleği sunar.
- **Özel Filtreler, Gerçek Bayraklar & Yüz Paketi:** **`Millî takım seçebilir`** (çift/çoklu uyruk + 0 maç), **`Gerçek / Yapay (Newgen)`** filtresi, tüm veritabanını kapsayan ülke filtresi, **200+ ülke bayrağı** (`FlagService`) ve tam çözünürlüklü **`sortitoutsi` yüz paketi** (`FacepackService`).
- **Tek Tıkla Toplu Onay & Millî Takım Dönüşü:** `Adayları Toplu Onayla` (otomatik yedekli) ve millî takımı bırakmış oyuncular için **`Millî takım dönüşü`** (`retired_from_international = false`, `clear_international_caps_lock = true`).
- **FM26 / FM27 Dışa Aktarım & Canlı Yardımcı:** Pre-Game Editor `.xml` (`Editor Data'ya Kaydet`, seçili sürüme göre `Football Manager 26` / `27` klasörü ve `game_version`), `.json` plan, Excel uyumlu `.csv`, kuyruk içi arama ve oyun açıkken üstte sabit duran **Canlı Uygulama Yardımcısı**. *(FM27 henüz yayımlanmadığı için çıkışta yalnızca XML sayısal sürüm kodu doğrulanacaktır.)*

---

## Kullanım Notu (Türkçe / Uluslararası Karakterler)

- **FM Genie Scout 26g** dışa aktarımlarını varsayılan olarak Windows ANSI (`Windows-1254`) kod sayfasında yazdığı için `Ș`, `Ə`, `Þ` gibi harfleri `?` olarak kaydedebilir.
- Tüm dillerde eksiksiz dışa aktarma için Windows'ta **`Denetim Masası → Saat ve Bölge → Bölge → Yönetimsel → Sistem yerel ayarını değiştir → Beta: Dünya çapında dil desteği için Unicode UTF-8 kullan`** ayarını açıp bilgisayarınızı yeniden başlatabilirsiniz.

---

## Geliştirme & Windows Derleme

> **Gereksinimler:** Windows x64, `.NET 8 SDK`. *(Kurulum paketi için isteğe bağlı Inno Setup 6.)*

```powershell
git clone https://github.com/mburakharput/FM-Origins.git
cd FM-Origins

# Bağımlılıkları geri yükleyin ve testleri çalıştırın
dotnet restore FMOrigins.sln
dotnet test FMOrigins.sln

# Uygulamayı geliştirme modunda başlatın
dotnet run --project src\FMOrigins\FMOrigins.csproj

# Tek dosya Release EXE (Windows x64) + test + SHA256 üretin
powershell -ExecutionPolicy Bypass -File .\build-windows.ps1 -Version "1.8.0"
```

---

## Proje Yapısı

```text
FM-Origins/
├── src/FMOrigins/          # .NET 8 + Avalonia UI 11 masaüstü uygulaması
│   ├── Assets/                  # Uygulama logosu ve çok çözünürlüklü simge
│   ├── Models/                  # Oyuncu, kanıt, inceleme ve platform modelleri
│   ├── Services/                # CSV/TXT/HTML, SQLite, Wikidata/Transfermarkt, FM26 köprüsü, bayrak & yüz paketi
│   ├── ViewModels/              # MVVM görünüm modelleri
│   └── Views/                   # Ana pencere ve yardımcı diyaloglar
├── tests/FMOrigins.Tests/  # xUnit birim testleri (11/11)
├── installer/                   # Inno Setup Windows kurulum betiği
├── scripts/                     # Windows x64 yayın betiği
├── .github/workflows/           # CI ve sürüm iş akışları
├── Directory.Build.props        # Merkezi sürüm ve güvenli derleme ayarları
├── FMOrigins.sln
├── README.md
└── LICENSE
```

---

## Güvenlik ve Gizlilik

- **Desteklenen Sürüm:** `1.8.x` (aktif destek).
- **Yerel Öncelikli Depolama:** Oyuncu listeleri, onay kararları ve işlem günlükleri yalnızca kullanıcının cihazında (`%LOCALAPPDATA%\FM Origins`) saklanır.
- **Yalnızca HTTPS & Anti-Bot Saygısı:** Harici kaynaklar (Wikidata, Wikipedia, Transfermarkt, FIFA) ve kullanıcı URL'leri `https://` ile doğrulanır; erişim kısıtı veya bot doğrulaması atlanmaya çalışılmaz.
- **Güvenli Derleme:** `Directory.Build.props` içinde `NuGetAudit` (`all` / `low`) ve `Deterministic` derleme etkindir.
- **Oyun Belleğine Müdahale Yok:** Çalışan FM26 sürecinin belleğine (RAM) doğrulanmamış yazma yapılmaz; resmi Pre-Game Editor XML çıktısı ve üstte sabit yardımcı pencere kullanılır.
- **Katkı & Bildirim:** Değişiklik göndermeden önce `dotnet test FMOrigins.sln` çalıştırın; güvenlik açığı için herkese açık issue yerine GitHub Security Advisories üzerinden özel bildirim gönderin.

---

## Sürüm Özeti

- **1.8.0:** **`FM26` / `FM27` sürüm seçici** (kalıcı ayar, otomatik klasör/yüz paketi/XML geçişi), `build-windows.ps1` ve manuel `windows-build.yml`, Genie Scout `.txt` / `.html` ve `UTF-16` BOM desteği, SQLite arama indeksleri (`name_norm`, `nations_norm`, `caps`, `is_regen`), sayfalama, `Millî takım seçebilir` & `Gerçek/Yapay` filtreleri, tam ülke listesi, `Millî takım dönüşü` XML aktarımı, `Adayları Toplu Onayla`, `Dosyayı Kaldır`, arama kutusunda `×`, `Ctrl+F`/`Esc`/`Ctrl+C` kısayolları, sağ tık menüsü, 200+ ülke bayrağı, Epic Games varsayılanı, tema kalıcılığı ve sentetik UID çakışma düzeltmesi.
- **1.7.0:** 161k+ büyük CSV desteği (`Windows-1254`, isteğe bağlı `UID`, `/` uyruk ayırma, `"Soyad, Ad"` dönüşümü), sürükle-bırak ve tema uyumlu Steam/Epic/Xbox logoları.
- **1.6.0:** Gerçek ülke bayrakları (`FlagService`), tam çözünürlüklü `sortitoutsi` yüz paketi (`FacepackService`) ve kompakt sağ panel.
- **1.5.0:** Açık / Koyu tema sistemi, responsive düzen ve yeni retro-modern kulüp rozeti logosu.
- **1.4.0:** FM26 Pre-Game Editor XML içe aktarma, `Editor Data'ya Kaydet` ve `game_plugin.dll` sürüm algılama.
- **1.3.0:** Canlı FM26 süreç algılama, sürüm güvenli köprü mimarisi ve Game Pass desteği.
- **1.2.0 – 1.0.0:** İlk .NET 8 + Avalonia UI 11 sürümü, köken tespiti, Wikidata/Wikipedia/Transfermarkt araştırması, örnek veri ve Inno Setup/CI akışları.

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) altında lisanslanmıştır.
