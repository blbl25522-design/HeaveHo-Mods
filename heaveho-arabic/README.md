# Heave Ho Arabic Translation

Translates Heave Ho (the first game, Steam version) into Arabic. Runs on BepInEx 5.

## What it does
- Translates all game text (195 strings): menus, options, trophies, credits, tutorial and score screens.
- Joins Arabic letters, lays text out right-to-left, and wraps long lines in the right order.
- Uses the Tahoma font that ships with Windows.
- Arabic replaces English: pick **English** in the language menu and it shows as "العربية". Other languages are unchanged.

## Install
1. Install BepInEx 5 (x64) into the game folder.
2. Put the `HeaveHoArabic` folder (`HeaveHoArabic.dll` + `ar.txt`) in `BepInEx\plugins\`.
3. Start the game and choose English under Options > Languages.

## Settings
`BepInEx\config\heaveho.arabic.cfg`:
- `Enabled`: turn the translation on or off.
- `FontNames`: fonts to use; the first one installed wins.
- `FontScale`: text size multiplier.
- `BoldTitles`: bold big titles.

## Editing the translation
Edit the text after `=` in `ar.txt` and restart the game. Keys missing from the file stay in English.
Some phrases are split around a button icon (`Menu_Title_Press` / `Menu_Title_ToStart`), so their halves are swapped on purpose.

## Uninstall
Delete `BepInEx\plugins\HeaveHoArabic`.

## Notes
- Text drawn inside images (game logo, world names) is not changed.
- Names in the credits stay in English.

## Build from source
```
GAME="D:/SteamLibrary/steamapps/common/Heave Ho" sh build.sh
```
Needs BepInEx 5 installed in the game folder.

Made with the help of AI (Claude). Contains no game files.

---

<div dir="rtl">

# تعريب Heave Ho

مود يعرّب لعبة Heave Ho (الجزء الأول، نسخة Steam). يعمل عبر BepInEx 5.

## ما يفعله المود
- يترجم كل نصوص اللعبة إلى العربية (195 نصاً)، ومنها القوائم والإعدادات والجوائز وفريق العمل والدرس التعليمي وشاشات النتائج.
- يصل الحروف العربية ببعضها، ويعرض النص من اليمين إلى اليسار، ويقسم الأسطر الطويلة بالترتيب الصحيح.
- يستخدم خط Tahoma الموجود في ويندوز.
- يحل العربية محل الإنجليزية. اختر **English** من قائمة اللغات وستظهر باسم "العربية". اللغات الأخرى تبقى كما هي.

## التثبيت
1. ثبّت BepInEx 5 (x64) في مجلد اللعبة.
2. ضع مجلد `HeaveHoArabic` (فيه `HeaveHoArabic.dll` و `ar.txt`) داخل `BepInEx\plugins\`.
3. شغّل اللعبة واختر English من الخيارات ← اللغات.

## الإعدادات
في الملف `BepInEx\config\heaveho.arabic.cfg`:
- `Enabled`: لتشغيل التعريب أو إيقافه.
- `FontNames`: أسماء الخطوط. يُستخدم أول خط موجود منها.
- `FontScale`: لتكبير الخط أو تصغيره.
- `BoldTitles`: لجعل العناوين الكبيرة عريضة.

## تعديل الترجمة
افتح `ar.txt` وعدّل النص بعد علامة `=`، ثم أعد تشغيل اللعبة. أي مفتاح غير موجود في الملف يبقى بالإنجليزية.
بعض العبارات تقسمها اللعبة حول أيقونة زر، مثل `Menu_Title_Press` و `Menu_Title_ToStart`، لذلك نصفاها مقلوبان في الملف عن قصد.

## الإزالة
احذف المجلد `BepInEx\plugins\HeaveHoArabic`.

## ملاحظات
- النصوص المرسومة داخل الصور، مثل شعار اللعبة وأسماء العوالم، لا تتغير.
- الأسماء في فريق العمل تبقى بالإنجليزية.

صُنع المود بمساعدة الذكاء الاصطناعي (Claude). المود لا يحتوي أي ملفات من اللعبة.

## البناء من الكود
```
GAME="D:/SteamLibrary/steamapps/common/Heave Ho" sh build.sh
```
يحتاج BepInEx 5 مثبتاً في مجلد اللعبة.

</div>
