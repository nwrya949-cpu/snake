# Snake Game | بازی مار

یک بازی مار ساده و ابتدایی با زبان C# و موتور Unity؛ ساخته‌شده برای یادگیری و تمرین برنامه‌نویسی بازی.

A simple beginner Snake game built with C# and the Unity engine, made for learning and practice.

## کنترل‌ها | Controls

| عمل | کلید / لمس |
|---|---|
| حرکت مار | کلیدهای جهت‌دار یا `W` `A` `S` `D` |
| حرکت در موبایل | کشیدن انگشت روی صفحه (Swipe) |
| توقف / ادامه | `P` یا `Esc` |
| شروع دوباره | `R`، یا لمس صفحه بعد از باخت/برد (Tap) |

| Action | Key / Touch |
|---|---|
| Move | Arrow keys or `W` `A` `S` `D` |
| Move on mobile | Swipe |
| Pause / resume | `P` or `Esc` |
| Restart | `R`, or tap after game over / win |

غذا را بخور تا مار بلندتر شود و امتیاز بگیری؛ به دیوار یا بدن خود مار برخورد نکنی. اگر تمام صفحه پر شود، برنده‌ای.

Eat the food to grow and score points. Avoid the walls and your own body. Fill the whole board to win.

## اجرا | How to run

1. پروژه را با **Unity 2022.1.22f1** باز کن (نسخه‌ای که پروژه با آن ساخته شده است).
2. صحنهٔ `Assets/Scenes/SampleScene.unity` را باز کن.
3. دکمهٔ Play را بزن.

1. Open the project with **Unity 2022.1.22f1** (the version this project was created with).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press Play.

## ساختار پروژه | Project structure

```
Assets/
  Scenes/
    SampleScene.unity   صحنهٔ اصلی بازی
  scripts/
    SnakeGame.cs        منطق کامل بازی (حرکت، غذا، امتیاز، ورودی و نمایش)
Packages/               پکیج‌های Unity
ProjectSettings/        تنظیمات پروژه
```

تمام رابط کاربری بازی (مار، غذا، امتیاز و متن‌ها) در زمان اجرا با کد ساخته می‌شود و نیازی به Prefab یا پکیج اضافه نیست. اندازهٔ خانه‌ها، سرعت حرکت و رنگ‌ها از Inspector روی آبجکت `SnakeGame` قابل تنظیم‌اند.

The whole UI (snake, food, score and texts) is built in code at runtime — no prefabs or extra packages needed. Cell size, move speed and colors can be adjusted in the Inspector on the `SnakeGame` object.
