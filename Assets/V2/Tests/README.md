# V2 TowerDefender — Tests

## Cómo correr

| Suite | Comando |
|-------|---------|
| **EditMode** | Unity Test Runner → EditMode (o MCP: `run_tests mode=EditMode`) |
| **PlayMode** | Unity Test Runner → PlayMode (o MCP: `run_tests mode=PlayMode`) |
| **Todo el suite** | Ejecutar ambas suites secuencialmente |
| **Coverage** | `-batchmode -enableCodeCoverage -coverageOptions "generateHtmlReport;assemblyFilters:+TowerDefender.Domain,+TowerDefender.Application,+TowerDefender.Infrastructure;pathFiltersFromFile:Assets/V2/Tests/Coverage/coverage.filters.json;dontClear"`<br/>O desde la ventana Window → Analysis → Code Coverage |

## Gate de cobertura (V2)

- **Objetivo**: ≥70% en `TowerDefender.Domain`, `TowerDefender.Application`, `TowerDefender.Infrastructure`
- **Excluido del reporte**: legacy `Assets/Scritps`, `Assets/UI`, `Assets/Editor`, tests assemblies, `MCPTestScene`
- **Reporte HTML**: se genera en `Assets/V2/Tests/Coverage/Report/`

> ⚠️ La medición honesta del % real requiere ejecutar **ambas** suites (EditMode + PlayMode) con coverage habilitado. Los tests EditMode unitarios solos no cubren el wiring de escena/UI — el PlayMode E2E sí.

## Fallos legacy conocidos (`[Ignore]`)

Estos 4 tests en `Assets/Editor/Tests/HudControllerTests.cs` fallan porque UI Toolkit **no renderiza paneles** en EditMode. Los labels (`GoldLabel`, `HealthLabel`) quedan vacíos al consultarlos vía `rootVisualElement.Q<Label>()`.

Se eliminarán cuando el **HUD legacy (`Assets/Scritps/HudController.cs`) sea reescrito** como parte de la migración V2.

| Test | Causa | Cuándo se reactiva |
|------|-------|--------------------|
| `InitializesWithCurrentValues` | goldLabel/healthLabel.text vacío en EditMode | Reescribir HUD en V2 |
| `OnHealthChanged_UpdatesHealthLabel` | healthLabel.text vacío en EditMode | Reescribir HUD en V2 |
| `OnHealthChanged_ZeroHealth_UpdatesLabel` | healthLabel.text vacío en EditMode | Reescribir HUD en V2 |
| `OnMoneyChanged_UpdatesGoldLabel` | goldLabel.text vacío en EditMode | Reescribir HUD en V2 |

## Arquitectura de tests V2

```
Assets/V2/Tests/
├── EditMode/           → TowerDefender.Tests (Editor-only, unit puros con fakes)
│   ├── StartGameUseCaseTests.cs
│   ├── StartGameFlowTests.cs
│   └── MainMenuPresenterTests.cs
├── PlayMode/           → TowerDefender.PlayMode.Tests (E2E con escena real)
│   ├── FakeSceneNavigation.cs
│   ├── MainMenuE2ETests.cs
│   └── TowerDefender.PlayMode.Tests.asmdef
├── Coverage/
│   └── coverage.filters.json
└── README.md           ← este archivo
```

## Patrón seguido

- **Dominio puro**: sin Engine (noEngineReferences:true), testeable vía fakes en EditMode
- **Application**: orquestación pura, inyección por constructor
- **Infrastructure**: adaptadores Unity, thin view (solo binding UI), bootstrapper (composition root)
- **E2E**: carga escena real, inyecta double via seam, dispara UI real, verifica request sin scene load

> 📝 Para nuevos features V2, el patrón es: Domain port → Application use-case → Infrastructure view/presenter → test unit en EditMode → E2E en PlayMode si incluye escena o UI Toolkit.
