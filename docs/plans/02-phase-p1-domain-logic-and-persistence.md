# المرحلة `P1`: منطق النطاق الغني، تصحيح قواعد الأعمال، وتكامل قاعدة البيانات

> **الهدف من المرحلة:** القضاء على جميع الأخطاء المنطقية في احتساب الإجازات وتحديث الأرصدة، ترقية كيانات النطاق من حاويات بيانات هزيلة (Anemic) إلى كيانات تحمي قواعدها ذاتياً، وتحصين قاعدة البيانات بالقيود الفريدة والفهارس وبيانات البذر السليمة.
>
> **الفرع المقترح قبل البدء:**
> ```powershell
> git checkout -b phase/p1-domain-logic-and-persistence
> ```

---

## الخطوة 1: ترقية كيان `LeaveRequest` إلى آلة حالة محمية (`LeaveRequestStatus`)

### لماذا اخترنا هذا الحل؟
- في الكود السابق، وجود متغيرين منفصلين (`bool? Approved` و`bool Cancelled`) سمح بظهور حالات مستحيلة منطقياً (طلب معتمد وملغى في آن واحد!)، وتسبب في **ثغرة مضاعفة رصيد الإجازة بلا حدود** عند استدعاء الإلغاء أكثر من مرة، أو خصم الرصيد مرتين عند تكرار الاعتماد.
- وضع تعداد واضح `LeaveRequestStatus` مع دوال تحوّل داخل الكيان (`Approve`, `Reject`, `Cancel`) يطبّق مبدأ **Rich Domain Model**: الكيان نفسه يرفض الانتقالات غير الشرعية ويخبر المعالج ما إذا كان التغيير يتطلب خصم الرصيد أو إرجاعه!

### ما الذي ستفعله؟

#### 1.1 إنشاء `Enums/LeaveRequestStatus.cs` في مشروع `HRLeaveManagement.Domain`
```csharp
namespace HRLeaveManagement.Domain.Enums;

public enum LeaveRequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3
}
```

#### 1.2 تحديث `HRLeaveManagement.Domain/LeaveRequest.cs`
```csharp
using HRLeaveManagement.Domain.Common;
using HRLeaveManagement.Domain.Enums;

namespace HRLeaveManagement.Domain;

public class LeaveRequest : BaseEntity
{
    public LeaveType? LeaveType { get; set; }
    public int LeaveTypeId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime DateRequested { get; set; }
    public string RequestComments { get; set; } = string.Empty;

    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Pending;
    public string RequestingEmployeeId { get; set; } = string.Empty;

    // حقول تدقيق قرار الإدارة (كانت ناقصة في النظام)
    public string? ApprovedById { get; private set; }
    public DateTime? DateActioned { get; private set; }
    public string? ApproverComments { get; private set; }

    /// <summary>
    /// يعتمد الطلب ويعيد true إذا تحوّل فعلياً من غير معتمد إلى معتمد (ليتم خصم الرصيد مرة واحدة فقط).
    /// </summary>
    public bool Approve(string approverId, string? comments = null)
    {
        if (Status == LeaveRequestStatus.Cancelled)
            throw new InvalidOperationException("Cannot approve a cancelled leave request.");

        if (Status == LeaveRequestStatus.Approved)
            return false; // معتمد مسبقاً: لا تخصم الرصيد مرة ثانية!

        Status = LeaveRequestStatus.Approved;
        ApprovedById = approverId;
        ApproverComments = comments;
        DateActioned = DateTime.UtcNow;
        return true;
    }

    /// <summary>
    /// يرفض الطلب ويعيد true إذا كان الطلب معتمداً سابقاً (ليتم إرجاع الرصيد المخصوم للموظف).
    /// </summary>
    public bool Reject(string approverId, string? comments = null)
    {
        if (Status == LeaveRequestStatus.Cancelled)
            throw new InvalidOperationException("Cannot reject a cancelled leave request.");

        bool wasApproved = Status == LeaveRequestStatus.Approved;
        Status = LeaveRequestStatus.Rejected;
        ApprovedById = approverId;
        ApproverComments = comments;
        DateActioned = DateTime.UtcNow;
        return wasApproved;
    }

    /// <summary>
    /// يلغي الطلب ويعيد true فقط إذا كان معتمداً قبل الإلغاء (لإرجاع الرصيد مرة واحدة فقط).
    /// </summary>
    public bool Cancel()
    {
        if (Status == LeaveRequestStatus.Cancelled)
            throw new InvalidOperationException("Leave request is already cancelled.");

        bool wasApproved = Status == LeaveRequestStatus.Approved;
        Status = LeaveRequestStatus.Cancelled;
        return wasApproved;
    }
}
```

#### 1.3 تحصين رصيد الأيام في `HRLeaveManagement.Domain/LeaveAllocation.cs`
أضف دالتين واضحتين بدلاً من التلاعب المباشر بـ `NumberOfDays -= ...`:
```csharp
public void DeductDays(int days)
{
    if (days <= 0) throw new ArgumentOutOfRangeException(nameof(days));
    if (NumberOfDays < days)
        throw new InvalidOperationException("Insufficient leave allocation balance.");
    NumberOfDays -= days;
}

public void RefundDays(int days)
{
    if (days <= 0) throw new ArgumentOutOfRangeException(nameof(days));
    NumberOfDays += days;
}
```
> **ملاحظة في `ExceptionMiddleware`:** أضف معالجة `InvalidOperationException` ضمن فئة `400 BadRequest` حتى تصل رسائل حماية النطاق للواجهة بوضوح.

---

## الخطوة 2: تصحيح حساب أيام العمل ومنع تداخل الإجازات

### لماذا اخترنا هذا الحل؟
- المعادلة السابقة `(int)(EndDate - StartDate).TotalDays` كانت تحسب إجازة اليوم الواحد (`2026-12-10` إلى `2026-12-10`) صفراً (`0` يوم!)، وتحسب إجازة من الأحد إلى الخميس `4` أيام بدلاً من `5`!
- وضع حساب الأيام في خدمة نطاق صافية وثابتة (`LeaveDaysCalculator`) يوحّد المنطق عبر الإنشاء والتعديل والاعتماد والإلغاء، ويسهّل اختباره في أجزاء من الثانية دون قاعدة بيانات.

### ما الذي ستفعله؟

#### 2.1 إنشاء `Services/LeaveDaysCalculator.cs` في مشروع `HRLeaveManagement.Domain`
```csharp
namespace HRLeaveManagement.Domain.Services;

public static class LeaveDaysCalculator
{
    private static readonly HashSet<DayOfWeek> DefaultWeekendDays =
    [
        DayOfWeek.Friday,
        DayOfWeek.Saturday
    ];

    public static int CalculateBusinessDays(
        DateTime startDate,
        DateTime endDate,
        ISet<DayOfWeek>? weekendDays = null)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start)
            throw new ArgumentException("End date cannot be earlier than start date.");

        var weekends = weekendDays ?? DefaultWeekendDays;
        int businessDays = 0;

        for (var date = start; date <= end; date = date.AddDays(1))
        {
            if (!weekends.Contains(date.DayOfWeek))
                businessDays++;
        }

        return businessDays;
    }
}
```
> *ملاحظة:* عدّل `DefaultWeekendDays` إلى `Saturday` و`Sunday` إن كانت سياسة المؤسسة تتبع عطلة السبت والأحد.

#### 2.2 تحديث `BaseLeaveRequestValidator.cs` للسماح بإجازة اليوم الواحد
```csharp
RuleFor(p => p.StartDate.Date)
    .LessThanOrEqualTo(p => p.EndDate.Date)
    .WithMessage("Start date must be on or before end date.");

RuleFor(p => p)
    .Must(p => LeaveDaysCalculator.CalculateBusinessDays(p.StartDate, p.EndDate) > 0)
    .WithMessage("The selected period contains no working days.");
```

#### 2.3 منع تداخل طلبات الإجازات لنفس الموظف (`Overlapping Requests`)
1. في `ILeaveRequestRepository`:
   ```csharp
   Task<bool> HasOverlappingRequestAsync(
       string employeeId,
       DateTime startDate,
       DateTime endDate,
       int? excludeRequestId = null,
       CancellationToken cancellationToken = default);
   ```
2. في `LeaveRequestRepository.cs`:
   ```csharp
   public async Task<bool> HasOverlappingRequestAsync(
       string employeeId,
       DateTime startDate,
       DateTime endDate,
       int? excludeRequestId = null,
       CancellationToken cancellationToken = default)
   {
       var start = startDate.Date;
       var end = endDate.Date;

       return await _context.leaveRequests.AnyAsync(q =>
           q.RequestingEmployeeId == employeeId
           && q.Status != LeaveRequestStatus.Cancelled
           && q.Status != LeaveRequestStatus.Rejected
           && (excludeRequestId == null || q.Id != excludeRequestId.Value)
           && q.StartDate.Date <= end
           && q.EndDate.Date >= start,
           cancellationToken);
   }
   ```
3. استدعِ هذا الفحص داخل `CreateLeaveRequestCommandHandler` و`UpdateLeaveRequestCommandHandler`، وارمِ `BadRequestException("You already have an active leave request overlapping with these dates.")` عند التعارض، وامنع تعديل الطلب في `UpdateLeaveRequestCommandHandler` إذا لم تعد حالته `Pending`!

---

## الخطوة 3: إصلاح البريد الإلكتروني، تصفية السنة (`Period`)، وتفرّد اسم `LeaveType`

### لماذا اخترنا هذا الحل؟
- إرسال جميع الإيميلات إلى `"4nis.dev@gmail.com"` خطأ تطويري متروك؛ يجب استرجاع بريد الموظف عبر `IUserService`.
- تمرير `period` (سنة بداية الإجازة `StartDate.Year`) إلى `GetUserAllocation` يمنع الخلط بين رصيد سنوات مختلفة، وإرجاع `LeaveAllocation?` (بدلاً من رمي `404`) يسمح بإظهار رسالة تحقق واضحة `400` للموظف.
- إضافة `excludeId` إلى `IsLeaveTypeUnique` يحل المشكلة التي كانت تمنع تعديل `DefaultDays` لأي نوع إجازة موجود دون تغيير اسمه!

### ما الذي ستفعله؟

#### 3.1 تحديث `ILeaveAllocationRepository.GetUserAllocation`
```csharp
public async Task<LeaveAllocation?> GetUserAllocation(
    string userId,
    int leaveTypeId,
    int period,
    CancellationToken cancellationToken = default)
{
    // بدون AsNoTracking لأننا سنعدّل الرصيد ونحفظه عبر IUnitOfWork
    return await _context.leaveAllocations
        .FirstOrDefaultAsync(q =>
            q.EmployeeId == userId
            && q.LeaveTypeId == leaveTypeId
            && q.Period == period,
            cancellationToken);
}
```
> **انتبه جيداً:** في `ChangeLeaveRequestApprovalCommandHandler` و`CancelLeaveRequestCommandHandler` و`UpdateLeaveTypeCommandHandler`، عندما تجلب كياناً لتعديله وحفظه عبر `IUnitOfWork`، إما أن تضيف دالة `GetTrackedByIdAsync` بدون `.AsNoTracking()` أو تستدعي `_leaveRequestRepository.UpdateAsync(leaveRequest)` التي تعيّن `EntityState.Modified`. الخيار الأنظف والأكثر أماناً مع الحقول المحمية هو جلب الكيان متتبَّعاً (`GetTrackedByIdAsync` بدون `AsNoTracking`) حتى يحدّث EF Core الأعمدة المتغيرة فقط!

#### 3.2 تحديث `ChangeLeaveRequestApprovalCommandHandler` و`CancelLeaveRequestCommandHandler`
مثال منطق الاعتماد النظيف والذري في `ChangeLeaveRequestApprovalCommandHandler`:
```csharp
var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.Id, cancellationToken)
    ?? throw new NotFoundException(nameof(LeaveRequest), request.Id);

int daysRequested = LeaveDaysCalculator.CalculateBusinessDays(leaveRequest.StartDate, leaveRequest.EndDate);
int period = leaveRequest.StartDate.Year;

if (request.Approved)
{
    bool transitionedToApproved = leaveRequest.Approve(_userService.UserId, request.ApproverComments);
    if (transitionedToApproved)
    {
        var allocation = await _leaveAllocationRepository.GetUserAllocation(
            leaveRequest.RequestingEmployeeId, leaveRequest.LeaveTypeId, period, cancellationToken)
            ?? throw new BadRequestException("Employee has no leave allocation for this leave type and year.");

        allocation.DeductDays(daysRequested);
    }
}
else
{
    bool wasPreviouslyApproved = leaveRequest.Reject(_userService.UserId, request.ApproverComments);
    if (wasPreviouslyApproved)
    {
        var allocation = await _leaveAllocationRepository.GetUserAllocation(
            leaveRequest.RequestingEmployeeId, leaveRequest.LeaveTypeId, period, cancellationToken);
        allocation?.RefundDays(daysRequested);
    }
}

await _leaveRequestRepository.UpdateAsync(leaveRequest);
await _unitOfWork.SaveChangesAsync(cancellationToken); // معاملة ذرّية واحدة!
```
وبعد الحفظ، اجلب بريد الموظف الفعلي وأرسل الإشعار مع تسجيل أي خطأ دون إسقاط الطلب:
```csharp
try
{
    var employee = await _userService.GetEmployee(leaveRequest.RequestingEmployeeId);
    await _emailSender.SendEmailAsync(new EmailMessage
    {
        To = employee.Email,
        Subject = "Leave Request Status Updated",
        Body = $"Your leave request ({leaveRequest.StartDate:yyyy-MM-dd} to {leaveRequest.EndDate:yyyy-MM-dd}) is now {leaveRequest.Status}."
    });
}
catch (Exception ex)
{
    _logger.LogWarning("Failed to send email for LeaveRequest {Id}: {Error}", leaveRequest.Id, ex.Message);
}
```

#### 3.3 إصلاح تفرّد اسم `LeaveType` وتوحيد طول الاسم الأقصى
1. أزل `[StringLength(50)]` من `HRLeaveManagement.Domain/LeaveType.cs` (لإبقاء طبقة النطاق نقية من سمات الجداول).
2. وحّد الطول الأقصى عند `100` حرف في `CreateLeaveTypeCommandValidator` و`UpdateLeaveTypeCommandValidator` ليطابق `LeaveTypeConfiguration` (`HasMaxLength(100)`).
3. عدّل `ILeaveTypeRepository.IsLeaveTypeUnique`:
   ```csharp
   public async Task<bool> IsLeaveTypeUnique(string name, int? excludeId = null, CancellationToken ct = default)
   {
       return !await _context.leaveTypes.AnyAsync(
           q => q.Name == name && (excludeId == null || q.Id != excludeId.Value), ct);
   }
   ```
   ومرّر `command.Id` داخل `UpdateLeaveTypeCommandValidator`:
   `return await _leaveTypeRepository.IsLeaveTypeUnique(command.Name, command.Id, token);`.

---

## الخطوة 4: إكمال تهيئة EF Core (`Configurations`) وإصلاح بيانات البذر (`Seed Data`)

### لماذا اخترنا هذا الحل؟
- فحص التفرّد في الكود وحده لا يمنع التزاحم المتزامن (Race Condition) إذا أُرسل طلبا تخصيص في نفس اللحظة؛ وجود **Unique Composite Index** في SQL Server هو خط الدفاع الحقيقي.
- استخدام `DeleteBehavior.Restrict` يمنع حذف `LeaveType` عن طريق الخطأ إذا كانت هناك إجازات تاريخية مرتبطة به.
- تثبيت القيم داخل `HasData` واجب في **EF Core 9/10**، لأن أي قيمة متغيرة مثل `DateTime.Now` أو `PasswordHasher.HashPassword` تطلق خطأ `PendingModelChangesWarning` عند تشغيل الترحيل!

### ما الذي ستفعله؟

#### 4.1 إنشاء `Configurations/LeaveAllocationConfiguration.cs` في `Persistence`
```csharp
using HRLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRLeaveManagement.Persistence.Configurations;

public class LeaveAllocationConfiguration : IEntityTypeConfiguration<LeaveAllocation>
{
    public void Configure(EntityTypeBuilder<LeaveAllocation> builder)
    {
        builder.Property(q => q.EmployeeId).IsRequired().HasMaxLength(450);

        // منع تكرار تخصيص نفس نوع الإجازة لنفس الموظف في نفس السنة على مستوى قاعدة البيانات
        builder.HasIndex(q => new { q.EmployeeId, q.LeaveTypeId, q.Period })
               .IsUnique();

        builder.HasOne(q => q.LeaveType)
               .WithMany()
               .HasForeignKey(q => q.LeaveTypeId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
```

#### 4.2 إنشاء `Configurations/LeaveRequestConfiguration.cs` في `Persistence`
```csharp
using HRLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRLeaveManagement.Persistence.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.Property(q => q.RequestingEmployeeId).IsRequired().HasMaxLength(450);
        builder.Property(q => q.RequestComments).HasMaxLength(500);
        builder.Property(q => q.ApproverComments).HasMaxLength(500);
        builder.Property(q => q.ApprovedById).HasMaxLength(450);

        builder.HasIndex(q => q.RequestingEmployeeId);
        builder.HasIndex(q => q.Status);

        builder.HasOne(q => q.LeaveType)
               .WithMany()
               .HasForeignKey(q => q.LeaveTypeId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
```

#### 4.3 تثبيت التواريخ في `LeaveTypeConfiguration.cs`
استبدل `DateTime.Now` بتاريخ ثابت مثل:
`new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)`.

#### 4.4 إصلاح `UserConfiguration.cs` و`RoleConfiguration.cs` وفصل سجل الـ Migrations
1. في `RoleConfiguration.cs` و`UserRoleConfiguration.cs` و`UserConfiguration.cs`:
   - صحّح المعرّفات غير السداسية عشرية (`...5f6u` ➔ `...5f6a`، و`...5f6g` ➔ `...5f6b`).
   - صحّح `NormalizedUserName` للمدير إلى `"ADMIN@LOCALHOST.COM"` وللموظف إلى `"EMPLOYEE@LOCALHOST.COM"` (ليتطابق مع `UserName.ToUpperInvariant()`).
   - عيّن قيمة ثابتة لـ `ConcurrencyStamp` و`SecurityStamp` و`PasswordHash` (يمكنك توليد الـ Hash لمرة واحدة في اختبار سريع ولصق النص الناتج مباشرةً بدلاً من استدعاء `hasher.HashPassword` داخل `Configure`).
2. في `IdentityServicesRegistration.cs`: افصل جدول تاريخ الترحيل عن جدول سياق الأعمال:
   ```csharp
   services.AddDbContext<HrIdentityDbContext>(options =>
       options.UseSqlServer(
           configuration.GetConnectionString("HRDatabaseConnectionString"),
           b => b.MigrationsHistoryTable("__EFMigrationsHistory_Identity")));
   ```
3. ولّد Migration جديدة لسياق الأعمال وسياق الهوية:
   ```powershell
   dotnet ef migrations add RefactorLeaveRequestStatusAndConstraints --project .\HRLeaveManagement.Persistence --startup-project .\HRLeaveManagement.Api
   dotnet ef database update --project .\HRLeaveManagement.Persistence --startup-project .\HRLeaveManagement.Api
   ```

---

## التحقق من اكتمال المرحلة `P1` (Verification Checklist)

1. **اختبارات الوحدات الجديدة الواجب إضافتها وتشغيلها:**
   - اختبار `LeaveDaysCalculatorTests`: التحقق من إجازة يوم عمل واحد (`= 1`)، إجازة تشمل الجمعة والسبت، وإجازة في عطلة نهاية الأسبوع فقط (`= 0`).
   - اختبار `LeaveRequestDomainTests`: التحقق من أن استدعاء `Cancel()` مرتين يرمي `InvalidOperationException`، وأن `Approve()` ثم `Reject()` يعيد `true` لاسترداد الرصيد.
2. شغّل:
   ```powershell
   dotnet test HRLeaveManagement.Clean.slnx
   ```
   وتأكد من نجاح جميع الاختبارات بدون أي تحذير `PendingModelChangesWarning` من EF Core.
