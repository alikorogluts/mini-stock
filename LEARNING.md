# Öğrenme ve AI kullanım notları

Bu görevi iki güne yayarak tamamladım. Toplam aktif çalışma sürem yaklaşık 4 saatti; bu süre kronometreyle ölçülmüş kesin bir değer değil, geriye dönük tahminimdir. Mevcut MiniStock projemi geliştirirken Codex'ten destek aldım.

## Üzerinde çalıştığım ve pekiştirdiğim konular

Aşağıdaki başlıklar bu görevde ele aldığım konulardır. Görev öncesindeki bilgi düzeyim için ayrı bir kayıt tutmadığımdan bunların tamamını ilk kez öğrendiğimi iddia etmiyorum.

| Konu | Bu görevde üzerinde çalıştığım nokta | Yararlanılan kaynak / çalışma biçimi |
|---|---|---|
| EF6 ve DbContext | Sorguların SQL'e çevrilmesi, nesne değişikliklerinin izlenmesi ve SaveChanges ile kaydedilmesi. Listeleme için AsNoTracking kullanımını inceledim. | Codex açıklamaları; StockDbContext, ProductsController ve mevcut proje kodu. |
| Code First migrations ve seed | Up ile tabloları oluşturma, Down ile geri alma ve başlangıç ürünlerini ekleme. Seed'in mevcut stokları yeniden başlangıç değerlerine döndürmemesi gerektiğini ele aldım. | Codex desteği; InitialCreate ve Configuration dosyaları; migration/seed test sonuçları. |
| Transaction ve rollback | Sipariş, sipariş satırları, stoklar ve hareketlerin birlikte kaydedilmesi. İki SaveChanges çağrısının tek açık transaction içinde kalmasının önemini ele aldım. | Codex açıklamaları; OrderService ve kontrollü hata oluşturulan rollback testi. |
| jQuery AJAX ve AntiForgeryToken | Sayfayı yenilemeden sipariş satırı ekleme/silme ve POST gönderme. Form token'ının isteğe eklenmesini ve sunucuda doğrulanmasını inceledim. | Codex desteği; sipariş Razor görünümü, orders.js ve token'sız HTTP isteği testi. |
| Eşzamanlılık ve sunucu doğrulaması | Son ürünü iki kişinin aynı anda satın alamaması; SKU benzersizliğinin veritabanında korunması; Türkçe fiyat girişinin sunucuda doğrulanması. | Codex açıklamaları; UPDLOCK/HOLDLOCK kullanılan sorgu, unique index ve eşzamanlılık/decimal testleri. |

Bu açıklamalar AI desteğiyle hazırlanmıştır; testleri ve kod değişikliklerini AI olmadan tek başıma yaptığım anlamına gelmez. Görüşme öncesinde kod akışını kendi başıma açıklayabilecek şekilde tekrar etmem gerekiyor.

Ek çalışma için resmi kaynaklar (tamamını şahsen okuduğuma dair bir iddia değildir):

- [EF6 transactions](https://learn.microsoft.com/en-us/ef/ef6/saving/transactions)
- [EF6 Code First migrations](https://learn.microsoft.com/en-us/ef/ef6/modeling/code-first/migrations/)
- [MVC AntiForgeryToken](https://learn.microsoft.com/en-us/aspnet/mvc/overview/security/xsrfcsrf-prevention-in-aspnet-mvc-and-web-pages)
- [SQL Server table hints](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table)

## Harcadığım süre

**Takvim süresi: 2 gün. Toplam aktif efor: yaklaşık 4 saat.** İki gün boyunca kesintisiz çalışmadım; çalışma bu iki güne yayıldı.

| Bölüm | Süre kaydı |
|---|---|
| Ortam kurulumu ve mevcut modeller | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |
| Migration / seed | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |
| Ürün ekranları | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |
| Sipariş / transaction | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |
| Test ve hata düzeltme | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |
| Dokümantasyon / GitHub | Toplam süreye dahil; ayrı bölüm süresi kaydedilmedi. |

Bölümler için güvenilir bir dakika dağılımı veremiyorum. Yaklaşık 4 saatlik toplam kendi tahminimdir; görevde belirtilen 4–6 saatlik beklenen eforun ölçülmüş sonuç olarak aktarılması değildir.

## AI nerede kullanıldı?

Mevcut çözümü inceleme, eksik ürün CRUD ekranları, sunucu decimal doğrulaması, AJAX sipariş formu, transaction ve kilitleme kodu, hata yönetimi, test programları, bağlantı sırrını ayırma, README/öğrenme taslağı ve Git işlemlerinde Codex kullanıldı. Mevcut model, ilk migration, seed ve listeleme kodu korunarak devam edildi. Bu tamamlamayı tamamen AI kullanmadan yazmış gibi sunmamalıyım.

## Gerçek sorunlar ve düzeltmeler

- Kullanıcının aktardığı önceki hata: fiyat için RangeAttribute Türkçe kültürde sorun çıkardı; mevcut PriceRangeAttribute incelendi, iki ondalık basamak kontrolü eklendi. Önceki görüşmenin tüm ayrıntıları bilinmiyor.
- İncelemede `ProductFormViewMode.cs` diskteydi ancak `.csproj` içinde Compile girdisi yoktu; eklendi. Ürün ekleme ekranı/controller action'larının mevcut olmadığı doğrulandı.
- Bu AI oturumunun ilk test kodunda LINQ sorgusunda `ids[3]` kullanıldı; EF6 `NotSupportedException` verdi. Dizi/listeden değer sorgu dışında yerel değişkene alındı ve test tekrar çalıştırıldı. İlk başarısız koşu başarılı olarak raporlanmadı.
- Görsel kontrolde Razor ekranındaki Türkçe karakterler bozuk göründü. Web.config globalization'a açık UTF-8 file/request/response encoding eklendi; tarayıcıda tekrar doğrulandı.
- İlk git push kimlik doğrulaması olmadığı için reddedildi. Bağlı GitHub connector oturumunun yerel git push oturumu olmadığı görüldü; Git Credential Manager cihaz girişi istendi.
- Salt `if (Stock >= quantity)` kontrolünün eşzamanlı isteklere yeterli olmadığı dikkate alındı. Okuma ve güncelleme aynı transaction içindeki SQL kilitleriyle korundu.

## Görüşme için kısa anlatım

**EF6:** C# nesnelerini SQL tablolarına eşler. DbContext sorguları çalıştırır, değişen nesneleri takip eder ve SaveChanges ile yazar. Listelemede AsNoTracking gereksiz takibi kapatır.

**Migrations:** Şemanın sürümlü değişiklikleridir. Up uygular, Down geri alır. Model kodunu değiştirmek tek başına var olan tabloyu değiştirmez. İlk migration dört tabloyu, ilişkileri, unique index'i ve CHECK kısıtlarını kurar.

**Seed:** Kurulumun başlangıç ürünlerini ekler. Mevcut stokları tekrar başlangıç değerlerine döndürmek yanlış olur; mevcut seed yalnızca ürün tablosu boşsa çalışır.

**Transaction:** Sipariş, satırlar, stok ve hareketler tek iş birimidir. İki SaveChanges tek açık transaction içindedir. Commit bütününü onaylar; hata olunca commit yapılmadan transaction kapanır ve rollback tüm yazmaları geri alır.

**AntiForgeryToken:** Sayfa form token'ı ve çerez birlikte doğrulanır. jQuery serialize formdaki gizli token'ı POST'a ekler. Sunucu action çalışmadan doğrular. Tek başına kimlik doğrulama/yetkilendirme sistemi değildir.

**Sunucu doğrulaması:** Tarayıcı denetimleri değiştirilebilir. Bu yüzden geçerli müşteri, ürün, adet ve stok sunucuda kontrol edilir. Fiyat istemciden alınmaz; ürün tablosundan okunur. UnitPrice geçmiş fiyatın anlık kopyasıdır.

**Eşzamanlılık:** UPDLOCK ile aynı ürün için yarışan siparişler sıraya girer; HOLDLOCK kilidi işlem sonuna kadar korur. İkinci kullanıcı ilk işlemden sonraki stoğu görür. Ürünleri Id sırasıyla kilitlemek ters sıralı beklemeleri azaltır.

**SKU benzersizliği:** Ön sorgu kullanıcıya erken hata verir, unique index ise iki isteğin aynı anda geçmesi durumunda kesin güvence sağlar. Duplicate key hatası alan hatasına çevrilir.

Kendi başıma açıklama provası: `OrdersController.Create` → `OrderService.Create` → kilitli ürün sorgusu → fiyat/stok kontrolü → ilk SaveChanges → hareketler → ikinci SaveChanges → Commit. Ardından `Tests` klasöründeki rollback ve eşzamanlılık testlerini okuyup her assertion'ın neden gerekli olduğunu anlatmalıyım.

- Tasarım iyileştirmesi sırasında yeni derlemede proje dosyasının sipariş sınıfları ve decimal binder için Compile girdilerini içermediği görüldü. Kayıtlar eklendi; Razor derlemesi, 22 LocalDB ve 17 HTTP kontrolü yeniden başarılı çalıştı. Yeni CSS için sürümlü dosya adresi kullanılarak tarayıcının eski stili göstermesi giderildi.
