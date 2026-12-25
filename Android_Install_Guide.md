# NightmarePantheon для Hollow Knight (Team Spore Android) — сборка без ПК

В архиве уже есть готовый `.github/workflows/build.yml`. Собрать `NightmarePantheon.dll` можно прямо с телефона за пару минут:

## Шаг 1. Вытащи 5 файлов из своего APK
1. Открой **ZArchiver** и найди свой APK Hollow Knight (Team Spore) — либо в «Загрузках», либо через резервную копию установленного приложения.
2. Нажми на APK → **Просмотр содержимого** (не устанавливай и не распаковывай всё).
3. Перейди в папку `assets/bin/Data/Managed/`.
4. Извлеки в отдельную папку на телефоне эти 5 файлов:
   - `Assembly-CSharp.dll`
   - `PlayMaker.dll`
   - `UnityEngine.dll`
   - `UnityEngine.CoreModule.dll`
   - `UnityEngine.Physics2DModule.dll`

## Шаг 2. Собери `NightmarePantheon.dll` через GitHub
1. Зайди на `github.com` в браузере телефона и создай **приватный** (Private) репозиторий.
2. Загрузи в него содержимое папки `NightmarePantheon_TeamSpore` (включая скрытую папку `.github/workflows/build.yml`).
3. Создай внутри репозитория папку `Refs` и загрузи туда 5 извлечённых `.dll`.
4. Перейди во вкладку **Actions** → выбери **Build NightmarePantheon (Android)** → нажми **Run workflow**.
5. Через ~30 секунд открой завершённый запуск и скачай архив **`NightmarePantheon-Android`** — внутри будет готовый `NightmarePantheon.dll`.

## Шаг 3. Установи мод на телефон
1. Распакуй `NightmarePantheon.dll`.
2. Перенеси его по пути:
   ```
   Android/data/com.TeamCherry.HollowKnight/files/Mods/NightmarePantheon/NightmarePantheon.dll
   ```
3. Запусти игру: в списке слева появится `NightmarePantheon : 1.1.0-android`, а в **Настройки → Моды** откроется меню сложности (`Torment` / `Abyss` / `Nightmare`).
