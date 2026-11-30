# YMH219 SpeechApp

YMH 219 Nesne Tabanlı Programlama dersi için geliştirilen Windows Forms uygulaması. Yazılan metni seslendirir ve varsayılan mikrofondan alınan konuşmayı yazıya dönüştürür.

## Kullanılan teknolojiler

- C# ve .NET 8
- Windows Forms
- [System.Speech 8.0.0](https://www.nuget.org/packages/System.Speech/8.0.0)
- Windows konuşma altyapısı, yüklü sesler ve tanıyıcılar

## Kurulum ve çalıştırma

1. Windows 10 veya 11 üzerinde Visual Studio 2022 (17.8 veya üzeri) ile **.NET masaüstü geliştirme** iş yükünü ve .NET 8 SDK'yı kurun.
2. GitHub'dan projeyi klonlayın veya kaynak kodu ZIP olarak indirin.
3. `YMH219-SpeechApp.sln` dosyasını Visual Studio'da açın. NuGet paketinin geri yüklenmesini bekleyin ve **F5** ile uygulamayı başlatın.
4. Mikrofonu kullanmak için Windows'un mikrofon gizlilik ayarlarında masaüstü uygulamalarına erişim izni verin. Seslendirme için varsayılan ses çıkışının açık olduğundan emin olun.

Visual Studio olmadan Windows'ta proje klasöründen `dotnet run --project SpeechApp.csproj` komutu da kullanılabilir.

## Temel özellikler

- **Metni seslendir.** Sol alana bir metin yazın ve **Seslendir** düğmesine basın. **Durdur** okumayı sonlandırır. **Temizle** yazı alanını boşaltır.
- **Konuşmayı yazıya çevir.** **Mikrofonu başlat** düğmesine basın ve durum alanında görüntülenen tanıma dilinde konuşun. Tanınan ifadeler sağ alana yeni satırlar halinde eklenir. **Durdur** dinlemeyi sonlandırır ve **Temizle** tanınan metni siler.
- **Durum ve hata bildirimi.** Alt durum alanı hangi işlemin sürdüğünü gösterir. Mikrofon, ses çıkışı veya Windows konuşma altyapısı kullanılamadığında uygulama neyin kontrol edileceğini bildiren bir uyarı gösterir.

## Ekran görüntüleri

Örnek metin girildikten sonra seslendirme ekranı.

![Seslendirmeye hazır örnek metin](docs/screenshots/metni-seslendir.png)

Windows konuşma tanıyıcısı kullanılamadığında gösterilen bildirim.

![Konuşma tanıma başlatılamadı uyarısı](docs/screenshots/mikrofon-bildirimi.png)

## Bilinen sınırlamalar ve geliştirme notları

- Windows'un `System.Speech` tarafından görülebilen ses ve tanıma paketleri kullanılır. Türkçe desteği varsa tercih edilir. Aksi durumda Windows'un varsayılan sesi veya tanıyıcısı kullanılır. Tanıma, dikteyi destekleyen bir Windows tanıyıcısı gerektirir.
- Mikrofon ve seslendirme sırayla kullanılır. Ses ve metin işleme yereldir. Tanınan metin pencere kapanınca silinir.
- `MainForm` arayüz olaylarını ve durum göstergesini yönetir. `SpeechService` seslendirme ve konuşma tanıma işlemlerini yürütür, olaylarla sonuç bildirir ve kullanılan kaynakları kapatır.

## Öğrenci

İbrahim Yıldırım · 250541040
