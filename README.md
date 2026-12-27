# FM Origins (FM26) · v1.8.0

Football Manager 26 oyuncuları için **çift vatandaşlık**, **diaspora/köken keşfi** ve **millî takım uygunluğu** yönetim uygulaması *(eski adıyla FM Köken Editörü)*.

## Özellikler
- **Modern Çift Tema Masaüstü Arayüzü:** C# (.NET 8) + Avalonia UI 11 ile yüksek performanslı **Koyu / Açık** tema (tercih kalıcı olarak kaydedilir) ve **Epic Games** varsayılan platform desteği.
- **Geniş İçe Aktarma & Sürükle-Bırak:** `.csv`, **FM Genie Scout `.txt` / `.html`**, `.xml` ve `.sqlite3` dosyalarını otomatik kodlama algılama (`UTF-8`, `UTF-16 LE/BE`, `Windows-1254`) ile içe alır.
- **Hızlı Arama & Sayfalama (161k+ Oyuncu):** Normalleştirilmiş SQLite indeksleri (`name_norm`, `nations_norm`, `caps`, `is_regen`), **`×`** temizleme düğmesi, **`Ctrl+F`** / **`Esc`** / **`Ctrl+C`** kısayolları ve **`← Önceki` / `Sonraki →`** sayfalama.
- **Akıllı Filtreler & Bayraklar:** **`Millî takım seçebilir`** (çift uyruklu & 0 maç), **`Gerçek / Yapay (Newgen)`** filtresi, tüm veritabanı ülkelerini kapsayan ülke filtresi, **200+ ülke bayrağı** (`FlagService`) ve tam çözünürlüklü **`sortitoutsi` yüz paketi** desteği (`FacepackService`).
- **Tek Tıkla Toplu Onay & Millî Takım Dönüşü:** `Adayları Toplu Onayla` (otomatik yedekli) ve millî takımı bırakmış oyuncular için **`Millî takım dönüşü`** (`retired_from_international = false`, `clear_international_caps_lock = true`).
- **FM26 Dışa Aktarım & Canlı Yardımcı:** FM26 Pre-Game Editor `.xml`, `.json` plan, Excel uyumlu `.csv`, kuyruk içi arama ve FM26 açıkken üstte sabit duran **Canlı Uygulama Yardımcısı**.

## Kullanım Notu (Türkçe / Uluslararası Karakterler)
- **FM Genie Scout 26g** dışa aktarımlarını varsayılan olarak Windows ANSI (`Windows-1254`) kod sayfasında yazdığı için `Ș`, `Ə`, `Þ` gibi harfleri `?` olarak kaydedebilir.
- Tüm dillerde eksiksiz dışa aktarma için Windows'ta **`Denetim Masası → Saat ve Bölge → Bölge → Yönetimsel → Sistem yerel ayarını değiştir → Beta: Dünya çapında dil desteği için Unicode UTF-8 kullan`** ayarını açıp yeniden başlatabilirsiniz.

## Geliştirme, Test ve Yayın
```powershell
dotnet restore FMKokenEditoru.sln
dotnet test FMKokenEditoru.sln
dotnet run --project src\FMKokenEditoru\FMKokenEditoru.csproj
.\scripts\publish-win-x64.ps1
```

## Katkı
- Değişiklik göndermeden önce `dotnet test FMKokenEditoru.sln` çalıştırın ve yeni özellikler için `tests/FMKokenEditoru.Tests` altına birim testi ekleyin.
- Tüm dış kaynak bağlantılarında HTTPS kullanın ve erişim kısıtı/anti-bot kurallarına uyun.

## Güvenlik ve Gizlilik
- **Desteklenen Sürüm:** `1.8.x` (aktif destek).
- **Yerel Öncelikli Depolama:** Oyuncu listeleri, onay kararları ve işlem günlükleri yalnızca kullanıcının cihazında (`%LOCALAPPDATA%\FM Koken Editoru`) saklanır.
- **Yalnızca HTTPS & Anti-Bot Saygısı:** Harici kaynaklar (Wikidata, Wikipedia, Transfermarkt, FIFA) ve kullanıcı URL'leri `https://` ile doğrulanır; erişim kısıtı/CAPTCHA atlanmaya çalışılmaz.
- **Güvenli Derleme:** `Directory.Build.props` içinde `NuGetAudit` (`all` / `low`) ve `Deterministic` derleme etkindir.
- **Oyun Belleğine Müdahale Yok:** Çalışan FM26 sürecinin belleğine (RAM) doğrulanmamış yazma yapılmaz; resmi Pre-Game Editor XML çıktısı ve üstte sabit yardımcı pencere kullanılır.
- **Bildirim:** Güvenlik açığı için herkese açık issue yerine GitHub Security Advisories üzerinden özel bildirim gönderin.

## Sürüm Özeti
- **1.8.0:** Genie Scout `.txt` / `.html` ve `UTF-16` BOM desteği, SQLite arama indeksleri (`name_norm`, `nations_norm`, `caps`, `is_regen`), sayfalama, `Millî takım seçebilir` & `Gerçek/Yapay` filtreleri, tam ülke listesi, `Millî takım dönüşü` XML aktarımı, `Adayları Toplu Onayla`, `Dosyayı Kaldır`, arama kutusunda `×`, `Ctrl+F`/`Esc`/`Ctrl+C` kısayolları, sağ tık menüsü, 200+ ülke bayrağı, Epic Games varsayılanı, tema kalıcılığı ve sentetik UID çakışma düzeltmesi.
- **1.7.0:** 161k+ büyük CSV desteği (`Windows-1254`, isteğe bağlı `UID`, `/` uyruk ayırma, `"Soyad, Ad"` dönüşümü), sürükle-bırak ve tema uyumlu Steam/Epic/Xbox logoları.
- **1.6.0:** Gerçek ülke bayrakları (`FlagService`), tam çözünürlüklü `sortitoutsi` yüz paketi (`FacepackService`) ve kompakt sağ panel.
- **1.5.0:** Açık / Koyu tema sistemi, responsive düzen ve yeni retro-modern kulüp rozeti logosu.
- **1.4.0:** FM26 Pre-Game Editor XML içe aktarma, `Editor Data'ya Kaydet` ve `game_plugin.dll` sürüm algılama.
- **1.3.0:** Canlı FM26 süreç algılama, sürüm güvenli köprü mimarisi ve Game Pass desteği.
- **1.2.0 – 1.0.0:** İlk .NET 8 + Avalonia UI 11 sürümü, köken tespiti, Wikidata/Wikipedia/Transfermarkt araştırması, örnek veri ve Inno Setup/CI akışları.

## Lisans
Bu proje [MIT Lisansı](LICENSE) altında lisanslanmıştır.
