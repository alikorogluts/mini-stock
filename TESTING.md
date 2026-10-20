# Test sonuçları — 20 Ekim 2026

## Gerçek çalıştırmalar

| Ortam / kontrol | Sonuç |
|---|---|
| VS 2026 MSBuild, .NET Framework 4.8 Debug + MvcBuildViews=true | Başarılı, 0 derleme hatası |
| MonsterASP SQL Server, kontrollü ürünlerle işlem testleri | 20/20 kontrol geçti |
| Ayrı SQL Server LocalDB, migration Up/Down/Up ve seed | Geçti |
| Ayrı LocalDB, genişletilmiş işlem testleri | 22/22 kontrol geçti |
| IIS Express, HTTP form/token/SKU/sayfalama kontrolleri | 17/17 kontrol geçti |
| Tarayıcı, jQuery satır ekleme/silme ve Türkçe metin | Geçti |

## Kapsam

- A: test Kalem/Defter stokları 100/50 → 98/45; toplam 220; 2 sipariş satırı ve 2 hareket.
- B: ardından yetersiz test Silgi siparişi reddedildi; Kalem 98 olarak kaldı, Silgi 3; üç işlem tablosunda kayıt sayısı değişmedi. Üretimdeki başlangıç ürünleri değiştirilmedi.
- C: token'sız HTTP POST hata cevabı verdi; Orders, OrderLines, StockMovements sayıları ve toplam stok aynı kaldı.
- İki eşzamanlı service isteğinde son test Cetvel için 1 başarı / 1 ret; stok 0, tek hareket.
- İki eşzamanlı gerçek ürün ekleme HTTP isteğinde aynı SKU için tek kayıt ve kaybeden formda alan hatası; Türkçe `12,50` SQL'e 12.50 kaydedildi.
- Sipariş fiyat kopyası, sıfır adet, olmayan ürün, yinelenen satır, eski stokla düzenlemenin engellenmesi, CHECK kısıtlarının varlığı.
- Genişletilmiş LocalDB testinde EF command interceptor, ikinci SaveChanges sırasında hareket INSERT'ine kontrollü hata verdi: ilk SaveChanges'daki sipariş, satırlar ve stok güncellemesi rollback oldu.
- Aynı adlı 12 kontrollü ürünle arama ve 10+2 sayfalama; aynı sayfa tekrar okunduğunda sıra aynı.
- Seed ikinci kez çalıştırıldığında değiştirilmiş stok korunuyor. Down uygulandıktan sonra dört tablo yok, tekrar Up başarılı.

Testlerdeki kontrollü ürünler/siparişler ve yalnızca test için oluşturulan LocalDB veritabanları temizlendi. Uzak veritabanındaki başlangıç ürünleri korunuyor. Identity değerlerinde boşluklar oluşabilir.

## Sınırlar

HTTP testi çalışan IIS Express uygulamasına yapıldı. ASP.NET oturumlu iki tarayıcıyla gerçek kullanıcı tıklaması üzerinden son ürün yarışı yapılmadı; aynı sunucu iş akışı iki ayrı DbContext/SQL bağlantısı üzerinde paralel test edildi. İki gerçek HTTP isteğiyle SKU yarışı ayrıca test edildi. Stored procedure bonusu test edilmedi, çünkü uygulanmadı.

İlk SQL test koşusu test kodundaki LINQ çeviri hatası nedeniyle başarısızdı; düzeltme sonrası tüm kontroller yeniden çalıştırıldı. Sonradan eklenen rollback hata enjeksiyonu LocalDB'de çalıştırıldı; uzak SQL için 20 kontrol sonucu, LocalDB için 22 kontrol sonucu ayrı raporlanmıştır.

## Tasarım güncellemesi sonrası

Ürün, sipariş, ürün formu ve stok geçmişi Razor ekranları ortak CSS düzenine taşındı. Proje dosyasındaki eksik derleme/içerik girdileri tamamlandı. Razor dahil derleme, LocalDB migration/seed ve 22 işlem kontrolü ile 17 HTTP kontrolü yeniden geçti. Tarayıcıda yeni stil ve sipariş satırı ekleme/silme doğrulandı.

## Klasik solution dosyası

Visual Studio 2022 için MiniStock.sln eklendi. Var olan proje GUID'i ve proje yolu korunarak Debug/Release Any CPU yapılandırmaları tanımlandı. Yeni .sln üzerinden Debug ve Razor derlemesi VS 2026 MSBuild ile başarılı oldu. Bu makinede yalnızca Visual Studio 2026 bulunduğundan VS 2022 arayüzünde açılış testi yapılmadı.
