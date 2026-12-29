# WinDrKeeper

[بالعربي](#بالعربي)

![Android buttons for Windows on your phone](images/1-cover.png)

An add-on for Windows running on a phone in [PocketNT](https://github.com/everettjf/PocketNT). It adds Android's buttons, keeps programs clear of the camera, and keeps windows on the screen. PocketNT itself stays as it is.

**[Download WinDrKeeper-Setup.exe](../../releases/latest)**

## Install and update

![One file, one tap](images/5-setup.png)

Open the file inside Windows on the phone and choose **Install**. It installs for the current user, starts with Windows, and keeps your settings when you update. The file is not signed, so Windows may warn about it.

**From 1.5.2 on it updates by itself.** Once a day it looks here for a newer release, takes it and goes on with your settings; the buttons are gone for a moment. It accepts only files signed with the key of this project. You can turn this off, or look right away, in the settings under **Screen**. Nothing more stays in memory for it: a second copy looks and ends. Older versions cannot do this yet, so update once by hand.

If the desktop lies on its side, the setup shows the PocketNT setting that turns it upright.

**Coming from WindowKeeper?** This is the same tool under a new name, and 1.5.2 follows WindowKeeper 1.5.1. The setup takes over your settings and removes WindowKeeper.

## The buttons

![What each button does](images/2-buttons.png)

They stay when a program fills the screen. The arrow puts them away, and the small handle brings them back.

- **Menu** offers PocketNT's settings or WinDrKeeper's.
- **Rotate** shows how to have the screen turn with the phone, and how to lock it. Without this button there is a gear in its place, which opens the settings.
- **Start** is there when the row replaces the taskbar. A long press opens a menu with notifications, File Explorer, Task Manager and Run.
- **Sideways video:** when a program fills the screen on its side, the row goes away by itself and comes back after it.
- **Taps you can see:** a button lights up when you press it, and a small circle shows where a finger tapped anywhere else.

## The camera

![Nothing hides under the camera](images/3-camera.png)

The bar is there on an upright screen only. Its height can be set. Time and date can be on one side of the camera, Wi-Fi and battery on the other. PocketNT does not tell Windows how strong the signal is, so the Wi-Fi sign only shows whether there is a connection.

## The settings

![See every change live](images/4-settings.png)

They open from the menu button in the row, or from the `WinDrKeeper` shortcut on the desktop. On a screen on its side the picture and the switches are beside each other.

**Keep working, screen off** plays silence so that Android does not stop Windows. It is experimental and uses more battery.

WinDrKeeper also brings back windows that go over the edge of the screen. When the phone is turned they come to the middle, and when it is turned back each one gets its place and size again.

## Turning and locking the screen

PocketNT does this, and no program inside Windows can do it for you. In PocketNT's menu open **Display**, choose one of these under **How the desktop lies**, then **Apply**:

| Choice | What happens |
|---|---|
| As the phone is held | The screen turns with the phone |
| Landscape | Locked on its side |
| Portrait | Locked upright |

For one program, such as a video, open it and choose **Window of its own** in PocketNT's menu. Android's own rotation lock works there.

## Building

`build.ps1` makes the setup file with the C# compiler that is part of Windows. Nothing else is needed.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The version is at the top of `WinDrKeeper.cs`, the windows are in `Interface.cs`, and updating is in `Update.cs`. `tools/sign.ps1` signs a setup file for a release. If you publish a build of your own, make a key of your own with it and change the address and the key in `Update.cs`. The pictures here come from the program's own drawing code: `tools/shots.ps1`, then `tools/pictures.py`. The phone around them and the programs in them are drawn.

## License

[GPL-3.0](LICENSE), like PocketNT.

---

## بالعربي

<div dir="rtl">

أداة صغيرة لويندوز اللي يشتغل على الجوال داخل PocketNT. تضيف أزرار أندرويد (رجوع، الرئيسية، البرامج المفتوحة)، وتقفل مكان الكاميرا بخط أسود، وترجّع أي نافذة تطلع عن الشاشة. واجهتها بالإنجليزي.

**التثبيت:** نزّلوا `WinDrKeeper-Setup.exe` من [صفحة الإصدارات](../../releases/latest)، وافتحوه داخل ويندوز اللي على الجوال، واضغطوا **Install**. الملف ما عليه توقيع رقمي، فممكن ويندوز يحذّركم.

**عندكم WindowKeeper؟** هذي نفس الأداة باسم جديد، و1.5.2 تكمل بعد WindowKeeper 1.5.1. التثبيت ينقل إعداداتكم ويشيل القديمة.

**التحديث:** من 1.5.2 وطالع تحدّث نفسها. تشيّك مرة في اليوم، وإذا نزل إصدار جديد تاخذه وتبقى إعداداتكم. وتقدرون توقفونه أو تشيّكون الحين من صفحة **Screen** في الإعدادات. اللي عنده نسخة أقدم يحدّث مرة وحدة بيده.

**الإعدادات:** من زر القائمة في صف الأزرار، أو من اختصار `WinDrKeeper` على سطح المكتب. الصورة اللي فوق تتغير معكم مباشرة.

**قلب الشاشة:** من قائمة PocketNT افتحوا **العرض**، ومن **اتجاه سطح المكتب** اختاروا **حسب وضعية الهاتف** أو **أفقي** أو **عمودي**، ثم **تطبيق**.

</div>
