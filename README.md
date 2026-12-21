# Mezun Bilgi Sistemi

ASP.NET Core MVC tabanlı mezun bilgi sistemi uygulaması. Veri kaybını önleyen Soft Delete (Geçici Silme) mekanizmasını içerir ve sürüm kontrol standartlarına uygun biçimde GitHub'da yayınlanır.

## 1. Soft Delete (Geçici Silme) Uygulaması
- Model ve Veritabanı Güncellemesi: Temel varlık (Entity) sınıfında varsayılanı `false` olan `bool IsDeleted` alanı (isteğe bağlı `DateTime? DeletedAt`) bulunur ve Migration / tablo ile veritabanına yansıtılır.
- Silme (Delete) İşleminin Güncellenmesi: Fiziksel silme (`Remove`) yerine `IsDeleted = true` yapılır, kaydedilir ve listeleme sayfasına yönlendirilir.
- Listeleme, Filtreleme ve Erişim Kontrolü: `Index`, arama ve filtreleme yalnızca `IsDeleted == false` kayıtlarını getirir; silinmiş kayıtların `Details` ve `Edit` URL'leri `NotFound()` / `HttpNotFound()` döndürür.
- Silinen Kayıtlar ve Geri Yükleme (Restore): Silinen kayıtlar (`IsDeleted == true`) ayrı sayfada listelenir ve `Restore` ile `IsDeleted` tekrar `false` yapılarak ana listeye döner.

## 2. Projeyi GitHub'a Yükleme (Push)
- Depo ve `.gitignore` Yapılandırması: Proje adıyla uyumlu herkese açık (Public) depoda kök dizinde `.gitignore` yer alır; `bin`, `obj`, `.vs/` ve `packages/` klasörleri depoya yüklenmez.
- Git İşlemleri:
  ```bash
  git init
  git add .
  git commit -m "Soft delete ozelligi eklendi"
  git remote add origin [https://github.com/sukransuleozkan-star/MezunBilgiSistemi.git](https://github.com/sukransuleozkan-star/MezunBilgiSistemi.git)
  git push -u origin main
