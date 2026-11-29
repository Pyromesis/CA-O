# Arquitectura CA-O 2.3.1

## Principio rector

> "¿Cuál es la mejor configuración para ESTE Windows, ESTE hardware, ESTE driver, ESTE juego y ESTE objetivo?"

No "¿qué tweaks tiene Internet?". Cada decisión de diseño sirve a los pilares **DIAGNOSE → OPTIMIZE → BENCHMARK → RECOVER**; **OVERCLOCK** es una especialización transversal que comparte diagnóstico, medición y recuperación.

## Procesos y confianza

```
┌──────────────────────┐   Named Pipe (ACL+nonce)   ┌─────────────────────────┐
│  CA-O.UI (WinUI 3)   │ ─────────────────────────► │ CA-O.Privileged         │
│  requireAdministrator│  Request fuertemente       │ Servicio Windows        │
│  - Diagnóstico       │  tipado + allowlist        │ (LocalSystem)           │
│  - Análisis          │ ◄───────────────────────── │ - Registry/Services     │
│  - Benchmark local   │  Respuesta JSON            │ - Power/Network/BCD     │
└──────────────────────┘                            └─────────────────────────┘
```

- La UI **siempre eleva** (`app.manifest` `requireAdministrator` — UAC en cada inicio). Las escrituras de las **optimizaciones del catálogo** cruzan el pipe al servicio `SYSTEM`; Overclock es una frontera separada, con backends directos NVML/ADLX y políticas de energía desde la UI elevada, snapshots, journal y checkpoints propios.
- El servicio valida protocolo, identidad del cliente (`RunAsClient` + `WindowsCallerInspector`), GUID + nonce, payload `ITypedPayload` y operación de la lista blanca antes del dispatch.
- No existe ningún endpoint HTTP de control ni ejecución de cadenas arbitrarias. Los comandos externos se limitan a `CommandPolicy` + `SystemCommandGateway`.
- Sin servicio se conservan diagnóstico, benchmark y las rutas de Overclock soportadas; las optimizaciones transaccionales que dependen del servicio quedan en modo solo lectura.

## Capas

| Proyecto | Responsabilidad | Dependencias |
|---|---|---|
| `CA-O.Shared` | DTOs, contratos IPC v2 (+Ping/GetServiceStatus), `ITypedPayload`, `CorrelationId`, `CaOPaths`, `ErrorCodes CAO-XXX-nnn` (`Contracts/`, `DTO/`, `IPC/`, `Enums/`, `Versioning/`) | — |
| `CA-O.Core` | Catálogo y motor transaccional (`PRECHECK→COMPATIBILITY→SNAPSHOT→APPLY→VERIFY→BENCHMARK→COMMIT` + `GameCompatibilityPolicy` matriz SAFE/CAUTION/BLOCKED `CAO-GAME-001`), scoring, perfiles, `AntiCheatGuard`, `HealthEngine`, `CaoHealthCheck`, `CrashRecovery` | Shared |
| `CA-O.Infrastructure` | WMI 5s timeout + `SystemAnalysisService` (WhenAll, cancelación) + `AnalysisStateStore` (atómico, schema 3, frescura semanal) + `SnapshotRepository` (TX identity) + `StructuredLogger` (correlation) + `FileSnapshotStore` (SHA-256) + `JsonHistoryLogger` (hash-chain) + benchmark | Core, Shared |
| `CA-O.Privileged` | Servicio `SYSTEM` + Named Pipe `CA-O.Privileged.v1` (ACL + `Ping` health + `ReplayCache` 15 min) + `OptimizationEngine` con hard block gaming | Core, Infrastructure, Shared |
| `CA-O.UI` | WinUI 3 Mica + 9 ViewModels DI (`AppHost`) + `Controls` (`RiskBadge/ScoreRing/Mascot/MascotFlipbook/CaoCat`) + `ErrorTranslator` + `ReducedMotion` + páginas con `VisualState` responsive | Core, Infrastructure, Shared |
| `CA-O.InstallerGui` | Instalador GUI 680×620, `requireAdministrator`, registro del servicio + atajos | Core, Infrastructure, Shared |
| `CA-O.Setup` | Descargador/instalador con ventana, `requireAdministrator`, verificación del manifiesto y handoff al GUI | Shared |

Las versiones de paquetes se centralizan en `Directory.Packages.props`.

### Guided tour (`CAO.UI.Tutorial`)

| Type | Responsibility |
|---|---|
| `TourCatalog` | Datos puros: 5 pasos del recorrido inicial y 12 capítulos de tutorial. Fuente única del copy general; `PageTourCatalog` añade 90 pasos por página. |
| `TourState` | Tour index and transitions (`Start` / `Next` / `Back` / `Skip` / `Complete`). Pure, unit-tested. |
| `TourCoordinator` | Engine: navigates to each step's route, resolves the target by `x:Name`, hands the rect to the overlay. `Finish(bool dismissed)`: Skip marks dismissed, natural end marks completed. Never throws. |
| `TourOverlay` | Dim + luminous hole + card, mounted as a sibling of `ContentFrame` inside the `NavigationView`. |
| `TutorialPage` | Sidebar page (`tutorial` route) whose chapter list is generated from `TourCatalog`; its relaunch bullet points at the Tutorial page. |
| `TourWelcome` | First-run welcome dialog, always routed through `UiDialogs`. `ShowAsync` returns `Task<bool?>`: true = Primary, false = presented-then-dismissed, null = never presented (gate busy, marks nothing, retries next launch). |
| `TourProgress` | Flags `tour_completed` / `tour_dismissed` in `ui_settings` (`settings.json`, load-mutate-save). |

Step 5 targets `NoteBar` (`SnapshotsList` collapses when empty on first run). Manual navigation interrupts the tour with a discreet notice that saves and restores the previous `TopBar.Child`, never leaving the top bar blank. While the tour runs, the initial-analysis gate in `MainWindow` is bypassed (`TourCoordinator.IsActive`) so the tour can reach Optimizar, Limpieza and Restaurar on a machine that has never been analysed.

## Motores

| Motor | Ubicación | Notas |
|---|---|---|
| Transaccional (PRECHECK→COMPATIBILITY→SNAPSHOT→APPLY→VERIFY→BENCHMARK→COMMIT) | `Core/Rollback/OptimizationTransaction.cs` | El evento terminal `Commit` se escribe después del benchmark; rollback con verificación post-reversión |
| Crash recovery | `Core/Rollback/CrashRecoveryService.cs` | Snapshot sin commit+verify = Incomplete; nunca asume éxito |
| Health | `Core/Diagnostics/HealthEngine.cs` | Sólo dimensiones medidas se puntúan; el resto Score=null |
| Recomendaciones + scoring | `Core/Scoring/` | Buckets analyze-first + score 0-100 |
| Known-issues | `Core/Compatibility/KnownIssueMatcher.cs` + store JSON en Infrastructure | DB versionada con override drop-in en `%ProgramData%\CA-O\known-issues.json` |
| Detección de juegos / anti-cheats | `Infrastructure/Gaming/` | Procesos conocidos; lectura de servicios/drivers |
| Overclock honesto | `Core/Overclock/` (catalogo, TuningEngine, recovery D4, delta) + `Infrastructure/Overclock/` (NVML, ADLX, policy) | Biseccion con checkpoints; 1er arranque sucio avisa, 2do revierte; delta total del perfil, nunca por ajuste |

Desviaciones documentadas respecto al árbol literal del prompt: `Core/Services` conserva accesores reutilizados por el servicio; `Infrastructure/SystemInterop` agrupa proveedores WMI en lugar de dividirlos por carpeta Windows/*; ETW queda como limitación documentada (DPC/ISR por contador, atribución por driver futura vía trazas).

## Ciclo de vida de una optimización (spec transaccional)

```
PRECHECK       CheckPreconditionsAsync(SystemContext)
COMPATIBILITY  build soportado, SSD requerido, térmico, batería, anti-cheat
SNAPSHOT       Capture() → persistido ANTES de mutar (crash-safe, spec 122)
APPLY          ApplyAsync(context)
VERIFY         VerifyAsync() → Detect en vivo; PendingReboot aceptado
BENCHMARK      posterior a la verificación; su fallo no invalida el cambio
COMMIT         evento terminal del journal + historial JSONL
ROLLBACK       RollbackAsync(snapshot) automático si APPLY o VERIFY fallan
```

Este es el flujo normal. Una irreversible con `Unknown` persistente después de `Apply` puede escribir `Commit` antes del benchmark, siempre con aviso de verificación no concluyente.

Hay dos flujos de lote: **Aplicar recomendados** (`OptimizePage`) procesa todos los IDs, aísla cada fallo y continúa sin revertir los éxitos anteriores. La primitiva `MultiOptimizationTransaction.RunAsync` sí se detiene en el primer fallo y revierte los commits previos de riesgo Safe/Low, registrando cualquier fallo de rollback.

## Clasificación y recomendación

El health score **nunca depende** de la cantidad de tweaks aplicados: cada dimensión se puntúa únicamente con mediciones reales y, sin datos, queda explícitamente como no medida (Score=null).

1. `AntiCheatGuard.Evaluate` — motivos específicos: `blocked-anticheat` > `blocked-by-default` > caution.
2. `Compatibility.Rules.EvaluatePreconditions` — contexto real (build, térmico, batería, SSD).
3. `RecommendationEngine.Classify` — exactamente un bucket por optimización:
   Recommended / Optional / Experimental / SecuritySensitive / NotApplicable.
4. `OptimizationScoreCalculator` — 0..100 combinando beneficio esperado, evidencia, riesgo, seguridad, compatibilidad y reversibilidad. Los cambios `DiagnosticOnly` no se puntúan.

## Perfiles (spec 104)

Safe · Balanced · Gaming · Competitive · Productivity · PowerSaver · Privacy · Security · Maintenance · Expert · Custom (11 perfiles en `CAO.Shared.ProfileId`, enumerados por `ProfileEngine.All`). Cada perfil consulta el `SystemContext`; ninguno es una lista fija. Expert es el único que ve experimental/security-sensitive y aun así exige confirmación + snapshot, sin saltarse los bloqueos críticos.

## Persistencia (atómica + versionada + tolerante a corrupción)

| Ruta | Contenido | Garantía |
|---|---|---|
| `%ProgramData%\CA-O\analysis-state.json` | `AnalysisStateStore` schema 3: `TimestampUtc, AppVersion, WindowsBuild, Context, Recommendations, Health, AnalysisState (Pending/Running/Completed/CompletedWithWarnings/Failed/Cancelled), Warnings, Duration, CorrelationId, Display` | `tmp→flush→Move(overwrite)`, cuarentena `.corrupt.timestamp`; `Stale` tras 7 días y `VeryStale` tras 14, además de cambios de build/juegos |
| `%ProgramData%\CA-O\history.jsonl` | `JsonHistoryLogger` hash-chain SHA-256: `seq, prev, hash, entry` — `ReadLast` tolera líneas corruptas, `VerifyIntegrity` reporta | `VerifyIntegrity` warnings, nunca crash |
| `%ProgramData%\CA-O\snapshots/{txid}/` | `snapshot.json + manifest.json + integrity.json (SHA256)` — TX identity, `TryLoadLatestForOptimization` | `SnapshotRepository` (UI nunca `Directory.GetDirectories`) |
| `%ProgramData%\CA-O\benchmarks\baseline.json` | `SystemBenchmarkResult` + `BenchmarkRunHeader` | Mediana de trials, suelo 3% |
| `%ProgramData%\CA-O\overclock\runs\*.json` | Checkpoints de tuning (Started/StepApplied/Interrupted/AutoReverted/Closed) + LastEvaluatedBootUtc | Escritura atómica tmp+move, cuarentena .corrupt, nunca se borra evidencia |
| `%ProgramData%\CA-O\overclock\profiles\*.json` | Perfiles validados por knob (un fichero por ajuste) | Escritura atómica, solo tras run estable hasta su techo |
| `%ProgramData%\CA-O\benchmarks\overclock-delta.json` | Último informe de delta (línea base vs candidato) | Vía BenchmarkStore atómico; informe vacío = Sin datos |
| `%AppData%\CA-O\settings.json` | Preferencias de tema, idioma, Expert, bandeja y progreso del tour | `UiState.LastAnalysisUtc` no vive aquí: se hidrata desde `analysis-state.json` |

Nunca se registran secretos, credenciales ni contenido de entrada del usuario (spec 75, 116).

## Arranque de la UI (2.3.1)

1. `App.OnLaunched` inicializa DI y preferencias, inicia `HydratePersistedAnalysisAsync` en segundo plano y construye/activa la ventana sin esperar la lectura fría del JSON.
2. Después de `Activate`, la primera apertura llama a `RestoreFromTray`. Mientras esa restauración esté pendiente, un `SC_MINIMIZE` inicial se intercepta y se vuelve a restaurar; `MinimizeToTray` solo puede ocultar la ventana después de la primera apertura.
3. `MainWindow` y `DashboardPage` esperan la tarea compartida `App.PersistedHydration` antes de decidir si hace falta un análisis nuevo, evitando duplicarlo.
4. La resolución WMI del medio físico se ejecuta fuera del hilo UI. `DiskMediaDetector.ResolveVolumeMediaCached` comparte el resultado por volumen durante 10 minutos; SSD o medio desconocido nunca se desfragmenta como HDD.
5. Las páginas invalidan respuestas tardías al navegar para no escribir estado obsoleto.
6. `BootMark` registra etapas y milisegundos. Si `CAO_STARTUP_LOG` contiene una **ruta de archivo**, añade allí la traza local opcional; no es un booleano ni telemetría.

## Decisiones técnicas documentadas

- **Comandos sin shell**: las optimizaciones usan APIs nativas cuando existen (Registry API, SCM) y, cuando necesitan un ejecutable, pasan por `CommandPolicy` + `SystemCommandGateway` con ruta absoluta y argumentos cerrados. `ElevatedCommandCatalog` está obsoleto; no es la autoridad para nuevos comandos.
- **DPC/ISR**: muestreo por contadores de rendimiento (% DPC Time / % Interrupt Time). La atribución por driver exige trazas ETW kernel; está documentada como limitación en lugar de fingir precisión.
- **Térmicas**: zonas ACPI vía WMI cuando existen; umbrales heurísticos declarados como tales hasta integrar APIs de fabricante.
- **i18n**: diccionario tipado es-ES/en-US (`Localizer`); migración a `.resw` planificada sin cambiar llamadas (`Localizer.Get(key)`).
- **HAGS/VBS/MPO/etc.**: nunca tratados como ganancias universales; HAGS es WorkloadDependent+Conditional+RequiresReboot, VBS es Critical+SecurityTradeoff+ExpertOnly.

## Pruebas (2711 passed, 0 failed, 0 skipped — Release 2.3.1)

| Suite | Cubre | Count |
|---|---|---:|
| `CA-O.Core.Tests` | Contratos catálogo 129, `AnalysisStateStore` (schema 3, save/load/corrupt), `GameCompatibility` (VBS bloqueado), transacciones, scoring, health, temporales, puerta anti-cheat por mecanismo, input-lag + red gaming, `DiskMediaCacheTests` y auditoría funcional del catálogo | 1602 |
| `CA-O.Security.Tests` | IPC validator (`Ping`/`Apply` cross-check), autorización, replay, `CommandPolicy` e inyección | 275 |
| `CA-O.Integration.Tests` | `E2EFlowsTests` 9 pruebas + `TransactionJournalRecovery` + contrato docs↔código + `PrivilegedServicePackagingTests` (payload self-contained) | 60 |
| `CA-O.Infrastructure.Tests` | `HistoryRobustness`, `SnapshotRepository` (TX identity), `SystemContextCache` dual-TTL, `DriverWmiQueryTests` (WMI real) | 222 |
| `CA-O.Benchmark.Tests` | `SystemBenchmarkRunner` (suelo 3%, mediana) | 17 |
| `CA-O.UI.Tests` | ViewModels, Overclock, tours (90 pasos por página), anti-cheat, firma Primary/Recovery, `StartupBehaviorTests` (apertura visible e hidratación) y `StartupDiagnosticsTests` (`CAO_STARTUP_LOG`) | 535 |
| **Total** | **12 gates de `verify.ps1` + `build-release` con `gui-installer`** | **2711** |

Para reproducir la configuración de la tabla: `powershell -File scripts/test.ps1 -Configuration Release`; `scripts/test.ps1` usa Debug si no se indica lo contrario.
