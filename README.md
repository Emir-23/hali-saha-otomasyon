# Halı Saha Otomasyon Sistemi

Nesne Tabanlı Programlama dönem projesi: WinForms masaüstü uygulaması ile halı saha rezervasyonu, ürün satışı, kasa ve Gemini tabanlı doluluk/gelir analizi.

## Teknolojiler

- C# / .NET 9 / Windows Forms
- Entity Framework Core + MySQL (yerel, XAMPP)
- Katmanlı mimari: `HaliSaha.UI` · `HaliSaha.Business` · `HaliSaha.Data`
- Google Gemini API (işletme analizi)
- DevExpress (kurulum sonrası arayüz bileşenleri eklenecek)

## Kurulum

### 1. MySQL (XAMPP)

1. XAMPP Control Panel'den **MySQL**'i başlatın.
2. Varsayılan bağlantı: `root` / şifresiz, veritabanı uygulama ilk açılışta oluşur (`halisaha`).

İsterseniz elle:

```sql
CREATE DATABASE IF NOT EXISTS halisaha CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

### 2. Yapılandırma

`src/HaliSaha.UI/appsettings.json` içinde bağlantı dizesini kontrol edin:

```json
"ConnectionStrings": {
  "Default": "Server=127.0.0.1;Port=3306;Database=halisaha;User=root;Password=;"
}
```

### 3. Gemini API anahtarı

1. [Google AI Studio](https://aistudio.google.com/apikey) üzerinden API key alın.
2. Güvenli yol (önerilen):

```powershell
cd src/HaliSaha.UI
dotnet user-secrets init
dotnet user-secrets set "Gemini:ApiKey" "SizinAnahtarınız"
```

API anahtarını GitHub'a **yüklemeyin**.

### 4. Çalıştırma

```powershell
cd "C:\Projelerim\Halı saha otomasyon sistemi"
dotnet restore
dotnet run --project src/HaliSaha.UI
```

veya Visual Studio ile `HaliSahaOtomasyon.sln` dosyasını açın.

## Varsayılan kullanıcılar

| Kullanıcı | Şifre       | Rol     |
|-----------|-------------|---------|
| admin     | admin123    | Admin   |
| gorevli   | gorevli123  | Görevli |

## Modüller

- Giriş / rol (Admin, Görevli)
- Saha yönetimi
- Müşteri CRUD
- Rezervasyon (çakışma kontrolü, yoğun saat fiyatlandırması)
- Ürün / stok
- Ürün satışı + ödeme
- AI analiz: boş saatler, doluluk, gelir, kampanya önerisi (Gemini)

## OOP vurguları

- Kalıtım: `BaseEntity`
- Interface + servis katmanı
- Çok biçimlilik: `IFiyatlandirmaStratejisi` (`Standart` / `YoğunSaat`)
- Kapsülleme / doğrulama
- `try/catch` + `BusinessException`
- Generic koleksiyonlar

## DevExpress notu

Dönem föyü DevExpress zorunlu kılıyor. Trial'ı projeye başladığınız haftaya yakın kurun (`devexpress.com/products/try`). Kurulumdan sonra GridControl / LayoutControl ile mevcut formlar zenginleştirilecek.
