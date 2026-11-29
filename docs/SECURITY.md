# Política de seguridad de CA-O

## Modelo de amenazas

CA-O manipula configuración crítica de Windows. Las superficies relevantes son: (1) el canal IPC entre UI elevada (`requireAdministrator`, UAC siempre) y el servicio SYSTEM para las mutaciones del catálogo transaccional, (2) la ejecución de herramientas externas, (3) los archivos de estado en `%ProgramData%` y (4) los backends directos de Overclock desde la UI elevada, con snapshots, journal y checkpoints propios. Véase [THREAT-MODEL.md](THREAT-MODEL.md).

## Controles implementados

### Canal privilegiado (v2 + Ping health)

- Named Pipe `CA-O.Privileged.v1` con ACL restrictiva `NamedPipeServerStreamAcl` (SYSTEM Full, Administrators R/W, Interactive R/W — conectar ≠ autorizar), una instancia por conexión y despacho concurrente acotado.
- `GetCallerIdentity()` vía `RunAsClient()` + `WindowsCallerInspector` (SID real, nombre, `SessionId` del token y elevación).
- Validación `IpcRequestValidator`: `ProtocolVersion == 2`, `RequestId != Empty`, nonce de 16–128 caracteres sin controles, antigüedad máxima de 30 s y adelanto máximo de 1 minuto, operación enumerada y payload polimórfico exacto. La regex de `OptimizationId` (`^[a-z0-9-]{1,80}$`) se aplica a los cinco payloads de optimización; las demás operaciones tienen sus propias reglas.
- **Ping / GetServiceStatus**: health check sin `OptimizationId` y sin suplantación. Devuelven versión, protocolo, PID, condición SYSTEM y estado/capacidades.
- Protección anti-replay: RequestId y nonce de un solo uso durante un TTL predeterminado de **15 minutos**, con capacidad acotada. Es independiente de la frescura de 30 s. Request ≤ 64 KB, response ≤ 256 KB.
- **Allowlist de 18 operaciones declaradas**: `ApplyOptimization`, `RevertOptimization`, `VerifyOptimization`, `DetectOptimization`, `CaptureSnapshot`, `Ping`, `GetServiceStatus`, `SetDns`, `SetTimerResolution`, `FixDriver`, `InstallDriver`, `RemovePhantomDevices`, `SearchDriverUpdates`, `InstallDriverUpdates`, `ExportDriver`, `SearchCatalogDrivers`, `DownloadCatalogDriver` y `RecoverTransaction`. No existe «ejecutar comando». `SetTimerResolution` valida 5000..156250 unidades de 100 ns.
- **Excepción conocida en 2.3.1:** `RecoverTransaction` está declarada, pero el validador genérico la rechaza antes del dispatch; no se considera un flujo IPC extremo a extremo verificado. Detalle en [IPC_PROTOCOL.md](IPC_PROTOCOL.md).
- Auditoría: `requestedBy SID/Name → executedBy SYSTEM, op, accepted, code`.

### Autorización por token

Tras `RunAsClient()` + `WindowsIdentity.GetCurrent()`, el servicio inspecciona SID, grupo Administrators, elevación y `SessionId` mediante `AdministratorsOnlyAuthorizer`:

- Permitido: token elevado con grupo Administrators, o SID en la lista configurada.
- Denegado: usuario estándar (`CAO-SEC-005`), admin sin elevación/token filtrado (`CAO-SEC-003`) o SID inválido (`CAO-SEC-004`).
- El SID se propaga por `CallerContext` para resolver HKCU y rutas de perfil incluso después de un `await`; no hay fallback silencioso a SYSTEM.

### Ejecución externa

- `CommandPolicy.Resolve` es la autoridad actual, con **68 claves `SystemCommandKey`**, rutas absolutas `%SystemRoot%`, argumentos validados por clave y validadores específicos para IDs PnP legítimos.
- `SystemCommandGateway` ejecuta con `UseShellExecute=false` y `ArgumentList`: sin shell, PATH lookup, chaining ni redirección. Toda desviación se rechaza con `CAO-SEC-010`.
- Las escrituras BCD permitidas (`DisableVbs`, `SetBootTimeout`) también pasan por este gateway con claves `BcdEdit*`; algunas lecturas BCD tienen una ruta directa acotada. `ElevatedCommandCatalog` está obsoleto y no es la autoridad general.

### Datos y red

- `history.jsonl` y snapshots no deben contener secretos ni entrada personal del usuario. Los snapshots restauran ausencias (DELETE), no valores por defecto inventados.
- Sin telemetría ni analítica. Existe una comprobación automática de actualizaciones unos 20 s después de abrir; la descarga se inicia al actualizar. Drivers, Red gaming, bufferbloat, DNS y traceroute tienen conexiones propias, descritas en el inventario completo de [PRIVACY.md](../PRIVACY.md).
- `CAO_STARTUP_LOG` es una ruta de archivo opcional para tiempos locales de arranque, no telemetría.

### Cancelación segura

Existe un checkpoint después de SNAPSHOT y antes de APPLY. Durante APPLY/VERIFY se usa `CancellationToken.None` para no dejar un cambio a medias; una cancelación pendiente se marca `CancellationDeferred` al cerrar.

### Verificación estricta

`VerificationStatus { Passed, Failed, Unknown, NotApplicable }`. `Unknown` **no equivale a `Passed`**:

- Reversible: tras reintentos, provoca rollback (`CAO-VERIFY-002`).
- Irreversible ya aplicada: puede cerrar con `Commit` y advertencia de verificación no concluyente, sin afirmar que la lectura pasó ni intentar una reversión inexistente.
- `Failed` en irreversible produce `Failed` y conserva la evidencia.

### Gaming — bloqueo real

`GameCompatibilityPolicy` clasifica `SAFE/CAUTION/BLOCKED`. `disable-vbs` y los ajustes sensibles se bloquean (`CAO-GAME-001`) si se detecta Vanguard, EAC o BattlEye. `OptimizationEngine.ApplyAsync` valida antes de la transacción en Core y Privileged, no solo en la UI. `Expert` no salta los bloqueos críticos. Overclock aplica además una puerta por mecanismo: los backends kernel se cierran con anti-cheat; las APIs del fabricante y políticas de Windows se evalúan por separado.

### Instalador y servicio

`CA-O.UI`, `CA-O.InstallerGui` y `CA-O.Setup` requieren administrador. En 2.3.1, `CA-O.Setup.exe` ocupa aproximadamente **135,3 MiB**, es self-contained single-file, instala en `C:\Program Files\CA-O`, configura `CAO.Privileged` como `delayed-auto` con recovery y crea atajos. `CA-O-Setup-GUI-x64.zip` ocupa **88,5 MiB** y contiene el instalador gráfico; si no encuentra el payload local, lo descarga y comprueba que el ZIP contiene los ejecutables necesarios, pero **no verifica el manifiesto firmado en este flujo**. El ZIP completo de aplicación es la opción offline. Log: `%TEMP%\CA-O-Setup*.log`.

El instalador Inno clásico tiene su propio desinstalador y exige Windows 11 (`MinVersion=10.0.22000`), aunque el proyecto de la app declare compatibilidad con Windows 10 1809+.

### Cadena de suministro

- CI ejecuta CodeQL, NuGet audit y dependency review; Dependabot está configurado semanalmente.
- **Actualizaciones con firma obligatoria:** el **ZIP completo estable** publica `*.manifest.json` (schema, versión, asset, tamaño y SHA-256) y `*.manifest.sig` (RSA-3072, PKCS#1 v1.5/SHA-256 sobre los bytes exactos del manifiesto). La app y `CA-O.Setup` verifican contra las anclas públicas autofirmadas `primary` y `recovery` compiladas en `ReleaseTrust`, y fallan cerrados si falta o no valida la firma, o si asset/versión/tamaño/hash difieren. El SHA-256 aislado no autoriza instalación. Esta afirmación no se extiende al ZIP del instalador GUI.
- **Dos raíces de confianza:** `Primary` firma el día a día; `Recovery` debe permanecer offline. Las versiones instaladas siguen aceptando `Primary` hasta actualizar: la transición no revoca retroactivamente una clave comprometida.
- **Clave privada protegida:** el PFX nunca se guarda sin contraseña. Los scripts permiten generarla/protegerla, cifrar la contraseña con DPAPI y endurecer ACL. La contraseña y la copia de recuperación deben guardarse en un medio separado.
- `scripts/package.ps1` firma el paquete completo estable y falla si no encuentra la clave, salvo `-SkipSigning` para builds locales no publicables. `scripts/verify-release.ps1` valida el manifiesto antes de publicar.
- **Firma de release ≠ Authenticode:** la firma RSA prueba procedencia e integridad para CA-O; Authenticode es la firma de editor que Windows/SmartScreen evalúan. `CAO_SIGN_THUMBPRINT` habilita la firma Authenticode opcional, pero no sustituye al manifiesto ni garantiza reputación SmartScreen.
- Los scripts de release generan `SHA256SUMS.txt` y SBOM CycloneDX 1.7 en `artifacts/sbom/bom.json` (67 componentes en 2.3.1). El SBOM no está dentro del ZIP ni debe darse por publicado como asset salvo que se adjunte expresamente.

## Reporte de vulnerabilidades

Reportar de forma privada al mantenedor del repositorio. Incluir reproducción mínima y versión afectada, revisando antes los logs para no adjuntar datos personales.
