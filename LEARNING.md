# Öğrenme ve AI kullanım notları

Bu belge doğrulanabilen geliştirme notları ile geliştiricinin kişisel olarak doldurması gereken alanları ayırır. Önceki bilgi düzeyi, kişisel öğrenme kaynakları ve çalışma süreleri AI tarafından tahmin edilmemiştir. Teslimden önce aşağıdaki boş alanları kendi deneyiminizle tamamlayın.

## Önceden bilmediğim konular (geliştirici dolduracak)

| Konu (3–5 tane seçin) | Görevden önce ne bilmiyordum? | Gerçekte nereden öğrendim? | Kendi cümlemle açıklama |
|---|---|---|---|
| EF6 ve DbContext | [doldur] | [doldur] | [doldur] |
| Code First migrations ve seed | [doldur] | [doldur] | [doldur] |
| SQL transaction / rollback | [doldur] | [doldur] | [doldur] |
| AJAX ve AntiForgeryToken | [doldur] | [doldur] | [doldur] |
| Eşzamanlı stok kontrolü | [doldur] | [doldur] | [doldur] |

Önerilen resmi okuma kaynakları (bunları önceden okuduğunuz iddia edilmiyor):

- [EF6 transactions](https://learn.microsoft.com/en-us/ef/ef6/saving/transactions)
- [EF6 Code First migrations](https://learn.microsoft.com/en-us/ef/ef6/modeling/code-first/migrations/)
- [MVC AntiForgeryToken](https://learn.microsoft.com/en-us/aspnet/mvc/overview/security/xsrfcsrf-prevention-in-aspnet-mvc-and-web-pages)
- [SQL Server table hints](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table)

## Harcadığım süre (geliştirici dolduracak)

| Bölüm | Gerçek yaklaşık süre |
|---|---|
| Ortam kurulumu ve mevcut modeller | [doldur] |
| Migration / seed | [doldur] |
| Ürün ekranları | [doldur] |
| Sipariş / transaction | [doldur] |
| Test ve hata düzeltme | [doldur] |
| Dokümantasyon / GitHub | [doldur] |

Görevdeki 4–6 saat beklenen efordur; burada gerçekleşmiş süre olarak yazılmamıştır. Davet zamanı ve teslim son tarihi geliştirici tarafından doğrulanmalıdır.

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
