# Yapay Zeka Kullanım ve Hata Günlüğü

Bu projede yapay zeka kodlama araçları gereksinim analizinden canlıya almaya kadar her aşamada kullanıldı. Bu belge, araçları nerede ve nasıl kullandığımızı, en verimli promptlarımızı ve YZ'nin yaptığı hataları nasıl yakalayıp düzelttiğimizi anlatır.

## Kullanılan YZ Araçları

| Araç | Kullanım amacı |
| --- | --- |
| **Claude (Anthropic, sohbet arayüzü)** | Proje fikri seçimi, PRD ve mimari taslağı, ASP.NET Core kod iskeleti, servis katmanı, xUnit testleri, Dockerfile ve GitHub Actions hatları, dokümantasyon. Ödev notebook'unu okuyup zorunlu dizin yapısına ve başlıklara göre kontrol listesi çıkarmak. |

**Çalışma yöntemimiz**

1. Önce bağlamı verdik: ödev notebook'u, zorunlu dizin yapısı ve `AGENTS.md` kuralları YZ'ye ilk mesajda iletildi.
2. Küçük, doğrulanabilir adımlar istedik: önce model ve servis, sonra testler, sonra controller ve görünümler.
3. Her adımdan sonra YZ'nin ürettiği kodu `dotnet format --verify-no-changes`, `dotnet build` ve `dotnet test` ile doğruladık. YZ'nin "çalışıyor" demesini yeterli saymadık.
4. Kritik yolları elle de denedik: uygulamayı çalıştırıp `curl` ile API'yi, tarayıcıda sayfaları ve yerel PostgreSQL ile üretim veritabanı yolunu test ettik.

**Nerede hız kazandık?**

- Proje iskeleti, `.editorconfig`, `Dockerfile`, `ci.yml` ve `docker-compose.yml` gibi kalıp dosyalar dakikalar içinde hazır oldu.
- Test paketinin büyük kısmı YZ tarafından tek seferde üretildi; biz senaryoları ve sınır değerlerini (tam 1 dakika, 10 yıl, tam açılış anı) belirledik.
- Mermaid diyagramları ve API tablosu koddan türetildiği için dokümantasyon ile kod tutarlı kaldı.

## Başarılı Prompt Örnekleri

**1. Kısıtları baştan veren mimari prompt'u**

> "ASP.NET Core MVC (.NET 10) ile Kapsül Mektup uygulaması yaz. Mektup seçilen tarihe kadar kilitli kalsın; kilitliyken hem HTML sayfası hem de API 423 Locked dönsün ve mektup metni hiçbir yanıtta görünmesin. İş kuralları servis katmanında olsun, zaman için `TimeProvider` kullan ki testlerde zamanı ileri sarabilelim. Render ücretsiz planında dosya sistemi kalıcı olmadığı için üretimde `DATABASE_URL` varsa PostgreSQL, yoksa SQLite kullan. Kodda yorum satırı olmasın."

*Sonuç:* Tek seferde katmanlı bir yapı geldi. `TimeProvider` kısıtı sayesinde "yarın açılacak mektup" senaryosu gerçek zaman beklemeden test edilebilir oldu. Bu prompt'tan iki ADR (ADR-01, ADR-04) doğrudan çıktı.

**2. Sınır değerlerini açıkça sayan test prompt'u**

> "`LetterService` için xUnit testleri yaz. Şu durumları ayrı ayrı test et: geçerli mektup kaydedilir; geçmiş tarih reddedilir; 30 saniye sonrası reddedilir; tam 1 dakika sonrası kabul edilir; 3651 gün sonrası reddedilir; boş alanların her biri için ayrı hata döner; açılıştan 1 saniye önce kilitli, tam açılış anında açıktır. Her testte SQLite in-memory ve `FakeTimeProvider` kullan."

*Sonuç:* Belirsiz "testleri yaz" isteğine göre çok daha anlamlı testler geldi. Sınır değerleri tek tek sayıldığı için "tam açılış anı" (`>=` ile `>` farkı) gibi kolay gözden kaçan bir kural da güvenceye alındı.

**3. Tam log ile hata ayıklama prompt'u**

> "Render deploy'u düştü. Log'un tamamını yapıştırıyorum. Hatanın kaynağını bul ve sorunun kodda mı yoksa ortam değişkenlerinde mi olduğunu söyle. Tahmin yürütme, sadece log'daki satırlara dayan."

*Sonuç:* Yalnızca çıkış kodunu verdiğimiz ilk denemede YZ yanlış bir teşhis koymuştu (bkz. Vaka 5). Tam log ve "log'a dayan" kısıtıyla verilen bu prompt, hatayı `Program.cs` içindeki `EnsureCreated()` satırına ve `DATABASE_URL` değerinin hatalı girilmesine doğru biçimde bağladı. Kodda değişiklik gerekmeden, yalnızca ortam değişkeni düzeltilerek uygulama ayağa kalktı.

## YZ Hataları ve İnsan Müdahalesi

### Vaka 1: Form gönderimi antiforgery anahtarı olmadığı için çalışmıyordu

- **Hata:** YZ ana sayfa formunu `<form method="post" action="/">` olarak yazdı ve controller'a `[ValidateAntiForgeryToken]` ekledi. ASP.NET Core'un form tag helper'ı, `action` özelliği elle yazıldığında gizli `__RequestVerificationToken` alanını **eklemez**. Sonuç: canlıda her form gönderimi `400 Bad Request` ile reddedilecekti. Kod derleniyordu ve YZ sorunu fark etmedi.
- **Nasıl tespit ettik:** Formu gönderen entegrasyon testleri (`PageTests`) "Form doğrulama anahtarı bulunamadı" hatasıyla düştü. Uygulamayı çalıştırıp sayfa kaynağına baktığımızda gizli alanın gerçekten olmadığını gördük.
- **Düzeltme:** `action="/"` kaldırılıp `asp-controller="Home" asp-action="Index"` kullanıldı. Tag helper artık anahtarı otomatik ekliyor ve 5 sayfa testi geçiyor.
- **Ders:** Derlenen kod doğru kod demek değildir. Uçtan uca form testi olmasaydı bu hata ilk olarak demo videosunda ortaya çıkacaktı.

### Vaka 2: Türkçe karakterler HTML'de kodlanmış çıkıyordu

- **Hata:** Razor varsayılan olarak ASCII dışı karakterleri HTML varlıklarına çevirir. "bulunamadı" sayfa kaynağında `bulunamad&#x131;` olarak çıkıyordu. Tarayıcıda doğru görünse de sayfa boyutunu büyütüyor, kaynak okunaksız oluyor ve metin arayan testler başarısız oluyordu. YZ bu davranışı hesaba katmamıştı.
- **Nasıl tespit ettik:** `UnknownLetter_Returns404Page` testi "bulunamadı" metnini bulamadı; test çıktısındaki HTML'i incelediğimizde kodlamayı fark ettik.
- **Düzeltme:** `Program.cs` içinde `WebEncoderOptions` tüm Unicode aralıklarına izin verecek şekilde ayarlandı. XSS koruması korunuyor (`<`, `>`, `&`, `"` hâlâ kodlanıyor), yalnızca Türkçe harfler olduğu gibi yazılıyor.

### Vaka 3: Paket sürümleri: güvenlik açığı ve uyumsuz sürüm

- **Hata:** YZ paket sürümlerini `10.0.0` olarak yazdı. `dotnet restore` bu sürümün getirdiği `SQLitePCLRaw.lib.e_sqlite3 2.1.11` paketi için **yüksek önem dereceli güvenlik açığı (NU1903)** uyarısı verdi. Sürümü belirtmeden güncellemeye çalıştığımızda ise NuGet en yeni `11.x` paketlerini seçti; bunlar `net10.0` ile uyumsuz olduğu için (NU1202) restore tamamen başarısız oldu.
- **Nasıl tespit ettik:** Restore çıktısındaki uyarı ve hata kodlarını okuduk, NuGet'te her paketin mevcut sürümlerini kontrol ettik.
- **Düzeltme:** Tüm paketler .NET 10 ile uyumlu en güncel yama sürümlerine sabitlendi (EF Core `10.0.16`, Npgsql `10.0.4`, `Mvc.Testing` `10.0.16`, `TimeProvider.Testing` `10.11.1`). Restore ve build artık sıfır uyarıyla bitiyor.
- **Ders:** YZ'nin önerdiği sürüm numaraları eğitim verisinden gelir ve güncel olmayabilir; güvenlik uyarıları mutlaka okunmalı.

### Vaka 4: Mermaid diyagramında sözdizimi hatası

- **Hata:** Mimari diyagramında YZ bir düğümü `Delivery[/api/deliveries/run]` şeklinde yazdı. Mermaid'de `[/ ... /]` paralelkenar şekli sözdizimidir; metin `/` ile başlayıp `]` ile bittiği için diyagram GitHub'da çizilemiyordu.
- **Nasıl tespit ettik:** Dört diyagramın her birini `mermaid-cli` ile ayrı ayrı çizmeye çalıştık.
- **Düzeltme:** `/` ile başlayan etiketler tırnak içine alındı (`Delivery["/api/deliveries/run"]`). Dört diyagram da hatasız çiziliyor. (Bu uç nokta, e-posta özelliğiyle birlikte daha sonra kaldırıldı; bkz. Vaka 6.)

### Vaka 5: Canlıya almada YZ'nin yanlış teşhisi

- **Hata:** Render'daki ilk deploy `Exited with status 139` mesajıyla düştü. YZ, log'u görmeden bunun .NET'in kısıtlı konteynerlerde yaşadığı bilinen bir çökme olduğunu tahmin etti ve `DOTNET_EnableWriteXorExecute=0` ile `DOTNET_gcServer=0` ortam değişkenlerinin eklenmesini önerdi. Değişkenler eklendi ama deploy yine aynı mesajla düştü; tahmin yanlıştı.
- **Nasıl tespit ettik:** Tahminle devam etmek yerine Render log'unun tamamını okuduk. Gerçek hata `Program.cs` içindeki `EnsureCreated()` çağrısında fırlatılan `System.ArgumentException: Format of the initialization string does not conform to specification starting at index 0` idi. `DATABASE_URL` değerine Neon'un tam bağlantı adresi yerine yalnızca şifre yapıştırılmıştı. Adres düzeltildikten sonra log bu kez `28P01: password authentication failed` hatası verdi; şifre yenilendikten sonra eski şifre kullanılmıştı.
- **Düzeltme:** Bağlantı adresi Neon'un *Connect* penceresinden tek parça olarak kopyalanıp Render'a girildi. Uygulama ayağa kalktı ve `/health` uç noktası `Healthy` döndü.
- **Ders:** YZ, hata mesajının yalnızca özetini (çıkış kodu) gördüğünde makul görünen ama yanlış bir teşhis koyabiliyor. Önce tam log'u okumak, sonra çözüm uygulamak gerekiyor. Bu vaka ayrıca gizli bilgilerin (veritabanı şifresi) sohbete yapıştırılmaması gerektiğini de gösterdi: şifre sohbette paylaşıldığı için Neon'da yenilendi.

### Vaka 6: YZ'nin önerdiği özelliğin ekip kararıyla kaldırılması

- **Durum:** YZ, ilk tasarımda kilidi açılan mektuplar için e-posta bildirimi önerdi ve uyguladı: SMTP gönderici, GitHub Actions ile 30 dakikada bir tetiklenen teslim iş akışı, gizli anahtarla korunan bir uç nokta ve 9 test. Canlıya alma sırasında bu özelliğin ayrı bir SMTP hesabı ve ek gizli anahtarlar gerektirdiği, ücretsiz planın uyku modu yüzünden bildirimlerin gecikebileceği görüldü. Demo sırasında alıcıya hiç e-posta gitmemesi de özelliğin henüz yapılandırılmadığını ortaya çıkardı.
- **İnsan kararı:** Ekip, ürünün temel vaadinin (zamanından önce okunamayan mektup) bildirimden bağımsız olduğuna karar verdi ve e-posta özelliğini kaldırdı. Mektup artık oluşturulunca verilen bağlantının paylaşılmasıyla açılıyor.
- **Uygulama:** Kaldırma işlemi YZ'ye yaptırıldı, sonuç ekip tarafından kontrol edildi: e-posta ve teslim servisleri, uç nokta, `deliver.yml`, ilgili 9 test ve tüm dokümanlardaki e-posta kısımları silindi. Kalan 26 test, lint ve build yeşil kaldı. Canlı veritabanında eski sürümden kalan iki boş sütunun uygulamayı bozmadığı yerel PostgreSQL ile doğrulandı. Ücretsiz planın uyku sorunu için kod yerine UptimeRobot ile `/health` izlemesi kuruldu (ADR-02).
- **Ders:** YZ çalışan ama gereğinden geniş bir kapsam önerebiliyor. Hangi özelliğin MVP'de kalacağına ekip karar vermeli; YZ'ye bırakılan kaldırma işi de testlerle doğrulanmalı.
