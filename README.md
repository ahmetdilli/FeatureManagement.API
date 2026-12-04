# FeatureManagement API

Bu çözüm, ASP.NET Core üzerinde özellikleri (feature flag) istek sırasında yönetmeyi ve özelliğin kullanılabilirliğini özel bir **tarayıcı User-Agent filtresi** ile sınırlamayı gösteren bir Web API örneğidir. Özellik kodunu yeniden dağıtmadan konfigürasyondan etkinleştirip devre dışı bırakabilir, belirli tarayıcı imzalarına sahip isteklerin özelliğe erişmesine izin verebilirsiniz.

## Teknoloji ve NuGet paketleri

Uygulama `.NET 10` hedefler. NuGet paketleri `FeatureManagement.API/FeatureManagement.API.csproj` içinde tanımlanmıştır.

| Paket | Sürüm | Kullanım |
|---|---:|---|
| `Microsoft.FeatureManagement` | 4.8.0 | Feature flag tanımları ve `IFeatureFilter` gibi temel Feature Management API'leri |
| `Microsoft.FeatureManagement.AspNetCore` | 4.8.0 | ASP.NET Core entegrasyonu, MVC `[FeatureGate]` attribute'u ve `AddFeatureManagement()` servis kaydı |
| `Microsoft.AspNetCore.OpenApi` | 10.0.15 | OpenAPI belgesi üretimi |
| `Swashbuckle.AspNetCore` | 10.3.1 | Swagger/OpenAPI altyapısı ve Swagger UI |
| `Scalar.AspNetCore` | 3.4.2 | OpenAPI belgesini Scalar arayüzünde görüntüleme |

`Microsoft.NET.Sdk.Web` ASP.NET Core uygulama SDK'sıdır; burada ayrıca bir NuGet `PackageReference` olarak yazılmaz.

## Proje yapısı

```text
FeatureManagement/
├── FeatureManagement.slnx
├── README.md
└── FeatureManagement.API/
	├── Controllers/
	│   ├── UserAgentController.cs
	│   └── WeatherForecastController.cs
	├── Filters/
	│   └── BrowserCustomFilter.cs
	├── appsettings.json
	├── appsettings.Development.json
	├── FeatureManagement.API.csproj
	└── Program.cs
```

### Önemli bileşenler

- **`Program.cs`**: Controller, OpenAPI/Swagger, HTTP context erişimi ve Feature Management servislerini kaydeder. Özel filtre `AddFeatureFilter<BrowserCustomFilter>()` ile sisteme eklenir.
- **`Filters/BrowserCustomFilter.cs`**: `IFeatureFilter` uygulaması. Aktif HTTP isteğinin `User-Agent` başlığını ve feature konfigürasyonundaki `AllowedBrowsers` parametresini değerlendirir.
- **`Controllers/UserAgentController.cs`**: `[FeatureGate("NewFeature")]` ile korunan örnek uç noktayı sunar.
- **`appsettings.json`**: `NewFeature` için etkinleştirme stratejisini ve izin verilen tarayıcı imzalarını belirler.

## Feature flag ve özel filtre nasıl çalışıyor?

### 1. Feature flag yapılandırması

`appsettings.json` içinde `NewFeature`, `BrowserAgentCheck` filtresiyle etkinleştirilmiştir:

```json
{
  "FeatureManagement": {
	"NewFeature": {
	  "EnabledFor": [
		{
		  "Name": "BrowserAgentCheck",
		  "Parameters": {
			"AllowedBrowsers": "Chrome;Firefox"
		  }
		}
	  ]
	}
  }
}
```

`Name`, filtre sınıfındaki `[FilterAlias("BrowserAgentCheck")]` alias'ı ile eşleşmelidir. `Parameters`, filtreye `FeatureFilterEvaluationContext` üzerinden ulaşır ve `BrowserCustomFilterSettings` nesnesine dönüştürülür. Bu örnekte `AllowedBrowsers` değerleri noktalı virgülle ayrılmıştır.

Aynı örnek ayar `appsettings.Development.json` dosyasında da bulunur. ASP.NET Core Development ortamında bu dosya `appsettings.json` ayarlarının üzerine yazabilir; ortam dosyasında değişiklik yaparken iki yapılandırmanın da farkında olun.

### 2. Servis ve filtre kaydı

`Program.cs` içindeki kayıtlar bu özellik için gereklidir:

```csharp
builder.Services.AddHttpContextAccessor();

builder.Services.AddFeatureManagement()
	.AddFeatureFilter<BrowserCustomFilter>();
```

- `AddHttpContextAccessor()` filtre içinden geçerli isteğin `HttpContext` nesnesine ulaşmayı sağlar.
- `AddFeatureManagement()` Feature Management servislerini ve yapılandırma kaynağını kaydeder.
- `AddFeatureFilter<BrowserCustomFilter>()` özel filtreyi sisteme tanıtır.

### 3. Filtrenin değerlendirme kuralları

`BrowserCustomFilter.EvaluateAsync` aşağıdaki sırayla değerlendirme yapar:

1. Geçerli bir `HttpContext` yoksa filtre `false` döndürür.
2. İstek başlığında `User-Agent` yoksa veya boşsa `false` döndürür.
3. `AllowedBrowsers` boş değilse değer `;` karakterine göre ayrılır. User-Agent, izin verilen değerlerden herhangi birini büyük/küçük harf duyarsız alt dize olarak içeriyorsa `true`, hiçbirini içermiyorsa `false` döner.
4. HTTP isteği ve User-Agent mevcut olduğu halde `AllowedBrowsers` boşsa `true` döner.

Bu filtre, User-Agent metnindeki tarayıcı imzasını kontrol eder; bir tarayıcının gerçekliğini doğrulayan güvenlik mekanizması değildir. User-Agent istemci tarafından değiştirilebilir. Bu nedenle yetkilendirme veya hassas erişim kararları için tek başına kullanılmamalıdır.

### 4. FeatureGate ile endpoint koruması

`UserAgentController.CheckBrowser` metodundaki `[FeatureGate("NewFeature")]`, endpoint'e erişmeden önce `NewFeature` durumunu değerlendirir. Feature etkin değilse bu controller action çalıştırılmaz; davranış ASP.NET Core Feature Management MVC entegrasyonunun varsayılan feature-disabled yanıtına tabidir.

Filtre, HTTP isteğine bağlı olduğundan bu şekilde kullanılan feature kararı istek sırasında tarayıcı User-Agent bilgisiyle değerlendirilir.

## API uç noktaları

Uygulamanın örnek launch profillerinde adresler:

- HTTP: `http://localhost:5033`
- HTTPS: `https://localhost:7109`

### Tarayıcı filtresiyle korunan uç

```http
GET /api/UserAgent
```

Örneğin `Chrome` veya `Firefox` içeren bir User-Agent ile çağrıldığında filtre özelliği etkinleştirir ve action şu cevabı döndürür:

```text
Tarayıcı kontrolü başarılı.
```

Diğer tarayıcılar veya User-Agent göndermeyen istemciler feature gate'i geçemez. Test istemcisinde User-Agent başlığını açıkça ayarlayabilirsiniz:

```powershell
Invoke-RestMethod `
  -Uri "http://localhost:5033/api/UserAgent" `
  -Headers @{ "User-Agent" = "Mozilla/5.0 Chrome/120.0" }
```

### Hava durumu örnek ucu

```http
GET /WeatherForecast
```

Bu uç, örnek ASP.NET Core hava durumu verisi döndürür ve özel feature filtresine bağlı değildir.

### API dokümantasyonu

Development ortamında uygulama çalışırken:

- Scalar: `http://localhost:5033/scalar`
- Swagger UI: `http://localhost:5033/swagger`
- OpenAPI belgesi: `http://localhost:5033/openapi/v1.json`

HTTP/HTTPS portları `FeatureManagement.API/Properties/launchSettings.json` içindeki launch profillerinden gelir.

## Çalıştırma

Ön koşul: .NET 10 SDK.

Solution kök dizininde:

```powershell
dotnet restore .\FeatureManagement.slnx
dotnet run --project .\FeatureManagement.API\FeatureManagement.API.csproj
```

Visual Studio'da `FeatureManagement.slnx` dosyasını açıp `FeatureManagement.API` projesini çalıştırma projesi olarak da seçebilirsiniz. Varsayılan launch profilleri Development ortamını kullanır.

## Tarayıcı izin listesini değiştirme

`FeatureManagement.API/appsettings.json` içindeki listeyi düzenleyin. Örneğin yalnızca Edge imzasına izin vermek için:

```json
"AllowedBrowsers": "Edg"
```

Birden fazla imza için noktalı virgül kullanın:

```json
"AllowedBrowsers": "Chrome;Firefox;Edg"
```

Uygulama Development ortamında çalışıyorsa `appsettings.Development.json` dosyasındaki `FeatureManagement.NewFeature` ayarı da düzenlenen değeri geçersiz kılabilir.

Özelliği tamamen kapatmak için `NewFeature` değerini şu şekilde yapılandırabilirsiniz:

```json
"NewFeature": false
```

## Notlar

- Filtre eşleştirmesi `User-Agent` üzerinde metinsel ve büyük/küçük harfe duyarsız `Contains` kontrolüdür. Örneğin `Chrome` metni, Chromium tabanlı farklı tarayıcıların User-Agent değerlerinde de bulunabilir.
- `AllowedBrowsers` boş bırakıldığında filtre, geçerli HTTP isteği ve User-Agent varsa erişime izin verir; boş değer “hiçbir tarayıcıya izin verme” anlamına gelmez.
- `HttpContext` yokluğu ve boş User-Agent reddedilir.
- `FeatureGate`'in reddettiği yanıt, feature-disabled davranışıdır; filtre action içinde bir özel HTTP yanıtı üretmez.
