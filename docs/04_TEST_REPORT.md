# Test ve Kalite Güvencesi Raporu

## Test Stratejisi

Testler, ürünün tek kritik vaadini korumak üzerine kuruldu: **mektup, açılış zamanından önce hiçbir şekilde okunamaz; açılış anında okunabilir olur.** Bunun yanında doğrulama kuralları ve sistem uç noktaları test edildi.

Test projesi: `tests/KapsulMektup.Tests` (xUnit). Toplam **26 test**, iki katmanda:

**1. Birim testleri (`Unit/`, 15 test)**: İş mantığı, veritabanı ve zaman kontrollü olarak test edilir.

| Sınıf | Test sayısı | Ne doğrulanıyor? |
| --- | :---: | --- |
| `LetterServiceTests` | 10 | Geçerli mektubun kaydı; geçmiş tarih, 30 saniye ve 10 yıldan uzun süre reddi; **tam 1 dakika sınırının kabulü**; boş alanların her biri için ayrı hata; metin kırpma; açılıştan önce kalan sürenin doğru hesaplanması; **tam açılış anında mektubun açık olması**; bilinmeyen kimlik. |
| `HelperTests` | 5 | Türkiye saati ↔ UTC dönüşümü (2 test); Neon tarzı `postgresql://` adresinin Npgsql bağlantı dizesine çevrilmesi (URL kodlu şifre ve `sslmode` dahil); düz bağlantı dizesinin değiştirilmemesi; boş adres hatası. |

Birim testlerinde gerçek EF Core sorgularının çalışması için **SQLite in-memory** veritabanı, zaman için **`FakeTimeProvider`** kullanıldı.

**2. Entegrasyon testleri (`Integration/`, 11 test)**: Uygulama `WebApplicationFactory` ile gerçek HTTP hattı (routing, model doğrulama, antiforgery, Razor, durum kodları) üzerinden test edilir. Her test kendi geçici SQLite dosyasıyla izole çalışır.

| Sınıf | Test sayısı | Ne doğrulanıyor? |
| --- | :---: | --- |
| `ApiTests` | 6 | `/health` → `200 Healthy`; geçerli mektup → `201` ve `Location` başlığı; açılıştan önce `GET` → **`423 Locked`** ve yanıtta mektup metninin **bulunmaması**; zaman ileri sarılınca `200` ve metin; geçmiş tarih → `400` ve `UnlockAt` hatası; başlıksız → `400`; bilinmeyen kimlik → `404`. |
| `PageTests` | 5 | Ana sayfa formu; antiforgery anahtarıyla form gönderimi → `302` yönlendirme → bağlantı sayfası → kilitli mektup sayfası (`423`, metin yok); zaman ileri sarılınca mektup sayfasında metin; geçmiş tarihle form → doğrulama mesajı; bilinmeyen mektup → `404` sayfası. |

**Hata ve çakışma senaryoları:** Ürünün temel hata senaryosu, mektubu zamanından önce açma girişimidir. Bu senaryo hem API (`423 Locked`, JSON) hem sayfa (`423`, geri sayım) düzeyinde test edilir. Geçersiz girişler `400`, bulunamayan kayıtlar `404` ile test edilir.

**Linter:** `dotnet format --verify-no-changes`, `.editorconfig` kurallarına (dosya kapsamlı namespace, süslü parantez zorunluluğu, `using` sıralaması, boşluk ve satır sonu) uymayan her dosyada CI'ı kırar.

**Elle yapılan doğrulamalar:**

- Yayımlanmış (Release) derleme `ASPNETCORE_ENVIRONMENT=Production` ile çalıştırıldı; `/health`, ana sayfa ve Render'ın kullandığı `PORT` değişkeni doğrulandı.
- Yerel PostgreSQL 16 ile uçtan uca senaryo: tablo oluşturma, mektup kaydı, `423` → 61 saniye sonra `200`.
- Canlı ortamda (`https://kapsul-mektup.onrender.com`) `/health` → `Healthy` ve ana sayfa kontrol edildi; UptimeRobot izleyicisi `Up` durumunda.

## Çalıştırma Komutları

```bash
dotnet restore KapsulMektup.sln
dotnet format KapsulMektup.sln --verify-no-changes
dotnet build KapsulMektup.sln --configuration Release
dotnet test KapsulMektup.sln --configuration Release
```

Tek bir test sınıfını çalıştırmak için:

```bash
dotnet test --filter "FullyQualifiedName~LetterServiceTests"
```

Docker imajını derleyip sağlık kontrolü yapmak için:

```bash
docker build -t kapsul-mektup .
docker run --rm -p 8080:8080 kapsul-mektup
curl http://localhost:8080/health
```

CI (`.github/workflows/ci.yml`) her `push` ve `pull_request` olayında sırasıyla restore, format kontrolü, Release build ve testleri çalıştırır; test sonuçlarını `.trx` dosyası olarak yükler. Ardından ikinci iş Docker imajını derler, konteyneri başlatır ve `/health` uç noktasının `Healthy` döndüğünü doğrular.

## Test Sonuçları

| Ölçüt | Sonuç |
| --- | --- |
| Toplam test | 26 |
| Geçen | **26** |
| Başarısız | 0 |
| Atlanan | 0 |
| Süre | yaklaşık 3 saniye |
| `dotnet format --verify-no-changes` | Değişiklik gerektiren dosya yok |
| `dotnet build` | 0 uyarı, 0 hata |

```text
Passed!  - Failed: 0, Passed: 26, Skipped: 0, Total: 26 - KapsulMektup.Tests.dll (net10.0)
```

Geliştirme sırasında testler gerçek hataları yakaladı: formda antiforgery anahtarının üretilmemesi (5 sayfa testi düştü) ve Türkçe karakterlerin HTML'de kodlanması (1 test düştü). Ayrıntılar `03_AI_WORKFLOW.md` dosyasındadır.

E-posta bildirimi kaldırıldığında (bkz. `02_ARCHITECTURE.md`, ADR-02) yalnızca o özelliğe ait 9 test (teslim servisi, cron uç noktası, e-posta doğrulaması) silindi; kilit ve doğrulama testlerinin tamamı korundu.

## Bilinen Kısıtlar

- **Bildirim yok:** Mektup açıldığında kimseye otomatik haber verilmez; bağlantının alıcıyla paylaşılması gerekir.
- **Testler SQLite üzerinde çalışır.** PostgreSQL'e özgü davranışlar otomatik testlerle değil, elle yapılan uçtan uca senaryo ile doğrulandı. İleride CI'a PostgreSQL servis konteyneri eklenerek entegrasyon testleri iki veritabanında da çalıştırılabilir.
- **Şema değişiklikleri:** `EnsureCreated` mevcut tabloyu güncellemez. Canlı veritabanındaki tabloda ilk sürümden kalan, artık kullanılmayan iki boş sütun (`RecipientEmail`, `NotifiedAtUtc`) bulunur; uygulamanın çalışmasını etkilemez. Yeni bir sütun gerekirse EF Core migration'a geçilmelidir.
- **İstek sınırlama yok:** Aynı istemcinin çok sayıda mektup oluşturması engellenmez. ASP.NET Core rate limiting ara katmanı eklenebilir.
- **Tarayıcı testleri yok:** Geri sayımın sıfırda sayfayı yenilemesi ve "Kopyala" düğmesi gibi JavaScript davranışları otomatik test edilmedi; elle doğrulandı. Playwright ile uçtan uca tarayıcı testleri eklenebilir.
- **Saat dilimi:** Tüm saatler UTC+3 kabul edilir; yurt dışındaki kullanıcılar için yerel saat desteği yoktur.
