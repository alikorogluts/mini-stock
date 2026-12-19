# MiniStock

.NET Framework 4.8, ASP.NET MVC 5.2.9 ve Entity Framework 6.5.1 ile küçük stok/sipariş uygulaması. Razor, jQuery 3.7 ve Bootstrap kullanır. Mevcut proje geliştirilmiştir; yeni bir uygulama iskeleti kurulmamıştır.

## Uygulama ekranları

Orijinal ASP.NET MVC 5 Razor ürün ve sipariş listeleme görünümleri, aynı CSS dosyaları ve sentetik örnek kayıtlarla yerel .NET 10 uyumluluk önizlemesinde çalıştırılmıştır. Görüntüler gerçek kaynak tasarımını gösterir; Windows MVC 5 uygulaması ve SQL Server işlemleri bu önizlemede test edilmemiştir. Depodaki .NET Framework 4.8 kaynakları aynen korunur.

**Ürün listesi**

[![MiniStock ürün listesi](docs/screenshots/products.jpg)](docs/screenshots/products.jpg)

**Sipariş listesi**

[![MiniStock sipariş listesi](docs/screenshots/orders.jpg)](docs/screenshots/orders.jpg)

## Kurulum

1. Windows üzerinde Visual Studio'nun **ASP.NET ve web geliştirme** iş yükü, .NET Framework 4.8 targeting pack ve SQL Server Express LocalDB gerekir. Geliştirme/test ortamı Visual Studio 2026 Community'dir. Visual Studio 2022 için klasik `MiniStock.sln` dosyası da depoya eklenmiştir; `.sln` ve `.slnx` aynı mevcut projeyi açar.
2. Depoyu klonlayın ve `MiniStock.sln` dosyasını açın (Visual Studio 2022 için önerilen giriş dosyası). Solution Explorer'da NuGet paketlerini geri yükleyin. Alternatif: `nuget restore MiniStock/packages.config -PackagesDirectory packages`.
3. `MiniStock/ConnectionStrings.example.config` dosyasını aynı klasörde `ConnectionStrings.config` adıyla kopyalayın. Örnek, Windows kimlik doğrulamalı LocalDB kullanır:

   ```xml
   <connectionStrings>
     <add name="StockDb"
          connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=MiniStock;Integrated Security=True;MultipleActiveResultSets=True"
          providerName="System.Data.SqlClient" />
   </connectionStrings>
   ```

   SQL Express için sunucuyu `.\SQLEXPRESS` yapın. Mevcut uzak veritabanını kullanan geliştirici kendi bağlantısını bu dosyada tutabilir. **Bu dosya Git tarafından ignore edilir.** Web.config, `<connectionStrings configSource="ConnectionStrings.config" />` ile onu yükler. Hosting'e yayımlarken gerçek dosyayı ayrıca güvenli şekilde yerleştirin; örnek dosya otomatik olarak gerçek dosyaya dönüşmez.
4. Visual Studio Package Manager Console'da varsayılan projeyi MiniStock seçip çalıştırın:

   ```powershell
   Update-Database -ProjectName MiniStock -StartupProjectName MiniStock
   ```

   Migration zaten vardır; tekrar `Enable-Migrations` veya yeni `InitialCreate` üretmeyin. Dört tablo, foreign key'ler, benzersiz SKU indeksi ve CHECK kısıtları oluşur. Boş ürün tablosuna Kalem 100, Defter 50, Silgi 3, Cetvel 1, Çanta 0 eklenir. Seed mevcut ürünlerin stoklarını sıfırlamaz.
5. MiniStock'u başlangıç projesi seçip F5 veya Ctrl+F5 ile çalıştırın. Başlangıç sayfası ürün listesidir. Visual Studio kendi IIS Express adresini açar.

## Ekranlar ve kurallar

- `/Products`: ada göre arama, SQL üzerinde `Count`, kararlı `OrderBy(Name).ThenBy(Id)`, `Skip/Take` ile sayfa başına 10 kayıt.
- `/Products/Create` ve `/Products/Edit/{id}`: ad/SKU zorunlu, SKU benzersiz, fiyat pozitif ve decimal(18,2) sınırında, stok negatif olamaz. Türkçe fiyat `12,50` şeklinde girilir; noktalı veya ikiden fazla ondalıklı giriş reddedilir. Alan hataları ilgili alanın yanında görünür. Basitlik için ürün formunda doğrulama sunucuda yapılır.
- SKU önce sorgulanır, ancak yarış koşullarını asıl önleyen veritabanındaki unique index'tir. SQL 2601/2627 hataları SKU alanında anlaşılır mesaja çevrilir.
- Ürün düzenlemede `UPDATE ... WHERE Id=... AND Stock=OriginalStock` kullanılır. Form açıkken sipariş stoğu değiştirmişse eski stokla üzerine yazılmaz; formu yenilemek gerekir. Bu, genel bir tüm-alanlar versiyonlama sistemi değildir.
- `/Orders/Create`: jQuery ile satır ekleme/silme, en çok 100 satır, AJAX form POST. Aynı ürün iki satırda gelirse reddedilir. Müşteri adı, ürün ve adet sunucuda doğrulanır. Başarıda sipariş numarası gösterilir; yetersiz stokta ürün adı gösterilir.
- `/Orders`: tüm siparişler, satır sayısı ve toplam tutar tek SQL projeksiyonuyla yüklenir; lazy loading kapalıdır. N+1 listeleme sorgusu yoktur.
- `/Products/History/{id}`: ürünün sipariş stok hareketleri, `Sipariş #id` açıklaması ve UTC tarih. Ürün ekranından yapılan manuel stok düzeltmeleri sipariş hareketi oluşturmaz.
- İstemciden fiyat/toplam alınmaz. `UnitPrice`, veritabanından okunan sipariş anındaki fiyatın kopyasıdır. Sonraki fiyat değişiklikleri eski siparişi etkilemez.
- Tüm veri değiştiren controller action'larında `[HttpPost, ValidateAntiForgeryToken]` vardır. AJAX `serialize()` ile gizli token'ı gönderir. SQL ve framework hata ayrıntıları kullanıcıya verilmez.

## Transaction ve son ürünün eşzamanlı satışı

`Services/OrderService.cs` tek context üzerinde `BeginTransaction(ReadCommitted)` açar. Her ürün artan Id sırasıyla parametrik `SELECT ... WITH (UPDLOCK, HOLDLOCK)` sorgusuyla okunur. Kilitler transaction sonuna kadar tutulur. İki işlem son Cetvel'i isterse ikinci işlem ilkini bekler, ardından stok 0 görüp reddedilir. Aynı kilit sırası deadlock riskini azaltır; deadlock/bağlantı hatasında genel hata verilir, otomatik sipariş tekrar gönderimi yapılmaz.

İlk `SaveChanges`, siparişi, satırları ve stokları yazar; sipariş numarası elde edilince hareketler `Sipariş #numara` açıklamasıyla ikinci `SaveChanges` ile yazılır. **İkisi de aynı açık SQL transaction içindedir.** En sonda `Commit` çalışır. Herhangi bir hata `using` bloğundan commit olmadan çıkarsa transaction dispose edilir ve rollback olur. İlk kayıttan sonra hareket eklemesi başarısız olsa bile stok ve sipariş kalmaz. Testte bu hata EF command interceptor ile özellikle üretilmiştir.

Microsoft kaynakları: [EF6 transaction](https://learn.microsoft.com/en-us/ef/ef6/saving/transactions), [SQL kilit ipuçları](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table), [AntiForgeryToken](https://learn.microsoft.com/en-us/aspnet/mvc/overview/security/xsrfcsrf-prevention-in-aspnet-mvc-and-web-pages).

## Kabul senaryolarını elle deneme

Mevcut verileri silmeyin veya seed'i stok sıfırlamak için değiştirmeyin. Ayrı LocalDB veritabanı adı seçerek `Update-Database` çalıştırın. A ve B'yi birbirinden bağımsız başlangıç stoklarıyla denemek için ayrı test veritabanları kullanın.

| Senaryo | İşlem | Beklenen |
|---|---|---|
| A | Müşteri girin; Kalem × 2 ve Defter × 5 siparişi gönderin | Sipariş numarası; stoklar 98/45; 2 satır, 2 hareket, toplam 220 TL |
| B | Başlangıç stoklarıyla Kalem × 2 ve Silgi × 5 gönderin | Silgi için hata; Kalem 100, Silgi 3; Orders/OrderLines/StockMovements sayıları aynı |
| C | Sipariş sayfasında DevTools Console'dan aşağıdaki token'sız isteği gönderin | HTTP hata cevabı; stok ve kayıt sayıları değişmez |

```javascript
$.ajax({
  url: '/Orders/Create', type: 'POST',
  data: { CustomerName: 'Token kontrolü', 'Lines[0].ProductId': 1, 'Lines[0].Quantity': 1 }
}).fail(function (xhr) { console.log(xhr.status); });
```

Token hatası MVC filtre katmanında action çalışmadan reddedilir (bu uygulamada HTTP 500, genel hata sayfası). Başarılı sipariş için sayfadaki normal butonu kullanın. Son Cetvel için iki ayrı tarayıcı/oturumdan aynı anda 1 adet gönderin; yalnızca biri başarılı olmalıdır.

SSMS ile önce/sonra kontrolü:

```sql
SELECT Name, Sku, Stock FROM dbo.Products ORDER BY Id;
SELECT COUNT(*) AS OrdersCount FROM dbo.Orders;
SELECT COUNT(*) AS LinesCount FROM dbo.OrderLines;
SELECT COUNT(*) AS MovementsCount FROM dbo.StockMovements;
SELECT * FROM dbo.StockMovements ORDER BY Id DESC;
```

## Tekrarlanabilir otomatik testler

Depo kökünde PowerShell 7 ile:

```powershell
# Derleme ve Razor view derlemesi; SQL testi değil
./Tests/Run-Tests.ps1

# Yeni, ayrı LocalDB veritabanı: migration Up/Down/Up, seed ve işlem testleri
./Tests/Run-Tests.ps1 -LocalDb

# Yapılandırılmış SQL üzerinde benzersiz TEST- ürünleri oluşturup temizler
./Tests/Run-Tests.ps1 -RunSql

# Uygulama çalışırken: URL'yi Visual Studio adresinizle değiştirin
./Tests/Http-Smoke.ps1 -BaseUrl http://localhost:53721
```

`-LocalDb` sadece kendisinin ürettiği `MiniStockAcceptance_<GUID>` veritabanını kaldırır; `MiniStock` veritabanını silmez. SQL testleri mevcut ürünleri değiştirmez; yalnızca bu koşunun benzersiz test ürünlerini/siparişlerini temizler. Identity numaralarında boşluk oluşması normaldir. Test sonuç klasörü ve bağlantı kopyaları ignore edilir. HTTP testi uygulamayla aynı yapılandırılmış veritabanına erişmelidir; test sırasında başka kullanıcı işlemi yapmayın (C önce/sonra sayıları karşılaştırılır).

İşlem testinde A'nın ardından B, Kalem'in 98 olan güncel stoğunun değişmediğini kontrol eder; elle bağımsız B senaryosunda başlangıç stoğu 100'dür. Başlangıç ürünlerinin kendileri otomatik testlerde kullanılmaz.

## Doğrulama durumu — 20 Ekim 2026

- Debug derlemesi ve Razor view derlemesi başarılı.
- Mevcut uzak SQL Server'da A/B, son Cetvel yarışı, fiyat kopyası, geçersiz/yinelenen satırlar ve Türkçe decimal dahil 20 kontrol başarılı.
- Ayrı LocalDB üzerinde migration Up/Down/Up, seed'in mevcut stoğu koruması ve işlem kontrolleri başarılı. İkinci SaveChanges sırasında hata enjeksiyonu dahil 22 kontrol geçti; ayrıntılar TESTING.md dosyasındadır.
- IIS Express üzerinden C: token'sız POST reddi ve veritabanının aynı kalması; sayfalar, alan doğrulamaları, AJAX hata cevabı ve eşzamanlı SKU ekleme doğrulandı.
- Tarayıcıda dinamik satır ekleme/silme ve Türkçe karakterler kontrol edildi.

## Şartname farkları ve kapsam

Bu çalışma makinesindeki varsayılan bağlantı kullanıcının isteğiyle MonsterASP uzak SQL Server olarak korundu. Bu, şartnamenin SQL Server Express/LocalDB koşuluyla aynı değildir. **LocalDB kurulumu ve ayrı LocalDB üzerinde gerçek testler tamamlandı; teslim demosu için örnek LocalDB yapılandırması kullanılabilir.** Connection string Web.config'in `configSource` mekanizmasıyla dış dosyadadır; gerçek şifre public repoya girmez.

Stored procedure bonusu uygulanmadı; zorunlu işlem akışı ve eşzamanlılık bonusu tamamlandı. Kullanıcı girişi/yetki yönetimi, sipariş idempotency anahtarı ve üretim izleme sistemi görev kapsamına eklenmedi. Ağ cevabı kaybolursa yeniden sipariş vermeden önce liste kontrol edilmelidir.

## Git ve sırlar

İlk incelemede bu klasörde `.git` ve geçmiş yoktu; verilen uzak depo boştu. İlk gerçek commit, mevcut kaynakları ve bağlantının dışarı alınmasını kaydetti. Sonraki commit'ler gerçek çalışma aşamalarına aittir; tarih değiştirme veya geçmiş üretme yapılmadı. `bin`, `obj`, `.vs`, `packages`, kişisel ayarlar ve gerçek bağlantı dosyası ignore edilir. Bu yeni geçmişte gerçek bağlantı sırrı bulunmadığı ayrıca kontrol edilir. Başka klasör/depolarda geçmiş sızıntısı olup olmadığı bu kontrolün kapsamı dışındadır.


