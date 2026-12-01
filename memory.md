# Bale | حافظه فنی پروژه

## معماری و وضعیت

- `Bale.sln` یک مونولیت ASP.NET Core روی .NET 10 با میزبان `Bale.WebApi` و کتابخانه‌های `Bale.Service`، `Bale.Data`، `Bale.Data.Static`، `Bale.Dto` و `Bale.Infra` است. موتور داده PostgreSQL و EF Core است.
- سورس فعلی فاقد endpoint، سرویس و entity کسب‌وکار است. `BaleDbContext` فقط entity دادهٔ ساختگی DataTables را دارد. سرویس نمونه، seed، migration و snapshot در سورس وجود ندارند. الگوی لایه‌بندی، ثبت سرویس Scoped با Scrutor، DTOها و منابع اعتبارسنجی مشترک در پروژه‌های مربوط نگهداری می‌شوند.
- یک `NpgsqlDataSource` از `ConnectionStrings:BaleDb` ساخته می‌شود و EF Core و مقصد لاگ آن را از DI می‌گیرند. خارج از Development، Npgsql با `VerifyFull` و Kestrel با HTTPS اجرا می‌شوند.
- `GET /health/ready` آمادگی اتصال PostgreSQL را با وضعیت ۲۰۰ یا ۵۰۳ گزارش می‌کند. خارج از Development، probe فقط از اتصال مستقیم loopback و روی HTTPS پذیرفته می‌شود.
- رابط مرورگری و API روی یک مبدأ HTTPS ارائه می‌شوند. CORS ثبت نشده است. HSTS خارج از Development فعال است. سیاست پیش‌فرض HTTP دسترسی بدون مجوز صریح را رد می‌کند.
- Swagger و OpenAPI با `Swagger:Enabled` کنترل می‌شوند. در Development سند `GET /openapi/v1.json` و ابزار تولید و دانلود TypeScript از loopback در دسترس‌اند. فایل‌های خروجی زیر `ClientApp/src/api` تولید می‌شوند.
- Serilog از تنظیمات محیط استفاده می‌کند. `Serilog:PostgreSqlEnabled` مقصد PostgreSQL را فعال می‌کند. فرمان `--record-task-completed` برای ثبت یکتای رویداد تکمیل به جدول `public.app_logs` و قید یکتای `task_key` متکی است.
- خروجی Console در تنظیمات فعلی Serilog متنی است. مقصد PostgreSQL نام رویداد، پیام رندرشده و شناسهٔ trace را ذخیره می‌کند و فیلدهای ساختاریافته را جداگانه نگه نمی‌دارد. خروجی JSON تک‌خطی و نگاشت ECS به تغییر خط لولهٔ لاگ نیاز دارند.
- کلیدهای Data Protection خارج از Development در مسیر پایدار ذخیره و با گواهی PKCS#12 رمز می‌شوند. کلیدهای محیط و جزئیات استقرار در [راهنمای استقرار HTTPS](./docs/security/deployment.md) آمده‌اند.

## گردش کار مخزن

- قرارداد `senior-git-flow` در Bale، Git Flow است. شاخه‌های دائمی `master` برای نسخهٔ منتشرشده و `develop` برای یکپارچه‌سازی‌اند. `feature/*` و `release/*` از `develop` و `hotfix/*` از `master` منشعب می‌شوند. قابلیت‌ها به `develop` برمی‌گردند. شاخه‌های انتشار و اصلاح فوری به هر دو شاخهٔ دائمی برمی‌گردند.
- شاخه‌های `master` و `develop` در GitHub محافظت‌شده‌اند. پوش مستقیم به هر دو شاخه ممنوع است. تغییرات را روی شاخهٔ کاری جداگانه کامیت و پوش کن و از طریق Pull Request به شاخهٔ مقصد ادغام کن.
- ریموت `origin` برای fetch و push از `https://github.com/0x-mhmdnzri/Bale.git` استفاده می‌کند.

### Graphify

- برای یافتن وابستگی ماژول‌ها و مسیر فراخوانی‌ها، از ریشه پروژه ابتدا `python -m graphify query "<module or relationship>" --budget 1000` یا `python -m graphify path "<source>" "<target>"` را اجرا کن. سپس فقط فایل‌های مرتبط را برای تأیید بخوان.
- نمودار محلی در `graphify-out/graph.json` و گزارش معماری در `graphify-out/GRAPH_REPORT.md` است. اگر نمودار غایب یا قدیمی است، `python -m graphify update .` را اجرا کن. در صورت نبود ابزار، جست‌وجو را به مسیرها یا نمادهای مرتبط محدود کن.
- در هر clone یک‌بار `python -m graphify hook install` را اجرا کن تا پس از کامیت نمودار به‌روز شود. اگر hook اجرا نشد یا خطا داد، پس از کامیت `python -m graphify update .` را اجرا کن. خروجی تولیدشدهٔ نمودار محلی است و در Git ثبت نمی‌شود.

### پیش از کامیت

- بعد از بررسی عملکرد و سخت‌سازی هر تسک، ابتدا `python -m graphify update .` را اجرا کن. سپس از ریشه پروژه `dotnet format Bale.sln` را برای تمام Solution مطابق `.editorconfig` اجرا کن. تغییرات formatter را بررسی کن، بیلد و آزمون‌های مرتبط را دوباره اجرا کن و بعد کامیت بزن.
