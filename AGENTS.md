# Yapay Zeka Kodlama Asistanı Kuralları

Bu dosya, projede çalışan tüm YZ kodlama asistanlarının (GitHub Copilot, Cursor, Claude vb.) uyması gereken kuralları tanımlar.

## Proje Özeti

Kapsül Mektup, kullanıcıların geleceğe kilitli mektup yazdığı bir ASP.NET Core MVC uygulamasıdır. Mektup, seçilen açılış zamanına kadar okunamaz; zamanı gelince bağlantı üzerinden açılır ve isteğe bağlı olarak alıcıya e-posta bildirimi gider.

## Teknoloji Yığını

- .NET 10, ASP.NET Core MVC (Razor view) ve Web API controller'ları
- Entity Framework Core 10: üretimde PostgreSQL (Npgsql), yerelde ve testlerde SQLite
- xUnit, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`
- Docker, GitHub Actions, Render

## Klasör Düzeni

1. Tüm uygulama kodu `src/KapsulMektup/` altında yer alır:
   - `Models/` veri ve görünüm modelleri
   - `Data/` `AppDbContext`
   - `Services/` iş mantığı (`LetterService`, `DeliveryService`, e-posta, zaman yardımcıları)
   - `Controllers/` MVC controller'ları, `Controllers/Api/` JSON API controller'ları
   - `Views/` Razor sayfaları, `wwwroot/` CSS ve JavaScript
2. Tüm testler `tests/KapsulMektup.Tests/` altında yer alır: `Unit/` birim testleri, `Integration/` uçtan uca testler, `Support/` test yardımcıları.
3. Dokümantasyon `docs/` altındadır ve dosya adları değiştirilmez.

## Kodlama Kuralları

1. İş kuralları controller'a yazılmaz; `Services/` altındaki sınıflarda tutulur. Controller yalnızca isteği alır, servisi çağırır ve sonucu döndürür.
2. Şu anki zaman için asla `DateTime.Now` veya `DateTime.UtcNow` kullanılmaz; `TimeProvider` enjekte edilir. Böylece testlerde zaman ileri sarılabilir.
3. Veritabanındaki tüm zamanlar UTC saklanır. Kullanıcıya gösterim ve form girişi `TurkeyTime` yardımcısıyla Türkiye saatine (UTC+3) çevrilir.
4. Kilitli bir mektubun gövdesi (`Body`) açılış zamanından önce hiçbir yanıtta (HTML veya JSON) yer almaz.
5. Kullanıcıya gösterilen tüm metinler Türkçedir; sınıf, metot ve değişken adları İngilizcedir.
6. Dosya kapsamlı namespace (`namespace X;`), birincil kurucu ve `async`/`await` kullanılır; her asenkron metot `CancellationToken` alır.
7. Kodda yorum satırı bırakılmaz; isimler kendini açıklayacak şekilde seçilir.

## Test Kuralları

1. Her yeni özellik, endpoint veya iş kuralı için `tests/` altında en az bir test yazılır.
2. Hata senaryoları (geçmiş tarih, eksik alan, bulunamayan mektup, yanlış anahtar) mutlaka test edilir.
3. Entegrasyon testleri `KapsulWebFactory` ile yazılır; gerçek e-posta gönderilmez (`FakeEmailSender`), zaman `FakeTimeProvider` ile kontrol edilir.

## Güvenlik Kuralları

1. Gizli anahtarlar (veritabanı adresi, SMTP şifresi, `CRON_SECRET`) asla koda veya repoya yazılmaz; ortam değişkenlerinden okunur. Örnek değerler yalnızca `.env.example` içinde bulunur.
2. `/api/deliveries/run` uç noktası `X-Cron-Secret` başlığı olmadan çalışmaz; anahtar karşılaştırması sabit zamanlı yapılır.
3. Loglarda e-posta adresleri maskelenir.

## Her Değişiklikten Sonra Çalıştırılacak Komutlar

```bash
dotnet format KapsulMektup.sln --verify-no-changes
dotnet build KapsulMektup.sln
dotnet test KapsulMektup.sln
```

Üç komut da hatasız bitmeden değişiklik tamamlanmış sayılmaz.

## Git Kuralları

1. Her özellik `feature/<kisa-ad>` dalında geliştirilir ve Pull Request ile `main` dalına birleştirilir.
2. Commit mesajları `feat:`, `fix:`, `docs:`, `test:`, `chore:`, `ci:` önekleriyle yazılır.
3. CI hattı yeşil olmadan PR birleştirilmez.
