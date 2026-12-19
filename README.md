<div align="center">

# ✉️ Postane — .NET 10 & ASP.NET Core Identity E-Posta ve Mesajlaşma Sistemi

**ASP.NET Core MVC, ASP.NET Core Identity, Entity Framework Core ve MailKit (SMTP) ile geliştirilmiş; güvenli kimlik doğrulama, kullanıcı bazlı bağımsız mesaj durumları ve canlı analitik dashboard sunan modern web tabanlı mesajlaşma uygulaması.**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC%20%26%20Identity-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/)
[![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?style=for-the-badge&logo=nuget&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![SQL Server](https://img.shields.io/badge/MS%20SQL%20Server-Database-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![MailKit](https://img.shields.io/badge/MailKit-5.0%20SMTP-2E7D32?style=for-the-badge&logo=gmail&logoColor=white)](https://github.com/jstedfast/MailKit)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)](https://getbootstrap.com/)
[![Chart.js](https://img.shields.io/badge/Chart.js-4.4-FF6384?style=for-the-badge&logo=chartdotjs&logoColor=white)](https://www.chartjs.org/)

</div>

---

## 📑 İçindekiler

- [Proje Hakkında](#-proje-hakkında)
- [Mimari Genel Bakış](#-mimari-genel-bakış)
- [Öne Çıkan Özellikler](#-öne-çıkan-özellikler)
- [Kimlik Doğrulama & SMTP Akışı](#-kimlik-doğrulama--smtp-akışı)
- [Veritabanı Şeması (ERD)](#-veritabanı-şeması-erd)
- [Teknoloji Yığını](#-teknoloji-yığını)
- [Klasör Yapısı](#-klasör-yapısı)
- [Uygulama Rotaları](#-uygulama-rotaları)
- [Kurulum ve Çalıştırma](#-kurulum-ve-çalıştırma)
- [Teşekkür](#-teşekkür)

---

## 🎯 Proje Hakkında

**Postane (`MYAcademy_IdentityEmailProject`)**, **M&Y Yazılım Eğitim Akademi Danışmanlık** bünyesinde, **Murat Yücedağ** rehberliğinde geliştirilen kapsamlı bir kurumsal kimlik doğrulama ve iç mesajlaşma platformudur.

Uygulama; sadece gelen/giden kutusu listelemekten ibaret olmayıp, gerçek bir e-posta istemcisinin temel davranışlarını **(SMTP tabanlı 6 haneli doğrulama kodu, token tabanlı HTML şifre sıfırlama, taslak yönetimi, gönderen/alıcı bazlı bağımsız etiketleme ve yıldızlama, çift aşamalı Soft/Hard Delete, asenkron AJAX yıldızlama ve Chart.js tabanlı analitik dashboard)** tek bir temiz mimari altında bir araya getirir.

---

## 🏗️ Mimari Genel Bakış

Uygulama, ASP.NET Core MVC deseni üzerine inşa edilmiş olup, tekrar kullanılabilir arayüz parçaları için **ViewComponent** mimarisini, veri erişimi için **EF Core Code-First** yaklaşımını ve güvenlik katmanı için **ASP.NET Core Identity** altyapısını kullanır.

```mermaid
flowchart TD
    Client["Tarayıcı (Bootstrap 5.3 + Vanilla JS + Chart.js + Zarf Animasyonları)"]

    subgraph ASPNET["ASP.NET Core MVC (.NET 10.0)"]
        MW["Middleware Pipeline (HTTPS, StatusCodePages 401/403/404/500, AuthN/AuthZ)"]
        
        subgraph Controllers["Controllers"]
            Reg["RegisterController (SignUp, ConfirmEmail, ResendCode)"]
            Log["LoginController (SignIn, Forgot/ResetPassword, Logout)"]
            Dash["DashboardController (KPI & Chart.js Verileri)"]
            Msg["MessageController (Inbox, SendBox, Drafts, Starred, Trash, Labels)"]
            Prof["ProfileController (Profil & Fotoğraf & Şifre)"]
            Err["ErrorPagesController (401, 403, 404, 500)"]
        end

        subgraph Components["ViewComponents (Modüler Layout)"]
            Sidebar["SidebarViewComponent (Canlı Klasör & Etiket Sayaçları)"]
            Navbar["NavbarComponent (Kullanıcı Profili & Baş Harf Avatarı)"]
            Assets["Style & Scripts Components"]
        end

        Identity["ASP.NET Core Identity (UserManager, SignInManager, CustomIdentityValidator, Lockout)"]
    end

    SMTP["MailKit / MimeKit (SMTP — Gmail)"]
    DB[("MS SQL Server (IdentityEmailDb)")]
    FS["wwwroot/uploads/profiles (Profil Görselleri)"]

    Client --> MW
    MW --> Controllers
    Controllers --> Components
    Controllers --> Identity
    Reg --> SMTP
    Log --> SMTP
    Identity --> DB
    Dash --> DB
    Msg --> DB
    Sidebar --> DB
    Prof --> FS
```

---

## ✨ Öne Çıkan Özellikler

### 🔐 Kimlik Doğrulama & Hesap Güvenliği
- **E-Posta Doğrulamalı Kayıt:** Kayıt sonrası kullanıcıya `MailKit` üzerinden **6 haneli ve 3 dakika geçerli** doğrulama kodu gönderilir; süre dolduğunda yeni kod talep edilebilir (`ResendCode`) ve geri sayım takip edilir.
- **Zorunlu E-Posta Onayı:** E-postasını doğrulamayan kullanıcıların giriş yapması engellenir (`RequireConfirmedEmail = true`) ve doğrulama ekranına yönlendirilir.
- **Hesap Kilitleme (Lockout):** 5 hatalı giriş denemesi sonrasında hesap otomatik olarak 5 dakika kilitlenir.
- **Token Bazlı Şifre Sıfırlama:** `GeneratePasswordResetTokenAsync` ile üretilen güvenli bağlantı, özel tasarlanmış HTML e-posta şablonu ile kullanıcıya iletilir; şifre yenilendiğinde varsa hesap kilidi kaldırılır.
- **Türkçe Doğrulama Mesajları:** `CustomIdentityValidator` (`IdentityErrorDescriber`) ile tüm şifre politikası ve tekillik uyarıları Türkçe ve kullanıcı dostu şekilde sunulur.
- **Cookie & CSRF Koruması:** 14 günlük kayan süreli (`SlidingExpiration`) oturum çerezi ve tüm `POST` aksiyonlarında `[ValidateAntiForgeryToken]` koruması uygulanır.

### 📩 Kapsamlı Mesajlaşma & Klasör Yönetimi
- **Tam Klasör Akışı:** Gelen Kutusu (`Inbox`), Gönderilenler (`SendBox`), Taslaklar (`Drafts`), Yıldızlılar (`Starred`), Etiketler (`ByLabel`) ve Çöp Kutusu (`Trash`).
- **Taslak Yönetimi:** Henüz tamamlanmamış mesajlar taslak olarak kaydedilebilir, düzenlenebilir, silinebilir veya doğrudan gönderilebilir.
- **Yanıtla & İlet (`Re:` / `Fwd:`):** Mesaj detay sayfasından tek tıkla orijinal içerik alıntılanarak yanıt verilebilir veya başka bir kullanıcıya iletilebilir.
- **Çift Taraflı Bağımsız Durumlar:**
  - Gönderen ve alıcı aynı mesajı birbirinden bağımsız olarak **yıldızlayabilir** (`IsStarredBySender` / `IsStarredByReceiver`).
  - Her kullanıcı kendi tarafında mesaja bağımsız **kategori etiketi** atayabilir (`SenderCategoryId` / `ReceiverCategoryId`).
  - **Çift Aşamalı Silme (Soft & Hard Delete):** Silinen mesaj önce ilgili kullanıcının çöp kutusuna taşınır (`IsDeletedBy...`) ve istenirse geri yüklenir (`RestoreFromTrash`). Kalıcı silindiğinde (`IsHardDeletedBy...`) yalnızca o kullanıcıdan gizlenir; **hem gönderen hem alıcı kalıcı sildiğinde** kayıt veritabanından tamamen temizlenir.

### 📊 Analitik Dashboard & Canlı KPI'lar
- **6 Dinamik KPI Kartı:** Gelen, Gönderilen, Okunmamış, Yıldızlı, Taslak ve Çöp Kutusu sayıları LINQ sorgularıyla anlık hesaplanır.
- **Son 7 Günlük Mesaj Trafiği (Chart.js):** Gelen ve giden mesaj yoğunluğu günlük olarak görselleştirilir; tek tıkla **Çizgi (Line)** ve **Çubuk (Bar)** grafik türleri arasında geçiş yapılabilir.
- **Etiket Dağılım Grafiği (Doughnut):** 6 varsayılan kategoriye (*İş, Kişisel, Önemli, Eğitim, Finans, Diğer*) göre dağılım grafiği ve doğrudan ilgili etikete giden hızlı bağlantılar.
- **Son Gelen Mesajlar Özeti:** En güncel 5 gelen mesaj, okunma durumu ve önizlemesiyle listelenir.

### ⚡ Asenkron Etkileşim, Profil Yönetimi & UX
- **AJAX Yıldızlama:** `Fetch API` kullanılarak sayfa yenilenmeden veritabanına anlık yıldız güncellemesi yapılır ve sidebar sayaçları canlı olarak güncellenir.
- **Toplu İşlemler & Anlık Filtreleme:** İstemci tarafında Türkçe karakter duyarlı anlık arama, durum filtreleri (*Tümü / Okunmamış / Yıldızlı*) ve çoklu seçimle toplu okundu/okunmadı işaretleme veya çöp kutusuna taşıma.
- **Güvenli Profil & Fotoğraf Yönetimi:** Ad, soyad, biyografi ve şifre güncelleme; yalnızca `.jpg`, `.jpeg`, `.png`, `.webp` uzantılı ve en fazla **2 MB** boyutundaki görsellerin yüklenmesine izin veren ve eski fotoğrafı diskten temizleyen dosya servisi.
- **Zarf Geçiş Animasyon Motoru (`postane-transitions.js`):** Oturum açma, mesaj gönderme ve güvenli çıkış anlarında Postane konseptine uygun zarf açılma/kapanma animasyonları (`prefers-reduced-motion` destekli).
- **Özel Hata Sayfaları:** `UseStatusCodePagesWithReExecute` ile özelleştirilmiş **401, 403, 404 ve 500** hata ekranları.

---

## 🔄 Kimlik Doğrulama & SMTP Akışı

```mermaid
sequenceDiagram
    actor U as Kullanıcı
    participant R as RegisterController
    participant ID as ASP.NET Identity
    participant SMTP as MailKit (SMTP)
    participant L as LoginController

    U->>R: Kayıt Formu (Ad, Soyad, Kullanıcı Adı, E-Posta, Şifre)
    R->>ID: CreateAsync(AppUser + 6 Haneli Kod + 3 Dk Süre)
    ID-->>R: Kullanıcı Oluşturuldu (EmailConfirmed = false)
    R->>SMTP: 6 Haneli Doğrulama Kodu E-Postası Gönder
    R-->>U: ConfirmEmail Sayfasına Yönlendir
    U->>R: 6 Haneli Kodu Girer
    R->>ID: Kod & Süre Kontrolü -> EmailConfirmed = true
    R-->>U: Login/SignIn Sayfasına Yönlendir
    U->>L: Kullanıcı Adı & Şifre ile Giriş
    L->>ID: PasswordSignInAsync (Lockout & Confirmed Kontrolü)
    ID-->>L: Oturum Çerezi Oluşturuldu
    L-->>U: Zarf Açılma Animasyonu -> Message/Inbox
```

---

## 🗄️ Veritabanı Şeması (ERD)

Uygulama başlatıldığında (`Program.cs`), varsayılan 6 kategori (**İş, Kişisel, Önemli, Eğitim, Finans, Diğer**) veritabanında eksikse otomatik olarak eklenir (*Auto-Seeding*).

```mermaid
erDiagram
    AppUser {
        string Id PK "IdentityUser PK"
        string UserName "Benzersiz Kullanıcı Adı"
        string Email "Benzersiz E-Posta"
        bool EmailConfirmed "Doğrulama Durumu"
        string Name "Ad"
        string Surname "Soyad"
        string ImageUrl "Profil Fotoğrafı Yolu"
        string Description "Hakkımda / Biyografi"
        int ValidCode "6 Haneli Doğrulama Kodu"
        datetime ValidCodeExpireDate "Kod Geçerlilik Süresi (UTC)"
    }

    Category {
        int CategoryId PK
        string CategoryName "İş, Kişisel, Önemli, Eğitim, Finans, Diğer"
    }

    Message {
        int MessageId PK
        string SenderMail "Gönderen E-Posta"
        string ReceiverEmail "Alıcı E-Posta"
        string Subject "Konu"
        string MessageDetail "Mesaj İçeriği"
        datetime SendDate "Gönderim Tarihi"
        bool IsRead "Okundu Bilgisi"
        bool IsDraft "Taslak mı?"
        bool IsStarredBySender "Gönderen Yıldızı"
        bool IsStarredByReceiver "Alıcı Yıldızı"
        bool IsDeletedBySender "Gönderen Çöp Kutusu"
        bool IsDeletedByReceiver "Alıcı Çöp Kutusu"
        bool IsHardDeletedBySender "Gönderen Kalıcı Silme"
        bool IsHardDeletedByReceiver "Alıcı Kalıcı Silme"
        int CategoryId FK "Varsayılan Kategori"
        int SenderCategoryId "Gönderen Özel Etiketi"
        int ReceiverCategoryId "Alıcı Özel Etiketi"
    }

    Category ||--o{ Message : "categorizes"
    AppUser ||--o{ Message : "sends / receives (via Email)"
```

---

## 🛠️ Teknoloji Yığını

| Katman | Kullanılan Teknolojiler ve Kütüphaneler |
| :--- | :--- |
| **Backend** | C#, .NET 10.0, ASP.NET Core MVC, ASP.NET Core Identity |
| **Veritabanı & ORM** | Microsoft SQL Server, Entity Framework Core 10.0 (Code-First & Migrations), LINQ |
| **E-Posta & Güvenlik** | MailKit 5.0 & MimeKit (SMTP), `CustomIdentityValidator`, Anti-Forgery Token, Account Lockout |
| **Mimari** | ViewComponents, Dependency Injection, ViewModel Pattern, StatusCode Re-Execution |
| **Frontend** | Bootstrap 5.3, Vanilla JavaScript (ES6+ & Fetch API), Chart.js 4.4, CSS3 Custom Properties, Bootstrap Icons, Inter Font |

---

## 📂 Klasör Yapısı

```text
MYAcademy_IdentityEmailProject/
├── Context/
│   └── EmailContext.cs                     # IdentityDbContext<AppUser> & DbSet tanımları
├── Controllers/
│   ├── DashboardController.cs              # KPI kartları ve Chart.js analitik verileri
│   ├── ErrorPagesController.cs             # 401, 403, 404, 500 özel hata sayfaları
│   ├── HomeController.cs                   # Varsayılan giriş controller'ı
│   ├── LoginController.cs                  # Giriş, çıkış, şifremi unuttum & şifre sıfırlama
│   ├── MessageController.cs                # Tüm mesajlaşma, etiket, yıldız, taslak ve çöp işlemleri
│   ├── MessageLayoutController.cs          # Ana uygulama layout controller'ı
│   ├── ProfileController.cs                # Profil bilgisi, fotoğraf yükleme ve şifre değiştirme
│   └── RegisterController.cs               # Kayıt, 6 haneli SMTP kod doğrulama ve yeniden gönderim
├── Entities/
│   ├── AppUser.cs                          # Genişletilmiş Identity kullanıcı varlığı
│   ├── Category.cs                         # Etiket / kategori varlığı
│   └── Message.cs                          # Çift taraflı durum yönetimli mesaj varlığı
├── Migrations/                             # EF Core Code-First veritabanı göçleri
├── Models/                                 # ViewModel'ler ve CustomIdentityValidator
├── ViewComponents/
│   └── MessageLayoutViewComponents/        # Navbar, Sidebar (canlı sayaçlar), Style, Scripts
├── Views/                                  # Razor görünümleri (Dashboard, Message, Login, Register, Profile, ErrorPages)
├── wwwroot/
│   ├── css/postane-transitions.css         # Zarf geçiş animasyonu stilleri
│   ├── js/postane-transitions.js           # İzole zarf geçiş animasyon motoru
│   └── images/                             # Kimlik doğrulama ekranı görselleri
└── Program.cs                              # Identity politikaları, Cookie ayarları, Category seed & Pipeline
```

---

## 🧭 Uygulama Rotaları

| Modül | Rota | Açıklama |
| :--- | :--- | :--- |
| **Kayıt & Doğrulama** | `/Register/SignUp`, `/Register/ConfirmEmail` | Yeni hesap oluşturma ve 6 haneli SMTP doğrulama |
| **Oturum & Şifre** | `/Login/SignIn`, `/Login/ForgotPassword`, `/Login/ResetPassword` | Giriş yapma, token tabanlı şifre sıfırlama |
| **Analitik Dashboard** | `/Dashboard/Index` | 6 KPI kartı, 7 günlük trafik grafiği ve etiket dağılımı |
| **Gelen & Giden Kutusu** | `/Message/Inbox`, `/Message/SendBox` | Arama, filtreleme, AJAX yıldızlama ve toplu işlemler |
| **Yeni Mesaj & Taslak** | `/Message/CreateMessage`, `/Message/Drafts` | Mesaj gönderme, yanıtla/ilet ve taslak yönetimi |
| **Yıldızlı / Etiket / Çöp** | `/Message/Starred`, `/Message/ByLabel/{id}`, `/Message/Trash` | Kişiselleştirilmiş mesaj organizasyonu ve geri yükleme |
| **Profil Yönetimi** | `/Profile/Index` | Profil bilgisi, görsel yükleme ve şifre güncelleme |
| **Hata Sayfaları** | `/ErrorPages/Page401`, `Page403`, `Page404`, `Page500` | Özelleştirilmiş HTTP durum sayfaları |

---

## ⚙️ Kurulum ve Çalıştırma

### Ön Gereksinimler
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Microsoft SQL Server (LocalDB, Express veya Developer Edition)
- E-posta doğrulama ve şifre sıfırlama testleri için bir SMTP hesabı (ör. Gmail Uygulama Şifresi)

### Adım Adım Kurulum

1. **Projeyi klonlayın:**
   ```bash
   git clone https://github.com/emirhansapmaz/MYAcademy_IdentityEmailProject.git
   cd MYAcademy_IdentityEmailProject
   ```

2. **Veritabanı bağlantı dizesini güncelleyin:**
   `Context/EmailContext.cs` dosyasındaki `UseSqlServer(...)` bağlantı dizesini kendi SQL Server sunucu adınıza göre düzenleyin:
   ```csharp
   optionsBuilder.UseSqlServer("Server=SUNUCU_ADINIZ;initial catalog=IdentityEmailDb;integrated security=true;trust server certificate=true;");
   ```

3. **SMTP bilgilerini yapılandırın:**
   `Controllers/RegisterController.cs` ve `Controllers/LoginController.cs` içerisindeki SMTP kimlik bilgilerini kendi e-posta ve uygulama şifrenizle güncelleyin.
   > 🔒 **Güvenlik Notu:** Canlı/herkese açık ortamlarda SMTP şifrelerini doğrudan kaynak kodda tutmak yerine `dotnet user-secrets` veya ortam değişkenleri üzerinden yönetmeniz önerilir.

4. **Veritabanı migration'larını uygulayın:**
   ```bash
   dotnet ef database update
   ```

5. **Uygulamayı başlatın:**
   ```bash
   dotnet run
   ```
   Uygulama varsayılan olarak aşağıdaki adreslerde çalışacaktır:
   - **HTTPS:** `https://localhost:7003`
   - **HTTP:** `http://localhost:5055`

   İlk açılışta varsayılan kategoriler (*İş, Kişisel, Önemli, Eğitim, Finans, Diğer*) otomatik olarak veritabanına eklenecektir. `/Register/SignUp` adresinden yeni bir kullanıcı oluşturup sistemi deneyimleyebilirsiniz.

---

## 🙏 Teşekkür

Bu projenin geliştirilme sürecindeki rehberliği, vizyoner anlatımı ve sektörel katkıları için kıymetli **Murat Yücedağ** hocama ve **M&Y Yazılım Eğitim Akademi Danışmanlık** ailesine teşekkür ederim.

---

<div align="center">
  Geliştirici: <strong>Emirhan Sapmaz</strong> • <a href="https://github.com/emirhansapmaz">GitHub</a>
</div>
