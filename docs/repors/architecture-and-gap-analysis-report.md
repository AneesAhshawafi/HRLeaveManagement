# تقرير التحليل الشامل وتقييم المعمارية والفجوات — `HRLeaveManagement.Clean`

- **تاريخ التقرير:** 2026-12-03
- **نطاق الفحص:** جميع مشاريع الحل (`HRLeaveManagement.Clean.slnx`) وكافة المجلدات البرمجية في المستودع
- **النمط المعماري المعتمد:** Clean Architecture + CQRS (MediatR) + Blazor WebAssembly
- **إطار العمل الحالي:** `.NET 7.0` (منتهي الدعم الرسمي EOL)

---

## 1. الملخص التنفيذي (Executive Summary)

يمثّل مشروع **`HRLeaveManagement.Clean`** نظاماً لإدارة إجازات الموظفين (أنواع الإجازات، أرصدة وتخصيصات الإجازات، وطلبات الإجازات والموافقة عليها) مبنياً وفق مبادئ **المعمارية النظيفة (Clean Architecture)** وفصل الأوامر عن الاستعلامات **(CQRS)** باستخدام `MediatR`، مع واجهة أمامية مبنية بتقنية **Blazor WebAssembly**.

أظهر الفحص الهندسي المعمّق للكود المصدري وتشغيل البناء والاختبارات ما يلي:
1. **من الناحية الهيكلية (Structural Architecture):** يطبّق الحل فصل الطبقات وقاعدة اتجاه الاعتماديات للداخل (Dependency Rule) بشكل جيد، ويعزل عقود البنية التحتية والهوية في طبقة `Application` **(التقييم الهيكلي: `3.8 / 5`)**.
2. **من ناحية الجاهزية للإنتاج والأمان وسلامة البيانات (Production Readiness):** يعاني المشروع من **ثغرات أمنية حرجة** (نقاط نهاية مكشوفة بلا مصادقة أو بلا صلاحيات أدوار RBAC)، و**أخطاء جوهرية في منطق الأعمال وسلامة البيانات** (غياب `Unit of Work`، ثغرة مضاعفة رصيد الإجازات عند الإلغاء المتكرر، بريد مستلم مثبّت يدوياً، خطأ احتساب عدد الأيام)، إضافة إلى **تعطّل مشروعي الاختبارات عن البناء (25 خطأ ترجمة)** ونواقص واضحة في شاشات `BlazorUI` **(تقييم الجاهزية للإنتاج: `1.8 / 5`)**.

### ملخص نتائج البناء والاختبارات الفعلي
| النطاق | الحالة | التفاصيل |
| :--- | :---: | :--- |
| مشاريع المصدر (`src/*` — 7 مشاريع) | تنجح في البناء | `0 Errors`، مع تحذيرات `NETSDK1138` (انتهاء دعم `.NET 7`)، وتحذيرات أمنية عالية `NU1903` في حزمة `AutoMapper 12.0.1` ومتوسطة `NU1902` في `System.IdentityModel.Tokens.Jwt 6.21.0`، وتحذير `RZ10012` لمكوّن مفقود في Blazor، وعشرات تحذيرات `CS8618` (Nullable). |
| `HRLeaveManagement.Application.UnitTests` | **يفشل البناء** | **20 خطأ ترجمة (`CS7036`, `CS0411`)** بسبب تحديث مُنشئات الـ Handlers وإضافة `IUserService` و`ILeaveAllocationRepository` و`IEmailSender` وتغيير نوع الإرجاع إلى `Unit` دون تحديث الاختبارات. |
| `HRLeaveManagement.Presistence.IntegrationTests` | **يفشل البناء** | **5 أخطاء ترجمة (`CS7036`)** بسبب إضافة المعامل الإلزامي `IUserService` إلى مُنشئ `HRDatabaseContext` دون تمريره في ملفات الاختبار الخمسة. |
| `ClassLibrary1HRLeaveManagement.Domain` | **مشروع يتيم مكرر** | مجلد مشروع قديم متروك على القرص خارج ملف الحل `.slnx`. |

---

## 2. جرد المشاريع وخريطة الاعتماديات (Projects Inventory & Dependency Graph)

### 2.1 مخطط الاعتماديات المعماري الفعلي

```mermaid
flowchart TD
    subgraph UI["طبقة العرض والمداخل (Presentation / Entry Points)"]
        Blazor["HRLeaveManagement.BlazorUI<br/>(Blazor WASM - net7.0)"]
        API["HRLeaveManagement.Api<br/>(ASP.NET Core Web API - net7.0)"]
    end

    subgraph Infra["طبقة البنية التحتية والبيانات (Infrastructure & Persistence)"]
        Persistence["HRLeaveManagement.Presistence<br/>(EF Core SQL Server)"]
        Identity["HRLeaveManagement.Identity<br/>(ASP.NET Identity + JWT)"]
        ExtInfra["HRLeaveManagement.Infrastructure<br/>(SendGrid Email + LoggerAdapter)"]
    end

    subgraph Core["القلب المعماري (Core)"]
        App["HRLeaveManagement.Application<br/>(CQRS / MediatR / FluentValidation / AutoMapper)"]
        Domain["HRLeaveManagement.Domain<br/>(Entities & BaseEntity)"]
    end

    subgraph Tests["مشاريع الاختبارات (Tests - Broken Build)"]
        UnitTests["HRLeaveManagement.Application.UnitTests"]
        IntTests["HRLeaveManagement.Presistence.IntegrationTests"]
    end

    Orphan["ClassLibrary1HRLeaveManagement.Domain<br/>(مشروع مكرر يتيم خارج الحل)"]:::orphan

    Blazor -. "HTTP / JSON (NSwag Client)" .-> API
    API --> App
    API --> Persistence
    API --> Identity
    API --> ExtInfra

    Persistence --> App
    Identity --> App
    ExtInfra --> App
    App --> Domain

    UnitTests --> App
    IntTests --> App
    IntTests --> Persistence

    classDef orphan stroke-dasharray: 5 5,stroke:#d9534f;
```

### 2.2 جدول تحليل المشاريع التفصيلي

| المشروع | الطبقة | الدور والمسؤولية | أبرز الملاحظات والحالة |
| :--- | :--- | :--- | :--- |
| `HRLeaveManagement.Domain` | Core | كيانات النطاق (`LeaveType`, `LeaveAllocation`, `LeaveRequest`, `BaseEntity`). | نظيف من الاعتماديات الخارجية، لكنه **نموذج هزيل (Anemic)**، ويحمل مساحة اسم خاطئة `ClassLibrary1HRLeaveManagement.Domain`! |
| `ClassLibrary1HRLeaveManagement.Domain` | خارج الحل | نسخة أولية قديمة مكررة من مشروع `Domain`. | غير مضمّن في `.slnx` ويجب حذفه لتجنب الالتباس (لا يحتوي على `CreatedBy`/`ModifiedBy`). |
| `HRLeaveManagement.Application` | Core | حالات الاستخدام (Commands/Queries)، العقود (`Contracts`)، التحقق (`Validators`)، التحويل (`AutoMapper`). | يفتقر إلى `IPipelineBehavior`، ويحتوي أخطاء منطقية حرجة في احتساب الإجازات وتحديث الأرصدة وبريداً ثابتاً وهمياً. |
| `HRLeaveManagement.Presistence` | Infrastructure | سياق البيانات `HRDatabaseContext`، المستودعات (`Repositories`)، والـ Migrations. | خطأ إملائي في اسم المشروع (`Presistence`)، غياب `Unit of Work`، غياب تهيئة كيانين في EF Core، ورمي `Exception` عام بدلاً من `NotFoundException`. |
| `HRLeaveManagement.Infrastructure` | Infrastructure | إرسال البريد عبر `SendGrid` (`EmailSender`) ومحوّل التسجيل (`LoggerAdapter<T>`). | بسيط ونظيف، لكن لا يعالج أخطاء `SendGrid` التفصيلية أو قوالب البريد. |
| `HRLeaveManagement.Identity` | Infrastructure | إدارة المستخدمين والأدوار (`HrIdentityDbContext`)، تسجيل الدخول وإصدار `JWT` (`AuthService`, `UserService`). | يفتقر لـ Refresh Tokens، تأكيد البريد، قفل الحساب، وبه خلل في `NormalizedUserName` ببيانات البذر. |
| `HRLeaveManagement.Api` | Presentation | وحدات التحكم (`Controllers`)، `ExceptionMiddleware`، إعداد `Serilog` و`Swagger` و`CORS`. | **ثغرة حرجة:** `LeaveAllocationsController` بدون `[Authorize]`، وغياب صلاحيات الأدوار في باقي الـ Controllers، وتسريب `StackTrace`. |
| `HRLeaveManagement.BlazorUI` | Presentation | تطبيق واجهة المستخدم `Blazor WebAssembly` مع عميل `NSwag`. | تنقصه شاشات إدارة التخصيصات (`LeaveAllocations`)، شاشات الموظفين، مكوّن `<BackToList />`، وعرض رصيد الموظف. |
| `HRLeaveManagement.Application.UnitTests` | Tests | اختبارات الوحدات لمعالجات طبقة `Application` باستخدام `xUnit` و`Moq` و`Shouldly`. | **معطّل (لا يُبنى)** — 20 خطأ ترجمة، ولا يختبر الـ Validators بشكل مستقل. |
| `HRLeaveManagement.Presistence.IntegrationTests` | Tests | اختبارات التكامل للمستودعات وسياق البيانات باستخدام `EF Core InMemory`. | **معطّل (لا يُبنى)** — 5 أخطاء ترجمة نتيجة نقص `IUserService` في `HRDatabaseContext`. |

---

## 3. تقييم المعمارية (Architectural Evaluation)

### 3.1 نقاط القوة المعمارية (Architectural Strengths)
1. **احترام قاعدة الاعتماديات (Dependency Inversion & Clean Boundaries):**
   - طبقة `Domain` لا تعتمد على أي إطار عمل أو مكتبة خارجية.
   - طبقة `Application` تعرّف واجهات واضحة (`IGenericRepository<T>`, `IEmailSender`, `IAppLogger<T>`, `IAuthService`, `IUserService`)، بينما تتولى مشاريع البنية التحتية التنفيذ الفعلي.
2. **تنظيم معياري لتسجيل الخدمات (Modular DI Registration):**
   - كل طبقة تقدّم دالة امتداد مستقلة (`AddApplicationServices`, `AddPersistenceServices`, `AddInfrastructureServices`, `AddIdentityServices`) مما يبقي `Program.cs` في الـ API نظيفاً وقابلاً للقراءة.
3. **فصل سياق الهوية عن سياق الأعمال (Bounded Context Separation):**
   - فصل `HrIdentityDbContext` عن `HRDatabaseContext` والتخاطب عبر `IUserService` يمنع تلويث كيانات النطاق بـ `ApplicationUser` التابع لـ ASP.NET Core Identity، ويسهّل استبدال مزوّد الهوية مستقبلاً.
4. **أتمتة التدقيق الزمني والفاعل (Centralized Audit Fields):**
   - تجاوز `SaveChangesAsync` داخل `HRDatabaseContext` لتعبئة `DateCreated`, `CreatedBy`, `DateModified`, `ModifiedBy` تلقائياً عبر `ChangeTracker` واستخدام `DateTime.UtcNow`.
5. **استخدام `AsNoTracking()` في استعلامات القراءة:**
   - أغلب دوال القراءة في المستودعات تستخدم `.AsNoTracking()` مما يحسّن استهلاك الذاكرة والأداء في جانب الـ Queries.

---

### 3.2 العيوب والانحرافات المعمارية (Architectural Weaknesses & Anti-Patterns)

#### 1) غياب نمط وحدة العمل (`Unit of Work`) والمعاملات الذرية (Atomic Transactions)
- في `GenericRepository.cs`، تستدعي كل من `CreateAsync` و`UpdateAsync` و`DeleteAsync` دالة `_context.SaveChangesAsync()` فوراً بشكل منفرد.
- **الأثر الخطير:** في `ChangeLeaveRequestApprovalCommandHandler.cs` (الأسطر 48–58) و`CancelLeaveRequestCommandHandler.cs` (الأسطر 42–52)، يتم تحديث حالة طلب الإجازة وحفظها في قاعدة البيانات أولاً، ثم جلب رصيد الموظف وتعديله وحفظه في معاملة منفصلة. إذا فشل التحديث الثاني (أو رُمِيَ `NotFoundException` لعدم وجود تخصيص)، يصبح النظام في **حالة بيانات فاسدة (Inconsistent State)**: الطلب معتمد في قاعدة البيانات دون خصم رصيد الإجازة!

#### 2) غياب خط أنابيب MediatR (`IPipelineBehavior`) وتكرار التحقق يدوياً
- في `ApplicationServiceRegistration.cs`، لم يتم تسجيل `FluentValidation` في حاوية الاعتماديات (`AddValidatorsFromAssembly`)، ولا يوجد `ValidationBehavior<TRequest, TResponse>` أو `LoggingBehavior`.
- بدلاً من ذلك، يقوم كل Handler بإنشاء الـ Validator يدوياً (`new CreateLeaveTypeCommandValidator(...)`).
- **الأثر الفعلي:** وُجد الملف `ChangeLeaveRequestApprovalCommandValidator.cs` في المشروع لكن **تم نسيان استدعائه نهائياً** داخل `ChangeLeaveRequestApprovalCommandHandler.cs`! كما اختلفت طريقة رمي أخطاء التحقق بين المعالجات (`BadRequestException` في بعضها مقابل `CustomValidationException` في `UpdateLeaveTypeCommandHandler`).

#### 3) تناقض معماري في رمي الاستثناءات بين المستودعات والمعالجات (Dead Code & HTTP 500s)
- `GenericRepository.GetByIdAsync` (السطر 44) و`LeaveRequestRepository.GetLeaveRequestWithDetails` (السطر 46) يرميان `new Exception(...)` عادياً عند عدم العثور على السجل بدلاً من إرجاع `null` أو رمي `NotFoundException`.
- نتيجة لذلك:
  1. جميع شروط `if (entity == null) throw new NotFoundException(...)` في معالجات الأوامر هي **كود ميت لا يُنفّذ أبداً (Dead Code)**.
  2. طلب معرّف غير موجود يُرجع للعميل **`500 Internal Server Error`** بدلاً من **`404 Not Found`**!
  3. في `CreateLeaveRequestCommandHandler.cs` (الأسطر 60–70)، يستدعي الكود `GetUserAllocation` ثم يفحص `if (allocation is null)` لإرجاع خطأ تحقق `400 BadRequest`، لكن `GetUserAllocation` يرمي `NotFoundException` مسبقاً فيتحول الخطأ إلى `404` ويصبح كود التحقق ميتاً!
  4. `ExceptionMiddleware.cs` يعالج `BadRequestException` و`NotFoundException` فقط، ويتجاهل `CustomValidationException` تماماً؛ لذا فإن أي خطأ تحقق أثناء تعديل نوع إجازة (`UpdateLeaveTypeCommandHandler`) يتحول إلى **`500 Internal Server Error`**!

#### 4) نموذج نطاق هزيل (Anemic Domain Model) وتمثيل حالة معيب
- الكيانات (`LeaveRequest`, `LeaveAllocation`, `LeaveType`) مجرّدة من أي سلوك أو قواعد حماية (Encapsulation)، وجميع خصائصها `public set`.
- في `LeaveRequest.cs`، استُخدمت خاصيتان منفصلتان (`bool? Approved` و`bool Cancelled`) بدلاً من تعداد واضح `enum LeaveRequestStatus { Pending, Approved, Rejected, Cancelled }`، مما سمح بوقوع حالات متناقضة منطقياً (طلب مقبول `Approved == true` وملغى `Cancelled == true` في الوقت ذاته!).
- تسرّب وسم `[StringLength(50)]` من `DataAnnotations` إلى `LeaveType.cs` في طبقة `Domain` مع تضاربه مع `FluentValidation` (`70` حرفاً) و`EF Core Configuration` (`100` حرف)!

#### 5) مشاكل الأداء واستعلامات `N+1` وغياب الترقيم (Scalability Bottlenecks)
- **مشكلة `N+1` الأولى:** في `GetLeaveRequestsQueryHandler.cs` (الأسطر 43–46)، عند جلب جميع طلبات الإجازات للإدارة، يتم تنفيذ استعلام منفصل لقاعدة بيانات الهوية (`await _userService.GetEmployee(req.RequestingEmployeeId)`) داخل حلقة `foreach` لكل طلب!
- **مشكلة `N+1` الثانية:** في `CreateLeaveAllocationCommandHandler.cs` (الأسطر 58–60)، يتم استدعاء `AllocationExists` بعملية استعلام لكل موظف على حدة داخل حلقة `foreach`.
- **غياب الـ Pagination:** جميع استعلامات القوائم (`GetAllAsync`, `GetLeaveRequestsWithDetails`, `GetLeaveAllocationsWithDetails`) تسحب كامل محتوى الجداول في الذاكرة دفعة واحدة.

#### 6) تشتت التسميات ومساحات الأسماء (Namespace & Naming Drift)
- بقاء مساحة الاسم الخاطئة `namespace ClassLibrary1HRLeaveManagement.Domain` في جميع ملفات `HRLeaveManagement.Domain` وكافة عبارات `using` في الحل!
- خلط مساحات أسماء مختلفة داخل نفس المشروع (`HR.LeaveManagement.Application.*` بنقطة بعد `HR` مقابل `HRLeaveManagement.Application.*` بدون نقطة، وكذلك `HR.LeaveManagement.Api.*` مقابل `HRLeaveManagement.Api.*`).
- أخطاء إملائية في أسماء المشاريع والملفات والمجلدات:
  - `HRLeaveManagement.Presistence` (بدلاً من `Persistence`)
  - `Contracts/Presistence`
  - `CreateLeaaveTypeCommandHandler.cs`
  - `ReqistrationResponse.cs`
  - `GetLeaveLeaveAllocationDetails`
  - `GetAllLeaveypes` و`GetLeavetypesQueryHandler`

---

### 3.3 مصفوفة تقييم سمات الجودة المعمارية (Quality Attributes Matrix)

| سمة الجودة (Quality Attribute) | التقييم (من 5) | المبررات المعمارية |
| :--- | :---: | :--- |
| **فصل المسؤوليات وقابلية الصيانة (Maintainability)** | **3.5 / 5** | هيكل طبقات واضح، لكن يتأثر بتكرار التحقق اليدوي وفوضى مساحات الأسماء. |
| **قابلية الاختبار (Testability)** | **2.5 / 5** | الاعتماد على الواجهات يسهّل الـ Mocking، لكن الاختبارات الحالية مكسورة البناء وتفتقر لعزل الـ Validators. |
| **الأمان (Security)** | **1.5 / 5** | غياب `[Authorize]` عن التخصيصات، غياب صلاحيات الأدوار RBAC، تسريب `StackTrace`، ومفاتيح سرية مكشوفة. |
| **سلامة البيانات والموثوقية (Data Integrity & Reliability)** | **2.0 / 5** | غياب `Unit of Work`، أخطاء احتساب الرصيد وتكرار الإلغاء، وغياب قيود الفهارس الفريدة في EF Core. |
| **الأداء وقابلية التوسع (Performance & Scalability)** | **2.5 / 5** | استخدام `AsNoTracking` إيجابي، لكن وجود استعلامات `N+1` وغياب الـ Pagination والـ Caching يعيق التوسع. |
| **قابلية المراقبة والتتبع (Observability)** | **3.0 / 5** | وجود `Serilog` لتسجيل الطلبات والملفات، لكن `ExceptionMiddleware` لا يسجّل الاستثناءات غير المعالجة، وتوجد كتل `catch` فارغة. |
| **جاهزية النشر والتشغيل (Deployability & DevOps)** | **1.5 / 5** | إطار منتهي الدعم (`.NET 7`)، روابط وبريد ثابتان في الكود، وغياب Docker وCI/CD وHealthChecks. |

---

## 4. الأشياء الناقصة والفجوات التفصيلية (Comprehensive Gap Analysis)

### أولاً: النواقص والثغرات الأمنية (Security & Authorization Gaps) — أولوية قصوى `P0`

1. **نقطة نهاية مكشوفة بالكامل بدون مصادقة (`LeaveAllocationsController.cs`):**
   - الكلاس يفتقر تماماً لوسم `[Authorize]`. أي مستخدم غير مسجّل يمكنه قراءة جميع التخصيصات أو إنشاؤها أو تعديل أيام إجازاته أو حذف أرصدة الموظفين!
2. **غياب التفويض المبني على الأدوار (`RBAC`) في الـ API:**
   - `LeaveTypesController`: يحمل `[Authorize]` فقط دون `[Authorize(Roles = "Administrator")]` على عمليات `POST`, `PUT`, `DELETE`؛ أي موظف عادي يستطيع إنشاء أو تعديل أو حذف أنواع الإجازات عبر الـ API.
   - `LeaveRequestsController`: عملية `PUT api/LeaveRequests/UpdateApproval` لا تشترط دور `Administrator`؛ **بإمكان أي موظف الموافقة على طلب إجازته بنفسه** عبر إرسال طلب HTTP مباشر! كما أن `GET api/LeaveRequests?onlyMyRequests=false` متاح لأي موظف لاستعراض طلبات كل زملائه.
3. **غياب التحقق من ملكية السجل (Broken Object Level Authorization / IDOR):**
   - في `UpdateLeaveRequestCommandHandler`, `CancelLeaveRequestCommandHandler`, `DeleteLeaveRequestCommandHandler`, و`GetLeaveRequestDetailsQueryHandler`، لا يتم التحقق من أن `leaveRequest.RequestingEmployeeId == _userService.UserId` (أو أن المستخدم مدير)، مما يسمح لموظف بإلغاء أو حذف أو قراءة طلب موظف آخر.
4. **تسريب تفاصيل البنية الداخلية (`StackTrace`) في الإنتاج:**
   - في `ExceptionMiddleware.cs` (السطر 61)، يُرسَل `Detail = ex.StackTrace` ضمن استجابة JSON لأي خطأ غير متوقع دون التحقق من `IHostEnvironment.IsDevelopment()`، ودون تسجيل الخطأ عبر `ILogger`.
5. **تخزين الأسرار في ملف `appsettings.json` المصدري:**
   - مفتاح `JwtSettings:Key` ومفتاح `EmailSettings:ApiKey` الخاص بـ `SendGrid` محفوظان كنص صريح داخل المستودع بدلاً من `dotnet user-secrets` أو متغيرات البيئة.
6. **سياسة CORS مفتوحة بلا قيود (`AllowAnyOrigin`):**
   - مفعّلة في جميع البيئات داخل `HRLeaveManagement.Api/Program.cs` بدلاً من قصرها على نطاق الواجهة المعتمد في الإنتاج.
7. **نواقص منظومة المصادقة والهوية (`HRLeaveManagement.Identity`):**
   - غياب آلية **Refresh Tokens** لتجديد الجلسة بسلاسة وأمان.
   - تفعيل `EmailConfirmed = true` تلقائياً عند التسجيل دون إرسال رابط تحقق عبر البريد.
   - غياب ميزات: استعادة كلمة المرور (Forgot/Reset Password)، تغيير كلمة المرور، وتغيير بيانات الحساب.
   - تعطيل قفل الحساب عند تكرار كلمات المرور الخاطئة (`CheckPasswordSignInAsync(user, request.Password, false)`).
   - ثغرة تعداد المستخدمين (User Enumeration) في `AuthService.Login`: إرجاع `404 NotFound` للبريد غير المسجّل و`400 BadRequest` لكلمة المرور الخاطئة بدلاً من رسالة موحّدة برمز `401 Unauthorized`.
8. **غياب تحديد معدل الطلبات (Rate Limiting):**
   - نقاط `/api/Auth/login` و`/api/Auth/register` غير محمية ضد هجمات التخمين المتكرر (Brute-force).

---

### ثانياً: النواقص والأخطاء في منطق الأعمال (Business Logic Gaps) — أولوية `P0 / P1`

1. **تثبيت البريد الإلكتروني للمستلم يدوياً (`"4nis.dev@gmail.com"`):**
   - في المعالجات الأربعة (`CreateLeaveRequest`, `UpdateLeaveRequest`, `CancelLeaveRequest`, `ChangeLeaveRequestApproval`)، يُرسَل البريد دائماً إلى `"4nis.dev@gmail.com"` مع تعليق متروك `/* Get email from employee record */` بدلاً من جلب بريد الموظف عبر `_userService.GetEmployee(...)`!
2. **خطأ حساب أيام الإجازة (Off-by-One & Non-Working Days):**
   - المعادلة `(int)(request.EndDate - request.StartDate).TotalDays` تُنتج **`0` يوم** إذا طلب الموظف إجازة ليوم واحد (`StartDate == EndDate`)، وتنقص بمقدار يوم واحد في جميع الفترات الشاملة ليوم النهاية (`+ 1` مفقودة)، فضلاً عن عدم استبعاد أيام العطل الأسبوعية والعطلات الرسمية.
   - علاوة على ذلك، في `BaseLeaveRequestValidator.cs` إذا كان الشرط يمنع تساوي تاريخ البداية والنهاية، فلن يتمكن الموظف من طلب إجازة ليوم واحد!
3. **أخطاء حرجة في دورة حياة رصيد الإجازات والطلبات:**
   - **ثغرة الإلغاء المتكرر:** في `CancelLeaveRequestCommandHandler.cs`، يتم تعيين `leaveRequest.Cancelled = true` وإذا كان `Approved == true` يُعاد الرصيد للموظف دون تغيير `Approved` أو منع إلغاء طلب ملغى مسبقاً؛ استدعاء الإلغاء عدة مرات لنفس الطلب يضاعف رصيد إجازات الموظف بلا حدود!
   - **تكرار الموافقة:** الموافقة على طلب سبق اعتماده تخصم الأيام مرة ثانية.
   - **رفض طلب معتمد:** تحويل طلب من `Approved = true` إلى `Approved = false` عبر `ChangeLeaveRequestApprovalCommandHandler` لا يُعيد الأيام التي خُصمت سابقاً.
   - **تعديل طلب معتمد أو تعديل التواريخ:** `UpdateLeaveRequestCommandHandler` يسمح بتعديل التواريخ ونوع الإجازة دون فحص كفاية الرصيد ودون منع تعديل الطلبات المعتمدة أو الملغاة.
4. **تعطّل تعديل نوع الإجازة عند الإبقاء على الاسم (`UpdateLeaveTypeCommandValidator.cs`):**
   - يستدعي `IsLeaveTypeUnique(command.Name)` الذي يفحص `AnyAsync(q => q.Name == name)` دون استثناء معرّف السجل الحالي (`q.Id != command.Id`)، فيفشل تعديل `DefaultDays` لأي نوع إجازة موجود!
5. **غياب التصفية بالسنة (`Period`) في `GetUserAllocation`:**
   - `LeaveAllocationRepository.GetUserAllocation(userId, leaveTypeId)` لا يأخذ `period` (مثل `DateTime.UtcNow.Year`)، مما يؤدي للسحب من رصيد سنة قديمة عند تعدد السنوات.
6. **غياب فحص تعارض/تداخل الفترات الزمنية (Overlapping Requests):**
   - لا يوجد تحقق يمنع الموظف من تقديم طلب إجازة يتداخل زمنياً مع طلب آخر معلّق أو معتمد له.
7. **نواقص وظيفية جوهرية لنظام موارد بشرية متكامل:**
   - التخصيص التلقائي لأرصدة الإجازات عند تسجيل موظف جديد (حالياً الموظف الجديد لا يملك أي رصيد حتى يتدخل المدير يدوياً).
   - تسجيل بيانات الاعتماد الإداري على الطلب (`ApprovedById`, `DateActioned`, `ApproverComments` لتوضيح سبب الرفض).
   - ترحيل الأرصدة المتبقية للسنة الجديدة (Annual Carry-Over) وجدولة التخصيص السنوي عبر وظيفة خلفية (Background Job).
   - دعم إرفاق المستندات (مثل التقارير الطبية للإجازات المرضية).

---

### ثالثاً: النواقص في الواجهة الأمامية (`HRLeaveManagement.BlazorUI`) — أولوية `P1`

1. **غياب شاشات إدارة أرصدة الإجازات (`LeaveAllocations`):**
   - لا يوجد مجلد `Pages/LeaveAllocations/` مطلقاً (لا عرض لقائمة أرصدة الموظفين، ولا تعديل رصيد موظف استثنائياً، ولا تفاصيل التخصيص، ولا حذفه)، والوظيفة الوحيدة المتاحة هي زر `Allocate` داخل صفحة أنواع الإجازات!
2. **عدم عرض رصيد الإجازات المتبقي للموظف في `EmployeeIndex.razor`:**
   - دالة `LeaveRequestService.GetUserLeaveRequests()` تجلب `LeaveAllocations` وتضعها في `EmployeeLeaveRequestViewVM.LeaveAllocations`، لكن صفحة `EmployeeIndex.razor` تعرض جدول الطلبات فقط ولا تعرض بطاقات الأرصدة المتبقية للموظف!
3. **مكوّن مفقود `<BackToList />`:**
   - استُخدم في `Pages/LeaveRequests/Details.razor` (السطر 52) دون وجود ملف `BackToList.razor` في المشروع (تحذير `RZ10012`)، فلا يظهر زر العودة للقائمة.
4. **غياب شاشات إدارة الموظفين والملف الشخصي ولوحة التقارير:**
   - لا توجد صفحة للمدير لعرض الموظفين أو إدارة حساباتهم، ولا صفحة ملف شخصي للموظف، والصفحة الرئيسية `Pages/Index.razor` شبه فارغة (تحتوي فقط أزرار Login/Register/Logout).
5. **ثغرات حماية الواجهة وصلاحيات العرض:**
   - غياب `@attribute [Authorize]` في صفحات `LeaveTypes` و`LeaveRequests`.
   - غياب `<AuthorizeView Roles="Administrator">` حول زري `Approve` و`Reject` في صفحة `LeaveRequests/Details.razor`.
   - رابط `Leave Types` في `NavMenu.razor` يظهر لجميع المسجّلين بمن فيهم الموظفون العاديون.
6. **أخطاء برمجية ودوال غير مكتملة في طبقة خدمات الواجهة:**
   - `LeaveRequestService.GetLeaveRequests()` ترمي `NotImplementedException()`.
   - `LeaveRequestService.CancelLeaveRequest(int id)` تنشئ `new Response<Guid>()` وتعيدها دون تعيين `Success = true`، وفي كتلة `catch (ApiException ex)` تعيد رمي الاستثناء `throw;` بدلاً من `ConvertApiExceptions`!
   - في `BaseHttpService.cs` (السطر 16): تعريف `ConvertApiExceptions<Guid>(...)` يستخدم اسم النوع `Guid` كاسم معامل نوع عام (Type Parameter Shadowing) بدلاً من `<T>`.
   - ازدواجية إرفاق رمز JWT بين `JwtAuthorizationMessageHandler` ودالة `AddBearerToken()` اليدوية.
7. **تثبيت عنوان الـ API وبقايا القالب الافتراضي:**
   - عنوان `https://localhost:7282` مكتوب مباشرة في `BlazorUI/Program.cs` بدلاً من قراءته من `wwwroot/appsettings.json`.
   - بقاء ملفات القالب التجريبي (`Counter.razor`, `FetchData.razor`, `SurveyPrompt.razor`, `wwwroot/sample-data/weather.json`) دون حذف، وغياب رسالة تأكيد قبل الحذف في `LeaveTypes/Index.razor`.

---

### رابعاً: النواقص في طبقة البيانات والـ API والاختبارات والتشغيل — أولوية `P0 / P1 / P2`

#### 1) قاعدة البيانات وطبقة `Presistence`
- **غياب تهيئة الكيانات (`IEntityTypeConfiguration`):** لا يوجد `LeaveAllocationConfiguration` ولا `LeaveRequestConfiguration` (غياب الفهارس على `EmployeeId` و`RequestingEmployeeId`، وغياب القيد الفريد المركّب `HasIndex(x => new { x.EmployeeId, x.LeaveTypeId, x.Period }).IsUnique()` لمنع تكرار التخصيص عند التزاحم).
- **أخطاء بيانات البذر (`Seed Data`):**
  - في `UserConfiguration.cs`: تعيين `NormalizedUserName = "ADMIN"` بينما `UserName = "admin@localhost.com"` (يجب أن تكون `"ADMIN@LOCALHOST.COM"` ليعمل `FindByNameAsync`)، واستخدام معرّفات تحتوي محارف خارج النظام الست عشري (`...5f6u`, `...5f6g`).
  - استخدام `DateTime.Now` في `LeaveTypeConfiguration.cs` و`PasswordHasher.HashPassword` داخل `HasData` مما يولّد قيماً متغيرة عند كل عملية `Add-Migration`.
- **غياب الحذف المنطقي (Soft Delete)** و**عدم تمرير `CancellationToken`** إلى دوال المستودعات و`SaveChangesAsync`.
- **إبقاء ملفات السجلات النصية (`HRLeaveManagement.Api/Logs/*.txt`)** داخل مجلد المشروع.

#### 2) طبقة الـ API (`HRLeaveManagement.Api`)
- **غياب دعم مصادقة Bearer في Swagger:** لا يوجد `AddSecurityDefinition("Bearer", ...)` في `Program.cs` لتجربة النقاط المحمية عبر واجهة Swagger.
- **عطب رأس `Location` في `CreatedAtAction`:** في `LeaveAllocationsController.Post` و`LeaveRequestsController.Post`، تُمرَّر قيمة `Unit` كمعرّف `id` في `CreatedAtAction(nameof(Get), new { id = response })`!
- **تجاهل معامل المسار `{id}` في طلبات `PUT`:** لا تتم مطابقة `id` الموجود في الرابط مع `command.Id` داخل الجسم.
- **غياب `EmployeesController`** و**غياب نقاط الفحص الصحي (`HealthChecks`)** و**تحديد إصدارات الـ API (`API Versioning`)**.

#### 3) الاختبارات (`UnitTests` & `IntegrationTests`)
- **إصلاح الأخطاء الـ 25 التي تمنع بناء مشروعي الاختبارات** وحذف الملف الفارغ `UnitTest1.cs`.
- **تغطية مفقودة تماماً:** لا توجد اختبارات وحدات منفصلة للـ `Validators`، ولا اختبارات لطبقة `Identity` (`AuthService` / `UserService`)، ولا اختبارات تكامل للـ API باستخدام `WebApplicationFactory<Program>` وقاعدة بيانات حقيقية (Testcontainers)، ولا اختبارات واجهة `bUnit` لمكونات Blazor.

#### 4) التحديث التقني والتشغيل والتوثيق (DevOps & Documentation)
- **ترقية إطار العمل والحزم الأمنية:** الترقية من `.NET 7.0` (المنتهي الدعم) إلى `.NET 8.0 LTS` أو `.NET 9.0`، وتحديث `AutoMapper` (لإغلاق الثغرات العالية `GHSA-6vhm-j9h7-f9gh`, `GHSA-gpwp-5797-mjff`, `GHSA-rvv3-g6hj-g44x`) وتحديث `System.IdentityModel.Tokens.Jwt` (لإغلاق `GHSA-59j7-ghrg-fj52`) وإزالة حزمة `Microsoft.AspNetCore.Identity 2.2.0` القديمة.
- **غياب البنية التحتية للتشغيل:** لا يوجد `Dockerfile` أو `docker-compose.yml`، ولا خط أنابيب CI/CD (`.github/workflows/ci.yml`)، ولا ملف `Directory.Build.props` أو `.editorconfig`، وملف `README.md` يحتوي على عنوان المشروع فقط دون خطوات الإعداد والتشغيل.

---

## 5. خارطة الطريق المقترحة للإصلاح والتطوير (Prioritized Roadmap)

### المرحلة 1: الإصلاحات الحرجة والعاجلة (`P0` — الأمان، البناء، وسلامة البيانات)
1. إضافة `[Authorize]` على `LeaveAllocationsController`، وتقييد عمليات الإدارة في جميع الـ Controllers بـ `[Authorize(Roles = "Administrator")]`، والتحقق من ملكية السجل للموظف في الأوامر والاستعلامات.
2. إصلاح مشروعي `Application.UnitTests` و`Presistence.IntegrationTests` بتحديث حقن `Mock<IUserService>` و`Mock<ILeaveAllocationRepository>` و`Mock<IEmailSender>` حتى تعمل `dotnet test` بنجاح 100%.
3. تطبيق نمط **`IUnitOfWork`** لضمان تنفيذ تعديل طلب الإجازة وتعديل رصيد الموظف ضمن معاملة قاعدة بيانات واحدة (Transaction).
4. إصلاح `ExceptionMiddleware` لمنع تسريب `StackTrace` في غير بيئة التطوير، وتسجيل الأخطاء عبر `ILogger`، وتوحيد استثناء التحقق، وتعديل `GetByIdAsync` ليرمي `NotFoundException` (أو يعيد `T?`).
5. نقل الأسرار (`JwtSettings:Key` و`SendGrid ApiKey`) إلى `User Secrets` ومتغيرات البيئة.

### المرحلة 2: تصحيح منطق الأعمال واستكمال الواجهة الأمامية (`P1`)
1. استبدال البريد الثابت `"4nis.dev@gmail.com"` ببريد الموظف الفعلي المسترجع عبر `IUserService`.
2. تصحيح معادلة احتساب أيام الإجازة (شمول يوم النهاية واستبعاد العطلات الأسبوعية)، واستبدال `Approved`/`Cancelled` بـ `LeaveRequestStatus` لمنع الإلغاء أو الخصم المتكرر، وتمرير `Period` إلى `GetUserAllocation`.
3. إصلاح `UpdateLeaveTypeCommandValidator` لتمرير `command.Id` عند فحص تفرّد الاسم، وتوحيد الحد الأقصى لطول الاسم بين جميع الطبقات.
4. استكمال `BlazorUI`: بناء صفحات `LeaveAllocations`، عرض أرصدة الإجازات في `EmployeeIndex.razor`، إنشاء مكوّن `BackToList.razor`، إصلاح `CancelLeaveRequest` و`BaseHttpService`، قراءة رابط الـ API من `appsettings.json`، وحذف صفحات القالب التجريبي.
5. إضافة `LeaveAllocationConfiguration` و`LeaveRequestConfiguration` بالفهارس والقيود الفريدة، وتصحيح بيانات البذر في `UserConfiguration` و`RoleConfiguration`.

### المرحلة 3: التحسينات المعمارية والأداء والترقية التقنية (`P2`)
1. ترقية جميع المشاريع إلى **`.NET 8 LTS`** (أو أحدث إصدار مدعوم) وتحديث الحزم المصابة بثغرات أمنية (`AutoMapper`, `System.IdentityModel.Tokens.Jwt`, `MediatR`).
2. حذف المشروع اليتيم `ClassLibrary1HRLeaveManagement.Domain` وتنظيف مساحات الأسماء في كل الحل لتتبع `HRLeaveManagement.*` بشكل موحّد.
3. إضافة `ValidationBehavior` و`LoggingBehavior` عبر `IPipelineBehavior` في `MediatR` وحذف كود التحقق اليدوي المكرر من الـ Handlers.
4. حل مشكلة `N+1` عبر جلب الموظفين بدفعة واحدة (`GetEmployeesByIds`) وفحص التخصيصات باستعلام جماعي، وإضافة دعم **Pagination** للاستعلامات، وتفعيل JWT Bearer في واجهة Swagger.

### المرحلة 4: الجاهزية المؤسسية والتشغيلية (`P3`)
1. استكمال دورة الهوية (Refresh Tokens، تأكيد البريد، استعادة كلمة المرور، قفل الحساب، Rate Limiting).
2. إضافة التخصيص التلقائي للموظفين الجدد، وترحيل الأرصدة السنوي، وملاحظات المدير عند القبول/الرفض.
3. إعداد `Docker` + `docker-compose.yml`، وأنبوب `GitHub Actions` للبناء والاختبار التلقائي، ونقاط `/health`، وتوثيق شامل في `README.md`.
