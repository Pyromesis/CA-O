# Threat Model — CA-O 2.3.1

## Scope

CA-O manipula Registry, Services, Power, Network y Boot mediante optimizaciones tipadas desde un servicio SYSTEM. El modelo cubre el canal IPC, la ejecución externa y la persistencia en `%ProgramData%\CA-O`. Overclock constituye una superficie separada: la UI elevada invoca backends NVML/ADLX y políticas de energía con snapshots, journal y checkpoints propios, sin pasar por las operaciones IPC del catálogo.

## Trust Boundaries

1. **UI (Interactive, High IL, elevada por manifiesto `requireAdministrator`) → Service (SYSTEM, High IL)** vía Named Pipe `CA-O.Privileged.v1` para las optimizaciones transaccionales del catálogo.
2. **Service → Windows** (Registry API, SCM y comandos permitidos por `CommandPolicy`).
3. **Service/UI → Filesystem** (`%ProgramData%\CA-O\{history.jsonl,snapshots/*,transactions/*,benchmarks,overclock/*}`).
4. **UI elevada → DLL del fabricante/driver** para Overclock (NVML/ADLX y política de energía), con validación de rangos, mecanismo y compatibilidad anti-cheat.

## Actors

| Actor | Capacidad |
|---|---|
| Standard User | Puede intentar lanzar la UI y conectar al pipe, pero no obtiene autorización privilegiada sin credenciales/elevación de administrador |
| Administrator (filtrado sin elevación) | Conecta pero token sin elevación → denegado `CAO-SEC-003` |
| Administrator elevado | Autorizado para las operaciones tipadas (`CAO-SEC-001`) |
| Malicious Local User / Compromised Process en misma sesión | Intenta replay, payload malformado, flooding o command injection |
| Tampered Client / Tampered Data | Binario modificado, snapshots/history corruptos |
| Broken Service / Corrupted Snapshot | Crash mid-transaction, disco lleno, ACL dañada |

## Assets

- Privilegios SYSTEM, Registry `HKLM\*`, Services, Boot BCD.
- `history.jsonl`, `snapshots/{txid}/`, `transactions/{txid}.jsonl`, benchmarks y checkpoints de Overclock.
- Datos de máquina (fingerprint sin PII) y claves públicas de confianza de releases.

## Threats & Mitigations (STRIDE)

| Threat | Surface | Mitigación | Test |
|---|---|---|---|
| **Privilege escalation** vía pipe | Named Pipe ACL + impersonation | ACL: SYSTEM Full, Administrators RW, Interactive RW (conectar ≠ autorizar); `GetCallerIdentity` + `AdministratorsOnlyAuthorizer` verifica SID, grupo y elevación; `IpcRequestValidator` exige protocolo 2, RequestId GUID, nonce de 16–128 caracteres sin controles, frescura de 30 s con hasta 1 minuto de adelanto, operación/payload exactos y validaciones específicas por tipo. `OptimizationId` usa `^[a-z0-9-]{1,80}$` solo en los cinco payloads de optimización. | `PrivilegedIpcSecurityTests`, `WindowsCallerInspectorTests`, `IpcPingTests` |
| **Replay** | Reutilización de Nonce/RequestId | `ReplayCache` single-use con TTL predeterminado de **15 minutos**, capacidad acotada y expulsión de entradas antiguas. La frescura de la petición es independiente: 30 s. | `ReplayCacheTests` |
| **Spoofing / Token confusion** | Session/IL | `WindowsCallerInspector` extrae SID real, nombre, `IsAdminGroup`, `IsElevated` y `SessionId` del token del cliente. El SID se propaga además por `CallerContext` para resolver HKCU/rutas sin depender de suplantación tras un `await`. | `WindowsCallerInspectorTests` |
| **Tampering** snapshots/history | Filesystem | Snapshots: `snapshot.json` con SHA-256 en `integrity.json`, directorios por `{txid}`, validación post-escritura `SnapshotStateEquals`. History: hash chain `prevHash→hash` por línea JSONL y detección de corrupción/truncamiento. Raíz centralizada en `CaOPaths`; `scripts/harden-data-acls.ps1` configura herencia deshabilitada, SYSTEM F, Administrators M y Users RX. | `HistoryAndSnapshotPersistenceTests`, `HistoryHashChainTests`, `TransactionJournalRecoveryTests` |
| **Command injection / PATH hijacking** | `IPrivilegedCommandExecutor` | `CommandPolicy.Resolve` es la autoridad actual: 68 claves, rutas absolutas `%SystemRoot%\System32\*`, argumentos validados por clave, validadores específicos para IDs PnP y `ArgumentList` sin shell ni resolución por PATH. Las escrituras BCD permitidas usan claves `BcdEdit*` por este mismo gateway. `ElevatedCommandCatalog` está obsoleto y no es la autoridad general. | `CommandPolicyTests`, `SystemPolicyTests`, `PnpUtilPolicyTests` |
| **DoS: oversized/malformed/flood** | Pipe | Límites `MaxRequestBytes 64KB` / `MaxResponseBytes 256KB`, timeout de lectura por conexión, throttle por SID, JSON estricto y despacho concurrente acotado. | `PrivilegedIpcSecurityTests` (oversized, malformed, flood) |
| **Rollback manipulation** | Colisión de snapshots | Identidad primaria `TransactionId` GUID, nunca `OptimizationId`; `RollbackVerified` solo con `SnapshotComparison.ExactMatch`. | `RegistryExactRoundTripTests`, `OptimizationTransactionTests` |
| **Downgrade / Protocol confusion** | Protocolo | Solo se rechaza una incompatibilidad de `ProtocolVersion` con `CAO-IPC-001`; el envelope no transporta `AppVersion`. Ping/GetServiceStatus expone la versión del servicio y Ajustes la marca como desactualizada cuando difiere de la UI. | `IpcRequestValidator`, `ServiceVersionProbe` |
| **Audit tampering** | `history.jsonl` / journal | History conserva hash chain, `TimestampUtc` y `User` (nombre/SID cuando está disponible); no define campos `RequestId` ni `CallerSid`. El journal guarda `RequestedBySid`/`RequestedByName`. La corrupción genera un aviso, nunca un `PASS`. | `HistoryHashChainTests`, `TransactionJournalRecoveryTests` |
| **Cancellation leaving half-state** | Atomicidad de Apply | Hay checkpoint después de SNAPSHOT y antes de APPLY; durante APPLY/VERIFY se usa `CancellationToken.None` y una cancelación pendiente se marca `CancellationDeferred`. | `CancellationSafetyTests` |
| **Update substitution / malicious release** | GitHub Release assets | El **ZIP completo estable** publica `*.manifest.json` + `*.manifest.sig` (RSA-3072, PKCS#1/SHA-256). Updater y `CA-O.Setup` verifican firma contra las anclas `primary` y `recovery`, después asset/versión/tamaño/SHA-256, y fallan cerrados. El sidecar `.sha256` aislado no autoriza instalación. | `ReleaseVerificationTests`, `scripts/verify-release.ps1` |
| **Overclock backend abuse** | UI elevada → NVML/ADLX/política | Catálogo de knobs y rangos, snapshots y read-back, journal/checkpoints, puertas de mecanismo y anti-cheat. No hay API para ejecutar comandos arbitrarios ni se instala un driver kernel propio. | Suites `Overclock*Tests`, `GameOverclockPolicyTests` |

## Residual Risks & Acceptance

- **ETW attribution por driver**: muestreo `%DPC`/`%Interrupt` por contadores, no por traza kernel; se presenta como contribuyente observado, no como causa raíz confirmada.
- **WPR ETW collector**: requiere trazas kernel futuras; no se finge precisión.
- **Compromiso de una clave de firma de releases**: si un `.pfx` se filtra, un atacante puede firmar manifiestos que CA-O aceptaría. Mitigación: PFX con contraseña, ACL restringida, contraseña separada y dos raíces (`Primary` diaria, `Recovery` offline). Las versiones instaladas seguirán aceptando `Primary` hasta actualizar; la recuperación no revoca retroactivamente ni gana una carrera de versiones.
- **Releases anteriores al manifiesto firmado**: no se auto-instala con el updater nuevo; requieren descarga manual. Es el precio de no aceptar paquetes sin procedencia verificable.
- **Authenticode ausente / SmartScreen**: la firma RSA del manifiesto no es una firma de editor de Windows. En 2.3.1 los ejecutables distribuidos pueden mostrar SmartScreen; los mecanismos no se presentan como sustitutos.
- **DLL search order / Binary replacement**: los comandos usan rutas absolutas y los paquetes firmados verifican procedencia. Los servicios se configuran como `delayed-auto`. Builds con `package.ps1 -SkipSigning` no son publicables.
- **Discrepancia `RecoverTransaction` en 2.3.1**: la operación está declarada, pero el validador genérico la rechaza antes del dispatch. No se considera un canal de recuperación IPC verificado; la limitación queda explícita en [IPC_PROTOCOL.md](IPC_PROTOCOL.md) y [TRANSACTIONS.md](TRANSACTIONS.md).

## Verification

- `scripts/verify.ps1` ejecuta 12 gates de build, pruebas, contratos, empaquetado, hashes, SBOM, versión, servicio y seguridad; CI añade NuGet audit, CodeQL y dependency review.
- Los instaladores configuran el servicio `CAO.Privileged` como `delayed-auto` y recovery `restart/5000/restart/10000/reboot/60000` con reset 86400. El script manual comprueba el arranque y el reset; no todos los instaladores verifican íntegramente cada valor tras configurarlo.

## Response

Reporte privado al mantenedor con reproducción y versión; revisar antes los logs para no adjuntar datos personales. Véase la sección «Reporte de vulnerabilidades» de [SECURITY.md](SECURITY.md).
