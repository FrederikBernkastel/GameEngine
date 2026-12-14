# PROJECT_CONTEXT

> Живой документ-хендовер. Обновляется при значимых изменениях.
> Новому чату/участнику: прочитать в первую очередь (см. `.clinerules/project.md`).

## 1. Что это и зачем
Модульный игровой движок на **C#/.NET 10** с графическим API **Direct3D 11** и редактором на **Dear ImGui**.
Точка входа — приложение **Sandbox**: поднимает окно (SDL3), создаёт D3D11-рендерер и редактор с
виртуальным вьюпортом (сцена рендерится в текстуру, которая затем показывается в ImGui).

Цель — редактор 3D-сцены: иерархия объектов, инспектор, редактирование трансформов, редакторская камера
(орбита/пан/зум), выбор и перемещение объектов, undo/redo, сохранение/загрузка сцены.

## 2. Структура решения и граф зависимостей
```
Engine.SceneGraph   (папка Engine.Scene/)  — модель сцены: Transform (иерархия), GameObject, Component,
                                             MeshRenderer/Camera/Light, Scene, CameraMatrices
Engine.Rendering                            — абстракции рендера: IRenderer, IRenderTarget, IMesh, IMeshRenderer,
                                             SceneRenderer, Vertex/MeshData/MeshPrimitives/MeshLibrary, Bounds,
                                             Material, FrameConstants, IImGuiLayer
Engine.Rendering.D3D11                      — реализация D3D11: D3D11Renderer, D3D11RenderTarget (владеет depth),
                                             D3D11Mesh / D3D11MeshRenderer
Engine.Editor                               — редактор (ImGui): EditorUI, панели (Hierarchy/Inspector/Viewport/
                                             Console/StatusBar/Project), EditorContext, EditorCamera, RayPicking,
                                             TranslateGizmo, UndoStack, SceneSerializer
Engine.Platform.SDL                         — окно SDL3, роутинг событий, ввод в ImGui
Sandbox                                     — приложение-хост (Program/SandboxApp/SandboxHost/SandboxRenderer)
```
Зависимости: `SceneGraph ← Rendering ← Rendering.D3D11`; `Editor → SceneGraph + Rendering`;
`Platform.SDL → Rendering`; `Sandbox → все`.

## 3. Стек и версии
- .NET 10 (`net10.0`); установленный SDK — 11.0.100.
- ImGui.NET 1.90.0.1; Vortice.Direct3D11/DXGI/D3DCompiler 3.8.3; Hexa.NET.SDL3 1.2.17.
- Тесты: xUnit (проект `Engine.Tests`).
- Математика: `System.Numerics` — left-handed, row-major для HLSL, `mul(vector, matrix)`.

## 4. Сборка / запуск / тесты
- Сборка: `dotnet build GameEngine.slnx`
- Запуск: `dotnet run --project Sandbox` либо F5 в VS Code (`.vscode/launch.json` → «Debug Sandbox»,
  preLaunchTask `build-sandbox`).
- Тесты: `dotnet test GameEngine.slnx` (в VS Code — задача `test`).
- **Быстрый запуск без VS Code:** `run.cmd` (сборка+запуск Sandbox), `build.cmd`, `test.cmd` в корне репозитория;
  ярлык «GameEngine» на рабочем столе → `run.cmd`.

## 5. Управление (вьюпорт, режим Scene) — как в Unity
- **ПКМ** (удерживая) — обзор мышью; удерживая ПКМ — **полёт WASD/QE** (Shift ускоряет), колесо — приближение.
- **Alt+ЛКМ** — орбита (сцена следует за курсором); **СКМ-драг** — пан; **F** — фокус на выделенном (без выделения — кадрировать всю сцену).
- **ЛКМ (без Alt)** — выбор объекта (рейкаст по треугольникам); перетаскивание гизмо — правка.
- **Гизмо:** **W/E/R** — перемещение/вращение/масштаб; **X** — мировые/локальные оси; тумблеры **Snap/Wireframe/Local** в тулбаре.
- Меню/Hotkeys: File (New/Save/Load Scene), Edit (Undo/Redo), GameObject (Create/Delete); **Ctrl+Z/Ctrl+Y**, **Ctrl+S**, **Ctrl+D** (дублировать), **Delete**.
- Тумблер **Scene/Game** в тулбаре вьюпорта. Game view использует камеру сцены (Main Camera).
- **Play/Pause/Stop** в тулбаре вьюпорта: Play снимает снимок сцены и переключает в Game; обновление компонентов (`Update`);
  Stop восстанавливает сцену из снимка и возвращает Scene view.
- Маппинг ввода SDL→ImGui: кнопки мыши 1→0(left), 2→2(middle), 3→1(right); буквы — строчные ASCII 97-122.

## 6. Статус фич
| Фича | Статус |
|---|---|
| D3D11-рендер в текстуру + вывод в ImGui | готово |
| Меши (Cube/Sphere/Plane/Cylinder) + `MeshLibrary` | готово |
| Камера (view/proj); depth-буфер в render target | готово |
| Forward-освещение (ambient + directional, нормали) | готово |
| Модель сцены: Transform-иерархия, компоненты | готово |
| Scene-driven рендер (обход объектов сцены) | готово |
| Панель Hierarchy (дерево/выбор/create/delete/rename) | готово |
| Inspector (Transform, компоненты, Add Component) | готово |
| Редакторская камера (обзор/полёт/орбита/пан/зум/фокус, как в Unity) | готово |
| Scene/Game view | готово |
| Выбор рейкастом по треугольникам + подсветка выделения | готово |
| Осевая сетка (grid) в Scene view | готово |
| Гизмо (W/E/R) + снаппинг + оси World/Local + uniform-масштаб | готово |
| Дублирование (Ctrl+D) и Frame All (F) | готово |
| Wireframe-режим (тумблер во вьюпорте) | готово |
| Цвет материала объекта (per-object tint) | готово |
| Текстуры (процедурные: checker/white) + `TextureId` | готово |
| Импорт мешей OBJ (File → Import OBJ…) | готово |
| Play / Pause / Stop + runtime-обновление (`SpinComponent`) | готово |
| MSAA (4x, resolve) + настраиваемый фон вьюпорта | готово |
| Frustum culling + статистика (draws/tris в статус-баре) | готово |
| Copy/Paste (Ctrl+C/V) и Reparent (меню Hierarchy) | готово |
| Open Scene… / New Project | готово |
| Импорт изображений BMP/TGA/PNG (File → Import Texture…) | готово |
| Импорт glTF .gltf (base64-буферы) | готово |
| Мультивыделение (Ctrl+клик; delete/duplicate групп) | готово |
| UI фона + переключение MSAA в рантайме | готово |
| Скайбокс-градиент (полноэкранный проход, тумблер Sky) | готово |
| Кубический скайбокс (TextureCube + процедурная генерация, тумблеры Sky/CubeSky) | готово |
| Загрузка cubemap из файлов (6 граней px/nx/py/ny/pz/nz) | готово |
| Направленные тени (shadow map, тумблер Shadows, по умолчанию выкл.) | готово |
| Reparent drag&drop в Hierarchy | готово |
| Undo/Redo (снапшоты; сохраняет выделение) | готово |
| Сериализация сцены (JSON, save/load) | готово |
| Статистика (FPS, число объектов) | готово |
| Сохранение позиции камеры + Ctrl+S | готово |
| Тесты (xUnit, `Engine.Tests`) | готово (186 passed) |

## 7. Архитектурные решения и соглашения
- Namespace модели — **`Engine.SceneGraph`** (не `Engine.Scene`): иначе тип `Scene` конфликтует с namespace-сегментом.
- **Depth-буфер принадлежит рендер-таргету** (`D3D11RenderTarget`), не mesh-рендереру; `BeginFrame` биндит RTV+DSV и чистит оба.
- Матрицы: per-object cbuffer (world, viewProj, albedo) + per-frame cbuffer b1 (свет + камера).
- HLSL row-major, `mul(v, M)`; шейдеры компилируются в рантайме (Vortice.D3DCompiler).
- Меши кэшируются в `SceneRenderer` по `MeshId`; компоненты ссылаются на ассеты строковыми id (`MeshLibrary`).
- Undo/Redo — **снапшоты всей сцены в JSON** (просто и надёжно для малых сцен); undo пересоздаёт `Scene`.
- Панели редактора: класс с `void Draw()`; имя окна = узел докинга; ввод вьюпорта — через `ImGui.InvisibleButton`
  поверх `ImGui.Image` (`Image` не интерактивен).
- `EditorContext` — общее состояние редактора (сцена, выделение, `EditorCamera`, режим вида, undo-стек).
- **Порядок кадра:** сначала ресайз вьюпорта, затем UI (обновляет камеру/гизмо/выделение), затем 3D-рендер
  вьюпорта той же камерой и ДО `ImGui.Render`. Ресайз обязан идти ДО UI — иначе SRV картинки пересоздаётся
  между её захватом и отрисовкой (был crash/access violation).
- **Ориентация вьюпорта:** `ImGui.Image` выводится с UV по умолчанию (без переворота) — стандартный D3D11-рендер
  в текстуру уже ориентирован верно. Гизмо/пикинг используют согласованную экранную проекцию (`WorldToScreen`).

## 8. Известные ограничения / TODO
- Текстуры: процедурные + импорт BMP/TGA/PNG; WIC/прочие форматы — нет.
- Ассеты: импорт OBJ/glTF/растровых текстур.
- Тени: реализованы (directional shadow map), по умолчанию ВЫКЛ (тумблер `Shadows`); визуальная проверка нужна.
- Скайбокс: кубический (TextureCube); процедурная генерация + загрузка из 6 файлов (px/nx/py/ny/pz/nz или posx/right/…).
- Reparent: меню Hierarchy и drag&drop.
- Гизмо: снаппинг + мировые/локальные оси + uniform-масштаб; нет мультивыделения и reparent перетаскиванием.
- Панорамирование использует `Right`/`UnitY` — для очень крутых углов это приближение.
- Game view: сетка и свободная камера отключены (используется камера сцены).

## 9. Журнал изменений
- **2026-12-13** — Фазы 0–8:
  вынос модели сцены в проект `Engine.Scene` (namespace `Engine.SceneGraph`); рефакторинг пайплайна
  (Mesh/Camera/Material, depth в render target, `D3D11MeshRenderer`); примитивы (sphere/plane/cylinder);
  forward-освещение (ambient + directional); связка редактора со сценой (Hierarchy, Inspector, меню, докинг);
  редакторская камера; рей-пикинг + подсветка + translate-гизмо; JSON-сериализация + snapshot undo/redo; статистика.
- **2026-12-13** — Фикс управления камерой: `ImGui.InvisibleButton` поверх Image; исправлен маппинг кнопок мыши
  (middle/right), букв и клавиш Delete/Home/End в `SdlImGuiInput`.
- **2026-12-13** — Конфигурация отладки VS Code (`.vscode/launch.json`, `.vscode/tasks.json`).
- **2026-12-13** — Добавлены `PROJECT_CONTEXT.md` и `.clinerules/project.md`.
- **2026-12-13** — Создан `Engine.Tests` (xUnit): 93 теста (92 pass / 1 skip) — модель сцены, математика камеры,
  примитивы/bounds, `SceneRenderer` через mock `IMeshRenderer`, undo/redo, JSON-сериализация, рей-пикинг,
  маппинг ввода SDL→ImGui. Вынесена чистая функция `SdlInputMapping` (кнопки мыши/клавиши). Задача `test` в VS Code.
- **2026-12-13** — Постоянное разрешение писать тесты после фич; правило закреплено в `.clinerules/project.md`
  и в `PROJECT_CONTEXT.md` (раздел 11).
- **2026-12-13** — Исправлена инверсия орбиты редакторской камеры: теперь «сцена следует за курсором»
  (тянешь вправо — обзор уезжает влево; вниз — смотришь сверху). Добавлены тесты направления орбиты
  (всего 95 тестов: 94 pass / 1 skip).
- **2026-12-13** — Добавлены лаунчеры без VS Code: `run.cmd` / `build.cmd` / `test.cmd` в корне
  и ярлык «GameEngine» на рабочем столе (→ `run.cmd`). Проверено: build/test exit 0, запуск без краша.
- **2026-12-13** — Исправлен порядок кадра (`SandboxApp`): 3D-рендер вьюпорта идёт ПОСЛЕ UI и ДО `ImGui.Render`
  (гизмо/пикинг больше не отстают на кадр). Гизмо берёт мировую позицию (`WorldMatrix.Translation`).
- **2026-12-13** — Точный рейкаст `MeshRaycast` (Möller–Trumbore) + AABB broad-phase; выделение по треугольникам.
- **2026-12-13** — Камера редактора — свободная (позиция+yaw/pitch): обзор (ПКМ), полёт WASD/QE (Shift),
  орбита (Alt+LMB), пан (СКМ), приближение (колесо), фокус (F).
- **2026-12-13** — Осевая сетка (grid): line-topology + `MeshPrimitives.Grid` (оси X/Z), рисуется в Scene view.
  Тесты: 104 всего (103 pass / 1 skip).
- **2026-12-13** — Доведены «недоделки»: NaN-защита `CameraMatrices.GetView` (pitch ±90°/нулевое направление);
  undo/redo сохраняет выделение (по имени); хоткей Ctrl+S; сохранение позиции камеры между запусками
  (EditorSettings). Цвет материала объекта (per-object tint): `MeshRendererComponent.Color` + Inspector + рендер.
- **2026-12-13** — Гизмо-режимы (W/E/R): перемещение / вращение (кольца) / масштаб (оси); общая математика
  `GizmoMath`. Wireframe-тумблер во вьюпорте (rasterizer `FillMode.Wireframe`).
- **2026-12-13** — Фикс краха при ресайзе вьюпорта: ресайз рендер-таргета перенесён ДО построения UI
  (иначе SRV картинки пересоздавался до `ImGui.Render` → access violation). Тесты: 114 (все зелёные).
- **2026-12-13** — Исправлена ориентация вьюпорта: убран лишний вертикальный переворот UV у `ImGui.Image`.
  Из-за него сцена показывалась зеркально по вертикали → казалось, что вращение камеры инвертировано,
  а гизмо/пикинг смещены по вертикали. Добавлены тесты: ориентация `WorldToScreen` (+X вправо, +Y вверх)
  и инверсность `WorldToScreen`↔`ScreenToRay`. Тесты: 116 (все зелёные).
- **2026-12-13** — P1 «Текстуры»: процедурные текстуры (`TextureFactory.Checkerboard/Solid`), `TextureLibrary`,
  `ITexture`/`IMeshRenderer.CreateTexture`, `D3D11Texture` + sampler, выборка текстуры в шейдере, `MeshRendererComponent.TextureId`
  (+ сериализация, Inspector). Тесты: фабрика/библиотека/сериализация/рендер ⇢ 128.
- **2026-12-13** — P2 (частично) «Снаппинг гизмо»: `GizmoMath.Snap/SnapAngle`; тумблер `Snap` во вьюпорте
  (сетка 1 / угол 15° / масштаб 0.25). Тесты: 130 (все зелёные).
- **2026-12-13** — P2/P3: локальные оси гизмо (тумблер `Local`, клавиша X), экранно-постоянный размер,
  uniform-scale ручка; дублирование (Ctrl+D, с поддеревом) и «Frame All» (F без выделения);
  `Bounds.Transform/Union`. Тесты: 137 (все зелёные).
- **2026-12-13** — P4 (часть) «Импорт ассетов»: OBJ-загрузчик `ObjLoader.Parse/Load` (v/vt/vn/f, триангуляция,
  относительные индексы), `MeshLibrary.Register`, `EditorContext.ImportMesh`, меню File → Import OBJ… (через `FilePicker`).
  Тесты: 146 (все зелёные).
- **2026-12-13** — P5 «Play-режим»: `Component.Update`/`SpinComponent`, `Scene.Update`; `EditorContext` Play/Pause/Stop
  (снимок сцены для восстановления, переключение Scene/Game) и per-frame `Update`; кнопки Play/Pause/Stop во вьюпорте;
  редактор компонента Spin. Тесты: 151 (все зелёные).
- **2026-12-13** — P6 (часть) «Качество рендера»: MSAA-рендер-таргет с resolve (`D3D11RenderTarget`),
  настраиваемый цвет фона (`IRenderer.ClearColor`, `EditorSettings.BackgroundColor/MSAASamples`, ClampSamples).
  Тесты: 153 (все зелёные).
- **2026-12-13** — P8/P7/P3/P4: frustum culling (`Frustum`, отсечение по мировым AABB) + статистика кадра
  (draw calls / треугольники в статус-баре); File → Open Scene… и New Project; copy/paste (Ctrl+C/V) и Reparent
  (меню Hierarchy); импорт текстур BMP (`BmpLoader`, `TextureLibrary.Register`, File → Import Texture…).
  Тесты: 166 (все зелёные).
- **2026-12-13** — Остаток P4/P6: форматы изображений BMP/TGA/PNG (`TgaLoader`,`PngLoader`,`ImageLoader`);
  glTF-загрузчик (`GltfLoader`, base64-буферы) + File → Import glTF; мультивыделение (Ctrl+клик, delete/duplicate
  группы); UI фона и MSAA в рантайме (пересоздание рендер-таргета). Тесты: 174 (все зелёные).
  Осталось: тени, скайбокс/градиент, reparent drag&drop.
- **2026-12-13** — Закрыты последние пункты: скайбокс-градиент (`IMeshRenderer.DrawSky`, тумблер `Sky`);
  направленные тени (орто-проекция + `ShadowMatrices`, shadow map 2048 R32F + depth-проход, сэмплинг в шейдере,
  тумблер `Shadows`, по умолчанию выкл.); reparent drag&drop в Hierarchy. Тесты: 178 (0 warnings).
- **2026-12-13** — Кубический скайбокс: `SkyboxData`/`SkyboxFactory` (процедурный градиент в 6 граней),
  `ICubemap`/`D3D11CubeMap` (TextureCube, immutable), шейдер сэмплинга по направлению (VS на дальней плоскости),
  `FrameConstants.SkyViewProj`, тумблеры `Sky`/`CubeSky`. Тесты: 182 (все зелёные).
- **2026-12-13** — Загрузка кубической карты из файлов: `SkyboxLoader` (6 граней по именам px/nx/py/ny/pz/nz и др.),
  `SkyboxLibrary` (реестр + встроенный `gradient`), `SceneRenderer.SkyboxId` + кэш, File → Import Skybox (folder)…,
  комбо скайбоксов во вьюпорте. Тесты: 186 (все зелёные).



## 10. Карта ключевых файлов
- **Модель сцены:** `Engine.Scene/code/{Transform,GameObject,Component,Scene,CameraMatrices,ShadowMatrices}.cs`, `Components/*` (в т.ч. `SpinComponent`)
- **Абстракции рендера:** `Engine.Rendering/code/{SceneRenderer,Vertex,MeshData,MeshPrimitives,MeshLibrary,ObjLoader,GltfLoader,BmpLoader,TgaLoader,PngLoader,ImageLoader,TextureData,TextureFactory,TextureLibrary,SkyboxData,SkyboxFactory,SkyboxLoader,SkyboxLibrary,ICubemap,ITexture,Bounds,Frustum,MeshRaycast,MeshTopology,Material,FrameConstants,IMesh,IMeshRenderer,IRenderer,IRenderTarget}.cs`
- **D3D11:** `Engine.Rendering.D3D11/code/{D3D11Renderer,D3D11RenderTarget,D3D11Mesh,D3D11MeshRenderer,D3D11Texture,D3D11CubeMap}.cs`
- **Редактор:** `Engine.Editor/code/{EditorUI,EditorContext,EditorCamera,EditorSettings,RayPicking,GizmoMath,TranslateGizmo,RotateGizmo,ScaleGizmo,UndoStack,SceneSerializer}.cs`, `code/UI/*`
- **Вход/хост:** `Sandbox/code/{Program,SandboxApp,SandboxHost,SandboxRenderer}.cs`
- **Платформа/ввод:** `Engine.Platform.SDL/code/{SdlWindow,SdlEventRouter,SdlImGuiInput,SdlInputMapping}.cs`
- **ImGui-бэкенд D3D11:** `Engine.Editor/code/{D3D11ImGuiLayer,D3D11ImGuiResources,ImGuiRenderer}.cs`
- **Тесты:** `Engine.Tests/*`

## 11. Рабочие договорённости
- **Тесты после фич (разрешение получено):** после реализации/изменения фичи я самостоятельно пишу/обновляю тесты
  в `Engine.Tests`, держу `dotnet test GameEngine.slnx` зелёным; новую «чистую» логику покрываю headless-юнит-тестами,
  GPU/интерактив — `[Trait("Category", ...)]` + skip. Реальный баг из теста — сначала `Skip` и сообщить, чинить после согласования.
- После значимых изменений обновляю разделы «Статус фич», «Известные ограничения / TODO», «Журнал изменений».

