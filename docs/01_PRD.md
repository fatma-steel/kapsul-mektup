# Ürün Gereksinim Dokümanı (PRD)

**Ürün:** Kapsül Mektup
**Sürüm:** 1.0 (MVP)

## Problem

İnsanlar geleceğe not bırakmak ister: bir yıl sonraki kendilerine hedeflerini hatırlatmak, bir arkadaşın doğum gününe sürpriz mesaj hazırlamak, mezuniyet gününde okunacak bir mektup yazmak gibi. Bugün bunun için kullanılan yöntemler (takvim hatırlatıcısı, taslak e-posta, kâğıda yazıp saklamak) mesajı **gerçekten kilitlemez**: yazan kişi veya alıcı mesajı zamanından önce okuyabilir, kâğıt kaybolur, hatırlatıcı unutulur.

Kapsül Mektup bu sorunu, seçilen tarihe kadar **sunucu tarafında kilitli kalan** ve zamanı gelince bağlantı ile açılan dijital mektuplarla çözer. Kilit yalnızca arayüzde değil, API düzeyinde de uygulanır: açılış zamanından önce mektubun içeriği hiçbir yanıtta yer almaz.

## Hedef Kitle

- **Kendine mektup yazmak isteyenler:** Yıl sonu, dönem başı veya doğum gününde gelecekteki kendine hedef ve duygularını bırakmak isteyen öğrenciler ve genç yetişkinler.
- **Sürpriz hazırlayan arkadaş ve aileler:** Doğum günü, yılbaşı, yıl dönümü gibi belirli bir anda açılması istenen mesajlar hazırlayan kişiler.
- **Sınıf ve topluluklar:** Mezuniyet veya dönem sonunda açılacak toplu "zaman kapsülü" mesajları oluşturmak isteyen gruplar.

Kullanıcıdan hesap açması beklenmez; ürün, ilk kez gelen birinin bir dakika içinde mektup kilitleyebileceği kadar basit olmalıdır.

## Kullanıcı Hikayeleri

1. **Mektup yazma:** Bir kullanıcı olarak, gönderen adı, başlık ve mektup metni girip bir açılış zamanı seçmek istiyorum; böylece geleceğe bir mesaj bırakabilirim.
   - *Örnek:* Fatma, "Bir yıl sonraki bana" başlıklı mektubunu 26 Aralık 2027, 20:00'de açılacak şekilde kilitler.
2. **Paylaşılabilir bağlantı:** Bir kullanıcı olarak, mektubu kilitledikten sonra kopyalayabileceğim benzersiz bir bağlantı almak istiyorum; böylece mektubu kendim saklayabilir veya alıcıya gönderebilirim.
3. **Kilitli görünüm:** Bir alıcı olarak, bağlantıyı zamanından önce açtığımda içeriği değil, açılışa kalan süreyi gösteren bir geri sayım görmek istiyorum; böylece mektubun ne zaman açılacağını bilirim.
4. **Mektubu okuma:** Bir alıcı olarak, açılış zamanı geldiğinde aynı bağlantıdan mektubun tamamını okumak istiyorum.
5. **E-posta bildirimi:** Bir kullanıcı olarak, isteğe bağlı bir alıcı e-postası girmek istiyorum; böylece kilit açıldığında alıcıya otomatik olarak haber verilir.
6. **Hatalı giriş uyarısı:** Bir kullanıcı olarak, geçmiş bir tarih, 1 dakikadan kısa bir süre, 10 yıldan uzun bir süre veya boş bir alan girdiğimde açıklayıcı bir hata mesajı görmek istiyorum; böylece formu düzeltebilirim.
7. **Geliştirici erişimi (API):** Bir geliştirici olarak, mektup oluşturma ve okuma işlemlerini JSON API üzerinden yapmak istiyorum; böylece ürün başka istemcilerle (mobil uygulama vb.) kullanılabilir.
8. **Sistem durumu:** Bir operatör olarak, `/health` uç noktasından uygulamanın ve veritabanının ayakta olduğunu görmek istiyorum.

## MVP Kapsamı

MVP'de canlıya alınacak özellikler:

1. Mektup oluşturma formu (gönderen, başlık, metin, Türkiye saatine göre açılış zamanı, isteğe bağlı alıcı e-postası).
2. Sunucu tarafı doğrulama kuralları:
   - Açılış zamanı en az 1 dakika, en fazla 10 yıl sonrası olmalıdır.
   - Gönderen adı en fazla 60, başlık en fazla 120, metin en fazla 5000 karakterdir; boş bırakılamazlar.
   - E-posta girilmişse geçerli formatta olmalıdır.
3. Oluşturma sonrası, kopyalama düğmeli benzersiz bağlantı sayfası (`/olusturuldu/{id}`).
4. Mektup sayfası (`/m/{id}`):
   - Kilitliyken HTTP **423 Locked** durum kodu ve canlı geri sayım; içerik gösterilmez.
   - Açıldıktan sonra mektubun tamamı.
   - Bilinmeyen bağlantı için 404 sayfası.
5. JSON API: `POST /api/letters`, `GET /api/letters/{id}` (201 / 400 / 404 / 423 / 200 yanıtları).
6. E-posta bildirimi: GitHub Actions zamanlanmış işi, `X-Cron-Secret` anahtarıyla korunan `POST /api/deliveries/run` uç noktasını çağırır; açılmış ve bildirimi gitmemiş mektuplar için SMTP ile e-posta gönderilir, her mektup için en fazla bir kez.
7. `/health` uç noktası (veritabanı kontrolü dahil) ve yapılandırılmış hata loglaması.
8. Docker ile tek komutla çalıştırma, GitHub Actions CI (lint + test + Docker build), Render üzerinde canlı yayın.

## Kapsam Dışı

Bu sürümde bilinçli olarak yapılmayacaklar:

- Kullanıcı hesabı, giriş/kayıt ve "mektuplarım" listesi (erişim yalnızca tahmin edilemeyen bağlantı ile sağlanır).
- Mektubu oluşturduktan sonra düzenleme veya silme.
- Fotoğraf, ses veya dosya eki.
- Birden fazla alıcı ve toplu (sınıf) kapsülleri.
- Uçtan uca şifreleme (mektuplar sunucuda düz metin saklanır).
- SMS veya mobil bildirim, mobil uygulama.
- Türkiye dışındaki saat dilimleri (tüm saatler UTC+3 kabul edilir).
- İstek sınırlama (rate limiting) ve spam koruması.
