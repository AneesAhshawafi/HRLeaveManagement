# المرحلة `P0`: الترقية إلى `.NET 10`، تنظيف الهيكل، إصلاح الاختبارات، وتأمين الـ API والمعاملات

> **الهدف من المرحلة:** تهيئة أرضية برمجية نظيفة وحديثة على `.NET 10` خالية من الثغرات المعروفة، وإعادة تشغيل حزمة الاختبارات المعطّلة، وإغلاق جميع الثغرات الأمنية الحرجة وعيوب المعاملات (`Unit of Work`).
>
> **الفرع المقترح قبل البدء:**
> ```powershell
> git checkout -b phase/p0-foundation-and-security
> ```

---

## الخطوة 1: الترقية إلى `.NET 10` وإدارة الإعدادات المشتركة مركزياً

### لماذا اخترنا هذا الحل؟
- إطار `.NET 7.0` الحالي خرج من الدعم الأمني (`NETSDK1138`)، بينما جهازك يحتوي بالفعل على حزمة تطوير `.NET 10.0.400` المدعومة طويلاً (LTS).
- وضع `<TargetFramework>` و`<Nullable>` في ملف واحد `Directory.Build.props` في جذر المستودع يضمن تطابق إعدادات المترجم عبر المشاريع التسعة ويمنع نسيان مشروع على إصدار قديم مستقبلاً.
- الترقية إلى `MediatR 12.4.1` تمنحك التسجيل المدمج ودعم `AddOpenBehavior` دون الحاجة للحزمة المهملة `MediatR.Extensions.Microsoft.DependencyInjection`.

### ما الذي ستفعله؟

#### 1.1 إنشاء ملف `Directory.Build.props` في الجذر (`HRLeaveManagement.Clean/Directory.Build.props`)
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

#### 1.2 تحديث ملفات `.csproj` للمشاريع التسعة
احذف `<TargetFramework>net7.0</TargetFramework>` المكرر من ملفات `.csproj` (لأنه سيُورث تلقائياً من `Directory.Build.props`)، وحدّث الحزم في كل مشروع وفق الجدول التالي:

| المشروع | الحزم المطلوب إزالتها | الحزم والإصدارات المحدّثة (`net10.0`) |
| :--- | :--- | :--- |
| `HRLeaveManagement.Application` | `AutoMapper`, `AutoMapper.Extensions.Microsoft.DependencyInjection`, `MediatR.Extensions.Microsoft.DependencyInjection` | `MediatR` (`12.4.1`), `FluentValidation` (`11.11.0`), `FluentValidation.DependencyInjectionExtensions` (`11.11.0`), `Riok.Mapperly` (`4.1.1`) |
| `HRLeaveManagement.Persistence` | — | `Microsoft.EntityFrameworkCore.SqlServer` (`10.0.*`), `Microsoft.Extensions.Options.ConfigurationExtensions` (`10.0.*`) |
| `HRLeaveManagement.Infrastructure` | — | `Microsoft.Extensions.Configuration.Abstractions` (`10.0.*`), `Microsoft.Extensions.DependencyInjection.Abstractions` (`10.0.*`), `Microsoft.Extensions.Logging.Abstractions` (`10.0.*`), `Microsoft.Extensions.Options.ConfigurationExtensions` (`10.0.*`), `SendGrid` (`9.29.3`) |
| `HRLeaveManagement.Identity` | `Microsoft.AspNetCore.Identity` (`2.2.0` المهملة), `AutoMapper*` | `Microsoft.AspNetCore.Authentication.JwtBearer` (`10.0.*`), `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (`10.0.*`), `Microsoft.EntityFrameworkCore.SqlServer` (`10.0.*`), `Microsoft.EntityFrameworkCore.Tools` (`10.0.*`), `Riok.Mapperly` (`4.1.1`) |
| `HRLeaveManagement.Api` | — | `Microsoft.AspNetCore.OpenApi` (`10.0.*`), `Microsoft.EntityFrameworkCore.Tools` (`10.0.*`), `Serilog.AspNetCore` (`9.0.0`), `Swashbuckle.AspNetCore` (`7.3.1` أو أحدث متوافق) |
| `HRLeaveManagement.BlazorUI` | `AutoMapper.Extensions.Microsoft.DependencyInjection` | `Microsoft.AspNetCore.Components.WebAssembly` (`10.0.*`), `Microsoft.AspNetCore.Components.WebAssembly.Authentication` (`10.0.*`), `Microsoft.AspNetCore.Components.WebAssembly.DevServer` (`10.0.*`), `Microsoft.Extensions.Http` (`10.0.*`), `System.IdentityModel.Tokens.Jwt` (`8.6.0`), `Riok.Mapperly` (`4.1.1`) |
| `Application.UnitTests` & `Persistence.IntegrationTests` | — | `Microsoft.NET.Test.Sdk` (`17.13.0`), `xunit` (`2.9.3`), `xunit.runner.visualstudio` (`3.0.2`), `Moq` (`4.20.72`), `Shouldly` (`4.3.0`), `Microsoft.EntityFrameworkCore.InMemory` (`10.0.*`) |

> **ملاحظة مهمّة:** تحديث `System.IdentityModel.Tokens.Jwt` إلى `8.6.0+` يغلق الثغرة الأمنية `GHSA-59j7-ghrg-fj52` (`NU1902`)، وإزالة `AutoMapper` تغلق الثغرات الثلاث العالية `NU1903` فوراً.

---

## الخطوة 2: حذف المشروع اليتيم وإعادة تسمية `Persistence` وتوحيد الـ Namespaces

### لماذا اخترنا هذا الحل؟
- وجود مشروعين باسم Domain على القرص (`ClassLibrary1HRLeaveManagement.Domain` و`HRLeaveManagement.Domain`) مع بقاء مساحة الاسم الخاطئة `ClassLibrary1HRLeaveManagement.Domain` يربك الاستيراد التلقائي ويشوّه نظافة الكود.
- استخدام `git mv` لإصلاح الخطأ الإملائي `Presistence` ➔ `Persistence` يحافظ على كامل سجل التاريخ (`git blame` / `git log`) دون فقدان تتبع الملفات.

### ما الذي ستفعله؟ (أغلق Visual Studio قبل تنفيذ أوامر النقل)

#### 2.1 حذف المجلد اليتيم وسجلات التشغيل النصية
```powershell
Remove-Item -Recurse -Force .\ClassLibrary1HRLeaveManagement.Domain
Remove-Item -Force .\HRLeaveManagement.Api\Logs\*.txt
```

#### 2.2 إعادة تسمية مجلدات وملفات `Persistence` عبر `git mv`
```powershell
git mv .\HRLeaveManagement.Presistence .\HRLeaveManagement.Persistence
git mv .\HRLeaveManagement.Persistence\HRLeaveManagement.Presistence.csproj .\HRLeaveManagement.Persistence\HRLeaveManagement.Persistence.csproj

git mv .\HRLeaveManagement.Presistence.IntegrationTests .\HRLeaveManagement.Persistence.IntegrationTests
git mv .\HRLeaveManagement.Persistence.IntegrationTests\HRLeaveManagement.Presistence.IntegrationTests.csproj .\HRLeaveManagement.Persistence.IntegrationTests\HRLeaveManagement.Persistence.IntegrationTests.csproj

git mv .\HRLeaveManagement.Application\Contracts\Presistence .\HRLeaveManagement.Application\Contracts\Persistence
```

#### 2.3 تحديث المسارات في `HRLeaveManagement.Clean.slnx` والمراجع `<ProjectReference>`
1. في ملف `HRLeaveManagement.Clean.slnx`: استبدل كل `Presistence` بـ `Persistence`.
2. في `HRLeaveManagement.Api/HRLeaveManagement.Api.csproj` و`HRLeaveManagement.Persistence.IntegrationTests/HRLeaveManagement.Persistence.IntegrationTests.csproj`: حدّث مسار `<ProjectReference>` ليشير إلى `..\HRLeaveManagement.Persistence\HRLeaveManagement.Persistence.csproj`.

#### 2.4 توحيد مساحات الأسماء (`Find & Replace` على مستوى الحل بالكامل)
افتح الحل في المحرر ونفّذ عمليات الاستبدال النصي الشامل بالترتيب التالي:
1. `ClassLibrary1HRLeaveManagement.Domain` ➔ `HRLeaveManagement.Domain`
2. `HRLeaveManagement.Presistence` ➔ `HRLeaveManagement.Persistence`
3. `Contracts.Presistence` ➔ `Contracts.Persistence`
4. `HR.LeaveManagement.Application` ➔ `HRLeaveManagement.Application`
5. `HR.LeaveManagement.Api` ➔ `HRLeaveManagement.Api`
6. `GetAllLeaveypes` ➔ `GetAllLeaveTypes` (وصحّح اسم ملف `CreateLeaaveTypeCommandHandler.cs` و`ReqistrationResponse.cs`).

> **تنبيه خاص بـ EF Core Migrations:** تأكد أن الاستبدال شمل ملفات `HRLeaveManagement.Persistence/Migrations/*.cs` حتى يظل `HRDatabaseContextModelSnapshot` مرتبطاً بنفس السياق دون الحاجة لإعادة إنشاء قاعدة البيانات من الصفر.

---

## الخطوة 3: استبدال `AutoMapper` بـ `Riok.Mapperly` (توليد التحويل وقت الترجمة)

### لماذا اخترنا هذا الحل؟
- `Mapperly` يعتمد على **C# Source Generators**؛ أي أنه يكتب كود التحويل العادي (`dto.Name = entity.Name`) أثناء الترجمة (Compile-Time) بدون أي `Reflection` وقت التشغيل!
- **النتيجة:** أداء أسرع، حجم أصغر لتطبيق `Blazor WASM`، اكتشاف فوري لأي حقل غير متطابق وقت البناء بدلاً من انهيار وقت التشغيل، وعدم الحاجة لحقن `IMapper` في كل Handler أو تهيئته في اختبارات الوحدات!

### ما الذي ستفعله؟

#### 3.1 إصلاح حالة الأحرف في `LeaveAllocationDto.cs` و`LeaveAllocationDetailsDto.cs`
في كلا الملفين، غيّر اسم الخاصية من `public LeaveTypeDto leaveType { get; set; }` (حرف صغير) إلى `public LeaveTypeDto? LeaveType { get; set; }` (حرف كبير) لتطابق اسم خاصية الكيان `LeaveAllocation.LeaveType`.

#### 3.2 إنشاء محوّلات `Application` الثابتة (`HRLeaveManagement.Application/MappingProfiles/`)
احذف ملفات `Profile` القديمة الثلاثة، وأنشئ محوّلات `static partial` نظيفة، مثال `LeaveTypeMapper.cs`:

```csharp
using HRLeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HRLeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using HRLeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes;
using HRLeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;
using HRLeaveManagement.Domain;
using Riok.Mapperly.Abstractions;

namespace HRLeaveManagement.Application.MappingProfiles;

[Mapper]
public static partial class LeaveTypeMapper
{
    public static partial LeaveTypeDto ToDto(this LeaveType entity);
    public static partial List<LeaveTypeDto> ToDtoList(this IReadOnlyList<LeaveType> entities);
    public static partial LeaveTypeDetailsDto ToDetailsDto(this LeaveType entity);
    public static partial LeaveType ToEntity(this CreateLeaveTypeCommand command);

    // تحديث كيان موجود في مكانه (بديل _mapper.Map(request, entity))
    public static partial void MapTo(this UpdateLeaveTypeCommand command, [MappingTarget] LeaveType target);
}
```
كرّر نفس النمط لـ `LeaveAllocationMapper.cs` و`LeaveRequestMapper.cs`، ثم احذف `IMapper _mapper` من مُنشئات جميع الـ Handlers واستخدم دوال الامتداد مباشرةً مثل:
- `var data = leaveTypes.ToDtoList();`
- `request.MapTo(leaveTypeToUpdate);`

#### 3.3 تحديث `ApplicationServiceRegistration.cs` ليتوافق مع `MediatR 12` وبدون `AutoMapper`
```csharp
using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace HRLeaveManagement.Application;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            // سنضيف ValidationBehavior هنا في الخطوة 6
        });

        return services;
    }
}
```

#### 3.4 استبدال `AutoMapper` في `Identity` و`BlazorUI`
1. في `HRLeaveManagement.Identity`: احذف `MappingConfiguration.cs` وسطر `services.AddAutoMapper(...)`، وأنشئ `EmployeeMapper.cs`:
   ```csharp
   [Mapper]
   public static partial class EmployeeMapper
   {
       public static partial Employee ToEmployee(this ApplicationUser user);
       public static partial List<Employee> ToEmployeeList(this IList<ApplicationUser> users);
   }
   ```
2. في `HRLeaveManagement.BlazorUI`: احذف `MappingConfig.cs` وسطر `builder.Services.AddAutoMapper(...)`، وأنشئ `BlazorUiMapper.cs` مع دالتي تحويل مساعدتين لنوع `DateTimeOffset` القادم من `NSwag`:
   ```csharp
   [Mapper(PropertyNameMappingStrategy = PropertyNameMappingStrategy.CaseInsensitive)]
   public static partial class BlazorUiMapper
   {
       public static partial LeaveTypeVM ToVm(this LeaveTypeDto dto);
       public static partial List<LeaveTypeVM> ToVmList(this ICollection<LeaveTypeDto> dtos);
       public static partial LeaveTypeVM ToVm(this LeaveTypeDetailsDto dto);
       public static partial CreateLeaveTypeCommand ToCreateCommand(this LeaveTypeVM vm);
       public static partial UpdateLeaveTypeCommand ToUpdateCommand(this LeaveTypeVM vm);

       public static partial LeaveRequestVM ToVm(this LeaveRequestDto dto);
       public static partial List<LeaveRequestVM> ToVmList(this ICollection<LeaveRequestDto> dtos);
       public static partial LeaveRequestVM ToVm(this LeaveRequestDetailsDto dto);
       public static partial CreateLeaveRequestCommand ToCreateCommand(this LeaveRequestVM vm);

       public static partial LeaveAllocationVM ToVm(this LeaveAllocationDto dto);
       public static partial List<LeaveAllocationVM> ToVmList(this ICollection<LeaveAllocationDto> dtos);

       // دوال مساعدة تلقائية لتحويل DateTimeOffset الخاص بـ NSwag إلى DateTime
       private static DateTime MapDateTime(DateTimeOffset offset) => offset.DateTime;
       private static DateTime? MapNullableDateTime(DateTimeOffset? offset) => offset?.DateTime;
       private static DateTimeOffset MapDateTimeOffset(DateTime dt) => new(dt);
   }
   ```

---

## الخطوة 4: إصلاح أخطاء الترجمة الـ 25 في مشروعي الاختبارات

### لماذا اخترنا هذا الحل؟
- الاختبارات لا قيمة لها إن لم تكن قابلة للبناء والتشغيل؛ إصلاحها الآن يجعل أمر `dotnet test` حارساً آلياً لك في كل خطوة لاحقة.
- جعل `IUserService?` اختيارياً في `HRDatabaseContext` يتيح لاختبارات التكامل فحص سلوك قاعدة البيانات دون إجبار كل اختبار بسيط على بناء Mock للهوية، مع دعم اختبار حقول `CreatedBy`/`ModifiedBy` عند تمرير Mock.

### ما الذي ستفعله؟

1. **في `HRDatabaseContext.cs`:**
   ```csharp
   private readonly IUserService? _userService;

   public HRDatabaseContext(DbContextOptions<HRDatabaseContext> options, IUserService? userService = null)
       : base(options)
   {
       _userService = userService;
   }
   ```
   وداخل `SaveChangesAsync`: استخدم `_userService?.UserId` بدلاً من `_userService.UserId`. (بذلك تختفي فوراً الأخطاء الخمسة في `HRLeaveManagement.Persistence.IntegrationTests`!).
2. **في `HRLeaveManagement.Application.UnitTests`:**
   - احذف الملف الفارغ `UnitTest1.cs`.
   - أزل إعدادات `IMapper` من جميع ملفات الاختبار (بفضل `Mapperly` الثابت!).
   - أضف `Mock<IUserService>` في `GetLeaveAllocationsQueryHandlerTest`, `GetLeaveRequestsQueryHandlerTest`, `GetLeaveRequestDetailsQueryHandlerTest`, `CreateLeaveAllocationCommandHandlerTest`, و`CreateLeaveRequestCommandHandlerTest` (وهيّئ `mockUserService.Setup(x => x.UserId).Returns("user-1")`).
   - أضف `Mock<ILeaveAllocationRepository>` في `CreateLeaveRequestCommandHandlerTest` و`CancelLeaveRequestCommandHandlerTest`، وأضف `Mock<IEmailSender>` في `ChangeLeaveRequestApprovalCommandHandlerTest`.
   - في `CreateLeaveAllocationCommandHandlerTest.cs` (السطر 53): استبدل `result.ShouldBeGreaterThan(0)` بـ `result.ShouldBe(MediatR.Unit.Value)`.
3. شغّل `dotnet test` وتأكد أن **جميع الاختبارات تُبنى وتعمل باللون الأخضر**.

---

## الخطوة 5: تطبيق نمط وحدة العمل (`IUnitOfWork`) لضمان ذرّية المعاملات

### لماذا اخترنا هذا الحل؟
- استدعاء `SaveChangesAsync()` داخل كل دالة في المستودع يكسر مبدأ ذرّية المعاملة (Atomicity) عند تعديل جدولين في أمر واحد (مثل الموافقة على إجازة + خصم رصيد الموظف).
- تغليف `_context.SaveChangesAsync(cancellationToken)` في `IUnitOfWork` يحافظ على عزل طبقة `Application` عن EF Core، ويضمن تنفيذ جميع التعديلات في معاملة قاعدة بيانات واحدة إما تنجح معاً أو تتراجع معاً.

### ما الذي ستفعله؟

#### 5.1 إنشاء `IUnitOfWork.cs` في `Application/Contracts/Persistence/`
```csharp
namespace HRLeaveManagement.Application.Contracts.Persistence;

public interface IUnitOfWork : IDisposable
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

#### 5.2 إنشاء `UnitOfWork.cs` في `Persistence/Repositories/` وتسجيله في DI
```csharp
using HRLeaveManagement.Application.Contracts.Persistence;
using HRLeaveManagement.Persistence.DatabaseContext;

namespace HRLeaveManagement.Persistence.Repositories;

public sealed class UnitOfWork(HRDatabaseContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);

    public void Dispose() => context.Dispose();
}
```
وسجّله في `PersistenceServiceRegistration.cs`:
```csharp
services.AddScoped<IUnitOfWork, UnitOfWork>();
```

#### 5.3 تحديث `GenericRepository<T>` والمعالجات
1. في `GenericRepository.cs` و`LeaveAllocationRepository.AddAllocations`: أزل استدعاءات `await _context.SaveChangesAsync();` من دوال الإضافة والتعديل والحذف (وأضف تمرير `CancellationToken cancellationToken = default` لجميع دوال القراءة في المستودعات).
2. بالنسبة لـ `CreateLeaveTypeCommandHandler` الذي يحتاج إرجاع `LeaveTypeToCreate.Id`: استدعِ `await _unitOfWork.SaveChangesAsync(cancellationToken);` بعد `CreateAsync` ليقوم SQL Server بتوليد `Id` ثم أرجعه.
3. احقن `IUnitOfWork` في جميع `CommandHandlers` واستدعِ `await _unitOfWork.SaveChangesAsync(cancellationToken);` مرة واحدة فقط في نهاية دالة `Handle` (وحدّث اختبارات الوحدات لتمرير `Mock<IUnitOfWork>` والتحقق من استدعاء `SaveChangesAsync` عبر `Times.Once`).

---

## الخطوة 6: إضافة `ValidationBehavior` وتوحيد الاستثناءات و`ExceptionMiddleware`

### لماذا اخترنا هذا الحل؟
- نقل التحقق إلى أنبوب `MediatR` (`IPipelineBehavior`) يزيل عشرات الأسطر المكررة من الـ Handlers ويمنع نسيان استدعاء أي Validator بشرياً.
- إرجاع `T?` (قيمة تقبل `null`) من `GetByIdAsync` بدلاً من رمي `Exception` عام يسمح للـ Handler برمي `NotFoundException` (`404`) بوضوح، وإخفاء `StackTrace` في الإنتاج يمنع كشف مسارات السيرفر للمهاجمين.

### ما الذي ستفعله؟

#### 6.1 تعديل `GenericRepository.GetByIdAsync` و`LeaveRequestRepository.GetLeaveRequestWithDetails`
```csharp
public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
{
    return await _context.Set<T>()
        .AsNoTracking()
        .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
}
```
(وحدّث الواجهة `IGenericRepository<T>` لتعيد `Task<T?>`).

#### 6.2 إنشاء `ForbiddenAccessException.cs` وحذف `CustomValidationException.cs`
- احذف `CustomValidationException.cs` المكرر ليكون `BadRequestException` هو الاستثناء الوحيد لأخطاء التحقق.
- أنشئ `Application/Exceptions/ForbiddenAccessException.cs`:
  ```csharp
  namespace HRLeaveManagement.Application.Exceptions;

  public sealed class ForbiddenAccessException(string message = "You do not have permission to access this resource.")
      : Exception(message);
  ```

#### 6.3 إنشاء `Application/Behaviors/ValidationBehavior.cs` وتسجيله
```csharp
using FluentValidation;
using HRLeaveManagement.Application.Exceptions;
using MediatR;

namespace HRLeaveManagement.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken)));
        var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();

        if (failures.Count != 0)
            throw new BadRequestException("One or more validation errors occurred.", new FluentValidation.Results.ValidationResult(failures));

        return await next();
    }
}
```
وسجّله داخل `AddMediatR` في `ApplicationServiceRegistration.cs`:
```csharp
cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
```
ثم **احذف كود `var validator = new ...Validator(...)` اليدوي** من جميع الـ CommandHandlers!

#### 6.4 تأمين `ExceptionMiddleware.cs` وتسجيل الأخطاء غير المتوقعة
```csharp
public sealed class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger,
    IHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await next(httpContext);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (statusCode, problem) = ex switch
        {
            BadRequestException badReq => (HttpStatusCode.BadRequest, new CustomProblemDetails
            {
                Title = badReq.Message,
                Status = StatusCodes.Status400BadRequest,
                Type = nameof(BadRequestException),
                Errors = badReq.ValidationErrors ?? new Dictionary<string, string[]>()
            }),
            NotFoundException notFound => (HttpStatusCode.NotFound, new CustomProblemDetails
            {
                Title = notFound.Message,
                Status = StatusCodes.Status404NotFound,
                Type = nameof(NotFoundException)
            }),
            ForbiddenAccessException forbidden => (HttpStatusCode.Forbidden, new CustomProblemDetails
            {
                Title = forbidden.Message,
                Status = StatusCodes.Status403Forbidden,
                Type = nameof(ForbiddenAccessException)
            }),
            _ => LogAndBuildInternalError(ex)
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }

    private (HttpStatusCode, CustomProblemDetails) LogAndBuildInternalError(Exception ex)
    {
        logger.LogError(ex, "Unhandled exception occurred while processing {Method} {Path}",
            ex.TargetSite?.Name, ex.Message);

        return (HttpStatusCode.InternalServerError, new CustomProblemDetails
        {
            Title = env.IsDevelopment() ? ex.Message : "An unexpected server error occurred.",
            Status = StatusCodes.Status500InternalServerError,
            Type = nameof(HttpStatusCode.InternalServerError),
            Detail = env.IsDevelopment() ? ex.StackTrace : null
        });
    }
}
```

---

## الخطوة 7: إغلاق ثغرات الصلاحيات (`RBAC` & `IDOR`) وتأمين الأسرار و`CORS`

### لماذا اخترنا هذا الحل؟
- حماية الواجهة وحدها لا تحمي الـ API من استدعاءات `curl`/`Postman`؛ لذلك نفرض أدوار `Administrator` على نقاط الإدارة في الـ Controllers، ونفرض ملكية السجل (`IDOR`) داخل الـ Handlers عبر خاصية `IsAdministrator` في `IUserService`.
- استخدام `dotnet user-secrets` في التطوير يمنع تسريب مفاتيح JWT وSendGrid إلى سجل Git.

### ما الذي ستفعله؟

1. **توسيع `IUserService` و`UserService`:**
   أضف خاصية `bool IsAdministrator { get; }` في `IUserService`، ونفّذها في `UserService.cs`:
   ```csharp
   public bool IsAdministrator =>
       _contextAccessor.HttpContext?.User?.IsInRole("Administrator") == true;
   ```
2. **تطبيق `[Authorize]` وأدوار `RBAC` على الـ Controllers الثلاثة:**
   - `LeaveTypesController`: أبقِ `[Authorize]` على الكلاس للسماح للموظفين بقراءة الأنواع (`GET`)، وأضف `[Authorize(Roles = "Administrator")]` على دوال `Post` و`Put` و`Delete`.
   - `LeaveAllocationsController`: أضف `[Authorize]` على مستوى الكلاس! وأضف `[Authorize(Roles = "Administrator")]` على `Post` و`Put` و`Delete`. وفي `Get`، إذا لم يكن المستخدم `Administrator`، اجعل `onlyMyAllocations = true` إجبارياً.
   - `LeaveRequestsController`: أضف `[Authorize(Roles = "Administrator")]` على `UpdateApproval`! وفي `Get`، إذا لم يكن المستخدم `Administrator`، افرض `onlyMyRequests = true`.
3. **فرض فحص الملكية (`IDOR`) داخل معالجات `LeaveRequest`:**
   في `GetLeaveRequestDetailsQueryHandler`, `UpdateLeaveRequestCommandHandler`, `CancelLeaveRequestCommandHandler`, و`DeleteLeaveRequestCommandHandler`:
   ```csharp
   if (!_userService.IsAdministrator && leaveRequest.RequestingEmployeeId != _userService.UserId)
   {
       throw new ForbiddenAccessException();
   }
   ```
4. **نقل الأسرار إلى `User Secrets` وتقييد `CORS`:**
   أفرغ قيم `JwtSettings:Key` و`EmailSettings:ApiKey` من `HRLeaveManagement.Api/appsettings.json`، ثم نفّذ في الطرفية داخل مجلد `HRLeaveManagement.Api`:
   ```powershell
   dotnet user-secrets init
   dotnet user-secrets set "JwtSettings:Key" "ReplaceWithAStrong32CharMinimumSecretKey_2026!"
   dotnet user-secrets set "EmailSettings:ApiKey" "YOUR_REAL_OR_DEV_SENDGRID_KEY"
   ```
   وفي `appsettings.json` أضف `"AllowedOrigins": [ "https://localhost:7095", "http://localhost:5150" ]` (أو منافذ `BlazorUI` من `launchSettings.json`) واستخدم `builder.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()` في `Program.cs`.

---

## التحقق من اكتمال المرحلة `P0` (Verification Checklist)

شغّل الأوامر التالية وتأكد من تحقيق جميع الشروط قبل الدمج والانتقال للمرحلة `P1`:

```powershell
# 1. التأكد من اختفاء كافة الثغرات الأمنية في الحزم (NU1902 / NU1903) وتحذير NETSDK1138
dotnet list HRLeaveManagement.Clean.slnx package --vulnerable --include-transitive

# 2. التأكد من نجاح البناء بالكامل على .NET 10
dotnet build HRLeaveManagement.Clean.slnx

# 3. التأكد من نجاح جميع اختبارات الوحدات والتكامل (بما فيها اختبارات ValidationBehavior عبر الميدياتور أو استدعاء الـ Validator)
dotnet test HRLeaveManagement.Clean.slnx --no-build
```
- **ملاحظة مهمّة للاختبارات:** بما أن التحقق انتقل من داخل الـ Handler إلى `ValidationBehavior`، تأكد في اختبارات الوحدات من اختبار الـ `Validator` مباشرةً لحالات الإدخال غير الصالح، واختبار الـ `Handler` لمنطق الأعمال وحفظ `IUnitOfWork`.
