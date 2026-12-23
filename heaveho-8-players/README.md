# Heave Ho 8 Players

A mod for Heave Ho (the first game) that raises local players from 4 to 8 in story and Versus, grows the finish zone with the player count, and unlocks every costume.

## Install
1. Install BepInEx 5 (win x64) into the game folder.
2. Copy `HeaveHo8Players.dll` to `Heave Ho\BepInEx\plugins\`.

## Settings
After the first launch, `BepInEx\config\heaveho.eightplayers.cfg` is created:
- `MaxPlayers`: 4 to 8, default 8.
- `ScaleFinishLine`: grow the finish zone (true or false).
- `UnlockAllCostumes`: show every costume in character select (true or false). Your save file is not changed.
- `VersusFreeCostume`: add a Costume arrow in Versus (true or false).

## What it does
- Adds 4 more players to the Rewired controller setup. The keyboard stays player 4.
- The character select screen shows 8 slots in two rows.
- Story runs made for 3-4 players accept up to 8.
- Every player gets a balloon at the finish, and the finish zone grows by (players / 4). With 8 players it is twice as wide and tall; it grows upward because players pile on top of each other.
- With more than 4 players the tutorial is skipped.
- Versus also takes 8 players (two rows of 4 on the team screen).
- Every costume is available in character select, even ones you haven't unlocked. Turning the setting off brings back your own unlocks.
- Versus gets a new **Costume** arrow under Team: each player picks any costume with left and right, and keeps it across rounds. The gloves keep the team colour.
- Minigames stay at 4 players.

## Uninstall
Delete `HeaveHo8Players.dll` from the `plugins` folder.

## Build from source
```
GAME="D:/SteamLibrary/steamapps/common/Heave Ho" sh build.sh
```
Needs BepInEx 5 installed in the game folder.

Made with the help of AI (Claude). Contains no game files.

---

<div dir="rtl">

# Heave Ho – 8 لاعبين

مود لـ Heave Ho (الجزء الأول) يرفع عدد اللاعبين المحليين من 4 إلى 8 في القصة و Versus، ويكبّر منطقة خط النهاية حسب عدد اللاعبين، ويفتح كل الأزياء.

## التثبيت
1. ثبّت BepInEx 5 (win x64) في مجلد اللعبة.
2. انسخ `HeaveHo8Players.dll` إلى `Heave Ho\BepInEx\plugins\`.

## الإعدادات
بعد أول تشغيل يُنشأ الملف `BepInEx\config\heaveho.eightplayers.cfg`:
- `MaxPlayers`: من 4 إلى 8، والافتراضي 8.
- `ScaleFinishLine`: تكبير منطقة النهاية (true أو false).
- `UnlockAllCostumes`: إظهار كل الأزياء في اختيار الشخصيات (true أو false). ملف حفظك لا يتغيّر.
- `VersusFreeCostume`: إضافة سهم «الزي» في Versus (true أو false).

## ماذا يفعل
- يضيف 4 لاعبين لنظام أذرع التحكم Rewired. الكيبورد يبقى اللاعب رقم 4.
- شاشة اختيار الشخصيات تعرض 8 خانات في صفين.
- مجموعات مراحل القصة لـ 3-4 لاعبين تقبل حتى 8 لاعبين.
- عند خط النهاية بالونات لكل اللاعبين، والمنطقة تكبر بنسبة (عدد اللاعبين ÷ 4). مع 8 لاعبين تصير الضعف عرضاً وارتفاعاً، والتكبير للأعلى لأن اللاعبين يتكدسون فوق بعض.
- وضع Versus يقبل 8 لاعبين أيضاً (صفين من 4 في شاشة الفرق).
- كل الأزياء متاحة في اختيار الشخصيات، حتى التي لم تفتحها. إذا أطفأت الإعداد ترجع أزياؤك المفتوحة فقط.
- في Versus سهم جديد اسمه **الزي** تحت الفريق: كل لاعب يختار أي زي بالأسهم يمين ويسار، ويبقى معه بين الجولات. القفازات تبقى بلون الفريق.
- الألعاب المصغّرة تبقى على 4 لاعبين.

## للإزالة
احذف `HeaveHo8Players.dll` من مجلد `plugins`.

صُنع بمساعدة Claude (ذكاء اصطناعي). لا يحتوي على أي ملفات من اللعبة.

## البناء من الكود
```
GAME="D:/SteamLibrary/steamapps/common/Heave Ho" sh build.sh
```
يحتاج BepInEx 5 مثبتاً في مجلد اللعبة.

</div>
