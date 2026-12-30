# Sistem Mimarisi ve Tasarım

## Sistem Mimarisi

Kapsül Mektup tek bir ASP.NET Core uygulamasıdır. Aynı süreç hem Razor sayfalarını (MVC) hem de JSON API'yi sunar. İş kuralları controller'lardan ayrılmış servis katmanındadır.

```mermaid
graph LR
    User[Tarayıcı] -->|HTML formlar| MVC[MVC Controller'ları<br/>Home, Letters, Errors]
    Client[API İstemcisi] -->|JSON| API["API Controller'ı<br/>/api/letters"]
    Monitor[UptimeRobot<br/>5 dk'da bir] -->|GET| Health["/health"]

    MVC --> LetterService
    API --> LetterService

    LetterService --> Db[(AppDbContext<br/>EF Core)]
    Health --> Db

    Db -->|DATABASE_URL varsa| Pg[(PostgreSQL<br/>Neon)]
    Db -->|yoksa| Lite[(SQLite<br/>yerel ve test)]
```

**Katmanlar**

| Katman | Sorumluluk | Dosyalar |
| --- | --- | --- |
| Sunum | HTTP isteğini alır, modeli doğrular, servisi çağırır, HTML veya JSON döndürür | `Controllers/`, `Controllers/Api/`, `Views/` |
| İş mantığı | Doğrulama kuralları, kilit kontrolü | `Services/LetterService.cs`, `Services/LetterRules.cs` |
| Altyapı | Veritabanı, zaman, bağlantı dizesi dönüşümü | `Data/AppDbContext.cs`, `Services/TurkeyTime.cs`, `Services/DatabaseUrl.cs` |

**Çalışma ortamı**

```mermaid
graph TB
    GitHub[GitHub deposu] -->|push / PR| CI[GitHub Actions ci.yml<br/>format, build, test, docker build]
    GitHub -->|main dalı otomatik deploy| Render[Render Web Service<br/>Dockerfile]
    Render --> Neon[(Neon PostgreSQL)]
    Uptime[UptimeRobot] -->|HTTPS /health| Render
```

**Mektup oluşturma ve açılma akışı**

```mermaid
sequenceDiagram
    actor K as Kullanıcı
    actor A as Alıcı
    participant W as Uygulama
    participant D as Veritabanı

    K->>W: POST / (form) veya POST /api/letters
    W->>W: Doğrulama (1 dk ≤ süre ≤ 10 yıl)
    W->>D: INSERT letters
    W-->>K: Bağlantı /m/{id}
    K-->>A: Bağlantıyı paylaşır
    A->>W: GET /m/{id} (açılıştan önce)
    W-->>A: 423 Locked + geri sayım
    A->>W: GET /m/{id} (açılıştan sonra)
    W-->>A: 200 OK + mektup metni
```

## Veritabanı Şeması (ERD)

```mermaid
erDiagram
    LETTERS {
        uuid Id PK "Tahmin edilemeyen bağlantı kimliği"
        varchar_60 SenderName "Gönderen adı, zorunlu"
        varchar_120 Title "Başlık, zorunlu"
        varchar_5000 Body "Mektup metni, zorunlu"
        timestamptz CreatedAtUtc "Oluşturulma zamanı (UTC)"
        timestamptz UnlockAtUtc "Açılış zamanı (UTC)"
    }
```

- Tablo adı: `letters`.
- Tüm zamanlar UTC saklanır. EF Core değer dönüştürücüsü okunan her `DateTime` değerini `DateTimeKind.Utc` olarak işaretler; böylece SQLite ve PostgreSQL aynı davranır.
- Kilit kontrolü veritabanında değil, istek anında `LetterService` içinde `UnlockAtUtc` ile şu anki zaman karşılaştırılarak yapılır.

## API Özeti

| Metot | Yol | Açıklama | Yanıtlar |
| --- | --- | --- | --- |
| `GET` | `/health` | Uygulama ve veritabanı durumu | `200 Healthy`, `503 Unhealthy` |
| `GET` | `/` | Mektup yazma formu | `200` |
| `POST` | `/` | Formdan mektup oluşturur (antiforgery korumalı) | `302 → /olusturuldu/{id}`, `200` (doğrulama hataları ile form) |
| `GET` | `/olusturuldu/{id}` | Bağlantı ve açılış zamanı sayfası | `200`, `404` |
| `GET` | `/m/{id}` | Mektup sayfası | `200` (açık), `423` (kilitli, geri sayım), `404` |
| `GET` | `/nasil-calisir` | Kullanım açıklaması | `200` |
| `POST` | `/api/letters` | JSON ile mektup oluşturur | `201` + `Location`, `400` (ValidationProblemDetails) |
| `GET` | `/api/letters/{id}` | Mektubu JSON olarak getirir | `200` (`status: "open"`, metin dahil), `423` (`status: "locked"`, kalan saniye, metin yok), `404` |

**Örnek istek**

```http
POST /api/letters
Content-Type: application/json

{
  "senderName": "Fatma",
  "title": "Bir yıl sonraki bana",
  "body": "Sevgili gelecekteki ben...",
  "unlockAt": "2027-12-26T20:00:00+03:00"
}
```

**Örnek kilitli yanıt (`423 Locked`)**

```json
{
  "id": "3c305cc9-7a1c-4a3f-a230-b5f4571832e2",
  "status": "locked",
  "title": "Bir yıl sonraki bana",
  "unlockAt": "2027-12-26T20:00:00+03:00",
  "remainingSeconds": 31536000
}
```

## Mimari Kararlar (ADR)

### ADR-01: Üretimde SQLite yerine harici PostgreSQL (Neon)

- **Bağlam:** Uygulama Render'ın ücretsiz planında Docker konteyneri olarak çalışıyor. Bu planda konteynerin dosya sistemi kalıcı değildir; her yeniden başlatma veya deploy'da yerel dosyalar silinir. Kilitli mektupların aylarca, hatta yıllarca saklanması gerekiyor.
- **Karar:** Üretimde ücretsiz ve kalıcı bir yönetilen PostgreSQL (Neon) kullanılır. `DATABASE_URL` ortam değişkeni varsa Npgsql sağlayıcısı, yoksa SQLite seçilir. `DatabaseUrl` yardımcısı Neon'un verdiği `postgresql://...` adresini Npgsql bağlantı dizesine çevirir.
- **Gerekçe:** Veri kaybını önler. Yerel geliştirme ve testler kurulum gerektirmeden SQLite ile çalışmaya devam eder. Aynı `AppDbContext` iki sağlayıcıda da çalışır; PostgreSQL yolu uçtan uca elle test edildi.

### ADR-02: E-posta bildirimini kaldırmak, erişimi bağlantı paylaşımına bırakmak

- **Bağlam:** İlk sürümde, kilidi açılan mektuplar için GitHub Actions cron'u ile tetiklenen bir e-posta bildirimi vardı. Bu özellik harici bir SMTP hesabı (Brevo), gizli anahtarlar, zamanlanmış bir iş akışı ve korumalı bir uç nokta gerektiriyordu. Render'ın ücretsiz planı 15 dakika istek gelmezse uygulamayı uykuya aldığı için bildirimlerin zamanında gitmesi de garanti değildi.
- **Karar:** E-posta bildirimi tamamen kaldırıldı (`DeliveryService`, `/api/deliveries/run`, `deliver.yml`, SMTP ayarları). Mektup oluşturulunca verilen bağlantı kullanıcı tarafından alıcıyla paylaşılır; mektup açılış zamanında aynı bağlantıdan okunur. Uygulamanın uykuya geçmemesi için harici bir izleme servisi (UptimeRobot) `/health` uç noktasını 5 dakikada bir çağırır.
- **Gerekçe:** Ürünün temel vaadi olan "zamanından önce okunamayan mektup" bildirimden bağımsızdır. Kaldırma; dış bağımlılık, gizli anahtar ve hata noktası sayısını azalttı. Kod tabanı ve test paketi sadeleşti. Bildirim gerekirse ileride bu katman yeniden eklenebilir.

### ADR-03: Kullanıcı hesabı yerine tahmin edilemeyen bağlantı

- **Bağlam:** Ürünün bir dakikada kullanılabilir olması isteniyor ve geliştirme süresi kısa. Giriş sistemi hem kapsamı hem de demo akışını uzatır.
- **Karar:** Her mektubun kimliği rastgele bir `Guid` (122 bit rastgelelik) olur ve erişim yalnızca `/m/{id}` bağlantısıyla sağlanır. Herkese açık bir mektup listesi yoktur.
- **Gerekçe:** Bağlantıyı bilmeyen birinin mektubu tahmin etmesi pratikte imkânsızdır. Hesap yönetimi, şifre saklama ve oturum güvenliği gibi riskler MVP dışında kalır. Hesap sistemi ileride bu modeli bozmadan eklenebilir.

### ADR-04: Zaman kaynağı olarak `TimeProvider` enjeksiyonu

- **Bağlam:** Uygulamanın temel kuralı zamana bağlıdır (kilitli/açık). `DateTime.UtcNow` doğrudan kullanılırsa "yarın açılacak mektup" testi gerçekten bir gün beklemeyi gerektirir.
- **Karar:** Tüm servisler .NET'in `TimeProvider` soyutlamasını alır. Üretimde `TimeProvider.System`, testlerde `FakeTimeProvider` kullanılır.
- **Gerekçe:** Testler zamanı saniyesine kadar kontrol edebilir (`Advance(TimeSpan.FromHours(2))`); kilit sınırı (tam açılış anı) deterministik olarak test edilir.

### ADR-05: Migration yerine `EnsureCreated` ve sabit UTC+3

- **Bağlam:** Şema tek tablodan oluşuyor ve iki farklı veritabanı sağlayıcısı kullanılıyor. Türkiye 2016'dan beri yaz saati uygulamıyor.
- **Karar:** Uygulama açılışta `Database.EnsureCreated()` çağırır. Kullanıcı arayüzünde tüm saatler sabit UTC+3 kabul edilir (`TurkeyTime`).
- **Gerekçe:** Sağlayıcıya özel migration dosyaları gerekmez, ilk deploy'da tablo kendiliğinden oluşur. Saat dilimi veritabanına bağımlı olmadan, Docker imajında ek paket gerektirmeden çalışır. Şema değişirse EF Core migration'a geçilmesi gerekir (bkz. `04_TEST_REPORT.md`, Bilinen Kısıtlar).
