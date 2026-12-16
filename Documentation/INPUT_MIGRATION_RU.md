# Техническая заметка: переход на новый Input System

Из стека исключения видно, что исключение исходило из `StandaloneInputModule.ShouldActivateModule`, который вызывает legacy `BaseInput.GetButtonDown`. Поэтому исправление заменяет старый модуль UI на `InputSystemUIInputModule`.

Собственные обращения к legacy API в v0.4.3 были найдены в:
- `PlayerController.cs`: Escape, Mouse Button, Mouse X/Y, Horizontal/Vertical, Shift, Jump.
- `PlayerInteractor.cs`: клавиша E.

Эти чтения переведены на `Keyboard.current`, `Mouse.current` и `Gamepad.current`.

`ModernInputBootstrap` обрабатывает ранее сохранённые сцены, в которых уже лежит StandaloneInputModule. Он выключает legacy-компонент до удаления и добавляет InputSystemUIInputModule. Новые EventSystem, создаваемые UiFactory, сразу используют новый модуль.

Проверено статически: в обновлённых PlayerController и PlayerInteractor отсутствуют вызовы `UnityEngine.Input`; UiFactory больше не создаёт StandaloneInputModule. Реальная проверка сборки Unity должна быть выполнена в редакторе.
