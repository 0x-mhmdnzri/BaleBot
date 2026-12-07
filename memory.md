# Bale | حافظه فنی پروژه

## معماری و وضعیت

- `BaleBot.sln` روی .NET 10 است. یک کتابخانهٔ `BaleBot`، دو پروژهٔ اجرایی `Bale.Console` و `Bale.MiniAppHost` و پروژهٔ تست `Bale.Tests` در ریشهٔ مخزن قرار دارند.
- کتابخانه قراردادها، کلاینت‌های Bot و Business و Safir، پردازش پیام و پرداخت، ذخیره‌سازی SQLite و میزبانی مشترک Mini App و webhook را در یک اسمبلی ارائه می‌دهد. هر دو پروژهٔ اجرایی از همین کتابخانه استفاده می‌کنند. میزبان مشترک از طریق `GET /healthz` و مسیرهای فایل‌های Mini App آزموده می‌شود.
- الگوی قدیمی `Bale.WebApi`، PostgreSQL، EF Core و فرمان `--record-task-completed` در این Solution وجود ندارند. مستندات امنیتی مرتبط با آن میزبان، مستندات الگوی قبلی هستند.
- فایل‌های `docs/api-coverage.md` و `docs/limitations.md` در این شاخه وجود ندارند. فرمان `coverage` در نبود فایل گزارش، پوشش را از کاتالوگ محلی می‌سازد.

### وضعیت بسته‌بندی BaleBot

- `BaleBot/BaleBot.csproj` تنها پروژهٔ قابل‌بسته‌بندی است. دستور `dotnet pack BaleBot/BaleBot.csproj -c Release -o artifacts` بستهٔ `BaleBot` و بستهٔ نمادهای آن را می‌سازد. نسخهٔ پیش‌فرض `0.1.0` است.
- بسته از یک منبع NuGet محلی در پروژهٔ مصرف‌کنندهٔ مستقل نصب و اجرا شد. منابع اعتبارسنجی انگلیسی و فارسی، مسیر سلامت و فایل‌های وب تعبیه‌شده کار کردند. بسته به `Microsoft.AspNetCore.App` روی .NET 10 نیاز دارد. مجوز توزیع در مخزن تعریف نشده است.

## گردش کار مخزن

- قرارداد `senior-git-flow` در Bale، Git Flow است. شاخه‌های دائمی `master` برای نسخهٔ منتشرشده و `develop` برای یکپارچه‌سازی‌اند. `feature/*` و `release/*` از `develop` و `hotfix/*` از `master` منشعب می‌شوند. قابلیت‌ها به `develop` برمی‌گردند. شاخه‌های انتشار و اصلاح فوری به هر دو شاخهٔ دائمی برمی‌گردند.
- شاخه‌های `master` و `develop` در GitHub محافظت‌شده‌اند. پوش مستقیم به هر دو شاخه ممنوع است. تغییرات را روی شاخهٔ کاری جداگانه کامیت و پوش کن و از طریق Pull Request به شاخهٔ مقصد ادغام کن.
- ریموت `origin` برای fetch و push از `https://github.com/0x-mhmdnzri/BaleBot.git` استفاده می‌کند.

### Graphify

- برای یافتن وابستگی ماژول‌ها و مسیر فراخوانی‌ها، از ریشه پروژه ابتدا `python -m graphify query "<module or relationship>" --budget 1000` یا `python -m graphify path "<source>" "<target>"` را اجرا کن. سپس فقط فایل‌های مرتبط را برای تأیید بخوان.
- نمودار محلی در `graphify-out/graph.json` و گزارش معماری در `graphify-out/GRAPH_REPORT.md` است. اگر نمودار غایب یا قدیمی است، `python -m graphify update .` را اجرا کن. در صورت نبود ابزار، جست‌وجو را به مسیرها یا نمادهای مرتبط محدود کن.
- در هر clone یک‌بار `python -m graphify hook install` را اجرا کن تا پس از کامیت نمودار به‌روز شود. اگر hook اجرا نشد یا خطا داد، پس از کامیت `python -m graphify update .` را اجرا کن. خروجی تولیدشدهٔ نمودار محلی است و در Git ثبت نمی‌شود.

### پیش از کامیت

- بعد از بررسی عملکرد و سخت‌سازی هر تسک، ابتدا `python -m graphify update .` را اجرا کن. سپس از ریشه پروژه `dotnet format BaleBot.sln` را برای تمام Solution مطابق `.editorconfig` اجرا کن. تغییرات formatter را بررسی کن، بیلد و آزمون‌های مرتبط را دوباره اجرا کن و بعد کامیت بزن.
