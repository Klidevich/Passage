# Passazh · 0.8.1 Beta

**English** · [Русский](#пассаж--081-beta)

Passazh is a custom single-player map for SPT based on a real Soviet-era building that once housed an industrial kitchen. The map ID in files and logs is `passazh`.

**Required dependency — [Tushonka Mapping SDK 1.9.3](https://github.com/ReplayDEVYT/TushonkaMappingSDK/tree/1.9.3).** To play, install CustomMapLoader from the SDK release. To build the map yourself, you’ll need the SDK’s Unity project. The map and loader are distributed separately.

[Releases](https://github.com/Klidevich/Passazh/releases) · [Report a bug](https://github.com/Klidevich/Passazh/issues/new) · [Build from source](BUILD.md)

> **0.8.1 Beta** · In two solo runs per version with Engine Fixes 0.33.3 enabled and bots disabled, average FPS rose from 85.73 in 0.8.0 to 95.48 (+11.4%). The 99th percentile frame time fell from 17.64 to 15.15 ms. Results vary by system and raid.

## Before you start

| Component | What you need for testing |
|---|---|
| Platform | Windows x64 and a separate local installation of SPT **4.1.6** |
| Loader | CustomMapLoader from the Tushonka Mapping SDK release |
| Map | `Passazh-0.8.1-beta.zip` from Releases or your own build |
| Profile | A separate test PMC. Back up your profile before installing the map. |

Launch SPT as usual. This beta targets solo play on SPT 4.1.6. Fika and other SPT versions are untested.

## Installation

1. Open your SPT root folder. It contains `EscapeFromTarkov.exe`, `BepInEx` and `SPT_Runtime`.
2. Download [CustomMapLoader.zip](https://github.com/ReplayDEVYT/TushonkaMappingSDK/releases/download/1.9.3/CustomMapLoader.zip). Follow the [SDK instructions](https://github.com/ReplayDEVYT/TushonkaMappingSDK/tree/1.9.3) to install both the client and server components. If you already have the required version, check that both components are installed.
3. Download [Passazh-0.8.1-beta.zip](https://github.com/Klidevich/Passazh/releases/download/v0.8.1-beta/Passazh-0.8.1-beta.zip) or [build it from source](BUILD.md). GitHub’s automatic source archives do not include a playable build.
4. Close the game and server. Extract both `BepInEx` and `SPT_Runtime` into your SPT root. When upgrading, replace the existing map files and check that `SPT_Runtime/user/mods/PassazhLoot/PassazhLoot.dll` is present.
5. The optional `Passazh` folder in the same ZIP contains the site and basement plans, the installation manifest and checksums. You can keep it outside SPT.

**To uninstall**, close the game and server. Remove only the Passazh files listed in the matching `Passazh/files.json` manifest, including `PassazhLoot.dll` for the beta. Keep the shared CustomMapLoader folders.

## First raid

### Site overview

Your PMC starts in the visitor car park at **B6**. Stairwells **S1–S7** have the same labels on both plans. Click either plan to open the full-size JPG.

[![Passazh site with the PMC spawn, four extracts and stairs S1–S7](docs/Passazh-Overview.jpg)](docs/Passazh-Overview.jpg)

### Basement plan

[![Basement rooms, stairwells S1–S7 and passages 41–46](docs/Passazh-Basement.jpg)](docs/Passazh-Basement.jpg)

### Extraction points

The three on-foot extracts take **8 seconds** each. The vehicle extract seats up to four players.

| Extraction point | Where to look | What to test |
|---|---|---|
| West Square (Западный сквер) | **A5** · South of the fountain | Take the short route from spawn and check the extraction countdown. |
| East Street (Восточная улица) | **F3** · East of the arcade | Go through the service yard and make your way around the vehicles. |
| Behind the Factory (За фабрикой) | **C1** · North fence behind storage | Take the long route through the workshop and check that you keep your loot after extraction. |
| Service Road V-Ex / Служебный выезд (авто) | **A2** · West end of the service road | Bring 5,000 roubles and allow 60 seconds for departure. |

### Loot, sound and bots

Water always spawns by the cart. Other loot varies from raid to raid.

The map has **580 possible loose loot spawns**, including 16 in the basement marked room. Check the shelves, plates and notebook. The door remains unlocked during testing. The included server mod assembles weapons and registers the room key.

There are **150 possible search locations**. Each raid uses 73 fixed locations plus 18–32 selected by area. Look for PCs, bags, safes, toolboxes and six searchable bodies. Body bags and the seated guest are scenery.

Compare footsteps or a shot in a corridor, across a door and on the next floor. Try the same door open and closed. The build includes the acoustic map and needs no additional sound mod.

With AI set to As Online, Passazh schedules 4–8 PMCs at the start and eight Scav waves over the hour. The map has 35 PMC bot starts and 40 Scav starts. Check character lighting as a bot moves indoors. Outdoor ambience is 3 dB quieter and the basement muffles precipitation.

The map now checks which objects and shadows are visible from each area. When you climb the basement stairs, look for objects appearing late or shadows disappearing near the landings.

## Tester checklist

- [ ] **Start a second raid.** Load into the map, leave the raid and load in again without restarting the client. If anything fails, note exactly when it happened.
- [ ] **Doors and stairs.** Open and close doors from both sides. Walk through with your gear on. Check stairs, corners, low ceilings and the spaces under staircases. Note any spots where you get stuck.
- [ ] **Visuals.** Watch for details popping into view, flickering, textures sliding as you move and overexposed hands or weapons.
- [ ] **Lighting and sound.** Compare the courtyard, an enclosed room and the basement. Check what changes when you walk through a doorway. If possible, try again at night and in the rain. Listen for sounds from other floors and sudden changes in volume.
- [ ] **Bots.** Enable bots for your second raid. Check whether they can move around cover and climb stairs. Watch for shots through solid walls. Note the location and direction of fire.
- [ ] **Loot and extraction.** Pick up an item, extract and find it in your inventory after the raid. If possible, try each available extraction point in a separate raid.

## What still needs testing

FPS may drop on the roof and in dark rooms. We still need to investigate occasional reports of players getting stuck and check how weather affects the visibility of details. The map also needs testing on an independent SPT installation.

## Troubleshooting

| Symptom | What to check first |
|---|---|
| The map is missing from the menu | Check the CustomMapLoader server DLL, the four JSON files in `maps/passazh` and the server startup log. |
| Loading stalls | Check your SPT and loader versions, both map `.bundle` files and the `.audiobakedata` file. Make sure extraction didn’t create an extra folder level. |
| Models or materials are missing | Check for all eight files in `BepInEx/plugins/Passage`. Search `BepInEx/LogOutput.log` for `Passage Runtime`, `Passazh ready` and `Passazh local objects loaded`. Look for errors near those lines. |
| The issue only occurs with bots | Repeat the route without bots. Include your AI mods and versions, bot count, time of day and weather in the report. |

## How to report a bug

[Open an issue](https://github.com/Klidevich/Passazh/issues/new) for each reproducible problem. A useful title might be “Second floor, club bar — floor flickers when I step left.” Attach a screenshot and describe what went wrong. For general feedback, list the routes you tested.

For loading errors, attach `BepInEx/LogOutput.log`.

## For developers

The [build guide](BUILD.md) covers scene setup and packaging. This project uses [Tushonka Mapping SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK) by [mizmii](https://github.com/ReplayDEVYT). The SDK license is included in [Data/SDK-LICENSE](Data/SDK-LICENSE). Passazh is an independent community map for SPT.

## Credits

- **[mizmii](https://github.com/ReplayDEVYT)** ([Tushonka Mapping SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK)) — You’re the reason I started making a custom map in the first place.
- **[chazut](https://github.com/Chazut)** ([COMET](https://github.com/Chazut/COMET)) — Thanks for your guidance and all our conversations.
- **[ODT](https://github.com/odt1)** ([Engine Fixes](https://github.com/odt1/SPT-EngineFixes)) — You’re the best, bro!
- **[fums](https://github.com/MrFums)** ([Satellite](https://github.com/MrFums/Satellite)) — Your work inspires me.

---

# Пассаж · 0.8.1 Beta

[English](#passazh--081-beta) · **Русский**

Пользовательская локация для одиночной игры в SPT. За основу взято реальное советское здание — бывшая фабрика-кухня. Идентификатор карты в файлах и журналах — `passazh`.

**Обязательная зависимость — [Tushonka Mapping SDK 1.9.3](https://github.com/ReplayDEVYT/TushonkaMappingSDK/tree/1.9.3).** Для игры установите CustomMapLoader из релиза SDK. Для самостоятельной сборки нужен Unity-проект SDK. Карта распространяется отдельно от загрузчика.

[Все версии](https://github.com/Klidevich/Passazh/releases) · [Сообщить об ошибке](https://github.com/Klidevich/Passazh/issues/new) · [Собрать из исходников](BUILD.md)

> **0.8.1 Beta** · За два прохода на каждой версии с Engine Fixes 0.33.3 и без ботов средний FPS вырос с 85,73 в 0.8.0 до 95,48 (+11,4%). Время кадра на 99-м процентиле снизилось с 17,64 до 15,15 мс. Результат зависит от системы и условий рейда.

## Перед первым запуском

| Компонент | Для тестирования |
|---|---|
| Платформа | Windows x64, отдельная локальная установка SPT **4.1.6** |
| Загрузчик | CustomMapLoader из релиза Tushonka Mapping SDK |
| Карта | `Passazh-0.8.1-beta.zip` из раздела Releases или собственной сборки |
| Профиль | Отдельный тестовый ЧВК. Сохраните резервную копию профиля до установки |

Запускайте SPT как обычно. Бета рассчитана на одиночную игру в SPT 4.1.6. Совместимость с Fika и другими версиями SPT не проверена.

## Установка

1. Откройте корневой каталог SPT, в котором находятся `EscapeFromTarkov.exe`, `BepInEx` и `SPT_Runtime`.
2. Скачайте [CustomMapLoader.zip](https://github.com/ReplayDEVYT/TushonkaMappingSDK/releases/download/1.9.3/CustomMapLoader.zip). Установите клиентскую и серверную части загрузчика согласно [инструкции SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK/tree/1.9.3). Если нужная версия уже установлена, убедитесь, что установлены обе части загрузчика.
3. Скачайте [Passazh-0.8.1-beta.zip](https://github.com/Klidevich/Passazh/releases/download/v0.8.1-beta/Passazh-0.8.1-beta.zip) или [соберите карту из исходников](BUILD.md). Автоматические архивы GitHub с пометкой Source code не содержат готовой карты.
4. Закройте игру и сервер. Распакуйте обе папки `BepInEx` и `SPT_Runtime` в корень SPT. При обновлении замените файлы карты и проверьте наличие `SPT_Runtime/user/mods/PassazhLoot/PassazhLoot.dll`.
5. В папке `Passazh` того же архива лежат общий план, план подвала, список файлов мода и контрольные суммы. Эту папку можно сохранить отдельно от SPT.

**Для удаления** закройте игру и сервер. Удалите только файлы Пассажа из списка `Passazh/files.json` соответствующей версии, включая `PassazhLoot.dll` для беты. Сохраните общие папки CustomMapLoader.

## Первый рейд

### Общий план

Старт ЧВК на парковке в секторе **B6**. На обоих планах лестницы обозначены одинаково, от **S1** до **S7**. Нажмите на схему, чтобы открыть JPG в полном размере.

[![Пассаж. Старт ЧВК, четыре выхода и лестницы S1–S7](docs/Passazh-Overview.jpg)](docs/Passazh-Overview.jpg)

### План подвала

[![Подвал. Помещения, лестницы S1–S7 и переходы 41–46](docs/Passazh-Basement.jpg)](docs/Passazh-Basement.jpg)

### Выходы

На каждом из трёх пеших выходов отсчёт занимает **8 секунд**. В машине четыре места.

| Выход | Где искать | Что проверить |
|---|---|---|
| Западный сквер (West Square) | **A5** · Южнее фонтана | Быстрый маршрут со старта и обратный отсчёт |
| Восточная улица (East Street) | **F3** · К востоку от торговой галереи | Путь через хозяйственную зону, обход машин |
| За фабрикой (Behind the Factory) | **C1** · У северного забора за складом | Длинный маршрут с заходом в мастерскую и сохранением добычи |
| Служебный выезд (авто) / Service Road V-Ex | **A2** · Западный конец служебной дороги | Для отъезда понадобятся 5 000 рублей и 60 секунд. |

### Лут, звук и боты

У тележки всегда появляется бутылка воды. Остальная добыча меняется от рейда к рейду.

На карте **580 возможных точек россыпи**, в том числе 16 в подвальной меченой комнате. Проверьте полки, места у тарелок и блокнот. На время тестирования вход свободный. Для собранного оружия и регистрации ключа установите вместе с картой серверный мод `PassazhLoot.dll` из архива.

Для обыска предусмотрено **150 мест**. В каждом рейде доступны 73 постоянных места и ещё 18–32 случайных по зонам. Обыскивать можно компьютеры, сумки, сейфы, инструментальные ящики и шесть тел. Мешки с телами и гость за столом остаются декорациями.

Сравните шаги или выстрел в коридоре, за дверью и этажом выше. Проверьте одну и ту же дверь в открытом и закрытом положении. Акустика входит в сборку. Дополнительный звуковой мод не требуется.

При настройке «Как в онлайне» на старт запланировано 4–8 ЧВК, а на часовой рейд — восемь волн Диких. Для ботов ЧВК предусмотрено 35 стартов, для Диких — 40. Обратите внимание, как меняется освещение бота при входе в здание. Уличный фон стал тише на 3 дБ, а в подвале сильнее приглушён звук осадков.

Карта отдельно проверяет видимость объектов и теней из разных участков. При подъёме из подвала обратите внимание, не появляются ли предметы с задержкой и не пропадают ли тени у лестничных площадок.

## Чек-лист тестера

- [ ] **Запуск и повторный рейд.** Загрузиться, выйти, заново открыть карту без перезапуска клиента. Записать, на каком этапе возникла ошибка, если она была.
- [ ] **Двери и лестницы.** Открывать и закрывать двери с двух сторон. Проверять проход с экипировкой, движение по лестницам, углы, низкие потолки и участки под маршами. Отметить места, где игрок застревает.

- [ ] **Изображение.** Отмечать резкое появление деталей, мерцание, плавающие текстуры, пересвет рук и оружия.
- [ ] **Свет и звук.** Сравнить двор, закрытую комнату и подвал, проверить переход через дверь. По возможности повторить ночью и в дождь. Отметить звуки соседнего этажа и резкие перепады громкости.
- [ ] **Боты.** Во втором рейде включить ботов. Проверять, обходят ли они укрытия, поднимаются ли по лестницам и не стреляют ли сквозь глухие стены. Записать место и направление выстрела.
- [ ] **Добыча и выход.** Подобрать предмет, эвакуироваться и найти его в инвентаре после рейда. По возможности проверить каждый доступный выход в отдельных рейдах.

## Что пока требует проверки

На крыше и в тёмных помещениях возможны просадки FPS. Редкие застревания и видимость деталей при разной погоде проверены частично. Нужна проверка на независимой установке.

## Если карта не запускается

| Симптом | Первая проверка |
|---|---|
| Карты нет в меню | Серверная DLL CustomMapLoader, папка `maps/passazh` с четырьмя JSON и журнал запуска сервера |
| Загрузка останавливается | Версия SPT и загрузчика, обе части карты `.bundle`, файл `.audiobakedata`, отсутствие двойной вложенности |
| Пропали модели или материалы | Наличие восьми файлов в `BepInEx/plugins/Passage`. В `BepInEx/LogOutput.log` искать `Passage Runtime`, `Passazh ready`, `Passazh local objects loaded` и ближайшую ошибку |
| Проблема только с ботами | Повторить маршрут без ботов, указать сборку ИИ, число ботов, время и погоду |

## Как прислать отчёт

[Открыть Issue](https://github.com/Klidevich/Passazh/issues/new). Одна воспроизводимая проблема — одна заявка. Хороший заголовок — «Второй этаж, бар клуба — при шаге влево мерцает пол». Для общего отзыва приложите список проверенных маршрутов. Приложите скриншот и опишите, что пошло не так.

Для ошибки загрузки приложите `BepInEx/LogOutput.log`.

## Для разработчиков

[Инструкция по сборке](BUILD.md) описывает подготовку сцены и сборку архива. В проекте используется [Tushonka Mapping SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK) от [mizmii](https://github.com/ReplayDEVYT). Условия распространения кода SDK сохранены в [Data/SDK-LICENSE](Data/SDK-LICENSE). Это независимая пользовательская карта для SPT.

## Credits

- **[mizmii](https://github.com/ReplayDEVYT)** ([Tushonka Mapping SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK)) — благодаря тебе я вообще начал делать кастомную карту.
- **[chazut](https://github.com/Chazut)** ([COMET](https://github.com/Chazut/COMET)) — спасибо за наставления и наши беседы.
- **[ODT](https://github.com/odt1)** ([Engine Fixes](https://github.com/odt1/SPT-EngineFixes)) — ты лучший, бро!
- **[fums](https://github.com/MrFums)** ([Satellite](https://github.com/MrFums/Satellite)) — я вдохновляюсь твоей работой.
