# Изменения v0.4.3 — полный комплект Player + World + Camera

## Исправлено/добавлено

1. Явное создание `CameraPivot/MainCamera` в генераторе каждой игровой сцены.
2. Явное создание `MainCamera_Menu` в MainMenu.
3. Камера создаётся с Tag `MainCamera`, Target Display 1, включённым Camera и AudioListener.
4. PlayerController теперь проверяет и восстанавливает камеру в Awake, даже если в сцене уже есть вручную добавленная камера.
5. Добавлена команда диагностики активной сцены.
6. Добавлена команда восстановления Player, CharacterController, PlayerController, PlayerInteractor и CameraRig в открытой сцене.
7. Валидатор полного проекта теперь проверяет камеру Display 1, дочернюю камеру игрока, CameraPivot и AudioListener.
8. В комплект включены ранее исправленные `using System;` в монетизации и `BuildLamp` в генераторе района.

## Сцены

Генератор создаёт MainMenu, Apartment, MoscowDistrict, FastFoodInterior, GroceryInterior и PetShopInterior. Все сцены пересоздаются из исходника генератора; перед пересборкой имеющиеся сцены копируются в Backups.

## Проверка

Выполнена статическая проверка структуры C#-исходников, имён меню, ссылок на Player/Camera и обязательных сцен. Unity Editor в среде подготовки архива не запускался, поэтому результат компиляции и запуск нужно подтвердить на целевом проекте.
