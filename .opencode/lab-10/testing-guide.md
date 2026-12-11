# Руководство по тестированию лабораторной работы №10

**Тема:** Разработка интерактивного 2D-приложения в Unity  
**Проект:** `Lab10/`  
**Unity Editor:** `6000.0.85f2` (проверено на этой версии)  
**Сцена:** `Assets/Scenes/MainScene.unity`

## 1. Что реализовано

- 2D-сцена с камерой, игроком, преследователем и стенами.
- `Player` (квадрат, голубой): движение WASD/стрелками, вращение Q/E, ускорение Shift, пульсация (анимация).
- `Enemy` (круг, оранжевый): автоматически следует за игроком.
- Физика: `Rigidbody2D` + коллайдеры у объектов, стены/препятствие для столкновений.
- Система ввода: `Active Input Handling = Both`.

## 2. Открытие проекта

1. Запустить Unity Hub.
2. Нажать `Add` / `Open` и выбрать папку репозитория: `Lab10/`.
3. Открыть проект версией Unity **6000.0.85f2** (или совместимой 6000.0.x).
4. После открытия загрузить сцену `Assets/Scenes/MainScene.unity` (двойной клик в Project).

> Если Unity предложит обновить версию/пакеты — для проверки можно оставить как есть.

## 3. Быстрая проверка настроек (перед Play)

### 3.1. Input Handling
`Edit → Project Settings → Player → Other Settings → Active Input Handling` должно быть **`Both`**.

В проекте уже выставлено: `ProjectSettings/ProjectSettings.asset` → `activeInputHandler: 2`.

### 3.2. Объекты на сцене
В `Hierarchy` должны быть:
- `Main Camera`
- `Player`
- `Enemy`
- `WallTop`, `WallBottom`, `WallLeft`, `WallRight`, `Obstacle`

### 3.3. Компоненты Player
Выбрать `Player` в Hierarchy и проверить в Inspector:
- `Transform`
- `Sprite Renderer`
- `Rigidbody 2D` (Gravity Scale = 0, Freeze Rotation Z включён)
- `Box Collider 2D`
- `Player Controller (Script)` с полями `Move Speed = 5`, `Rotate Speed = 180`
- `Animator` (Controller = `PlayerAnimator`)

### 3.4. Компоненты Enemy
Выбрать `Enemy`:
- `Sprite Renderer`
- `Rigidbody 2D` (Kinematic)
- `Circle Collider 2D`
- `Follower (Script)` с `Target = Player`, `Speed = 2.5`

## 4. Запуск

1. Нажать кнопку **Play (▶)** в верхней части редактора Unity.
2. Кликнуть мышью в окно `Game`, чтобы фокус ввода попал в игру.

## 5. Сценарии проверки

### Сценарий 1. Базовое движение (методичка)
- Нажимать `W/A/S/D` или стрелки.
- **Ожидается:** синий квадрат `Player` плавно движется по сцене по осям X/Y.

### Сценарий 2. Вращение (методичка)
- Нажать и удерживать `Q`.
- Нажать и удерживать `E`.
- **Ожидается:** `Player` вращается вокруг оси Z в противоположные стороны.

### Сценарий 3. Анимация Pulse (методичка)
- Ничего не нажимать после запуска.
- **Ожидается:** `Player` периодически «пульсирует» (масштаб увеличивается примерно до 1.5 и возвращается к 1).

### Сценарий 4. Ускорение Shift (Задание 1)
- Двигать `Player` клавишами WASD.
- Зажать `Left Shift` и продолжить движение.
- **Ожидается:** скорость движения заметно возрастает (в 2 раза).

### Сценарий 5. Преследователь (Задание 2)
- Увести `Player` в сторону от оранжевого круга `Enemy`.
- **Ожидается:** `Enemy` автоматически движется к текущей позиции `Player` (используется `Vector2.MoveTowards`).

### Сценарий 6. Физика и столкновения (Задание 3)
- Двигать `Player` в стены по краям сцены или в объект `Obstacle`.
- Попробовать наехать на `Enemy`.
- **Ожидается:** `Player` не проходит сквозь стены/препятствие (работают коллайдеры). Движение игрока реализовано через `Rigidbody2D.linearVelocity` (Unity 6 эквивалент `rb.velocity` из методички).

## 6. Проверка компиляции скриптов (CLI, для отчёта)

В среде, где установлен Unity Editor, можно проверить компиляцию без GUI:

```bash
~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity -batchmode -nographics \
  -projectPath /home/masqueradis/ssp/Lab10 \
  -quit -logFile - 
```

Ожидаемый результат:
- код завершения `0`
- в логе есть `Exiting batchmode successfully now!`
- нет строк `error CS` / `Scripts have compiler errors`

Фактический результат на момент выполнения лабы: **exit code 0**, `Exiting batchmode successfully now!`, ошибок компиляции нет (см. `.opencode/lab-10/session-01.md`).

## 7. Если что-то не работает

| Проблема | Что проверить |
|---|---|
| Управление не реагирует | Кликнуть в окно Game; проверить `Active Input Handling = Both`; перезапустить Unity |
| Ошибка `InvalidOperationException` про Input | `Edit → Project Settings → Player → Other Settings → Active Input Handling = Both`, затем перезапуск Unity |
| Player проходит сквозь стены | У `Player` должен быть `Rigidbody2D` + `BoxCollider2D2D`; у стен — `BoxCollider2D` |
| Enemy не двигается | У `Enemy` в компоненте `Follower` поле `Target` должно ссылаться на `Player` |
| Нет пульсации | У `Player` должен быть `Animator` с контроллером `PlayerAnimator` и клипом `Pulse` |
| Скрипт не прикрепился | Проверить Console на ошибки компиляции; убедиться, что имя класса совпадает с именем файла (`PlayerController`, `Follower`) |

## 8. Что показывать преподавателю

1. Открыть проект `Lab10/` и сцену `MainScene.unity`.
2. Показать в Inspector компоненты `Player` (скрипт, Rigidbody2D, Collider2D, Animator) и `Enemy` (Follower).
3. Показать `Project Settings → Active Input Handling = Both`.
4. Запустить Play и продемонстрировать: WASD/стрелки, Q/E, Shift (ускорение), пульсацию, преследование Enemy, столкновения со стенами.
5. Открыть скрипты `Assets/Scripts/PlayerController.cs` и `Assets/Scripts/Follower.cs` и кратко объяснить ключевые методы.
