<p align="center">
  <img src="./assets/pixelex-cover.jpg" alt="Pixelex — Amareh Labs" width="820" />
</p>

<div align="center">

# Pixelex — نشانگر مدرن و هوشمند ویندوز

**جایگزین کامل و بدون لگ نشانگر سیستم‌عامل ویندوز با افکت هاله‌ی نوری، تغییر شکل لحظه‌ای روی متن و دکمه‌ها، نمایش جهت اسکرول و ۱۴ تم اختصاصی — محصولی از استودیو Amareh Labs.**

[![Latest Release](https://img.shields.io/github/v/release/Amareh-Labs/Pixelex?label=Download%20EXE&color=f9d824&style=for-the-badge)](https://github.com/Amareh-Labs/Pixelex/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-0d0d0d?style=for-the-badge&logo=windows)](https://github.com/Amareh-Labs/Pixelex/releases/latest)
[![Themes](https://img.shields.io/badge/Themes-14%20Presets-a855f7?style=for-the-badge)](#امکانات-کلیدی)

</div>

---

## معرفی پروژه

**Pixelex** نشانگر پیش‌فرض ویندوز را به‌صورت کامل در **لایه سخت‌افزاری سیستم (Hardware Cursor Plane)** جایگزین می‌کند تا بدون هیچ‌گونه لگ، تیک یا مصرف اضافه CPU، روی تمام پنجره‌ها — از جمله **Start Menu**، **Taskbar**، مرورگرها و برنامه‌های تمام‌صفحه — همیشه در بالاترین لایه باقی بماند.

## امکانات کلیدی

- **اجرا در لایه سخت‌افزاری (Zero-Lag & Always On Top)**: حرکت با نرخ واقعی ماوس و نمایش دائمی روی استارت‌منو، تسک‌بار و تمام پنجره‌های ویندوز بدون افت فریم.
- **تغییر شکل هوشمند در هر وضعیت**:
  - **حالت عادی**: دایره با ۳ استایل قابل انتخاب (**Filled** پُر، **Glass** شیشه‌ای، **Ring** حلقه توخالی).
  - **روی دکمه و لینک (`OPEN` / `LIFT`)**: تبدیل به دایره تیره جمع‌وجور با برچسب و تشخیص هوشمند دکمه‌های برنامه‌های ویندوز (UI Automation).
  - **روی متن (`I-Beam`)**: تبدیل به خط عمودی باریک با دو خط افقی بالا و پایین مشابه کلاسیک ویندوز بدون چشمک‌زدن.
  - **هنگام اسکرول (`Scroll Up / Down`)**: نمایش همان شکل I-Beam همراه با فلش جهت‌نما در بالا یا پایین (با Raw Input بدون هوک سنگین ماوس).
- **۱۴ تم اختصاصی با کنتراست خودکار**: شامل *Amareh Editorial*، *Violet Dusk*، *Cyber Neon*، *Emerald Matrix*، *Gold Luxe*، *Ghost Glass* و ۸ تم دیگر با تشخیص خودکار پس‌زمینه روشن/تیره.
- **هاله‌ی نوری قابل تنظیم (Halo Glow)**: هاله‌ی نرم دنباله‌کننده قابل تنظیم از `10%` تا `140%` و قابلیت خاموش/روشن.
- **کلید میانبر سریع (`Ctrl + Alt + M`)**: توقف یا فعال‌سازی فوری نشانگر و بازگردانی سالم نشانگر اصلی ویندوز در هر لحظه.
- **رابط کاربری تماماً انگلیسی (English UI)** با تایپوگرافی مدرن (`Segoe UI Variable` / `Cascadia Mono`) و پنل تست زنده.

## دانلود و نصب

از بخش **[Releases](https://github.com/Amareh-Labs/Pixelex/releases/latest)** یکی از دو نسخه زیر را دانلود کنید:

- **`Pixelex_Portable_Windows.exe`** — نسخه **بدون نیاز به نصب** (اجرای مستقیم از هر پوشه)
- **`Pixelex_Setup_Windows.exe`** — نسخه **با ویزارد نصب** (ساخت شورتکات دسکتاپ و Start Menu، اجرای خودکار با ویندوز و حذف کامل از Windows Settings)

> **نکته اضطراری:** در هر زمان می‌توانید با کلید ترکیبی `Ctrl + Alt + M`، گزینه‌ی `Restore Windows Cursor` در منوی کنار ساعت، یا اجرای `Pixelex_Portable_Windows.exe --restore` نشانگر پیش‌فرض ویندوز را برگردانید.

## بیلد از سورس (Build from Source)

نیاز به نصب هیچ SDK اضافه‌ای نیست؛ بیلد مستقیماً با کامپایلر داخلی `.NET Framework 4.x` ویندوز انجام می‌شود:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
