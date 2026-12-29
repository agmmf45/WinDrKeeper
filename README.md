# WindowKeeper

[English](#in-english)

![أزرار أندرويد على ويندوز الجوال](images/1-cover.png)

<div dir="rtl">

أداة صغيرة لويندوز اللي يشتغل على الجوال داخل [PocketNT](https://github.com/everettjf/PocketNT). تشتغل معه مثل ما هو، بدون أي تعديل عليه.

## التثبيت والتحديث

1. نزّلوا `WindowKeeper-Setup.exe` من [صفحة الإصدارات](../../releases/latest).
2. افتحوه واضغطوا "تثبيت".
3. إذا كانت الشاشة بالعرض، يطلع لكم زر "فتح القائمة". منها: العرض، ثم اتجاه سطح المكتب، ثم عمودي، ثم تطبيق. هذا الخيار من PocketNT نفسه، وما يقدر برنامج داخل ويندوز يغيّره عنكم.

التحديث بنفس الطريقة: افتحوا ملف النسخة الجديدة واضغطوا "تحديث"، والإعدادات تبقى مثل ما هي.

الملف ما عليه توقيع رقمي، فممكن ويندوز يحذّركم أول مرة تفتحونه.

## الأزرار

</div>

![كل زر ووش يسوي](images/2-buttons.png)

<div dir="rtl">

الأزرار تبقى حتى مع ملء الشاشة. السهم يخفيها، والمقبض الصغير تحت يرجّعها. والضغط المطوّل على ☰ يفتح إعدادات WindowKeeper.

## مكان الكاميرا

</div>

![الكاميرا ما تغطي أزراركم](images/3-camera.png)

<div dir="rtl">

الخط الأسود يطلع والجوال واقف بس، وما يوصله أي برنامج.

## الساعة والتاريخ

</div>

![الساعة عند الكاميرا](images/5-clock.png)

<div dir="rtl">

الخيار مطفي من البداية. شغّلوه من الإعدادات واختاروا يمين الكاميرا أو يسارها. شريط المهام في PocketNT ما فيه خيار يطفي ساعته، فالأداة تغطّيها بلون الشريط، والضغط على مكانها يفتح الإشعارات مثل قبل.

## الإعدادات

</div>

![المقاس على كيفكم](images/4-settings.png)

<div dir="rtl">

تنفتح من اختصار `WindowKeeper` على سطح المكتب، أو بضغطة مطوّلة على ☰. وفيها غير اللي فوق:

- **أعرض وأنحف:** ارتفاع خط الكاميرا، عشر نقاط كل ضغطة.
- **متابعة العمل والشاشة مطفأة:** تشغّل صوت صامت عشان ما يوقف أندرويد الشغل. تجريبية، وتستهلك البطارية أكثر.

والأداة ترجّع أي نافذة تطلع عن حافة الشاشة، وكذلك بعد لف الجوال.

الإزالة من قائمة البرامج المثبّتة في إعدادات ويندوز.

</div>

---

## In English

![Android buttons for Windows on a phone](images/1-cover-en.png)

A small add-on for Windows running on a phone in [PocketNT](https://github.com/everettjf/PocketNT). It works with PocketNT as it is.

### Install and update

Get `WindowKeeper-Setup.exe` from the [latest release](../../releases/latest) and open it. It installs for the current user, and updates what is there while keeping the settings. If the desktop lies on its side, the setup leads to PocketNT's own setting for an upright one. The file is not signed, so Windows may warn about it. The program's own windows are in Arabic.

### The buttons

![What each button does](images/2-buttons-en.png)

They stay when a program fills the screen. The arrow puts them away and the small handle brings them back. A long press on ☰ opens WindowKeeper's settings.

### The camera

![No button under the camera](images/3-camera-en.png)

The black bar is there on an upright screen only, and no window reaches it. Its height can be set.

### The clock

![The clock beside the camera](images/5-clock-en.png)

Off at first. PocketNT's taskbar has no way to turn its own clock off, so WindowKeeper covers it with the taskbar's colour; a tap there still opens the notifications.

### The settings

![Any size you like](images/4-settings-en.png)

They open from the `WindowKeeper` shortcut on the desktop or by a long press on ☰. From the top: the bar at the camera and its height, the clock and its side, the buttons and their size, and going on with work while the phone's screen is off. That last one plays silence so that Android does not stop Windows; it is experimental and uses more battery.

WindowKeeper also puts windows back that go over the edge of the screen, also after the phone is turned.

Tried on Windows 11 ARM64 in PocketNT 0.2.10 on one phone only.

### Building

`build.ps1` makes the setup file with the C# compiler that is part of Windows; nothing else is needed. The version is at the top of `WindowKeeper.cs`.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
