# Test ve Kalite Güvencesi Raporu

## Test Stratejisi

Testler, ürünün tek kritik vaadini korumak üzerine kuruldu: **mektup, açılış zamanından önce hiçbir şekilde okunamaz; açılış anında okunabilir olur.** Bunun yanında doğrulama kuralları, e-posta teslimi ve sistem uç noktaları test edildi.

Test projesi: `tests/KapsulMektup.Tests` (xUnit). Toplam **35 test**, iki katmanda:

**1. Birim testleri (`Unit/`, 21 test)**: İş mantığı, veritabanı ve zaman kontrollü olarak test edilir.

| Sınıf | Test sayısı | Ne doğrulanıyor? |
| --- | :---: | --- |
| `LetterServiceTests` | 10 | Geçerli mektubun kaydı; geçmiş tarih, 30 saniye ve 10 yıldan uzun süre reddi; **tam 1 dakika sınırının kabulü**; boş alanların her biri için ayrı hata; metin kırpma ve boş e-postanın `null` saklanması; açılıştan önce kalan sürenin doğru hesaplanması; **tam açılış anında mektubun açık olması**; bilinmeyen kimlik. |
| `DeliveryServiceTests` | 3 | Yalnızca açılmış ve e-postası olan mektuplara bildirim gitmesi; aynı mektuba ikinci kez gönderim yapılmaması; SMTP hatasında hatanın sayılması, mektubun bildirilmemiş kalması ve sonraki turda yeniden gönderilmesi. |
| `HelperTests` | 8 | Türkiye saati ↔ UTC dönüşümü; Neon tarzı `postgresql://` adresinin Npgsql bağlantı dizesine çevrilmesi (URL kodlu şifre ve `sslmode` dahil); düz bağlantı dizesinin değiştirilmemesi; boş adres hatası; cron anahtarı karşılaştırması (3 durum). |

Birim testlerinde gerçek EF Core sorgularının çalışması için **SQLite in-memory** veritabanı, zaman için **`FakeTimeProvider`**, e-posta için **`FakeEmailSender`** kullanıldı.

**2. Entegrasyon testleri (`Integration/`, 14 test)**: Uygulama `WebApplicationFactory` ile gerçek HTTP hattı (routing, model doğrulama, antiforgery, Razor, durum kodları) üzerinden test edilir. Her test kendi geçici SQLite dosyasıyla izole çalışır.

| Sınıf | Test sayısı | Ne doğrulanıyor? |
| --- | :---: | --- |
| `ApiTests` | 9 | `/health` → `200 Healthy`; geçerli mektup → `201` ve `Location` başlığı; açılıştan önce `GET` → **`423 Locked`** ve yanıtta mektup metninin **bulunmaması**; zaman ileri sarılınca `200` ve metin; geçmiş tarih → `400` ve `UnlockAt` hatası; başlıksız → `400`; geçersiz e-posta → `400`; bilinmeyen kimlik → `404`; anahtarsız teslim → `401`; anahtarlı teslim → yalnızca açılmış mektup için e-posta. |
| `PageTests` | 5 | Ana sayfa formu; antiforgery anahtarıyla form gönderimi → `302` yönlendirme → bağlantı sayfası → kilitli mektup sayfası (`423`, metin yok); zaman ileri sarılınca mektup sayfasında metin; geçmiş tarihle form → doğrulama mesajı; bilinmeyen mektup → `404` sayfası. |

**Hata ve çakışma senaryoları:** Ürünün temel hata senaryosu, mektubu zamanından önce açma girişimidir. Bu senaryo hem API (`423 Locked`, JSON) hem sayfa (`423`, geri sayım) düzeyinde test edilir. Geçersiz girişler `400`, bulunamayan kayıtlar `404`, yetkisiz teslim çağrısı `401` ile test edilir.

**Linter:** `dotnet format --verify-no-changes`, `.editorconfig` kurallarına (dosya kapsamlı namespace, süslü parantez zorunluluğu, `using` sıralaması, boşluk ve satır sonu) uymayan her dosyada CI'ı kırar.

**Elle yapılan doğrulamalar:**

- Yayımlanmış (Release) derleme `ASPNETCORE_ENVIRONMENT=Production` ile çalıştırıldı; `/health`, ana sayfa ve Render'ın kullandığı `PORT` değişkeni doğrulandı.
- Yerel PostgreSQL 16 ile uçtan uca senaryo: tablo oluşturma, mektup kaydı, `423` → 61 saniye sonra `200`, teslim turu (`sent: 1`), ikinci turda tekrar gönderim yapılmaması.
- Dört sayfa (form, bağlantı, kilitli, açık) başsız Chrome ile ekran görüntüsü alınarak görsel olarak kontrol edildi.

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
| Toplam test | 35 |
| Geçen | **35** |
| Başarısız | 0 |
| Atlanan | 0 |
| Süre | yaklaşık 4 saniye |
| `dotnet format --verify-no-changes` | 0 / 37 dosyada değişiklik gerekli |
| `dotnet build` | 0 uyarı, 0 hata |

```text
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35 - KapsulMektup.Tests.dll (net10.0)
```

Geliştirme sırasında testler gerçek hataları yakaladı: formda antiforgery anahtarının üretilmemesi (5 sayfa testi düştü) ve Türkçe karakterlerin HTML'de kodlanması (1 test düştü). Ayrıntılar `03_AI_WORKFLOW.md` dosyasındadır.

## Bilinen Kısıtlar

- **SMTP ayarlanmamışsa** `LoggingEmailSender` devreye girer: e-posta gönderilmez, yalnızca log yazılır, ancak mektup "bildirildi" olarak işaretlenir. Canlı ortamda `SMTP_HOST` ve `SMTP_FROM` tanımlanmalıdır.
- **Bildirim gecikmesi:** GitHub Actions zamanlanmış işleri 30 dakikada bir çalışır ve yoğunlukta birkaç dakika gecikebilir. Mektubun açılması bu gecikmeden etkilenmez; yalnızca e-posta geç gelebilir.
- **Testler SQLite üzerinde çalışır.** PostgreSQL'e özgü davranışlar otomatik testlerle değil, elle yapılan uçtan uca senaryo ile doğrulandı. İleride CI'a PostgreSQL servis konteyneri eklenerek entegrasyon testleri iki veritabanında da çalıştırılabilir.
- **Şema değişiklikleri:** `EnsureCreated` mevcut tabloyu güncellemez. Yeni bir sütun eklenirse EF Core migration'a geçilmelidir.
- **İstek sınırlama yok:** Aynı istemcinin çok sayıda mektup oluşturması engellenmez. ASP.NET Core rate limiting ara katmanı eklenebilir.
- **Tarayıcı testleri yok:** Geri sayımın sıfırda sayfayı yenilemesi ve "Kopyala" düğmesi gibi JavaScript davranışları otomatik test edilmedi; elle doğrulandı. Playwright ile uçtan uca tarayıcı testleri eklenebilir.
- **Saat dilimi:** Tüm saatler UTC+3 kabul edilir; yurt dışındaki kullanıcılar için yerel saat desteği yoktur.
