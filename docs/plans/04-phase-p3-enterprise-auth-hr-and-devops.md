# المرحلة `P3`: الهوية المؤسسية، أتمتة الموارد البشرية، اختبارات التكامل، وDevOps

> **الهدف من المرحلة:** نقل النظام إلى مستوى الجاهزية للإنتاج الفعلي (Production-Grade) باستكمال دورة المصادقة (`Refresh Tokens`، قفل الحساب، وتحديد المعدل `Rate Limiting`)، أتمتة تخصيص الرصيد للموظفين الجدد بفك ارتباط تام، توسيع اختبارات التكامل للـ API، وإعداد `HealthChecks` و`Docker` و`GitHub Actions CI` وتوثيق `README.md`.
>
> **الفرع المقترح قبل البدء:**
> ```powershell
> git checkout -b phase/p3-enterprise-auth-and-devops
> ```

---

## الخطوة 1: تحصين منظومة الهوية (`Lockout`، منع `User Enumeration`، و`Refresh Tokens`)

### لماذا اخترنا هذا الحل؟
- في الكود الحالي، إرجاع `404` للبريد غير المسجّل و`400` لكلمة المرور الخاطئة يمكّن المهاجم من فحص قائمة البريد المسجّلة في النظام (User Enumeration)؛ التوحيد إلى `401 Unauthorized` برسالة عامة يغلق هذه الثغرة.
- تفعيل `lockoutOnFailure: true` مع `RateLimiter` المدمج في ASP.NET Core يحمي الحسابات من تخمين كلمات المرور دون أي مكتبات خارجية.
- استخدام **Refresh Token Rotation** يتيح جعل مدة صلاحية `Access Token` قصيرة وآمنة (`15` دقيقة) مع تجديد الجلسة تلقائياً في الخلفية وإمكانية إبطال الجلسات عند تسجيل الخروج.

### ما الذي ستفعله؟

#### 1.1 إنشاء `UnauthorizedAccessAppException` وتوحيد استجابة فشل الدخول
1. أضف استثناء `UnauthorizedException` في `Application/Exceptions/` وعالجه في `ExceptionMiddleware` ليعيد `StatusCodes.Status401Unauthorized`.
2. في `AuthService.Login`:
   ```csharp
   var user = await _userManager.FindByEmailAsync(request.Email);
   if (user is null)
       throw new UnauthorizedException("Invalid email or password.");

   var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
   if (result.IsLockedOut)
       throw new UnauthorizedException("Account is temporarily locked due to multiple failed attempts.");
   if (!result.Succeeded)
       throw new UnauthorizedException("Invalid email or password.");
   ```
3. في `IdentityServicesRegistration.cs`، هيّئ سياسة القفل داخل `AddIdentity`:
   ```csharp
   services.AddIdentity<ApplicationUser, IdentityRole>(options =>
   {
       options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
       options.Lockout.MaxFailedAccessAttempts = 5;
       options.User.RequireUniqueEmail = true;
   })
   ```

#### 1.2 إضافة `RefreshToken` مع التدوير (Token Rotation)
1. أضف جدول `RefreshTokens` داخل `HrIdentityDbContext` (`Id`, `UserId`, `TokenHash`, `ExpiresAtUtc`, `RevokedAtUtc`, `ReplacedByTokenHash`).
2. عند `Login` أو `POST /api/Auth/refresh`:
   - ولّد رمزاً عشوائياً آمناً `Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))`، واحفظ **تجزئته (`SHA256`)** فقط في قاعدة البيانات (حتى لا تُكشف الجلسات لو سُرّبت قاعدة البيانات!).
   - عند استدعاء `/api/Auth/refresh`، تحقّق من عدم انتهاء الرمز أو إبطاله، أبطله فوراً وأصدر زوجاً جديداً (`AccessToken` + `RefreshToken`).
   - أضف نقطة `POST /api/Auth/logout` لإبطال الـ `RefreshToken` الفعال عند خروج المستخدم.

#### 1.3 تفعيل `Rate Limiting` المدمج في `.NET 10` لحماية `/api/Auth/*`
في `HRLeaveManagement.Api/Program.cs`:
```csharp
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth-policy", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });
});
```
وبعد `app.UseCors(...)` أضف `app.UseRateLimiter();`، وضع `[EnableRateLimiting("auth-policy")]` أعلى `AuthController`.

---

## الخطوة 2: أتمتة تخصيص أرصدة الإجازات للموظف الجديد عبر أحداث `MediatR`

### لماذا اخترنا هذا الحل؟
- في النظام الحالي، عندما يسجّل موظف جديد يبدأ بصفر تخصيصات ولا يستطيع طلب أي إجازة حتى يدخل المدير ويضغط `Allocate` يدوياً!
- لو جعلنا `AuthService` (في مشروع `Identity`) يستدعي `ILeaveAllocationRepository` مباشرةً لخلقنا اعتمادية معمارية غير مرغوبة؛ أما نشر حدث تطبيقي خفيف **`EmployeeRegisteredEvent : INotification`** عبر `IPublisher` من `MediatR` فيحافظ على **فك الارتباط الكامل (Loose Coupling)** بين مشروع `Identity` ومنطق الإجازات!

### ما الذي ستفعله؟

#### 2.1 تعريف الحدث ومعالجه داخل `HRLeaveManagement.Application`
1. `Features/LeaveAllocation/Events/EmployeeRegisteredEvent.cs`:
   ```csharp
   using MediatR;

   namespace HRLeaveManagement.Application.Features.LeaveAllocation.Events;

   public sealed record EmployeeRegisteredEvent(string EmployeeId) : INotification;
   ```
2. `Features/LeaveAllocation/Events/AssignDefaultAllocationsEventHandler.cs`:
   ```csharp
   using HRLeaveManagement.Application.Contracts.Logging;
   using HRLeaveManagement.Application.Contracts.Persistence;
   using MediatR;

   namespace HRLeaveManagement.Application.Features.LeaveAllocation.Events;

   public sealed class AssignDefaultAllocationsEventHandler(
       ILeaveTypeRepository leaveTypeRepository,
       ILeaveAllocationRepository leaveAllocationRepository,
       IUnitOfWork unitOfWork,
       IAppLogger<AssignDefaultAllocationsEventHandler> logger)
       : INotificationHandler<EmployeeRegisteredEvent>
   {
       public async Task Handle(EmployeeRegisteredEvent notification, CancellationToken cancellationToken)
       {
           var leaveTypes = await leaveTypeRepository.GetAllAsync(cancellationToken);
           if (leaveTypes.Count == 0) return;

           int currentPeriod = DateTime.UtcNow.Year;
           var allocations = new List<Domain.LeaveAllocation>();

           foreach (var type in leaveTypes)
           {
               bool exists = await leaveAllocationRepository.AllocationExists(
                   notification.EmployeeId, type.Id, currentPeriod);
               if (!exists)
               {
                   allocations.Add(new Domain.LeaveAllocation
                   {
                       EmployeeId = notification.EmployeeId,
                       LeaveTypeId = type.Id,
                       Period = currentPeriod,
                       NumberOfDays = type.DefaultDays
                   });
               }
           }

           if (allocations.Count > 0)
           {
               await leaveAllocationRepository.AddAllocations(allocations);
               await unitOfWork.SaveChangesAsync(cancellationToken);
               logger.LogInformation("Assigned {Count} default leave allocations to new employee {EmployeeId}.",
                   allocations.Count, notification.EmployeeId);
           }
       }
   }
   ```
3. في `AuthService.Register`: احقن `IPublisher publisher`، وفور نجاح `AddToRoleAsync(user, "Employee")` استدعِ:
   ```csharp
   await publisher.Publish(new EmployeeRegisteredEvent(user.Id));
   ```

---

## الخطوة 3: توسيع اختبارات التحقق واختبارات التكامل للـ API (`WebApplicationFactory`)

### لماذا اخترنا هذا الحل؟
- اختبارات الوحدات تختبر الـ Handlers بمعزل عن إطار العمل، لكنها لا تختبر عمل `[Authorize(Roles = "Administrator")]` ولا `ExceptionMiddleware` ولا التسجيل الفعلي في DI!
- مشروع اختبار بسيط يستخدم `WebApplicationFactory<Program>` يختبر خط أنابيب HTTP بالكامل من الطلب وحتى قاعدة البيانات.

### ما الذي ستفعله؟
1. داخل `HRLeaveManagement.Application.UnitTests`: أضف مجلد `Validators/` واكتب اختبارات مباشرة لـ `CreateLeaveTypeCommandValidator`، `UpdateLeaveTypeCommandValidator` (بما فيها حالة بقاء نفس الاسم لنفس الـ `Id`)، و`CreateLeaveRequestCommandValidator`.
2. أنشئ مشروع اختبار جديد `HRLeaveManagement.Api.IntegrationTests` (باستخدام `Microsoft.AspNetCore.Mvc.Testing` `10.0.*`):
   - اجعل `public partial class Program { }` في آخر ملف `HRLeaveManagement.Api/Program.cs`.
   - اكتب 3 اختبارات أساسية تتحقق من:
     1. استدعاء `GET /api/LeaveAllocations` بدون توكن يعيد `401 Unauthorized`.
     2. استدعاء `PUT /api/LeaveRequests/UpdateApproval` بتوكن `Employee` يعيد `403 Forbidden`.
     3. تدفق كامل: إنشاء طلب إجازة ➔ اعتماده بتوكن `Administrator` ➔ التحقق من نقص رصيد الموظف.

---

## الخطوة 4: نقاط الفحص الصحي (`HealthChecks`)، الحاويات (`Docker`)، أنبوب `CI`، وتوثيق `README.md`

### لماذا اخترنا هذا الحل؟
- نقاط `/health` ضرورية لموازنات الأحمال ومنصات السحابة (Kubernetes / Azure / Railway) لمعرفة جاهزية اتصال قاعدة البيانات.
- توفير `docker-compose.yml` يسمح لأي مطوّر أو مراجع بتشغيل الـ API وقاعدة بيانات SQL Server وخادم السجلات `Seq` بأمر واحد `docker compose up -d`.
- أنبوب `GitHub Actions` يمنع دمج أي تعديل مستقبلي يكسر البناء أو الاختبارات (كما حدث سابقاً مع الأخطاء الـ 25!).

### ما الذي ستفعله؟

#### 4.1 إضافة `HealthChecks` في `HRLeaveManagement.Api`
أضف حزمة `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` (`10.0.*`)، وسجّل في `Program.cs`:
```csharp
builder.Services.AddHealthChecks()
    .AddDbContextCheck<HRDatabaseContext>("business-db")
    .AddDbContextCheck<HrIdentityDbContext>("identity-db");
...
app.MapHealthChecks("/health");
```

#### 4.2 إنشاء `Dockerfile` للـ API وملف `docker-compose.yml` في الجذر
مثال `HRLeaveManagement.Api/Dockerfile` متعدد المراحل على `.NET 10`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY HRLeaveManagement.Domain/*.csproj HRLeaveManagement.Domain/
COPY HRLeaveManagement.Application/*.csproj HRLeaveManagement.Application/
COPY HRLeaveManagement.Persistence/*.csproj HRLeaveManagement.Persistence/
COPY HRLeaveManagement.Infrastructure/*.csproj HRLeaveManagement.Infrastructure/
COPY HRLeaveManagement.Identity/*.csproj HRLeaveManagement.Identity/
COPY HRLeaveManagement.Api/*.csproj HRLeaveManagement.Api/
RUN dotnet restore HRLeaveManagement.Api/HRLeaveManagement.Api.csproj

COPY . .
RUN dotnet publish HRLeaveManagement.Api/HRLeaveManagement.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "HRLeaveManagement.Api.dll"]
```
وأضف `docker-compose.yml` يجمع `hr-api` + `mcr.microsoft.com/mssql/server:2022-latest` + `datalust/seq:latest`.

#### 4.3 إنشاء أنبوب التكامل المستمر `.github/workflows/dotnet-ci.yml`
```yaml
name: .NET 10 CI

on:
  push:
    branches: [ main, master ]
  pull_request:
    branches: [ main, master ]

jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      - name: Restore & Audit Vulnerable Packages
        run: |
          dotnet restore HRLeaveManagement.Clean.slnx
          dotnet list HRLeaveManagement.Clean.slnx package --vulnerable --include-transitive
      - name: Build
        run: dotnet build HRLeaveManagement.Clean.slnx --configuration Release --no-restore
      - name: Test
        run: dotnet test HRLeaveManagement.Clean.slnx --configuration Release --no-build --verbosity normal
```

#### 4.4 كتابة ملف `README.md` احترافي في جذر المستودع
استبدل السطر الوحيد الحالي في `README.md` بملف يوثّق:
1. نظرة عامة على النظام ومخطط المعمارية (`Clean Architecture` + `CQRS` + `Unit of Work` + `Mapperly`).
2. المتطلبات المسبقة (`.NET 10 SDK`، `SQL Server` أو `Docker`).
3. خطوات إعداد `dotnet user-secrets` وتطبيق الترحيلات `dotnet ef database update`.
4. بيانات حسابات الاختبار الافتراضية للتجربة المحلية (`admin@localhost.com` و`employee@localhost.com`).
5. أوامر تشغيل الاختبارات والحاويات.

---

## التحقق الختامي الشامل للمشروع (Final Verification)

```powershell
# 1. فحص الثغرات الأمنية وبناء الإصدار النهائي
dotnet list HRLeaveManagement.Clean.slnx package --vulnerable --include-transitive
dotnet build HRLeaveManagement.Clean.slnx -c Release

# 2. تشغيل كافة اختبارات الوحدات والتكامل والـ API
dotnet test HRLeaveManagement.Clean.slnx -c Release --no-build --collect:"XPlat Code Coverage"

# 3. التحقق من نقطة الفحص الصحي بعد التشغيل
curl https://localhost:7282/health
```
بنجاح هذه الخطوات تكون قد حوّلت `HRLeaveManagement.Clean` بالكامل إلى مشروع مرجعي نظيف، محصّن أمنياً، ومبني وفق أحدث ممارسات `.NET 10`.
