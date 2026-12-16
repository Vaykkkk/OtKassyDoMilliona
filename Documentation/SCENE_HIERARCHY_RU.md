# Иерархия полного комплекта

## MainMenu

```text
MainCamera_Menu
  Camera
  AudioListener
GameRuntime_Persistent
MainMenuController
```

## Каждая игровая сцена

```text
DirectionalLight
[Geometry and world props]
[Interaction targets]
[SceneSpawnPoints]
GameRuntime_SceneBootstrap
GameHud
Player
  CharacterController
  PlayerController
  PlayerInteractor
  CameraPivot
    MainCamera
      Camera
      AudioListener
```

Система `PlayerController` в runtime дополнительно валидирует `CameraPivot` и `MainCamera`, поэтому камера не должна создаваться только после первого кадра.
