# دستورالعمل تغییر: placeholderهای ساختاریافته

> **به‌روزرسانی:** پیاده‌سازی فعلی مقادیر placeholder را به‌صورت YAML کانونیکال ذخیره می‌کند (پسوند `.yaml`). بخش‌های JSON این سند تاریخی‌اند؛ قرارداد نوع‌ها و اعتبارسنجی تغییر نکرده است.
>
> **این سند تاریخی است.** قواعد جاری ساخت component type و component در
> [`component-construction.md`](component-construction.md) و
> [`semantic-placeholders.md`](semantic-placeholders.md) ثبت شده است.

## ۰. هدف

یک placeholder باید بتواند **شکل تایپ‌دار** داشته باشد که در خودِ مدل `ComponentType` تعریف می‌شود؛ مقدارش متنی است که با همان شکل منطبق است (JSON برای رکوردها)؛ و قالب Scriban روی گراف تایپ‌دار `if`/`for` بزند تا کد زیادی از داده‌ی کم تولید شود.

ذخیره‌سازی، مسیر فایل، هش SHA-256 و قرارداد «محتوای دقیق» دست‌نخورده می‌ماند.

**خارج از محدوده:** نسخه‌بندی شکل، انواع nullable، پشتیبانی YAML، تغییر نمونه‌ی `CreateSampleModel`.

---

## ۱. تصمیم‌های قفل‌شده

| # | تصمیم |
|---|--------|
| D1 | شکل = زیردرخت مدل (`Placeholder → field* → field*`). هیچ JSON Schema یا رشته‌ی آزاد `"json"` نداریم. |
| D2 | `valueType` از رشته‌ی آزاد به چهار مقدار محدود می‌شود: `text \| number \| boolean \| record`. |
| D3 | `many: bool` روی placeholder و روی field. یعنی مقدار/فیلد آرایه است. |
| D4 | متن فایل مقدار همان چیزی است که ایجنت نوشته؛ سیستم بازقالب‌بندی نمی‌کند (هش و بایت‌های دقیق حفظ می‌شود). |
| D5 | `text` و `text + many` (newline-separated) ارزان‌ترین شکل‌اند و پیش‌فرض می‌مانند. |
| D6 | یک دروازه: binder داخل `RenderComponentTemplate` صدا زده می‌شود، پس `preview_component` و `write_component` یک رفتار دارند. |
| D7 | کلید `placeholders` در context شکلش را از تایپ می‌گیرد؛ برای `text` همان `string` است ⇒ قالب‌های موجود بدون تغییر کار می‌کنند. |
| D8 | بازنویسی placeholder در نوع مشتق، **کل شکل** را جایگزین می‌کند (merge جزئی نداریم). |
| D9 | `null` وجود ندارد؛ نبودِ فیلد غیرالزامی با حذف کلید بیان می‌شود. |

---

## ۲. گام‌ها

### گام ۱ — متامدل

فایل‌ها:
- `src/Codewise.Infrastructure/Nmf/Metamodel/Component/PlaceholderMetamodel.cs`
- جدید: `src/Codewise.Infrastructure/Nmf/Metamodel/Component/PlaceholderFieldMetamodel.cs`
- `src/Codewise.Infrastructure/Nmf/Metamodel/CodewiseMetamodel.cs`

کارها:

1. `PlaceholderMetamodel`:
   - افزودن `valueType` (string، اختیاری، پیش‌فرض `text` در لایه‌ی دامنه).
   - افزودن `many` (boolean، اختیاری).
   - افزودن containment `fields` به کلاس `Placeholder`.
   - امضا به `Create(modelNamespace, stringType, booleanType, placeholderField)` تغییر می‌کند.
2. `PlaceholderFieldMetamodel` (جدید):
   - کلاس `PlaceholderField` با `id` (identifier محلی)، `name` (اختیاری)، `valueType` (الزامی)، `required` (boolean، اختیاری)، `many` (boolean، اختیاری) و containment بازگشتی `fields` به خودش.
3. دو wrapper جدا با `CollectionMetamodel` (نام کلاس‌های container باید در namespace یکتا باشد):
   - `PlaceholderFields` با item `field` → متصل به `Placeholder` با نام `fields`.
   - `NestedFields` با item `field` → متصل به `PlaceholderField` با نام `fields`.
4. `CodewiseMetamodel`: expose کردن `PlaceholderValueType`، `PlaceholderMany`، `PlaceholderField`، `PlaceholderFieldId`، `PlaceholderFieldName`، `PlaceholderFieldValueType`، `PlaceholderFieldRequired`، `PlaceholderFieldMany` و collectionهای جدید؛ افزودن به ctor.
   - چون ctor همین حالا ۵۰+ پارامتر دارد، این گروه را در یک `record PlaceholderWiring` جمع کن و یک پارامتر بده (بازآرایی کوچک، رفتار بدون تغییر).
5. `CreateSampleModel` را تغییر نده.

معیار: `dotnet build Codewise.slnx` سبز.

### گام ۲ — مدل دامنه

فایل‌ها:
- `src/Codewise.Model/ValueObjects/ComponentPlaceholder.cs`
- جدید: `src/Codewise.Model/ValueObjects/PlaceholderShape.cs`
- `src/Codewise.Model/Entities/ComponentType.cs`
- جدید: `src/Codewise.Model/ValueObjects/TemplateMemberName.cs`

کارها:

1. `enum PlaceholderValueKind { Text, Number, Boolean, File, Record }`.
2. `record PlaceholderField` با سازنده‌ای که `Id` را با `TemplateMemberName` اعتبارسنجی می‌کند و فیلدهای `Id`، `Name`، `Kind`، `Required`، `Many` و `Fields` را نگه می‌دارد.
3. `record PlaceholderShape(PlaceholderValueKind Kind, bool Many, IReadOnlyList<PlaceholderField> Fields)` با `static PlaceholderShape Text => ...`.
4. `ComponentPlaceholder(string Id, string Name, PlaceholderShape Shape)` — فیلد رشته‌ای `ValueType` حذف می‌شود (نام سیمی در مدل همان `valueType` می‌ماند).
5. `TemplateMemberName.Create(string? value, string parameterName)`: فقط `^[a-z][a-z0-9_]*$` — تا در قالب با `placeholders["x"].field` و بدون کوتیشن قابل استفاده باشد.
6. در `ComponentType.ReplacePlaceholders` این قواعد را اضافه کن و پیام‌ها را هم‌سبک پیام‌های موجود نگه دار:
   - `Record` باید حداقل یک field داشته باشد؛ `Text|Number|Boolean` نباید field داشته باشند.
   - `id` فیلدها در هر scope یکتا باشد؛ اعتبارسنجی خود `id` در سازنده‌ی `PlaceholderField` انجام می‌شود.
   - عمق درخت ≤ ۸.
   - `Name` فیلد اختیاری است؛ اگر بود نباید خالی باشد.

معیار: تست‌های دامنه برای هر قاعده‌ی بالا.

### گام ۳ — نگاشت NMF (و رفع باگ فعلی)

فایل: `src/Codewise.Infrastructure/Nmf/NmfArchitectureRepository.cs`

**نکته‌ی مهم:** امروز `valueType` اصلاً در متامدل وجود ندارد؛ `ReadComponentType` آن را از ویژگی‌ای می‌خواند که نیست (همیشه رشته‌ی خالی) و `SyncComponentType` فقط `id` و `name` را می‌نویسد. یعنی هر `valueType` که ایجنت اعلام کند در ذخیره‌سازی دور ریخته می‌شود. این باگ بخشی از همین تغییر است.

1. `ReadComponentType` → `ReadPlaceholder` جدید: خواندن `valueType` و `many` و پیمایش بازگشتی `fields`.
2. `SyncComponentType` → `SyncPlaceholder` جدید: نوشتن `valueType`، `many` و sync بازگشتی فیلدها با همان `SyncChildren`.
3. مقدار ناشناخته‌ی `valueType` در خواندن ⇒ `InvalidOperationException` با مسیر `module/layer/type/placeholder` (fail loud، نه پیش‌فرض بی‌صدا).
4. `PlaceholderValue` و مسیر فایل تغییر نمی‌کند.

معیار: تست round-trip ذخیره/بازخوانی شکل (این تست با کد امروز شکست می‌خورد و همین، اثبات باگ است).

### گام ۴ — binder

فایل جدید: `src/Codewise.Application/Placeholders/PlaceholderValueBinder.cs`

```csharp
public static PlaceholderBinding Bind(
    IReadOnlyDictionary<string, string> rawValues,
    IReadOnlyList<ComponentPlaceholder> effectivePlaceholders);

public sealed record PlaceholderBinding(
    IReadOnlyDictionary<string, object?> Values,
    IReadOnlyList<string> Errors);
```

قواعد:

| شکل | ورودی | خروجی به قالب |
|---|---|---|
| `text` | متن خام (بدون تغییر) | `string` |
| `text` + `many` | متن، یک آیتم در هر خط | `string[]` (trim `\r`، حذف خط خالی انتهایی) |
| `number` | عدد JSON | `decimal` |
| `boolean` | `true`/`false` | `bool` |
| `record` | آبجکت JSON | `Dictionary<string, object?>` |
| `record` + `many` | آرایه‌ی آبجکت | `List<Dictionary<string, object?>>` |

اعتبارسنجی (سخت‌گیرانه، با `System.Text.Json`):
- کلید ناشناخته ⇒ خطا. کلید تکراری ⇒ خطا. `null` ⇒ خطا. محتوای اضافی بعد از JSON ⇒ خطا.
- فیلد `required` غایب ⇒ خطا.
- نوع غلط (`"5"` برای number) ⇒ خطا؛ تبدیل ضمنی نداریم.
- موازی‌سازی/عمق بیش از حد ⇒ خطا.
- متن خطا با مسیر مدل، نه JSON pointer: `placeholders["entities"][2].name: expected number`.
- ترتیب کلیدها هرگز بر خروجی اثر ندارد.

هیچ interface جدیدی نساز؛ این یک تابع خالص در Application است و renderer مستقیم صدایش می‌زند (اگر بعداً فرمت دیگری لازم شد، آن‌وقت port).

### گام ۵ — رندر

فایل: `src/Codewise.Infrastructure/Templates/DomainComponentTemplateRenderer.cs`

1. بعد از چک `missing`/`undeclared` موجود، `PlaceholderValueBinder.Bind(...)` را صدا بزن؛ اگر `Errors` خالی نبود `TemplateRenderResult.Invalid(errors)` برگردان.
2. `CreateContext` مقدار تایپ‌دار بگیرد و `placeholders` همان دیکشنری تایپ‌دار باشد (D7).
3. `IsPlaceholderReferenced`، محاسبه‌ی `UnusedPlaceholders`، مسیر خروجی و `allowExistingFile` بدون تغییر.
4. `StrictVariables = true` بماند.

معیار: قالب موجود `{{ placeholders["db-connection"] }}` بدون تغییر تست، همان خروجی قبلی را بدهد.

### گام ۶ — escape در قالب (الزامی برای داده‌ی ساختاریافته)

فایل جدید: `src/Codewise.Infrastructure/Templates/TemplateFunctions.cs` و ثبت در همان `Render`.

- `cw.identifier(value)` → شناسه‌ی ایمن برای زبان مقصد.
- `cw.stringLiteral(value)` → رشته‌ی escape‌شده.
- `cw.json(value)` → معادل `System.Text.Json` برای درج ایمن.
- تست: مقداری شامل `"`، `\n`، `*/`، `${` نباید کد را بشکند.

> بدون این گام، JSON بودن مقدار هیچ محافظتی در برابر شکستن کد تولیدی نمی‌دهد؛ فقط داده را مرتب می‌کند.

### گام ۷ — قرارداد MCP

فایل‌ها:
- `src/Codewise.Application/Contracts/ArchitectureUseCaseContracts.cs`
- `src/Codewise.Cli/Mcp/ComponentTemplateTools.cs`
- `src/Codewise.Cli/Mcp/ModelMutationTools.cs`

1. `DeclaredField(string Id, string Name, string ValueType, bool Required = true, bool Many = false, IReadOnlyList<DeclaredField>? Fields = null)`.
2. `DeclaredPlaceholder(string Id, string Name, string ValueType = "text", bool Many = false, IReadOnlyList<DeclaredField>? Fields = null)`.
3. `ComponentTypeContext` و `ComponentTypeDetails` شکل کامل (declared و effective) را برگردانند تا ایجنت بدون حدس مقدار بنویسد.
4. اگر اعتبارسنجی مقدار شکست خورد، پیش‌نمایش یک‌بار شکل مورد انتظار همان placeholder را در errors بازگو کند.
5. توضیح ابزارها: عبارت «persisted as .txt assets» به این اضافه شود که مقدار ساختاریافته داخل همان فایل JSON است.
6. اگر schema generation برای record بازگشتی مشکل داشت، ورودی ابزار را رشته‌ی JSON بگیر و در adapter پارس کن؛ مدل تغییر نمی‌کند.

### گام ۸ — تست‌ها

| فایل | تست |
|---|---|
| `PlaceholderValueBinderTests.cs` (جدید) | کلید ناشناخته، فیلد required غایب، نوع غلط، کلید تکراری، `null`، آرایه به‌جای آبجکت، عمق زیاد، مسیر خطا، `text` بدون تغییر، `text+many` با newline |
| `PlaceholderShapePersistenceTests.cs` (جدید) | round-trip شکل از طریق `NmfArchitectureRepository.Save/Load`؛ مقدار ناشناخته ⇒ خطا |
| `ComponentWorkflowTests.cs` | loop روی `many`، شرط روی `boolean`، رکورد تودرتو، دو ترتیب کلید مختلف ⇒ محتوای یکسان، render تحت `fr-FR` ⇒ عدد `1.5` نه `1,5`، قالب قدیمی بدون تغییر |
| `ModelMutationTests.cs` | `write_component` با مقدار نامعتبر ⇒ خطا و **هیچ فایلی** نوشته نشود؛ مسیر موفق، hash و بازخوانی `get_component_placeholder_values` |
| `ComponentTypeManagementTests.cs` | اعلام شکل از طریق update، بازگشتش در `Get`، بازنویسی کامل در نوع مشتق |

معیار: `dotnet test Codewise.slnx` سبز.

### گام ۹ — مستندات

- `README.md`، بخش placeholder values (حدود خطوط ۶۹–۸۳): اضافه‌کردن اینکه مقدار می‌تواند منطبق بر شکل اعلامی باشد (`text`/`number`/`boolean`/`record`، `many`)، فایل همان `.txt` می‌ماند و برای رکوردها JSON است.
- بخش component workflow: نمونه‌ی کوتاه مدل + مقدار + قالب.
- اشاره به اینکه تغییر شکل یک placeholder مقدارهای ذخیره‌شده‌ی قبلی را نامعتبر می‌کند و خطا مسیر فایل را نام می‌برد.

---

## ۳. نمونه‌ی هدف

مدل:

```text
ComponentType: repository  (kind: concrete)
  placeholder entities (record, many: true)
    field name     (text, required)
    field table    (text, required)
    field cached   (boolean)
```

مقدار (`.../components/orderrepository/placeholdervalues/entities.txt`):

```json
[{ "name": "Order", "table": "orders", "cached": true },
 { "name": "Invoice", "table": "invoices" }]
```

قالب:

```scriban
{{ for e in placeholders["entities"] }}
public sealed class {{ cw.identifier e.name }}Repository
{
    private const string Table = "{{ cw.stringLiteral e.table }}";
{{ if e.cached }}    private static readonly bool Cached = true;
{{ end }}}
{{ end }}
```

خروجی: دو کلاس از سه خط داده، با escape ایمن.

---

## ۴. معیار پذیرش نهایی

- [ ] شکل در مدل `ComponentType` تعریف و در NMF پایدار می‌شود (round-trip تست دارد).
- [ ] `valueType` دیگر دور ریخته نمی‌شود.
- [ ] `text` بدون تغییر رفتار؛ همه‌ی تست‌های فعلی سبز.
- [ ] `preview_component` و `write_component` دقیقاً یک اعتبارسنجی دارند.
- [ ] خطای مقدار، مسیر مدل را نشان می‌دهد؛ خطای نوشتن، فایل orphan باقی نمی‌گذارد.
- [ ] خروجی مستقل از ترتیب کلید و culture است.
- [ ] escape در قالب تست شده است.

---

## ۵. تقسیم پیشنهادی commit

1. متامدل + مدل دامنه + تست‌های دامنه (بدون تغییر رفتار).
2. نگاشت NMF + رفع باگ `valueType` + تست persistence.
3. binder + اتصال به renderer + تست‌های binder و رندر.
4. escape helpers + تست.
5. قرارداد MCP + توضیحات ابزار + تست‌های e2e.
6. README و نمونه‌ها.

## ۶. ریسک‌ها

| ریسک | کاهش |
|---|---|
| schema generation برای `DeclaredField` بازگشتی | اگر SDK بازگشتی تولید کرد، ورودی را JSON string بگیر و در adapter پارس کن. |
| فرمت اعداد وابسته به culture | تست `fr-FR`؛ در صورت نیاز فرمت invariant در binder. |
| تغییر شکل، مقدارهای موجود را می‌شکند | پیام خطا با نام placeholder و مسیر فایل؛ مستندسازی در README. |
| شکل بزرگ و تکراری در چند نوع | ارث‌بری موجود؛ در آینده می‌توان «ارجاع به تایپ دامنه» را اضافه کرد، الان نه. |

---

## ۷. وضعیت پیاده‌سازی

| گام | وضعیت | محل |
|---|---|---|
| متامدل (`valueType`, `many`, `PlaceholderField`) | انجام شد | `PlaceholderMetamodel`, `PlaceholderFieldMetamodel`, `CodewiseMetamodel` |
| مدل دامنه (`PlaceholderShape`, اعتبارسنجی) | انجام شد | `PlaceholderShape.cs`, `ComponentType`, `TemplateMemberName` |
| نگاشت NMF + رفع باگ `valueType` | انجام شد | `NmfArchitectureRepository` |
| binder | انجام شد | `Application/Placeholders/PlaceholderValueBinder.cs` |
| رندر تایپ‌دار | انجام شد | `DomainComponentTemplateRenderer` |
| escape helpers | انجام شد | `Infrastructure/Templates/TemplateFunctions.cs` (`cw.identifier`, `cw.stringLiteral`, `cw.json`) |
| قرارداد MCP | انجام شد | `DeclaredField`, `DeclaredPlaceholder`, توضیحات ابزارها |
| تست‌ها | انجام شد | `PlaceholderValueBinderTests`, `PlaceholderShapeTests`, به‌روزرسانی `ComponentWorkflowTests`/`ComponentTypeManagementTests`/`ModelMutationTests` |
| مستندات | انجام شد | `README.md` (بخش Placeholder shapes) |

انحراف‌های آگاهانه از متن پیشنهاد:

- **culture:** `TemplateContext.CurrentCulture` فقط‌خواندنی است؛ رندر در یک محدوده‌ی کوتاه `CultureInfo.CurrentCulture` را به invariant تغییر می‌دهد و در `finally` برمی‌گرداند. تست `fr-FR` این را قفل می‌کند.
- **`valueType` قدیمی:** مقدار `string` به‌عنوان نام مستعار `text` پذیرفته می‌شود تا مدل‌های موجود و فرم فعلی UI نشکنند.
- **UI:** نوع `DeclaredPlaceholderModel` با `many`/`fields` گسترش یافت و فرم ویرایش، شکل را دست‌نخورده عبور می‌دهد تا با ذخیره‌ی مجدد حذف نشود. ویرایش گرافیکی شکل خارج از محدوده ماند.
- **schema ابزار MCP:** با `tools/list` روی سرور stdio بررسی شد؛ `fields` بازگشتی به‌صورت `$ref` تولید می‌شود و بدون خطا پذیرفته می‌شود.

