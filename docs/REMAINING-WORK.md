# کارهای باقی‌مانده — سند تحویل سشن

**تاریخ:** ۲۰۲۶-۱۱-۲۳ · **وضعیت:** فازهای ۱–۶ تمام؛ فاز ۸ (publish + نصب‌کننده) تمام و تأییدشده؛ فاز ۷ فقط بخش خودکارش اجرا شده و ماتریس تعاملی به یک سشن با انسان نیاز دارد.

این سند مرجع «چه کاری مانده» است. نقطهٔ شروع هر سشن: همین فایل + `README.md` + `docs/manual-test-log.md`. فازهای ۱–۶ و فاز ۸ را دوباره نساز.

---

## ۱. وضعیت تأییدشدهٔ فعلی (آخرین اجرا: همین سند)

| مورد | نتیجه |
| --- | --- |
| `dotnet build KeyboardChanger.sln -c Release` | `BUILD_EXIT=0` — ۰ هشدار، ۰ خطا |
| `dotnet test KeyboardChanger.sln -c Release --no-build` | `TEST_EXIT=0` — **۴۰۶** Core + **۹** Desktop = **۴۱۵** پاس |
| publish تک‌فایل | `artifacts/publish/win-x64/KeyboardChanger.exe` — ۱۷۲.۳ MB، ۰ هشدار (هشدار IL3000 رفع شد) |
| اجرای exe از پوشهٔ خالی | `tools/smoke-run.ps1` — زنده و پاسخ‌ده، ۱۱۰ MB working set، بدون MessageBox خطا |
| نمونهٔ دوم (single instance) | نمونهٔ دوم `ExitCode=0` خارج شد؛ `INSTANCE_COUNT=1`؛ داشبورد نمونهٔ اول باز شد |
| مصرف idle | ۰٪ CPU، working set ۱۱۲ MB، private ۵۴ MB، ۱۴ thread |
| نصب‌کننده | `artifacts/installer/KeyboardChanger-Setup-1.0.0.exe` — ۴۹.۱ MB، per-user، بدون UAC |
| چرخهٔ نصب/اجرا/حذف | `tools/verify-installer.ps1` — همهٔ موارد PASS (میانبر، متادیتا، نداشتن autostart، حذف کامل) |
| اصلاح واقعی متن با تایپ واقعی | **اجرا نشده** — نیاز به انسان؛ جزئیات در `docs/manual-test-log.md` §۲ |

نکته‌ها:
- مخزن **git نیست** (`git status` → fatal)؛ همه‌چیز uncommitted روی دیسک است. اگر commit می‌خواهی، اول `git init`.
- SDK نصب‌شده .NET 10.0.301 است؛ هدف پروژه‌ها `net8.0` / `net8.0-windows`.
- `artifacts/` در `.gitignore` است.
- Inno Setup برای کامپایل نصب‌کننده لازم است؛ در این ماشین نسخهٔ ۷ به‌صورت per-user در `%LOCALAPPDATA%\Programs\Inno Setup 7\ISCC.exe` نصب شد (بدون admin).

دستورهای تأیید (هر نوبت را با همین‌ها ببند):

```bash
dotnet build KeyboardChanger.sln -c Release --nologo; echo "BUILD_EXIT=$?"
dotnet test KeyboardChanger.sln -c Release --nologo -v minimal --no-build; echo "TEST_EXIT=$?"
powershell -File tools/smoke-run.ps1            # اختیاری، فقط وقتی publish عوض شده
powershell -File tools/verify-installer.ps1     # اختیاری، فقط وقتی installer عوض شده
```

---

## ۲. اصولی که نباید نقض شوند

- فقط **نگاشت موقعیت فیزیکی کلید (scancode)**؛ هیچ transliteration فونتیک، هیچ AI/LLM، هیچ سرویس ابری.
- آفلاین کامل، بدون تله‌متری، **متن تایپ‌شده هرگز لاگ/ذخیره/ارسال نمی‌شود**.
- در تردید دست نزن: High = جایگزینی خودکار، Medium = فقط پیشنهاد با پذیرش صریح، Low = هیچ.
- فیلد رمز/نامشخص هرگز تغییر نکند.
- Undo پیش‌فرض `Ctrl+Alt+Z`؛ مصرف کم CPU/RAM.
- هر تغییر با build و `dotnet test` واقعی و گزارش صادقانه، بدون pseudocode.

---

## ۳. فاز ۷ — تنها بخش باقی‌ماندهٔ واقعی

بخش خودکارش اجرا و ثبت شده است (`docs/manual-test-log.md` §۱). آنچه مانده **ماتریس تعاملی** است: `docs/manual-test-log.md` §۲.

### ۳.۱ چرا خودکار نمی‌شود

hook رویدادهای `LLKHF_INJECTED` را عمداً دور می‌ریزد، پس `SendKeys`/`SendInput`/AutoHotkey/Playwright هیچ کاراکتری به بافر نمی‌دهند. تست خودکار در این ناحیه فقط PASS کاذب تولید می‌کند. تنها راه، تایپ واقعی توسط انسان است.

### ۳.۲ پیش‌نیاز اجرا

1. `dotnet build KeyboardChanger.sln -c Release`
2. اجرای `src/KeyboardChanger.Desktop/bin/Release/net8.0-windows/KeyboardChanger.exe` (یا نسخهٔ نصب‌شده)
3. اطمینان از: آیکن tray دیده می‌شود، چیدمان تایپ‌شده روی **Automatic** است و ویندوز روی US English است.

### ۳.۳ ترتیب پیشنهادی

1. A1 → A2 (اصلاح و undo در Notepad) — اگر اینجا شکست خورد، بقیه را متوقف کن و اول `SendInputTextInjector` را بررسی کن.
2. A3–A6، سپس B1–B2.
3. بخش «ج» (کلاس‌های اپلیکیشن)، سپس «د» (ایمنی)، «ه» (پیشنهاد/داشبورد)، «و» (محیط).
4. هر ردیف را در `docs/manual-test-log.md` از «اجرا نشده» به نتیجهٔ واقعی تغییر بده.

### ۳.۴ باگ‌های محتملی که تست باید دنبالشان باشد

1. **`SendInput` واقعی**: تعداد backspace، ترتیب رویدادها، اپ‌هایی که کلیدهای سریع را می‌بلعند.
2. **زمان‌بندی UIA**: `NonBlockingFieldProbe` ممکن است بار اول `Unknown` بدهد و اصلاح را عقب بیندازد؛ بررسی کن بعد از گرم شدن، اصلاح انجام شود.
3. **بازنشانی بافر** در اپ‌هایی که رویداد foreground/click نمی‌دهند (fullscreen exclusive).
4. **جای پنجرهٔ پیشنهاد** وقتی مکان‌نمای متنی در دسترس نیست؛ نباید از صفحه بیرون بزند.
5. **elevated**: غیر-elevated نمی‌تواند در پنجرهٔ elevated تایپ کند؛ انتظار: رد شدن امن + پیام tray، نه کرش.
6. ~~چند نمونه~~ — **حل شد**: `Startup/SingleInstanceGuard` (mutex + رویداد فعال‌سازی)؛ نمونهٔ دوم داشبورد را نشان می‌دهد و خارج می‌شود. ۴ تست + تأیید روی exe واقعی.

---

## ۴. فاز ۸ — انجام‌شده (خلاصه برای مرجع)

| مورد | فایل / مقدار |
| --- | --- |
| publish تک‌فایل | `dotnet publish ... -r win-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false -p:PublishReadyToRun=true -o artifacts/publish/win-x64` → ۱۷۲.۳ MB |
| متادیتا | در `KeyboardChanger.Desktop.csproj`: `Version=1.0.0`، `Product`، `Company`، `Copyright`، `ApplicationIcon` |
| آیکن | `src/KeyboardChanger.Desktop/Assets/KeyboardChanger.ico` (۱۶/۲۴/۳۲/۴۸/۶۴/۱۲۸ DIB + ۲۵۶ PNG)، ساخته‌شده با `tools/make-icon.ps1`؛ هم آیکن exe و هم tray (embedded) |
| manifest | `asInvoker`، بدون بلوک DPI (WPF خودش per-monitor v2 است) |
| نصب‌کننده | `installer/KeyboardChanger.iss` → `artifacts/installer/KeyboardChanger-Setup-1.0.0.exe` (۴۹.۱ MB) |
| نصب | per-user در `{localappdata}\Programs\KeyboardChanger`، بدون UAC |
| autostart | تحمیل نمی‌شود؛ تنظیم درون‌برنامه‌ای مرجع است؛ uninstaller مقدار `Run` باقی‌مانده را پاک می‌کند |
| حذف | پرسش دربارهٔ `%APPDATA%\KeyboardChanger` (پیش‌فرض: نگه‌داشتن؛ در حالت بی‌صدا هم نگه می‌دارد) |
| مستندات بسته | `resources/dictionaries/LICENSES.md`، `resources/keyboard-layouts/SOURCE.md`، `docs/REMAINING-WORK.md` |

**نکته:** `#define MyAppVersion` در `.iss` باید با `<Version>` در csproj هم‌تراز بماند.

مورد باز فاز ۸: **امضای کد (code signing)** وجود ندارد؛ SmartScreen روی نصب‌کننده هشدار می‌دهد. تأیید روی «حساب کاربری دیگر / محیط تمیز» نیز انجام نشده (همان حساب، نصب/حذف واقعی تأیید شد).

---

## ۵. کارهای کیفی باقی‌مانده

- **تست خودکار برای لایهٔ واقعی ویندوز**: `SendInputTextInjector`، `LowLevelKeyboardHook` و hook نصب‌شده هنوز تست خودکار ندارند؛ تنها مدرک موجود، اجرای واقعی `tools/smoke-run.ps1` و ماتریس دستی است.
- **`KeyboardChanger.Windows` تست پروژه ندارد**؛ اگر منطق غیر P/Invoke اضافه شد، تست بگیرد.
- **زبان رابط کاربری**: UI انگلیسی است؛ اگر فارسی‌سازی لازم است، Resource-based (`.resx`/`x:Static`) انجام شود.
- **لاگ خطا (اختیاری و با احتیاط)**: هیچ لاگی نوشته نمی‌شود. اگر لازم شد، فقط رویدادهای فنی، بدون متن تایپ‌شده و بدون عنوان پنجره.
- **دسترس‌پذیری**: `AutomationProperties` برای داشبورد/پیشنهاد و ناوبری Tab/Enter بررسی نشده.
- **رفتار `Enabled=false`**: آزاد شدن کامل hook بررسی نشده (نشتی حافظه/هندل).
- **پروژهٔ تست کوچک WinForms/WPF** برای بخش «ج» ماتریس دستی ساخته نشده است.
- **حجم بیلد**: ۱۷۲ MB / ۴۹ MB. راه‌های کاهش: حذف `PublishReadyToRun`، یا `-p:EnableCompressionInSingleFile=true` (هزینه: کندتر شدن شروع). عمداً تغییر نکرد چون باعث تفاوت با دستور مستند می‌شد.

---

## ۶. محدودیت‌های پذیرفته‌شده (دوباره «حل» نشوند)

- اپ‌های elevated پوشش داده نمی‌شوند (UIPI) — عمداً bypass نمی‌شود.
- تشخیص فیلد رمز بین‌فریم‌ورکی جهانی نیست؛ «ناشناخته = امن».
- چیدمان‌های shipped فقط US English + Persian Standard + Persian Legacy؛ زبان دیگر = بافر خالی.
- هر دو واریانت فارسی یک LANGID دارند؛ حالت Automatic فقط Standard را فرض می‌کند.
- ZWNJ در دیکشنری fold می‌شود.
- تایپ فونتیک (`slh khoobi`) عمداً پشتیبانی نمی‌شود؛ تبدیل صحیح `sghl o,fd` ⟷ `سلام خوبی` است.
- backspace بر مبنای واحد UTF-16 است (surrogate pair ممکن است شمارش را یک واحد بیشتر کند).
- نصب‌کننده امضا نشده است.

---

## ۷. نقشهٔ فایل‌های کلیدی

| فایل | نقش |
| --- | --- |
| `src/KeyboardChanger.Core/Pipeline/KeyboardCorrectionPipeline.cs` | composition root؛ رویدادها، `ApplySuggestion`، ترتیب subscribe undo |
| `src/KeyboardChanger.Core/Replacement/ReplacementService.cs` | بررسی‌های ایمنی قبل از تزریق |
| `src/KeyboardChanger.Windows/Input/SendInputTextInjector.cs` | تزریق واقعی (بدون تست خودکار) |
| `src/KeyboardChanger.Windows/Input/LowLevelKeyboardHook.cs` | hook واقعی (بدون تست خودکار) |
| `src/KeyboardChanger.Desktop/AppHost.cs` | ساخت pipeline با آداپتورهای واقعی، تنظیمات، شمارنده‌ها |
| `src/KeyboardChanger.Desktop/App.xaml.cs` | شروع tray-only + single instance |
| `src/KeyboardChanger.Desktop/Startup/SingleInstanceGuard.cs` | mutex + رویداد فعال‌سازی |
| `src/KeyboardChanger.Desktop/Views/*` | داشبورد و پنجرهٔ پیشنهاد |
| `src/KeyboardChanger.Desktop/Settings/*` | JSON در `%APPDATA%\KeyboardChanger` + Run key |
| `src/KeyboardChanger.Windows/Input/WindowsScanCodeCharacterMap.cs` | چیدمان فعال از HKL |
| `installer/KeyboardChanger.iss` | نصب‌کنندهٔ per-user |
| `tools/make-icon.ps1` | بازتولید آیکن |
| `tools/smoke-run.ps1` | تست exe منتشرشده (پوشهٔ خالی + نمونهٔ دوم) |
| `tools/verify-installer.ps1` | چرخهٔ نصب/اجرا/حذف |
