# المرحلة `P2`: استكمال واجهة `BlazorUI`، تحسين الأداء (`N+1` & `Pagination`)، وتوثيق الـ API

> **الهدف من المرحلة:** سدّ الفجوة بين الخلفية والواجهة الأمامية باستكمال الشاشات والمكونات الناقصة في `BlazorUI`، تحديث عميل `NSwag` بعد تغييرات المرحلة `P1`، القضاء على بطء استعلامات `N+1`، وإضافة الترقيم ودعم مصادقة JWT داخل `Swagger`.
>
> **الفرع المقترح قبل البدء:**
> ```powershell
> git checkout -b phase/p2-blazor-ui-and-performance
> ```

---

## الخطوة 1: تحسين أداء الاستعلامات (القضاء على `N+1`) وإضافة `EmployeesController`

### لماذا اخترنا هذا الحل؟
- في الكود القديم، عرض صفحة طلبات الإجازات التي تحتوي 100 طلب كان ينفّذ **101 استعلام قاعدة بيانات** لأن `GetLeaveRequestsQueryHandler` يستدعي `GetEmployee` داخل حلقة `foreach`!
- إضافة دالة `GetEmployeesByIdsAsync` تستخدم استعلام `WHERE Id IN (...)` واحد فقط وتعيد `Dictionary<string, Employee>`، فينخفض الحمل إلى **استعلامين فقط** مهما بلغ عدد الطلبات!
- كما نحتاج إلى `EmployeesController` في الـ API حتى تتمكن شاشات الإدارة في `BlazorUI` من عرض الموظفين وتخصيصاتهم.

### ما الذي ستفعله؟

#### 1.1 إضافة الجلب الدفعي للموظفين في `IUserService` و`UserService.cs`
1. في `IUserService.cs`:
   ```csharp
   Task<Dictionary<string, Employee>> GetEmployeesByIdsAsync(IEnumerable<string> userIds);
   ```
2. في `HRLeaveManagement.Identity/Services/UserService.cs`:
   ```csharp
   public async Task<Dictionary<string, Employee>> GetEmployeesByIdsAsync(IEnumerable<string> userIds)
   {
       var distinctIds = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
       if (distinctIds.Count == 0)
           return new Dictionary<string, Employee>();

       var users = await _userManager.Users
           .AsNoTracking()
           .Where(u => distinctIds.Contains(u.Id))
           .ToListAsync();

       return users.ToDictionary(u => u.Id, u => u.ToEmployee());
   }
   ```
3. حدّث `GetLeaveRequestsQueryHandler.cs`:
   ```csharp
   leaveRequests = await _leaveRequestRepository.GetLeaveRequestsWithDetails(cancellationToken);
   requests = leaveRequests.ToDtoList();

   var employeeMap = await _userService.GetEmployeesByIdsAsync(
       requests.Select(r => r.RequestingEmployeeId));

   foreach (var req in requests)
   {
       if (employeeMap.TryGetValue(req.RequestingEmployeeId, out var emp))
           req.Employee = emp;
   }
   ```

#### 1.2 إزالة حلقة `N+1` من `CreateLeaveAllocationCommandHandler.cs`
1. في `ILeaveAllocationRepository` و`LeaveAllocationRepository`: أضف دالة تعيد معرّفات الموظفين الذين لديهم تخصيص مسبق لنفس النوع والسنة باستعلام واحد:
   ```csharp
   public async Task<HashSet<string>> GetAllocatedEmployeeIdsAsync(
       int leaveTypeId, int period, CancellationToken ct = default)
   {
       var ids = await _context.leaveAllocations
           .Where(q => q.LeaveTypeId == leaveTypeId && q.Period == period)
           .Select(q => q.EmployeeId)
           .ToListAsync(ct);

       return ids.ToHashSet();
   }
   ```
2. في `CreateLeaveAllocationCommandHandler`: استبدل استدعاء `AllocationExists` داخل `foreach` بفحص سريع في الذاكرة `!existingEmployeeIds.Contains(emp.Id)`.

#### 1.3 إنشاء `Controllers/EmployeesController.cs` في `HRLeaveManagement.Api`
```csharp
using HRLeaveManagement.Application.Contracts.Identity;
using HRLeaveManagement.Application.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRLeaveManagement.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Administrator")]
public class EmployeesController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<Employee>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Employee>>> Get()
        => Ok(await userService.GetEmployees());

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Employee), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Employee>> Get(string id)
        => Ok(await userService.GetEmployee(id));
}
```

---

## الخطوة 2: إضافة الترقيم (`Pagination`)، إصلاح `CreatedAtAction`، وتفعيل JWT في `Swagger`

### لماذا اخترنا هذا الحل؟
- جلب آلاف طلبات الإجازات التاريخية دفعة واحدة يبطئ الشبكة والمتصفح؛ نموذج `PagedResult<T>` خفيف ومعياري.
- إضافة تعريف `Bearer` في `SwaggerGen` يتيح لك لصق التوكن مرة واحدة في المتصفح وتجربة جميع نقاط النهاية المحمية فوراً، كما أن تناسق عقود الـ API ضروري قبل إعادة توليد عميل `NSwag` للواجهة!

### ما الذي ستفعله؟

#### 2.1 إنشاء `Application/Models/Common/PagedResult.cs`
```csharp
namespace HRLeaveManagement.Application.Models.Common;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
```
ويمكنك تمرير `int pageNumber = 1, int pageSize = 20` كمعاملات اختيارية في `GetLeaveRequestsQuery` و`GetLeaveAllocationsQuery` مع تقييد `pageSize = Math.Clamp(pageSize, 1, 100)`.

#### 2.2 إصلاح `CreatedAtAction` ومطابقة `{id}` في الـ Controllers
- غيّر نوع إرجاع `CreateLeaveRequestCommand` من `Unit` إلى `int` (معرّف الطلب المنشأ بعد `await _unitOfWork.SaveChangesAsync`) حتى يعمل `CreatedAtAction(nameof(Get), new { id = response }, null)` بشكل صحيح.
- بالنسبة لـ `LeaveAllocationsController.Post` (الذي يخصّص أرصدة لمجموعة موظفين ولا يعيد معرّفاً مفرداً): أرجع `NoContent()` (`204`) أو `Ok()` بدلاً من `CreatedAtAction` المغلوط.
- في دوال `Put(int id, Update...Command command)`: تحقّق من `if (id != command.Id) return BadRequest("Route ID mismatch.");`.

#### 2.3 إضافة زر `Authorize (JWT)` في `HRLeaveManagement.Api/Program.cs`
```csharp
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token directly (without the 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
```

---

## الخطوة 3: إصلاح البنية التحتية لـ `BlazorUI` وإعادة توليد عميل `NSwag` على `.NET 10`

### لماذا اخترنا هذا الحل؟
- وضع رابط الـ API في `wwwroot/appsettings.json` بدلاً من كتابته داخل `Program.cs` يمكّنك من تغيير عنوان السيرفر عند النشر دون إعادة ترجمة الكود.
- الاعتماد الحصري على `JwtAuthorizationMessageHandler` وحذف `AddBearerToken()` اليدوية من `BaseHttpService` يمنع تضارب ترويسات `HttpClient` المشتركة ويضمن إرفاق التوكن في كل طلب تلقائياً.
- إعادة توليد `ServiceClient.cs` عبر `NSwag` بعد تحديث `LeaveRequestStatus` و`EmployeesController` يضمن تطابق النماذج بين الواجهة والـ API بنسبة 100%.

### ما الذي ستفعله؟

#### 3.1 إضافة `HRLeaveManagement.BlazorUI/wwwroot/appsettings.json` وتحديث `Program.cs`
```json
{
  "ApiBaseUrl": "https://localhost:7282"
}
```
وفي `HRLeaveManagement.BlazorUI/Program.cs`:
```csharp
var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl is missing from configuration.");

builder.Services.AddHttpClient<IClient, Client>(client => client.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtAuthorizationMessageHandler>();
```

#### 3.2 تنظيف `BaseHttpService.cs` وإصلاح `LeaveRequestService.cs`
1. في `BaseHttpService.cs`:
   - صحّح توقيع الدالة من `ConvertApiExceptions<Guid>` إلى `protected Response<T> ConvertApiExceptions<T>(ApiException apiException)`.
   - أضف حالتي `401` (`"Please log in to continue."`) و`403` (`"You are not authorized to perform this action."`).
   - احذف دالة `AddBearerToken()` واستدعاءاتها من جميع الخدمات (لأن `JwtAuthorizationMessageHandler` يتكفل بها لكل طلب!).
2. في `LeaveRequestService.cs`:
   - أصلح دالة `CancelLeaveRequest(int id)` التي كانت تعيد `Success = false` دائماً:
     ```csharp
     public async Task<Response<Guid>> CancelLeaveRequest(int id)
     {
         try
         {
             await _client.CancelRequestAsync(new CancelLeaveRequestCommand { Id = id });
             return new Response<Guid> { Success = true, Message = "Leave request cancelled successfully." };
         }
         catch (ApiException ex)
         {
             return ConvertApiExceptions<Guid>(ex);
         }
     }
     ```
   - وفي `EmployeeIndex.razor.cs` داخل `CancelLeaveRequestAsync`: بعد نجاح الإلغاء، أعد تحميل البيانات `Model = await leaveRequestService.GetUserLeaveRequests();` ليظهر التحديث وحساب الرصيد الجديد فوراً!
   - نفّذ `ApproveLeaveRequest` لترجع `Response<Guid>` مع `ConvertApiExceptions` بدلاً من رمي الاستثناء الخام للواجهة، واحذف `GetLeaveRequests()` غير المستخدمة التي ترمي `NotImplementedException`.

#### 3.3 تحديث `clientsettings.nswag` وإعادة توليد `ServiceClient.cs`
1. شغّل مشروع `HRLeaveManagement.Api` محلياً وافتح `https://localhost:7282/swagger/v1/swagger.json`.
2. في `BlazorUI/Services/Base/clientsettings.nswag`، حدّث `"runtime": "Net100"` وحدّث وثيقة OpenAPI (أو استخدم أداة سطر الأوامر `nswag run clientsettings.nswag`) لتوليد `ServiceClient.cs` المحدّث متضمناً `LeaveRequestStatus` و`EmployeesAllAsync` و`LeaveAllocationsPUTAsync`.

---

## الخطوة 4: بناء الشاشات والمكونات الناقصة في `BlazorUI` وحماية المسارات

### لماذا اخترنا هذا الحل؟
- النظام كان يمتلك نقاط نهاية كاملة لـ `LeaveAllocations` في الخلفية دون أي شاشة في الواجهة، وكان يجلب رصيد الموظف في `EmployeeIndex` دون عرضه! استكمال هذه المكونات يحوّل التطبيق لمنتج مترابط فعلياً للموظف والمدير.

### ما الذي ستفعله؟

#### 4.1 إنشاء المكوّن المفقود `Shared/BackToList.razor` (لإغلاق تحذير `RZ10012`)
```razor
<a href="@Target" class="btn btn-outline-secondary">
    <span class="oi oi-arrow-left" aria-hidden="true"></span> Back to List
</a>

@code {
    [Parameter, EditorRequired]
    public string Target { get; set; } = string.Empty;
}
```
وتأكد من وجود `@using HRLeaveManagement.BlazorUI.Shared` في `_Imports.razor`.

#### 4.2 عرض بطاقات أرصدة الإجازات المتبقية في `Pages/LeaveRequests/EmployeeIndex.razor`
أضف أعلى جدول طلبات الإجازات في `EmployeeIndex.razor` قسم البطاقات التالي لعرض `Model.LeaveAllocations`:
```razor
<h4>My Leave Balances</h4>
@if (Model.LeaveAllocations is null || !Model.LeaveAllocations.Any())
{
    <div class="alert alert-info">No leave allocations assigned for the current period yet.</div>
}
else
{
    <div class="row mb-4">
        @foreach (var allocation in Model.LeaveAllocations)
        {
            <div class="col-md-3 mb-2">
                <div class="card border-primary h-100">
                    <div class="card-body text-center">
                        <h6 class="card-subtitle mb-2 text-muted">@allocation.LeaveType?.Name (@allocation.Period)</h6>
                        <h2 class="card-title text-primary">@allocation.NumberOfDays</h2>
                        <small class="text-muted">Days Remaining</small>
                    </div>
                </div>
            </div>
        }
    </div>
}
```
وحدّث عرض الشارات (`Badges`) في `EmployeeIndex.razor` و`LeaveRequests/Index.razor` و`Details.razor` لتقرأ `leaveRequest.Status` (`Pending`, `Approved`, `Rejected`, `Cancelled`) بدلاً من `Approved`/`Cancelled` القديمة.

#### 4.3 إنشاء شاشات إدارة التخصيصات والموظفين للمدير
1. وسّع `ILeaveAllocationService` و`LeaveAllocationService.cs` لإضافة:
   - `GetLeaveAllocations()`، `GetLeaveAllocationDetails(int id)`، `UpdateLeaveAllocation(LeaveAllocationVM model)`، و`DeleteLeaveAllocation(int id)`.
2. أنشئ مجلد `Pages/LeaveAllocations/`:
   - `Index.razor`: جدول يعرض التخصيصات (نوع الإجازة، السنة `Period`، عدد الأيام المتبقية) مع أزرار `Edit` و`Delete` للمدير.
   - `Edit.razor`: نموذج بسيط (`EditForm`) يتيح للمدير تعديل `NumberOfDays` أو `Period` لموظف معيّن (مثل منح أيام استثنائية).
3. أنشئ `Contracts/IEmployeeService.cs` + `Services/EmployeeService.cs` + `Pages/Employees/Index.razor` لعرض جدول جميع الموظفين المسجّلين للمدير.
4. أضف روابط `Leave Allocations` و`Employees` داخل `<AuthorizeView Roles="Administrator">` في `Shared/NavMenu.razor`.

#### 4.4 حماية جميع صفحات الواجهة وتنظيف مخلفات القالب
1. أضف `@attribute [Authorize]` في أعلى صفحات الموظفين والعامة (`LeaveTypes/Index.razor`, `LeaveTypes/Details.razor`, `LeaveRequests/Create.razor`, `LeaveRequests/Details.razor`, `LeaveRequests/EmployeeIndex.razor`).
2. أضف `@attribute [Authorize(Roles = "Administrator")]` في أعلى صفحات الإدارة (`LeaveTypes/Create.razor`, `LeaveTypes/Edit.razor`, `LeaveRequests/Index.razor`, `LeaveAllocations/*`, `Employees/*`).
3. في `Pages/LeaveRequests/Details.razor`: غلّف زري `Approve` و`Reject` بـ `<AuthorizeView Roles="Administrator">`.
4. في `Pages/LeaveTypes/Index.razor.cs`: أضف نافذة تأكيد `await js.InvokeAsync<bool>("confirm", "Are you sure you want to delete this leave type?")` قبل استدعاء `DeleteLeaveType`.
5. **احذف ملفات القالب الافتراضي غير المستخدمة:**
   - `Pages/Counter.razor`
   - `Pages/FetchData.razor`
   - `Shared/SurveyPrompt.razor`
   - `wwwroot/sample-data/weather.json`

---

## التحقق من اكتمال المرحلة `P2` (Verification Checklist)

1. شغّل البناء الكامل وتأكد من **اختفاء تحذير `RZ10012`** تماماً:
   ```powershell
   dotnet build HRLeaveManagement.Clean.slnx
   ```
2. شغّل مشروعي `HRLeaveManagement.Api` و`HRLeaveManagement.BlazorUI` معاً وجرّب السيناريو الكامل يدوياً:
   - افتح `Swagger`، جرّب زر **Authorize**، واستدعِ `GET /api/Employees`.
   - سجّل الدخول في `BlazorUI` بحساب المدير (`admin@localhost.com` / `Admin@123`): تحقّق من ظهور قوائم `Leave Types`، `Leave Allocations`، `Leave Requests`، و`Employees`، وقم بتخصيص إجازات وتعديل رصيد موظف.
   - سجّل الدخول بحساب الموظف (`employee@localhost.com` / `Employee@123`): تحقّق من ظهور بطاقات رصيده المتبقي في `EmployeeIndex`، قدّم طلب إجازة ليوم واحد، اعتمد الطلب من حساب المدير (راقب خصم يوم واحد)، ثم ألغِ الطلب من حساب الموظف (راقب عودة اليوم فوراً على الشاشة).
