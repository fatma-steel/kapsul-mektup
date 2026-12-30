# Kapsül Mektup

## Proje Özeti

Kapsül Mektup, geleceğe kilitli mektup bırakmanızı sağlayan bir web uygulamasıdır. Bir mektup yazar, açılış zamanını seçer ve kilitlersiniz; o zamana kadar mektuba yalnızca geri sayım gösteren bir bağlantı ile ulaşılır, zamanı geldiğinde mektup okunabilir hale gelir. Bağlantıyı mektubu bırakmak istediğiniz kişiyle paylaşırsınız.

## Canlı Erişim

- **Canlı Uygulama:** https://kapsul-mektup.onrender.com
- **Health Check:** https://kapsul-mektup.onrender.com/health
- **Demo Videosu:** https://youtu.be/DEMO-VIDEO-LINKI

> Uygulama Render'ın ücretsiz planında çalışır. Uyku moduna geçmemesi için UptimeRobot `/health` adresini 5 dakikada bir kontrol eder.

## Özellikler

- Gönderen, başlık, metin, ve açılış zamanı (Türkiye saati) ile mektup oluşturma
- Açılış zamanı en az 1 dakika, en fazla 10 yıl sonrası olabilir; hatalı girişlerde açıklayıcı mesajlar
- Kopyalanabilir, tahmin edilemeyen mektup bağlantısı
- Kilitli mektupta canlı geri sayım ve `423 Locked` durum kodu; içerik zamanından önce hiçbir yanıtta yer almaz
- JSON API, `/health` uç noktası, yapılandırılmış loglama

## Teknolojiler

| Alan | Teknoloji |
| --- | --- |
| Uygulama | .NET 10, ASP.NET Core MVC + Web API, Razor |
| Veritabanı | Entity Framework Core 10, PostgreSQL (Neon) üretimde, SQLite yerelde ve testlerde |
| Test | xUnit, Microsoft.AspNetCore.Mvc.Testing, FakeTimeProvider |
| Kalite | `dotnet format` (lint), `.editorconfig` |
| Altyapı | Docker, Docker Compose, GitHub Actions, Render |
| İzleme | UptimeRobot (`/health`, 5 dakikada bir) |
| YZ aracı | Claude (Anthropic) |

## Kurulum ve Çalıştırma

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download) veya Docker

### Docker ile (tek komut)

```bash
cp .env.example .env
docker compose up --build
```

Uygulama http://localhost:8080 adresinde açılır. Compose dosyası uygulamayla birlikte bir PostgreSQL konteyneri de başlatır.

### .NET SDK ile

```bash
dotnet restore
dotnet run --project src/KapsulMektup
```

Ortam değişkeni verilmezse uygulama proje klasöründe `kapsul.db` adlı bir SQLite dosyası oluşturur.

### Testler ve lint

```bash
dotnet format --verify-no-changes
dotnet test
```

Ayrıntılar için: [docs/04_TEST_REPORT.md](docs/04_TEST_REPORT.md)

## Ortam Değişkenleri

| Değişken | Zorunlu | Açıklama |
| --- | --- | --- |
| `DATABASE_URL` | Üretimde evet | PostgreSQL adresi (`postgresql://kullanici:sifre@sunucu/veritabani?sslmode=require`). Boşsa SQLite kullanılır. |
| `SQLITE_PATH` | Hayır | SQLite dosya yolu (varsayılan `kapsul.db`, Docker'da `/tmp/kapsul.db`). |
| `PORT` | Hayır | Render gibi platformların verdiği port. |

Gerçek değerler asla repoya eklenmez; şablon için `.env.example` dosyasına bakın.

## Canlıya Alma

1. **Veritabanı:** [Neon](https://neon.tech) üzerinde ücretsiz bir PostgreSQL projesi açın ve bağlantı adresini (`postgresql://...`) kopyalayın.
2. **Render:** [Render](https://render.com) üzerinde *New → Web Service* ile bu GitHub deposunu bağlayın. *Language* olarak **Docker** seçin, plan olarak *Free* seçin.
3. **Ortam değişkeni (Render → Environment):** `DATABASE_URL` (Neon'un *Connect* penceresinden kopyalanan tam adres).
4. **Health check (Render → Settings):** *Health Check Path* alanına `/health` yazın.
5. **Uyku modunu önleme:** [UptimeRobot](https://uptimerobot.com) üzerinde `https://kapsul-mektup.onrender.com/health` adresi için 5 dakikalık bir HTTP izleyicisi oluşturun; böylece ücretsiz plan uygulamayı uykuya almaz.

## API

| Metot | Yol | Açıklama |
| --- | --- | --- |
| `GET` | `/health` | Sağlık kontrolü |
| `POST` | `/api/letters` | Mektup oluşturur (`201`, `400`) |
| `GET` | `/api/letters/{id}` | Mektubu getirir (`200` açık, `423` kilitli, `404`) |

```bash
curl -X POST https://kapsul-mektup.onrender.com/api/letters \
  -H "Content-Type: application/json" \
  -d '{"senderName":"Fatma","title":"Deneme","body":"Merhaba gelecek!","unlockAt":"2027-01-01T00:00:00+03:00"}'
```

Ayrıntılar için: [docs/02_ARCHITECTURE.md](docs/02_ARCHITECTURE.md)

## Proje Yapısı

```text
.
├── .github/workflows/
│   └── ci.yml                 # Lint, build, test ve Docker build
├── docs/                      # PRD, mimari, YZ günlüğü, test raporu
├── src/KapsulMektup/
│   ├── Controllers/           # MVC ve API controller'ları
│   ├── Data/                  # AppDbContext
│   ├── Models/                # Veri, form ve yanıt modelleri
│   ├── Services/              # İş mantığı ve zaman yardımcıları
│   ├── Views/                 # Razor sayfaları
│   └── wwwroot/               # CSS ve JavaScript
├── tests/KapsulMektup.Tests/
│   ├── Unit/                  # Birim testleri
│   ├── Integration/           # HTTP üzerinden uçtan uca testler
│   └── Support/               # Test yardımcıları
├── AGENTS.md                  # YZ kodlama asistanı kuralları
├── Dockerfile
├── docker-compose.yml
└── SUBMISSION.json
```

## Dokümantasyon

- [Ürün Gereksinimleri (PRD)](docs/01_PRD.md)
- [Sistem Mimarisi](docs/02_ARCHITECTURE.md)
- [YZ Kullanım Günlüğü](docs/03_AI_WORKFLOW.md)
- [Test Raporu](docs/04_TEST_REPORT.md)

## Ekip

| İsim | Rol |
| --- | --- |
| Fatma Çelik | PRD & Backend |
| Emir Güven | Frontend & Dokümantasyon |
| Hamza Burak Yamuk | DevOps & QA |
