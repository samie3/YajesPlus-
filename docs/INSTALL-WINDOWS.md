---
title: Install Yajes Plus on Windows
---

# Install Yajes Plus on Windows

[English](#english) · [عربي](#عربي)

## English

Yajes Plus is not code-signed yet (a signing certificate costs money every year). Windows therefore shows a warning the
first time you open a downloaded copy. The steps below are safe as long as the file came from one of the official places.

**Download only from:**
- https://github.com/samie3/YajesPlus-/releases (file `YajesPlus-<version>.msi`)
- https://plus.yaajes.com/

**Install:**
1. Double-click `YajesPlus-<version>.msi`.
2. If Windows shows **"Windows protected your PC"** (SmartScreen): click **More info**, check that the file name is
   `YajesPlus-<version>.msi`, then click **Run anyway**.
3. If the browser says the file "isn't commonly downloaded": open the downloads list, choose **Keep** (Edge: **...** ›
   **Keep** › **Show more** › **Keep anyway**).
4. Setup needs no admin rights. It installs for your Windows user only and adds Desktop and Start menu shortcuts.

**Check that the file is the real one (optional):** each release has `SHA256SUMS.txt`. In PowerShell:

```
Get-FileHash .\YajesPlus-<version>.msi -Algorithm SHA256
```

The long code must be the same as the line for that file in `SHA256SUMS.txt`.

**What you can see after installing:** Settings › Apps (or Programs and Features) lists **Yajes Plus**, publisher **Yajes**,
with the Yajes Plus icon, links to plus.yaajes.com and to the releases page, and the support address help@yaajes.com. The
installer file's Properties › Details show "Yajes Plus <version> installer".

**Portable ZIP:** if you use `YajesPlus-<version>.zip`, right-click the ZIP › **Properties** › tick **Unblock** › **OK**
before you unzip it, so Windows does not ask about every file.

**Where your data is (1.0.22 and later):** `%LOCALAPPDATA%\YajesPlus\Data` (your Windows user only). Updating from an older
version copies your data there once and keeps the old folder `C:\ProgramData\YajesPlus` as a backup. Uninstalling keeps
your data.

## عربي

<div dir="rtl">

ياجس بلس غير موقّع رقميًا بعد (شهادة التوقيع لها رسوم سنوية)، لذلك يعرض Windows تحذيرًا عند فتح النسخة المنزّلة أول مرة.
الخطوات التالية آمنة ما دام الملف من أحد المصادر الرسمية.

**نزّل فقط من:**
- https://github.com/samie3/YajesPlus-/releases (الملف `YajesPlus-<version>.msi`)
- https://plus.yaajes.com/

**التثبيت:**
1. افتح ملف `YajesPlus-<version>.msi`.
2. إذا ظهرت رسالة **«تم حماية الكمبيوتر بواسطة Windows»**: اضغط **مزيد من المعلومات**، تأكد أن اسم الملف
   `YajesPlus-<version>.msi`، ثم اضغط **تشغيل على أي حال**.
3. إذا قال المتصفح إن الملف «لا يتم تنزيله عادةً»: افتح قائمة التنزيلات واختر **الاحتفاظ** (في Edge: **...** ‹ **الاحتفاظ** ‹
   **إظهار المزيد** ‹ **الاحتفاظ على أي حال**).
4. لا يحتاج التثبيت صلاحيات مدير، ويُثبَّت لحسابك فقط مع اختصار على سطح المكتب وقائمة ابدأ.

**للتأكد أن الملف أصلي (اختياري):** في كل إصدار ملف `SHA256SUMS.txt`. في PowerShell اكتب
`Get-FileHash .\YajesPlus-<version>.msi -Algorithm SHA256` ويجب أن يطابق الرمز السطر الخاص بالملف.

**بعد التثبيت:** تظهر **Yajes Plus** في الإعدادات ‹ التطبيقات باسم الناشر **Yajes** مع أيقونة البرنامج وروابط الموقع وصفحة
الإصدارات وبريد الدعم help@yaajes.com.

**النسخة المحمولة ZIP:** قبل فك الضغط: زر الفأرة الأيمن على الملف ‹ **خصائص** ‹ علّم **إلغاء الحظر** ‹ **موافق**.

**أين بياناتك (من 1.0.22):** `%LOCALAPPDATA%\YajesPlus\Data` لحسابك في Windows فقط. التحديث من نسخة أقدم ينسخ بياناتك إلى هناك
مرة واحدة ويحتفظ بالمجلد القديم `C:\ProgramData\YajesPlus` نسخةً احتياطية. إلغاء التثبيت لا يحذف بياناتك.

</div>
