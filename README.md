# Symphony of Pharloom

Мод для Hollow Knight: Silksong. Атриум с пятью симфониями (бои с боссами подряд), Зал богов со статуями, вериги и окно снаряжения.

[English below](#english)

## Установка

1. Поставь BepInEx 5 для Hollow Knight: Silksong.
2. Скачай мод со страницы [Releases](../../releases), последнюю версию.
3. Если мод уже стоял, удали его старый файл или папку из `BepInEx\plugins`.
4. Положи скачанный `.dll` в `Hollow Knight Silksong\BepInEx\plugins\Symphony` (папку создай сам). Если скачал архив, положи в `plugins` папку `Symphony` из него.

Мод собран на игре 1.1.33502. Боссам DLC нужна версия игры, в которой они есть.

**Сделай копию сейва перед первым запуском.** Уровень иглы, маски, катушка и навыки из окна снаряжения пишутся в сейв.

## Как попасть в Атриум

- Нажми `F6` в любом месте.
- Или сыграй около двух секунд на Иголине перед зеркалом в доме Хорнет в Звонвилле. Комната с зеркалом справа.

## Управление

| Клавиша | Что делает |
| --- | --- |
| `F6` | войти в Атриум; выйти из Атриума, боя или симфонии |
| `B` | окно снаряжения и вериг |
| `↑` | войти в дверь, начать бой у статуи, сесть на скамейку |

Из Атриума можно выйти и пешком: зайди в красный свет слева внизу.

Подсказок на экране нет: подойди к двери, статуе или скамейке и нажми `↑`.

Клавишу выхода можно сменить или выключить для боёв: окно снаряжения, страница «Выход». Остальные настройки, в том числе язык, лежат в `BepInEx\config\sova.symphony.loader.cfg`.

У мода Gods of Pharloom клавиши `F6` и `B` тоже заняты. Выключи его или смени клавиши.

## Сложности у статуй

- **Сонастроенный:** обычный бой.
- **Вознесшийся:** двойной урон по Хорнет.
- **Светозарный:** любой удар смертелен.

## Нашёл баг

Открой [Issues](../../issues), напиши, что случилось, и приложи `BepInEx\LogOutput.log`. Забери файл до следующего запуска игры: он перезаписывается.

## Сборка из исходников

Код лежит в папке `Loader`. Нужны .NET SDK 8, игра и BepInEx 5.

1. Картинки и комнаты мода в репозиторий не входят. Открой `SymphonyLoader.dll` из релиза в ILSpy и сохрани в папку `Loader` все ресурсы с именами `symphony_...`. Без них код собирается, но комнат и картинок мода не будет.
2. Выполни `dotnet build Loader -c Release "-p:GameDir=<папка игры>"`.

## Благодарности

Часть кода боёв взята из мода Gods of Pharloom (Reinzer, лицензия MIT). Текст лицензии: файл `LICENSE-GodsOfPharloom.txt`.

---

## English

A mod for Hollow Knight: Silksong. An Atrium with five symphonies (boss rushes), a Hall of Gods with boss statues, bindings and a gear window.

### Install

1. Install BepInEx 5 for Hollow Knight: Silksong.
2. Download the latest version from [Releases](../../releases).
3. If you had the mod before, delete its old file or folder from `BepInEx\plugins`.
4. Put the `.dll` into `Hollow Knight Silksong\BepInEx\plugins\Symphony` (create the folder). If you downloaded an archive, put its `Symphony` folder into `plugins`.

Built on game version 1.1.33502. DLC bosses need a game version that has them.

**Back up your save first.** Needle level, masks, silk spool and skills set in the gear window are written to your save.

### How to enter the Atrium

- Press `F6` anywhere.
- Or play the Needolin for about two seconds in front of the mirror in Hornet's house in Bellhart. The mirror room is on the right.

### Controls

| Key | Action |
| --- | --- |
| `F6` | enter the Atrium; leave the Atrium, a fight or a symphony |
| `B` | gear and bindings window |
| `↑` | enter a door, start a fight at a statue, rest on a bench |

You can also leave the Atrium on foot: walk into the red light at the bottom left.

There are no hints on the screen: walk up to a door, statue or bench and press `↑`.

The leave key can be changed, or turned off for fights: gear window, page Exit. Other settings, including the language, are in `BepInEx\config\sova.symphony.loader.cfg`.

Gods of Pharloom also uses `F6` and `B`. Turn that mod off or change the keys.

### Statue difficulties

- **Attuned:** normal fight.
- **Ascended:** double damage to Hornet.
- **Radiant:** any hit kills.

### Bugs

Open [Issues](../../issues), say what happened and attach `BepInEx\LogOutput.log`. Copy it before you start the game again: it is overwritten.

### Build from source

The code is in the `Loader` folder. You need .NET SDK 8, the game and BepInEx 5.

1. The mod's pictures and rooms are not in the repository. Open `SymphonyLoader.dll` from the release in ILSpy and save all resources named `symphony_...` into `Loader`. The code builds without them, but the mod will have no rooms or pictures.
2. Run `dotnet build Loader -c Release "-p:GameDir=<game folder>"`.

### Credits

Part of the fight code comes from Gods of Pharloom (Reinzer, MIT license). License text: file `LICENSE-GodsOfPharloom.txt`.
