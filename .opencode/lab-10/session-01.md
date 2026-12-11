# Сессия 01 — Лабораторная работа №10

**Дата:** 2026-12-11  
**Среда:** Unity 6000.0.85f2 (`~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity`), Unity Hub установлен, .NET SDK 10.0.115, Linux  
**Тема:** «Разработка интерактивного приложения в Unity»  
**Методичка:** `.opencode/lab-10/Lab10_Unity.docx`

## Поставленные задачи

1. Изучить методичку лабораторной работы №10.
2. Создать Unity 2D-проект в `Lab10/` (не перезаписывая существующие файлы других лаб).
3. Реализовать базовую часть: 2D-сцена, объект `Player` (квадрат), скрипт `PlayerController` с движением WASD/стрелками и вращением Q/E, анимация `Pulse`.
4. Выполнить задания 1–3 из методички:
   - ускорение на `LeftShift` (x2);
   - второй объект (`Enemy`, круг), который автоматически движется к игроку через `Vector2.MoveTowards`;
   - физика: `Rigidbody2D` + коллайдеры, движение игрока через `rb.linearVelocity` (эквивалент `rb.velocity` в Unity 6), столкновения.
5. Настроить `Active Input Handling = Both`.
6. Выполнить проверку компиляции (headless Unity batchmode) и зафиксировать вывод.
7. Подготовить `testing-guide.md` и ответы на контрольные вопросы.

## Выполненные работы

### 1. Проверка окружения

Команды:

```bash
which unityhub
dotnet --version
ls ~/Unity/Hub/Editor
```

Результат:
- Unity Hub: `/usr/bin/unityhub`
- .NET SDK: `10.0.115`
- Установленный редактор Unity: `6000.0.85f2`

### 2. Создание проекта

Команда:

```bash
mkdir -p /tmp/opencode
~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity -batchmode -quit -createProject /home/masqueradis/ssp/Lab10 -logFile /tmp/opencode/unity_create_lab10.log
echo "EXIT:$?"
```

Результат: `EXIT:0`, создан проект `Lab10/` со стандартной структурой (`Assets`, `Packages`, `ProjectSettings`, ...).

Создан `Lab10/.gitignore` (Unity-специфичный): `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`, генерируемые IDE-файлы.

### 3. Настройка Input System

В `Lab10/ProjectSettings/ProjectSettings.asset` параметр изменён:

- было: `activeInputHandler: 0`
- стало: `activeInputHandler: 2` (`Both` — поддержка и старого Input Manager, и нового Input System)

Это обеспечивает совместимость с `Input.GetAxis` и `Input.GetKey`, как требуется в методичке.

### 4. Написанный код

#### `Lab10/Assets/Scripts/PlayerController.cs`

- Наследуется от `MonoBehaviour`.
- Поля: `moveSpeed = 5f`, `rotateSpeed = 180f`.
- В `Start()` получает `Rigidbody2D`, отключает гравитацию (`gravityScale = 0`) и фиксирует вращение физикой (`freezeRotation = true`).
- В `Update()`:
  - читает `Input.GetAxis("Horizontal")` и `Input.GetAxis("Vertical")` (WASD/стрелки);
  - **Задание 1:** при зажатом `LeftShift` скорость умножается на 2;
  - **Задание 3:** движение задаётся через `rb.linearVelocity = movement * speed` (в Unity 6 это API-эквивалент `rb.velocity` из методички);
  - вращение по Z при `Q`/`E` через `transform.Rotate(0, 0, ±rotateSpeed * Time.deltaTime)`.

#### `Lab10/Assets/Scripts/Follower.cs`

- **Задание 2:** объект автоматически движется к цели.
- Поля: `target` (`Transform`), `speed = 2.5f`.
- В `Update()` использует `Vector2.MoveTowards(transform.position, target.position, speed * Time.deltaTime)`.

#### `Lab10/Assets/Editor/SceneSetup.cs` (editor-скрипт для воспроизводимой сборки сцены)

Скрипт создаёт сцену программно (запускается через `-executeMethod SceneSetup.Setup`):
- `Main Camera` (Orthographic, размер 5).
- `Player` (Sprite Square, голубой): `SpriteRenderer`, `Rigidbody2D` (gravity 0, freeze rotation, continuous collision), `BoxCollider2D`, `PlayerController`, `Animator` с клипом `Pulse`.
- `Enemy` (Sprite Circle, оранжевый): `SpriteRenderer`, `Rigidbody2D` (kinematic), `CircleCollider2D`, `Follower` с целью на `Player`.
- Стены/препятствие (`WallTop/Bottom/Left/Right`, `Obstacle`) с `BoxCollider2D` для демонстрации столкновений.
- Анимация `Pulse.anim` (Scale 1 → 1.5 → 1, loop) + `PlayerAnimator.controller`.
- Сцена сохраняется в `Assets/Scenes/MainScene.unity`, добавляется в Build Settings.

### 5. Генерация сцены и анимации

Команда:

```bash
~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity -batchmode -nographics \
  -projectPath /home/masqueradis/ssp/Lab10 \
  -executeMethod SceneSetup.Setup -quit \
  -logFile /tmp/opencode/unity_setup.log
echo "EXIT:$?"
```

Результат: `EXIT:0`.

Проверка лога:

```bash
grep -n "Scene setup complete\|error CS\|Exception" /tmp/opencode/unity_setup.log | tail -20
```

Фрагмент вывода:

```text
107:[Licensing::Module] Error: Access token is unavailable; failed to update
180:			LogAssemblyErrors (0ms)
349:			LogAssemblyErrors (0ms)
493:Scene setup complete.
505:Curl error 42: Callback aborted
```

`Scene setup complete.` подтверждает успешное выполнение. Ошибка лицензирования/token — особенность batchmode в данном окружении, на компиляцию/создание сцены не повлияла (exit code 0).

Созданные ассеты:
- `Assets/Scenes/MainScene.unity`
- `Assets/Animations/Pulse.anim`, `Assets/Animations/PlayerAnimator.controller`
- спрайты/текстуры для Player/Enemy/стен

### 6. Проверка компиляции (обязательная)

Команда:

```bash
~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity -batchmode -nographics \
  -projectPath /home/masqueradis/ssp/Lab10 \
  -quit -logFile /tmp/opencode/unity_compile.log
echo "EXIT:$?"
grep -n "error CS\|Scripts have compiler errors\|Compilation failed\|Exiting batchmode successfully" /tmp/opencode/unity_compile.log | tail -10
```

Результат:

```text
EXIT:0
357:Exiting batchmode successfully now!
```

Ошибок компиляции C# (`error CS`, `Scripts have compiler errors`) не обнаружено. Проект успешно открывается и компилируется в batchmode.

### 7. Проверка привязки скриптов к объектам сцены

Проверено по GUID в `.meta` и ссылкам в `MainScene.unity`:

- `PlayerController.cs.meta` → guid `f5b090e9a1071a0a3a7a501f61377554`, используется объектом `Player`.
- `Follower.cs.meta` → guid `b9dd31baa7e25e71b9ee18e59b4e3cba`, используется объектом `Enemy`.

Также подтверждено наличие объектов в сцене: `Main Camera`, `Player`, `Enemy`, `WallTop/Bottom/Left/Right`, `Obstacle`.

## Соответствие заданиям методички

| Требование | Статус | Где реализовано |
|---|---|---|
| 2D сцена, объект Square (Player) | Выполнено | `Assets/Scenes/MainScene.unity` |
| Скрипт `PlayerController : MonoBehaviour` | Выполнено | `Assets/Scripts/PlayerController.cs` |
| Движение WASD/стрелки (`GetAxis`) | Выполнено | `PlayerController.Update()` |
| Вращение Q/E вокруг Z | Выполнено | `PlayerController.Update()` |
| `Time.deltaTime` для плавности | Выполнено | движение и вращение |
| Параметры `moveSpeed`/`rotateSpeed` в Inspector | Выполнено | public-поля |
| Active Input Handling = Both | Выполнено | `ProjectSettings/ProjectSettings.asset` (`activeInputHandler: 2`) |
| Анимация Pulse (Scale) | Выполнено | `Assets/Animations/Pulse.anim`, Animator на `Player` |
| Задание 1: Shift ускорение x2 | Выполнено | `Input.GetKey(KeyCode.LeftShift)` |
| Задание 2: второй объект движется к игроку | Выполнено | `Assets/Scripts/Follower.cs`, `Vector2.MoveTowards` |
| Задание 3: Rigidbody2D + Collider2D | Выполнено | Player: `Rigidbody2D` + `BoxCollider2D`; Enemy: `Rigidbody2D` + `CircleCollider2D`; стены: `BoxCollider2D` |
| Задание 3: движение через `rb.velocity` | Выполнено (Unity 6 API) | `rb.linearVelocity = movement * speed` (в Unity 6000 поле `velocity` переименовано в `linearVelocity`) |

## Примечания

- Проект создан на Unity 6000.0.85f2 (установлен на машине), что новее LTS из примера в методичке, но полностью совместимо с заданием.
- В Unity 6 свойство `Rigidbody2D.velocity` переименовано в `Rigidbody2D.linearVelocity`; в коде использовано актуальное имя. По смыслу это то же самое требование из задания 3.
- Автоматическая графическая проверка Play-mode в batchmode не выполнялась (ограничение headless/окружения); компиляция скриптов и сборка сцены проверены успешно. Ручной Play-тест описан в `testing-guide.md`.
