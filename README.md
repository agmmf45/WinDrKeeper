# WindowKeeper

<div dir="rtl">

أداة صغيرة لويندوز اللي يشتغل على الجوال داخل [PocketNT](https://github.com/everettjf/PocketNT). تشتغل معه مثل ما هو، بدون أي تعديل عليه.

## وش تسوي

- **أزرار مثل الأندرويد فوق شريط المهام:** الرجوع يرجّع صفحة ورا، والدائرة تطلّعكم لسطح المكتب، والمربع يعرض البرامج المفتوحة. وزر ☰ يفتح قائمة PocketNT (لوحة المفاتيح والماوس وغيرها).
- **الأزرار تبقى حتى مع ملء الشاشة:** السهم اللي على اليمين يخفيها، والمقبض الصغير تحت يرجّعها.
- **تقفل مكان الكاميرا:** خط أسود فوق على عرض الشاشة ما يوصله أي برنامج، والبرامج تبدأ من تحته. يطلع والجوال واقف بس.
- **ترجّع النوافذ:** النافذة اللي تطلع عن حافة الشاشة ترجع داخلها، وكذلك بعد لف الجوال.
- **تكمّل والشاشة مطفأة:** تشغّل صوت صامت عشان ما يوقف أندرويد الشغل. تجريبية، وتنطفي من الإعدادات.

## التثبيت والتحديث

1. نزّلوا `WindowKeeper-Setup.exe` من [صفحة الإصدارات](../../releases/latest).
2. افتحوه واضغطوا "تثبيت".
3. إذا كانت الشاشة بالعرض، يطلع لكم زر "فتح القائمة". منها: العرض، ثم اتجاه سطح المكتب، ثم عمودي، ثم تطبيق. هذا الخيار من PocketNT نفسه، وما يقدر برنامج داخل ويندوز يغيّره عنكم.

التحديث بنفس الطريقة: افتحوا ملف النسخة الجديدة واضغطوا "تحديث"، والإعدادات تبقى مثل ما هي.

الملف ما عليه توقيع رقمي، فممكن ويندوز يحذّركم أول مرة تفتحونه.

## الإعدادات والإزالة

افتحوا `WindowKeeper` من سطح المكتب. منها تشغّلون أو تطفّون كل ميزة، و"أعرض" و"أنحف" تغيّر ارتفاع خط الكاميرا عشر نقاط كل مرة.

الإزالة من قائمة البرامج المثبّتة في إعدادات ويندوز.

</div>

## In English

A small add-on for Windows running on a phone in [PocketNT](https://github.com/everettjf/PocketNT). It works with PocketNT as it is.

- Android's three buttons above the taskbar: back (Alt+Left), home (the desktop) and the open windows, and one for PocketNT's own menu. They stay when a program fills the screen; the arrow puts them away and the small handle brings them back.
- Keeps a black bar at the phone's camera that no window reaches (upright screen only; its height can be set).
- Puts windows back that go over the edge of the screen, also after the phone is turned.
- Plays silence so that Android lets work go on with the screen off (experimental, can be turned off).

Get `WindowKeeper-Setup.exe` from the [latest release](../../releases/latest) and open it. It installs for the current user, and updates what is there while keeping the settings. If the desktop lies on its side, the setup leads to PocketNT's own setting for an upright one. The file is not signed, so Windows may warn about it. The program's own windows are in Arabic.

Tried on Windows 11 ARM64 in PocketNT 0.2.10 on one phone only.

### Building

`build.ps1` makes the setup file with the C# compiler that is part of Windows; nothing else is needed. The version is at the top of `WindowKeeper.cs`.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
