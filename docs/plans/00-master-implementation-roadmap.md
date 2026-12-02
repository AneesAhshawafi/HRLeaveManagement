# خارطة الطريق الهندسية الشاملة للتنفيذ الذاتي — `HRLeaveManagement.Clean` (`.NET 10`)

> **الغرض من هذا الدليل:** صُمّمت هذه السلسلة لتكون دليلاً عملياً تنفّذه بنفسك خطوةً بخطوة لرفع مشروع `HRLeaveManagement.Clean` من حالته الحالية على `.NET 7` إلى نظام مؤسسي متكامل، آمن، وعالي الأداء على **`.NET 10`**، مع توضيح مختصر لسبب اختيار كل حل هندسي (**"لماذا هذا الحل؟"**).
>
> **مرجع التحليل:** يستند هذا الدليل إلى الفجوات المرصودة في التقرير المعماري `docs/repors/architecture-and-gap-analysis-report.md`.

---

## 1. فهرس ملفات الخطة وترتيب التنفيذ الإلزامي

تم ترتيب المراحل وفق مبدأ **عدم إعادة العمل (Zero Rework)**: نبدأ بترقية الإطار وتنظيف التسميات وإصلاح الاختبارات أولاً، حتى لا تضطر لتعديل أي ملف جديد مرتين.

| الترتيب | الملف | التركيز الهندسي | المخرج النهائي للمرحلة |
| :---: | :--- | :--- | :--- |
| **1** | [`01-phase-p0-foundation-net10-and-security.md`](./01-phase-p0-foundation-net10-and-security.md) | الترقية إلى `.NET 10`، اعتماد `Riok.Mapperly`، إعادة تسمية `Persistence` وتوحيد الـ Namespaces، إصلاح بناء الاختبارات الـ 25، تطبيق `IUnitOfWork` و`ValidationBehavior`، وإغلاق ثغرات `RBAC`/`IDOR`. | بناء نظيف `0 Errors` على `.NET 10`، اختبارات خضراء، صفر ثغرات حزم، وحماية كاملة للـ API والمعاملات. |
| **2** | [`02-phase-p1-domain-logic-and-persistence.md`](./02-phase-p1-domain-logic-and-persistence.md) | ترقية كيان `LeaveRequest` لآلة حالة (`LeaveRequestStatus`)، تصحيح معادلة أيام العمل ومنع تداخل الإجازات، جلب بريد الموظف الفعلي، تمرير `Period`، إصلاح تفرّد الاسم عند التعديل، وإكمال `EF Configurations` وبيانات البذر. | منطق أعمال محصّن ضد تكرار الخصم/الاسترداد، وتكامل مرجعي وفهارس فريدة في SQL Server. |
| **3** | [`03-phase-p2-blazor-ui-api-and-performance.md`](./03-phase-p2-blazor-ui-api-and-performance.md) | تحديث عميل `NSwag` لـ `.NET 10`، استكمال شاشات `BlazorUI` الناقصة (`LeaveAllocations`، `Employees`، رصيد الموظف، `<BackToList />`)، حل مشاكل استعلامات `N+1`، إضافة `Pagination`، وتفعيل JWT في `Swagger`. | واجهة أمامية متكاملة للموظف والمدير، وانخفاض استعلامات القوائم من `N+1` إلى استعلامين فقط. |
| **4** | [`04-phase-p3-enterprise-auth-hr-and-devops.md`](./04-phase-p3-enterprise-auth-hr-and-devops.md) | استكمال دورة الهوية (`Refresh Tokens`، قفل الحساب، منع تعداد المستخدمين، `Rate Limiting`)، أتمتة تخصيص الرصيد للموظفين الجدد عبر أحداث `MediatR`، `HealthChecks`، `Docker`، أنبوب `GitHub Actions CI`، وتوثيق `README.md`. | نظام جاهز للنشر المؤسسي والتشغيل الآلي بالحاويات وخطوط التكامل المستمر. |

---

## 2. المعمارية المستهدفة بعد اكتمال الخطة

```mermaid
flowchart TD
    subgraph Client["واجهة العرض (Blazor WASM - .NET 10)"]
        Pages["Pages & Protected Routes<br/>(LeaveTypes / Allocations / Requests / Employees)"]
        Services["Typed Services + Mapperly<br/>(BaseHttpService + JwtAuthorizationMessageHandler)"]
        NSwag["Generated NSwag Client (Net100)"]
        Pages --> Services --> NSwag
    end

    subgraph ApiLayer["طبقة المدخلات (ASP.NET Core Web API - .NET 10)"]
        RateLimit["RateLimiter + Restricted CORS"]
        ExMw["ExceptionMiddleware (RFC 7807 + No StackTrace Leak)"]
        Controllers["Controllers ([Authorize] + RBAC Roles)"]
        RateLimit --> ExMw --> Controllers
    end

    subgraph AppLayer["طبقة التطبيق (HRLeaveManagement.Application)"]
        Pipe["MediatR Pipeline Behaviors<br/>(LoggingBehavior ➔ ValidationBehavior)"]
        Handlers["Command & Query Handlers + Ownership Checks"]
        Contracts["Contracts (IUnitOfWork, Repositories, IUserService, IEmailSender)"]
        Mapper["Static Mapperly Mappers (Compile-Time)"]
        Pipe --> Handlers
        Handlers --> Contracts
        Handlers --> Mapper
    end

    subgraph DomainLayer["طبقة النطاق الغني (HRLeaveManagement.Domain)"]
        Entities["Rich Entities (LeaveRequest State Machine, LeaveAllocation, LeaveType)"]
        Calc["Domain Services (LeaveDaysCalculator)"]
    end

    subgraph InfraLayer["طبقة البنية التحتية والبيانات"]
        Persistence["HRLeaveManagement.Persistence<br/>(HRDatabaseContext + UnitOfWork + EF Configurations)"]
        Identity["HRLeaveManagement.Identity<br/>(HrIdentityDbContext + JWT + RefreshTokens)"]
        ExtInfra["HRLeaveManagement.Infrastructure<br/>(SendGrid Email + Serilog Adapter)"]
    end

    NSwag -. "HTTPS + Bearer JWT" .-> RateLimit
    Controllers --> Pipe
    Handlers --> Entities
    Handlers --> Calc
    Persistence --> Contracts
    Identity --> Contracts
    ExtInfra --> Contracts
```

---

## 3. القواعد الهندسية الذهبية أثناء تنفيذك للخطة

1. **فرع Git مستقل لكل مرحلة (Branch per Phase):**
   - قبل البدء بكل ملف مرحلة، أنشئ فرعاً مستقلاً مثل:
     `git checkout -b phase/p0-foundation-and-security`
   - **لماذا؟** يتيح لك الرجوع الآمن لأي نقطة مستقرة ومراجعة تغييرات كل مرحلة بوضوح عبر `git diff`.
2. **قاعدة "البناء الأخضر بين الخطوات" (Incremental Verification):**
   - لا تنتقل من خطوة فرعية إلى التي تليها قبل تشغيل `dotnet build` والتأكد من نجاحها؛ إصلاح خطأ واحد في وقته أسرع بعشر مرات من تراكم 50 خطأ عبر عدة طبقات.
3. **إغلاق Visual Studio أثناء إعادة تسمية المجلدات:**
   - في الخطوة الثانية من `Phase P0` (إعادة تسمية `Presistence` إلى `Persistence`)، أغلق Visual Studio ونفّذ أوامر `git mv` من الطرفية حتى لا تمنع قفلات مجلد `.vs/` نقل الملفات.

---

## 4. لوحة متابعة الإنجاز الشاملة (Master Progress Checklist)

يمكنك وضع علامة `[x]` أمام كل بند كلما أنهيته:

### المرحلة `P0`: التأسيس على `.NET 10` والأمان والمعاملات
- [ ] إنشاء `Directory.Build.props` وترقية كافة المشاريع والحزم إلى `net10.0`.
- [ ] استبدال `AutoMapper` بحزمة `Riok.Mapperly` في `Application` و`Identity` و`BlazorUI` وإغلاق ثغرات `NU1903`.
- [ ] حذف المشروع اليتيم `ClassLibrary1HRLeaveManagement.Domain` وملفات `Logs/*.txt`.
- [ ] إعادة تسمية `HRLeaveManagement.Presistence` (ومشروع اختباراته ومجلد العقود) إلى `Persistence` وتوحيد مساحات الأسماء `HRLeaveManagement.*`.
- [ ] إصلاح أخطاء الترجمة الـ 25 في `Application.UnitTests` و`Persistence.IntegrationTests` والوصول لـ `dotnet test` أخضر.
- [ ] تطبيق `IUnitOfWork` وإزالة `SaveChangesAsync` الفورية من `GenericRepository`.
- [ ] إضافة `ValidationBehavior` عبر `IPipelineBehavior` وتوحيد معالجة الأخطاء في `ExceptionMiddleware`.
- [ ] تطبيق `[Authorize]` وصلاحيات الأدوار `RBAC` وفحص ملكية السجل `IDOR` ونقل المفاتيح إلى `User Secrets`.

### المرحلة `P1`: منطق النطاق الغني وتكامل قاعدة البيانات
- [ ] استبدال `Approved` و`Cancelled` بتعداد `LeaveRequestStatus` ودوال تحوّل محمية داخل `LeaveRequest`.
- [ ] تصحيح حساب أيام الإجازة الفعلي (`LeaveDaysCalculator`) والسماح بإجازة اليوم الواحد ومنع تداخل التواريخ.
- [ ] إرسال الإشعارات البريدية لبريد الموظف الفعلي وتمرير `Period` عند استعلام الرصيد.
- [ ] إصلاح فحص تفرّد اسم نوع الإجازة عند التعديل (`excludeId`) وتوحيد طول الاسم الأقصى عند `100`.
- [ ] إضافة `LeaveAllocationConfiguration` و`LeaveRequestConfiguration` وتثبيت بيانات البذر (`Seed Data`) وتوليد Migration نظيفة.

### المرحلة `P2`: استكمال `BlazorUI` وتحسين الأداء والـ API
- [ ] نقل عنوان الـ API إلى `wwwroot/appsettings.json`، إصلاح `BaseHttpService` و`CancelLeaveRequest`، وتحديث عميل `NSwag` لـ `Net100`.
- [ ] إنشاء مكوّن `<BackToList />` وعرض بطاقات رصيد الإجازات في `EmployeeIndex.razor`.
- [ ] بناء شاشات `Pages/LeaveAllocations` و`Pages/Employees` مع `EmployeesController`، وحماية الصفحات وحذف صفحات القالب التجريبي.
- [ ] القضاء على استعلامات `N+1`، وإضافة `Pagination`، وتفعيل زر `Authorize (JWT)` في واجهة Swagger.

### المرحلة `P3`: الهوية المؤسسية، أتمتة الموارد البشرية، وDevOps
- [ ] توحيد استجابة فشل الدخول `401`، تفعيل قفل الحساب، إضافة `Refresh Tokens`، وتفعيل `RateLimiter`.
- [ ] أتمتة منح الأرصدة الافتراضية للموظف الجديد فور تسجيله عبر `MediatR INotification`.
- [ ] توسيع اختبارات الـ Validators والـ API (`WebApplicationFactory`).
- [ ] إضافة `/health`، ملفات `Dockerfile` و`docker-compose.yml`، أنبوب `GitHub Actions CI`، وتوثيق `README.md`.
