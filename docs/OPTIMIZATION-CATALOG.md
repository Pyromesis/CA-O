# CA-O Optimization Catalog

Calidad sobre cantidad. **129 optimizaciones verificadas en producción. 13 optimizaciones históricas retiradas del catálogo de producción; no se incluyen en `OptimizationCatalog.All` y quedan en `AllLegacy` solo para trazabilidad.** Cada entrada responde qué cambia, por qué, con qué evidencia, qué riesgo y seguridad afecta, si es reversible y cómo se verifica.

## Summary

Existing optimizations: 18 (histórico)
New optimizations: 50 (histórico)
Total histórico: 68
**Producción verificada: 129** (ninguna entrada parcial; 13 históricas retiradas y excluidas)
**Históricas retiradas: 13** (permanecen en `AllLegacy` solo para trazabilidad)

## Evidence model

- `Official` -> documentacion Microsoft
- `Vendor` -> NVIDIA/AMD/Intel/fabricante
- `Benchmark` -> benchmark reproducible
- `Empirical` -> resultados controlados
- `Heuristic` -> tweak historico sin evidencia solida
- `Unknown` -> dudosa (nunca en Recommended)

## Risk model

`Safe` < `Low` < `Moderate` < `High` < `Critical`. `High/Critical` + `PrivacySecurity` se bloquea con anti-cheat.

## Gaming compatibility

`GameCompatibilityPolicy` con anti-cheats Vanguard/EAC/BattlEye/Faceit/Ricochet. `VBS/HVCI` bloqueado `CAO-GAME-001`.

## Security rules

Nunca se deshabilita silenciosamente Secure Boot/TPM/VBS/HVCI/Defender/firewall. VBS/HVCI requiere Expert + confirmacion.

## Catalogo Overclock (separado del de 129)

Los ajustes de overclock NO son entradas de `OptimizationCatalog` y no aparecen en la tabla de arriba: viven en su propio catalogo declarativo (`src/CA-O.Core/Overclock/Catalog/OverclockCatalog.cs`), con 11 knobs servidos por 4 backends (`src/CA-O.Infrastructure/Overclock/`):

- `nvidia.gpu.powerLimit`, `nvidia.gpu.thermalLimit`, `nvidia.gpu.coreClockOffset`, `nvidia.gpu.memoryClockOffset`, `nvidia.gpu.fanTarget`, `nvidia.gpu.clockReadout` (NVML para lectura y escritura, evidencia Vendor; el ID histórico `nvidia-nvapi` solo se conserva para compatibilidad con checkpoints)
- `cpu.policy.boostMode`, `cpu.policy.maxFrequencyPercent` (powercfg + XTU guiado, evidencia Official)
- `memory.smbios.nominalSpeed`, `memory.smbios.configuredSpeed` (SMBIOS solo lectura, evidencia Official)
- `amd.gpu.powerLimit` (ADLX, evidencia Vendor; verificado contra headers, pendiente de ejecucion en silicio AMD)

Reglas que comparte con este catalogo: ninguna entrada con evidencia `Unknown`, dependencias explicitas (`Requires`/`PairsWith`), riesgo declarado por knob y verificacion con read-back (una escritura que no se pega es fallo, nunca exito). El delta se reporta por perfil completo, nunca por ajuste (`OverclockDeltaBuilder`).

## Buckets de recomendación

`RecommendationEngine.Classify` asigna cada optimización a un bucket según contexto (Windows 11 para Gaming, SSD, AC, sin throttling, sin anticheat):

- `Recommended` — `Risk` Safe/Low + `ExpectedImpact` distinto de None. Es el trabajo sugerido.
- `Optional` — ya aplicado (`already-applied`/`PendingReboot`), `NotReversible` (mantenimiento), `OneShot` (acción única), `Impact` None, o riesgo Moderate+.
- `Experimental` — evidencia `Heuristic`/`Unknown`, compatibilidad con conflicto potencial, o `ExpertOnly` fuera de modo experto.
- `SecuritySensitive` — `SecurityTradeoff`/`ReducedProtection` (p. ej. `disable-vbs` con anticheat activo).
- `NotApplicable` — precondiciones no cumplidas (p. ej. Gaming sin Windows 11) o ids legacy.

La columna `Batch` indica si la optimización entra en `CatalogProjections.BatchDefault` (89 de 129): los sets `Repair` (27), `Diagnostic` (4) y `Restore` (9) se excluyen del lote automático y viven en sus propias vistas (Solucionar, diagnósticos, restauración).

## Optimization registry — Producción verificada (129)

| Id | Categoria | Impacto | Evidencia | Riesgo | Compatibilidad | Reversible | Flags | Batch |
|---|---|---|---|---|---|---|---|---|
| analyze-component-store | Storage | DiagnosticOnly | Official | Safe | Compatible | Sí | — | No |
| cleanup-app-caches | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-browser-code-cache | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-cbs-logs | Storage | None | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-crash-dumps-extended | Storage | Small | Official | Moderate | Compatible | No | NotReversible | Sí |
| cleanup-delivery-optimization-cache | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| cleanup-gpu-shader-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-memory-ram | Performance | Small | Official | Low | Compatible | No | NotReversible | Sí |
| cleanup-nvidia-downloader-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-outlook-cache | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-prefetch-stale | Storage | None | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-windows-temp | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| cleanup-windows-update-cache | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| cleanup-print-spooler-jobs | Performance | Small | Official | Moderate | Compatible | No | NotReversible | No |
| clear-icon-thumbnail-cache | Performance | Tiny | Official | Low | Compatible | No | NotReversible | Sí |
| configure-interrupt-moderation-for-low-latency | Network | WorkloadDependent | Vendor | Moderate | Conditional | Sí | — | Sí |
| configure-storage-sense | Storage | Tiny | Official | Low | Compatible | Sí | — | Sí |
| create-restore-point-before-optimization-batch | Storage | None | Official | Safe | Compatible | Sí | — | Sí |
| defragment-hdd-only | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| delay-safe-third-party-service-start | Performance | Small | Empirical | Low | Compatible | Sí | — | Sí |
| delivery-optimization-bandwidth-profile | Network | Tiny | Official | Low | Compatible | Sí | — | Sí |
| disable-accessibility-hotkeys | Gaming | Tiny | Official | Safe | Compatible | Sí | — | Sí |
| disable-energy-efficient-ethernet | Network | Small | Vendor | Low | Conditional | Sí | RequiresReboot | Sí |
| disable-background-apps | Performance | Small | Official | Low | Compatible | Sí | — | Sí |
| disable-background-game-captures | Gaming | Small | Vendor | Low | Compatible | Sí | — | Sí |
| disable-bluetooth-absolute-volume | Performance | Tiny | Official | Low | Conditional | Sí | — | No |
| disable-copilot | PrivacySecurity | None | Vendor | Low | Compatible | Sí | — | Sí |
| disable-edge-prelaunch | Performance | Small | Official | Low | Compatible | Sí | — | Sí |
| disable-fast-startup | Performance | Tiny | Official | Low | Compatible | Sí | — | Sí |
| disable-game-bar-auto-launch | Gaming | Tiny | Official | Safe | Compatible | Sí | — | Sí |
| disable-game-bar-dvr | Gaming | WorkloadDependent | Vendor | Low | Compatible | Sí | — | Sí |
| disable-heavy-startup-apps | Performance | Small | Empirical | Moderate | Compatible | Sí | — | Sí |
| disable-hibernate | Storage | None | Official | Moderate | Compatible | Sí | — | Sí |
| disable-nagle-tcp-acks | Network | Small | Official | Moderate | Conditional | Sí | RequiresReboot | Sí |
| disable-nic-power-saving-ac | Network | Small | Empirical | Low | Conditional | Sí | — | Sí |
| disable-onedrive-autostart | PrivacySecurity | Tiny | Official | Low | Conditional | Sí | ExpertOnly | Sí |
| disable-pcie-link-state-power-saving-ac | Performance | Small | Official | Low | Compatible | Sí | OneShot | Sí |
| disable-pointer-precision | Gaming | Small | Official | Safe | Compatible | Sí | — | Sí |
| disable-search-indexing | Performance | WorkloadDependent | Empirical | Moderate | Conditional | Sí | RecommendedOnSsd | Sí |
| disable-selected-third-party-background-task | Performance | Small | Empirical | Moderate | Compatible | Sí | — | Sí |
| disable-suggestions | PrivacySecurity | None | Official | Low | Compatible | Sí | — | Sí |
| disable-telemetry | PrivacySecurity | None | Official | Low | Compatible | Sí | — | Sí |
| disable-transparency | Performance | Tiny | Empirical | Safe | Compatible | Sí | — | Sí |
| disable-unnecessary-startup-apps | Performance | Small | Empirical | Low | Compatible | Sí | — | Sí |
| disable-usb-selective-suspend-ac | Performance | WorkloadDependent | Official | Low | Conditional | Sí | OneShot | Sí |
| disable-vbs | Performance | WorkloadDependent | Vendor | Critical | PotentialConflict | Sí | ExpertOnly, SecurityTradeoff, RequiresReboot **[Gated: ExpertOnly+RestorePoint]** | Sí |
| disable-visual-effects | Performance | Tiny | Empirical | Safe | Compatible | Sí | — | Sí |
| disable-widgets | PrivacySecurity | Tiny | Official | Low | Compatible | Sí | — | Sí |
| disable-wifi-background-scan | Network | Small | Official | Moderate | Conditional | Sí | ExpertOnly | Sí |
| enable-auto-hdr | Gaming | None | Official | Safe | Conditional | Sí | — | Sí |
| enable-global-timer-resolution | Gaming | Small | Empirical | Low | Conditional | Sí | RequiresReboot | Sí |
| enable-game-mode | Gaming | WorkloadDependent | Official | Low | Compatible | Sí | — | Sí |
| enable-gpu-scheduling | Gaming | WorkloadDependent | Vendor | Moderate | Conditional | Sí | RequiresReboot | Sí |
| enable-rss | Network | Small | Vendor | Low | Conditional | Sí | — | Sí |
| enable-vrr | Gaming | WorkloadDependent | Official | Low | Conditional | Sí | — | Sí |
| enable-windowed-game-optimizations | Gaming | WorkloadDependent | Official | Low | Conditional | Sí | — | Sí |
| ensure-trim-enabled | Storage | Small | Official | Low | Compatible | Sí | — | Sí |
| fix-microphone-access | Performance | Tiny | Official | Low | Compatible | Sí | — | No |
| flush-dns-cache | Network | Tiny | Official | Low | Compatible | Sí | OneShot | No |
| free-low-storage-space | Storage | DiagnosticOnly | Official | Safe | Compatible | Sí | — | No |
| keyboard-fast-repeat | Gaming | Tiny | Official | Safe | Compatible | Sí | — | Sí |
| maximum-power-plan | Performance | Small | Official | Low | Compatible | Sí | — | Sí |
| mmcss-games-task-priority | Gaming | Small | Empirical | Low | Compatible | Sí | — | Sí |
| mmcss-system-responsiveness | Gaming | Small | Empirical | Low | Compatible | Sí | — | Sí |
| mouse-driver-queue-trim | Gaming | Tiny | Empirical | Moderate | Conditional | Sí | RequiresReboot | Sí |
| normalize-tcp-autotuning | Network | WorkloadDependent | Official | Low | Conditional | Sí | — | Sí |
| ntfs-disable-last-access | Storage | Small | Official | Low | Compatible | Sí | OneShot, RequiresReboot | Sí |
| optimize-startup-recovery-state | Storage | DiagnosticOnly | Official | Safe | Compatible | Sí | — | No |
| optimize-system-drive | Storage | None | Official | Low | Compatible | No | NotReversible | Sí |
| pending-reboot-maintenance | Storage | DiagnosticOnly | Official | Safe | Compatible | Sí | — | No |
| prioritize-game-traffic-qos | Network | WorkloadDependent | Official | Low | Conditional | Sí | RequiresReboot | Sí |
| recover-windows-explorer | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| remove-unused-custom-power-plans | Performance | Tiny | Official | Low | Compatible | No | NotReversible | Sí |
| repair-windows-update | Performance | Small | Official | Moderate | Compatible | Sí | — | No |
| reset-network-stack-repair | Network | Small | Official | Moderate | Compatible | No | NotReversible, RequiresReboot | No |
| restart-bluetooth-service | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-desktop-compositor | Performance | Small | Official | Moderate | Compatible | No | NotReversible | No |
| restart-dns-client | Network | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-print-spooler | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-windows-audio-services | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-windows-explorer | Performance | Small | Official | Moderate | Compatible | No | NotReversible | No |
| restart-windows-search | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restore-balanced-power-dc | Performance | Small | Official | Low | Compatible | Sí | — | No |
| restore-default-gpu-preference | Gaming | Tiny | Official | Low | Compatible | Sí | — | No |
| restore-large-send-offload | Network | Tiny | Vendor | Low | Conditional | Sí | — | No |
| restore-sysmain-default | Performance | Small | Official | Low | Compatible | Sí | — | No |
| restore-system-managed-pagefile | Storage | Small | Official | Low | Compatible | Sí | RequiresReboot | No |
| restore-tcp-checksum-offload | Network | Tiny | Vendor | Low | Conditional | Sí | — | No |
| restore-udp-checksum-offload | Network | Tiny | Vendor | Low | Conditional | Sí | — | No |
| restore-windows-search-default | Performance | Small | Official | Low | Compatible | Sí | — | No |
| restore-windows-tcp-congestion-default | Network | Small | Official | Low | Compatible | Sí | OneShot | No |
| resync-system-clock | Performance | Tiny | Official | Low | Compatible | No | NotReversible | No |
| retrim-system-ssd | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| set-boot-timeout | Performance | Tiny | Official | Moderate | Conditional | Limitada* | — | Sí |
| set-games-high-performance-gpu | Gaming | WorkloadDependent | Official | Low | Conditional | Sí | — | Sí |
| set-wireless-adapter-max-performance-ac | Performance | Small | Official | Low | Conditional | Sí | OneShot | Sí |
| windows-component-store-cleanup | Storage | Small | Official | Moderate | Compatible | No | NotReversible | Sí |
| windows-component-store-resetbase | Storage | Moderate | Official | High | Compatible | No | NotReversible, ExpertOnly, OneShot **[Gated: ExpertOnly+RestorePoint]** | Sí |
| zero-menu-delay | Performance | Tiny | Heuristic | Safe | Compatible | Sí | — | Sí |

| ensure-foreground-priority-separation | Gaming | Small | Official | Low | Compatible | Sí | — | Sí |
| disable-receive-segment-coalescing | Network | Small | Vendor | Low | Conditional | Sí | RequiresReboot | Sí |
| prioritize-voice-chat-qos | Network | WorkloadDependent | Official | Low | Conditional | Sí | RequiresReboot | Sí |
| limit-update-background-bandwidth | Network | WorkloadDependent | Official | Low | Compatible | Sí | — | Sí |
| reduce-wifi-roaming-aggressiveness | Network | WorkloadDependent | Vendor | Low | Conditional | Sí | — | Sí |
| cleanup-steam-web-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-epic-launcher-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-battlenet-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-game-launcher-logs | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-gpu-driver-installer-leftovers | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-windows-error-reports | Storage | Small | Official | Low | Compatible | No | NotReversible | Sí |
| cleanup-old-system-logs | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-obs-logs | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-vscode-cache | Storage | Small | Empirical | Low | Compatible | No | NotReversible | Sí |
| cleanup-developer-caches | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| renew-ip-address | Network | Small | Official | Low | Compatible | No | NotReversible | No |
| clear-arp-cache | Network | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-wlan-service | Network | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-xbox-services | Gaming | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-text-input-service | Performance | Tiny | Official | Low | Compatible | No | NotReversible | No |
| rebuild-font-cache | Performance | Tiny | Official | Low | Compatible | No | NotReversible | No |
| run-system-file-checker | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| repair-windows-image | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| cleanup-browser-crash-reports | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-nuget-http-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| cleanup-gradle-download-cache | Storage | Small | Vendor | Low | Compatible | No | NotReversible | Sí |
| restart-update-transfer-services | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-store-app-services | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-windows-biometric-service | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
| restart-camera-frame-server | Performance | Small | Official | Low | Compatible | No | NotReversible | No |
*13 optimizaciones históricas retiradas del catálogo de producción; permanecen en `AllLegacy` solo para trazabilidad. Ver `OptimizationCatalog.AllLegacy`.*

## Optimizaciones retiradas (históricas; no forman parte del catálogo activo)

- `set-best-performance-ac` (duplicado de `maximum-power-plan`; alias en `RetiredAliases`)
- `optimize-hdd-media-aware` (duplicado de `optimize-system-drive`; alias en `RetiredAliases`)
- `disk-cleanup-system-files` (duplicado exacto de `cleanup-windows-update-cache`; alias en `LegacyIds`)
- `restore-power-plan-after-gaming` (duplicado de `restore-balanced-power-dc`; alias en `LegacyIds`)
- `disable-dynamic-tick` (eliminada auditoría 2026-09-29: sin efecto medible; sin alias, solo `LegacyIds`)
- `disable-cortana` (eliminada auditoría 2026-09-29: Cortana retirada de Windows; sin alias, solo `LegacyIds`)
- `gaming-display-refresh-rate-audit` (eliminada auditoría 2026-09-29: diagnóstico sin acción; sin alias, solo `LegacyIds`)
- `configure-gaming-power-mode-ac` (fusionada en `maximum-power-plan`; alias en `RetiredAliases`)
- `stale-crash-dump-cleanup` (fusionada en `cleanup-crash-dumps-extended`; alias en `RetiredAliases`)
- `enable-storage-sense` (fusionada en `configure-storage-sense`; alias en `RetiredAliases`)
- `storage-sense-temp-cleanup` (fusionada en `configure-storage-sense`; alias en `RetiredAliases`)
- `storage-sense-recycle-bin-policy` (fusionada en `configure-storage-sense`; alias en `RetiredAliases`)
- `disable-network-throttling` (retirada 2.2.20: es el `network-throttling-index-hack` vetado por spec 75/100 con otro nombre; el límite de MMCSS ronda 10 000 paquetes/s y un juego usa del orden de 100. Sin alias; sigue en `AllLegacy` y Restaurar puede deshacerla)

## Detailed definitions

### Auto HDR en 24H2+ (`enable-auto-hdr`)
Hasta 23H2 el interruptor es `GameBar\AutoHdrToggleState`; desde la build 26100 Windows lo guarda como `AutoHDREnable=1` dentro de `DirectXUserGlobalSettings`. Antes el Detect se rendía a `Unknown` en 24H2+ y la optimización no se podía verificar nunca. Ahora escribe ambas ubicaciones (la combinada sin pisar VRR, GPU preferida ni juegos en ventana) y verifica la de la build actual.

### Input lag y red 2.2.20
- `ensure-foreground-priority-separation`: `PriorityControl\Win32PrioritySeparation=0x26` (la opción "Programas"). Corrige equipos configurados como servidor.
- `disable-receive-segment-coalescing`: `*RscIPv4/*RscIPv6=0` en NICs físicas que lo exponen.
- `prioritize-voice-chat-qos`: DSCP 46 para Discord, TeamSpeak y Mumble. Comparte `Do not use NLA` con la QoS de juegos: `QosPolicyOptimization` no lo restaura mientras otra política de CA-O siga activa y lo borra al revertir la última si lo había puesto CA-O.
- `limit-update-background-bandwidth`: política `DOPercentageMaxBackgroundBandwidth=20`.
- `reduce-wifi-roaming-aggressiveness`: `RoamAggressiveness=0` en adaptadores Wi-Fi Intel que lo exponen.
- `disable-power-throttling` no se añadió: está vetado por spec 75/100.

### Limpieza 2.2.20
Diez limpiezas nuevas sobre `TempFileCleanupOptimization` (recursivas, omiten lo que está en uso, informan espacio liberado): caché web de Steam, Epic y Battle.net; registros de launchers (+7 d); restos de instaladores de NVIDIA/AMD en `C:\NVIDIA` y `C:\AMD` (+1 d, con confirmación); informes WER (+7 d); registros de DISM/WindowsUpdate/NetSetup/SIH/waasmedic (+30 d); OBS Studio (+7 d); VS Code; npm/pip/Yarn (+1 d, con confirmación). `D3DSCache` e `INetCache` no tienen entrada propia: ya las cubre `cleanup-windows-temp`.

### Solucionar 2.2.20
Ocho arreglos nuevos en `RepairIds` (fuera del lote): renovar IP (`ipconfig /release` opcional + `/renew` + `/flushdns`), vaciar ARP, reiniciar WLAN AutoConfig, servicios Xbox (cinco servicios, omite los que no existen), entrada de texto, reconstruir caché de fuentes, SFC `/scannow` y DISM `/RestoreHealth` (timeout Heavy). Los comandos nuevos tienen forma fija en `CommandPolicy`.

### Ampliación segura (2026-11-28)
- `cleanup-browser-crash-reports`: solo `User Data\Crashpad\reports\*.dmp` de Chrome/Edge con más de 30 días. Nunca perfiles, sesiones, contraseñas ni historial.
- `cleanup-nuget-http-cache`: solo `NuGet\v3-cache` y `NuGet\Scratch` con más de un día; nunca `.nuget\packages` ni proyectos.
- `cleanup-gradle-download-cache`: solo `.gradle\caches\modules-2\files-2.1`; las dependencias se vuelven a descargar al compilar.
- `restart-update-transfer-services`: reinicia `wuauserv`, `bits` y `DoSvc` como primer paso no destructivo para descargas detenidas; no renueva carpetas ni borra historial.
- `restart-store-app-services`: reinicia `InstallService` y `AppReadiness` para Microsoft Store, conservando cuentas, apps y datos.
- `restart-windows-biometric-service`: reinicia `WbioSrvc` sin borrar huellas, PIN ni datos biométricos.
- `restart-camera-frame-server`: reinicia `FrameServer` con las aplicaciones de cámara cerradas; no cambia permisos ni drivers.

Las siete entradas declaran `AntiCheatImpact.None` y `SecurityImpact.None`; pruebas con Vanguard, EAC y BattlEye presentes comprueban que no se bloquean ni modifican ningún componente anti-cheat. Las limpiezas usan el timeout Heavy y los cuatro arreglos quedan fuera del lote automático (`RepairIds`).

### enable-global-timer-resolution
Desde Windows 10 2004 la petición de timer de un proceso solo le afecta a él, y Windows 11 la ignora si el proceso no tiene ventana visible: el timer que mantiene el servicio no llegaba a los juegos. `GlobalTimerResolutionRequests=1` (build 20348+) devuelve el comportamiento global. El servicio persiste la resolución elegida en `%ProgramData%\CA-O\timer-resolution.txt` y la re-aplica al arrancar; "Predeterminado" la libera (`NtSetTimerResolution(..., FALSE)`) y borra el fichero.

### prioritize-game-traffic-qos
Policy-based QoS (`HKLM\SOFTWARE\Policies\Microsoft\Windows\QoS\CA-O Game <exe>`): DSCP 46 sin límite (`Throttle Rate=-1`) para 15 ejecutables de juego online, más `Tcpip\QoS\Do not use NLA=1` para que aplique fuera de dominio. En Wi-Fi, WMM mapea DSCP 46 a la cola de voz; un router con QoS/SQM también lo respeta. No toca el juego ni su anti-cheat. Revert borra los valores (una política sin `Version` se ignora).

### disable-energy-efficient-ethernet
`*EEE`, `EEE`, `AdvancedEEE`, `EnableGreenEthernet`, `GreenEthernet`, `EEELinkAdvertisement` = 0 solo en adaptadores físicos que ya exponen la propiedad (base `NicAdvancedPropertyOptimization`).

### mmcss-games-task-priority / disable-accessibility-hotkeys / keyboard-fast-repeat
Tarea MMCSS `Games` a prioridad 6 y categoría High; atajos de Teclas especiales/filtro/alternancia fuera (Flags 506/122/58); repetición de teclado al extremo del panel (0/31). Todas registro puro, reversibles exactas.

### disable-pointer-precision
Ratón 1:1 sin aceleración

### mouse-driver-queue-trim
Cola de ratón 32

### disable-edge-prelaunch
Sin precarga de Edge (AllowPrelaunch=0)

### disable-fast-startup
Apagado completo (HiberbootEnabled=0); no duplica a disable-hibernate

### mmcss-system-responsiveness
Prioridad MMCSS al juego

### set-boot-timeout
Menú de arranque a 5 s, solo multiboot. Riesgo `Moderate`. *La reversión es limitada: si el valor previo ya era 5 s no requiere cambios; para cualquier otro valor devuelve `revert-out-of-policy` y solicita restaurarlo manualmente con `bcdedit`, porque `CommandPolicy` solo autoriza fijar 5 s.

### enable-game-mode

#### What changes
`HKCU\Software\Microsoft\GameBar\AllowAutoGameMode=1`

#### Why
Prioriza juegos reduciendo interferencia de fondo.

#### Evidence
Official

#### Applicability
Windows build >= 15063

#### Preconditions
Soportado

#### Current-state detection
Lee registro

#### Apply
Escribe registro

#### Verify
Re-lee registro

#### Rollback
Restaura snapshot

#### Risks
Low

#### Anti-cheat
Safe

#### Benchmark
n/a salvo WorkloadDependent

#### UI behavior
Card con Current->Target, Bucket

### enable-windowed-game-optimizations

#### What changes
`HKCU\Software\Microsoft\DirectX\UserGpuPreferences\DirectXUserGlobalSettings = "SwapEffectUpgradeEnable=1;"`

#### Why
Habilita optimizaciones de DWM para juegos DX10/11 en modo ventana/borderless, reduciendo latencia de presentación y habilitando Auto HDR y VRR para juegos en ventana.

#### Evidence
Official (Microsoft Learn: "Optimizations for windowed games in Windows 11")

#### Applicability
Windows 11 22H2+ (build >= 22621)

#### Preconditions
Windows build >= 22621, DirectX 10/11 games

#### Current-state detection
Lee `HKCU\Software\Microsoft\DirectX\UserGpuPreferences\DirectXUserGlobalSettings` y normaliza `SwapEffectUpgradeEnable=1`

#### Apply
Escribe `SwapEffectUpgradeEnable=1;` en el valor `DirectXUserGlobalSettings`

#### Verify
Re-lee registro y normaliza; confirma `AppliedByCao` si está en 1

#### Rollback
Restaura valor exacto original (incluyendo eliminar si no existía)

#### Risks
Low - solo afecta presentación DWM de juegos windowed

#### Anti-cheat
Safe - no modifica seguridad del kernel

#### Benchmark
WorkloadDependent - beneficio en latencia frame-time para DX10/11 windowed/borderless

#### UI behavior
Card con Current->Target, Bucket Gaming, requiere reiniciar juego

### enable-vrr
Gestiona VRR solo si display compatible

### set-games-high-performance-gpu
Asigna GPU dedicada

### disable-background-game-captures
Separa Game DVR de capturas

### disable-game-bar-auto-launch
Evita inicio automatico

### restore-default-gpu-preference **[Restore]**
Limpia tokens GPU de CA-O sin tocar el resto

### enable-auto-hdr
Visual, no FPS. En build 26100+ detecta y verifica `AutoHDREnable` dentro de `DirectXUserGlobalSettings`; en builds anteriores usa `GameBar\AutoHdrToggleState`.

### ntfs-disable-last-access
Sin last access NTFS (fsutil, acción única, requiere reinicio)

### disable-usb-selective-suspend-ac
Solo Competitive AC (powercfg, acción única)

### disable-pcie-link-state-power-saving-ac
Solo AC PCIe (powercfg, acción única)

### set-wireless-adapter-max-performance-ac
Wi-Fi max rendimiento (powercfg, acción única)

### restore-balanced-power-dc **[Restore]**
DC -> Balanced

### remove-unused-custom-power-plans
Detecta huerfanos

### ensure-trim-enabled
TRIM en SSD

### retrim-system-ssd
ReTrim SSD

### optimize-system-drive
defrag /O segun medio

### configure-storage-sense
Storage Sense completo (6 valores de una vez)

### cleanup-windows-temp
Temporales Windows (+10 min)

### cleanup-delivery-optimization-cache
Cache DO (+10 min)

### defragment-hdd-only
Desfragmenta HDD, jamás SSD

### cleanup-windows-update-cache
Caché WU (para + borra + arranca, +10 min)

### cleanup-app-caches
Cachés Discord/Spotify/Slack (+10 min, nunca sesiones)

### cleanup-prefetch-stale
Prefetch *.pf +30d (solo espacio)

### cleanup-cbs-logs
CBS *.log +30d (solo espacio)

### cleanup-crash-dumps-extended
Minidump + LiveKernelReports + MEMORY.DMP + CrashDumps por usuario (+30d)

### cleanup-gpu-shader-cache
Shaders NVIDIA/AMD/Intel (+10 min, +50 MB, nunca drivers)

### cleanup-nvidia-downloader-cache
Instaladores viejos de GeForce Experience (+10 min)

### cleanup-outlook-cache
Adjuntos temp Outlook Content.Outlook +7d

### cleanup-browser-code-cache
Cachés regenerables Chrome/Edge/Teams (+10 min, nunca sesiones)

### cleanup-memory-ram
EmptyWorkingSet por proceso + purga standby en SYSTEM (efecto temporal, no acelera)

### windows-component-store-cleanup
DISM StartComponentCleanup

### windows-component-store-resetbase **[Gated: ExpertOnly+RestorePoint]**
DISM ResetBase, irreversible, acción única

### analyze-component-store **[Diagnostic]**
DISM AnalyzeComponentStore: tamaño WinSxS + recomendación (solo informa)

### free-low-storage-space **[Diagnostic]**
Umbral fijo 10 GB libres en C:

### restore-system-managed-pagefile **[Restore]**
System Managed

### enable-rss
RSS

### restore-tcp-checksum-offload **[Restore]**
TCP offload

### restore-udp-checksum-offload **[Restore]**
UDP offload

### restore-large-send-offload **[Restore]**
LSO

### configure-interrupt-moderation-for-low-latency
Solo Competitive

### disable-nic-power-saving-ac
NIC AC

### restore-windows-tcp-congestion-default **[Restore]**
Congestion TCP (netsh, acción única)

### flush-dns-cache **[Repair]**
Limpieza DNS (ipconfig, acción única)

### reset-network-stack-repair **[Repair]**
Winsock/TCP

### delivery-optimization-bandwidth-profile
DO perfil

### disable-nagle-tcp-acks
Sin Nagle: ACK inmediato

### disable-wifi-background-scan
Wi-Fi sin barridos (Expert)

### disable-unnecessary-startup-apps
Startup classification

### disable-heavy-startup-apps
High impact

### delay-safe-third-party-service-start
Delayed auto

### disable-selected-third-party-background-task
Disable tareas

### restore-sysmain-default **[Restore]**
Restaura SysMain

### restore-windows-search-default **[Restore]**
Restaura Search

### create-restore-point-before-optimization-batch
SRSetRestorePoint

### cleanup-print-spooler-jobs **[Repair]**
Vacía *.SPL/*.SHD con Spooler detenido (pide confirmación)

### pending-reboot-maintenance **[Diagnostic]**
Detecta reboot

### optimize-startup-recovery-state **[Diagnostic]**
Audita boot
