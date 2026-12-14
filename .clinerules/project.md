# Cline project rules

## Context first
- В начале любой задачи прочитай `PROJECT_CONTEXT.md` в корне репозитория — это источник правды о проекте
  (цель, структура решения, фичи и их статус, управление, ограничения, журнал изменений).
- Опирайся на него при планировании и реализации; не противоречь ему без явного запроса.

## Maintain context
- После значимых изменений (новая фича, фикс, изменение управления/архитектуры) обновляй `PROJECT_CONTEXT.md`:
  разделы «Статус фич», «Известные ограничения / TODO», «Журнал изменений».

## Project specifics
- Стек: C#/.NET 10, Direct3D 11 (Vortice.Direct3D11/DXGI/D3DCompiler), ImGui.NET, SDL3 (Hexa.NET.SDL3).
- Тесты: xUnit, проект `Engine.Tests`.
- Математика: `System.Numerics`, row-major + left-handed для HLSL (`mul(v, M)`).
- Namespace модели сцены — `Engine.SceneGraph` (проект `Engine.Scene`).
- Сборка: `dotnet build GameEngine.slnx`; тесты: `dotnet test GameEngine.slnx`.
- Не добавляй внешние зависимости без необходимости; следуй существующим паттернам (панели-`Draw()`, GlobalUsings).

## Tests (standing permission)
- Пользователь разрешил: после реализации/изменения фичи я САМ пишу и обновляю тесты, без отдельного запроса.
- Тесты — xUnit в `Engine.Tests`; запуск `dotnet test GameEngine.slnx`; набор держать зелёным.
- Новую «чистую» логику покрывать headless-юнит-тестами; GPU/интерактив — помечать `[Trait("Category", ...)]` и пропускать.
- Если тест вскрывает реальный баг — сначала `Skip` и сообщить, чинить после согласования.
