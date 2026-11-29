<p align="center">
  <img src="assets/app-icon-minimal.png" width="88" alt="CA-O">
</p>

<h1 align="center">CA-O</h1>

<p align="center">
  <b>Plataforma nativa de rendimiento, diagnóstico y optimización para Windows 11</b><br>
  Diagnostica primero · recomienda con evidencia · aplica en transacción · revierte si falla
</p>

<p align="center">
  <a href="https://github.com/Pyromesis/CA-O/releases/latest/download/CA-O.Setup.exe"><img src="https://img.shields.io/badge/Descargar-CA--O.Setup.exe-00C2A8?style=for-the-badge&logo=windows&logoColor=white" alt="Descargar CA-O.Setup.exe"></a>
  <a href="https://github.com/Pyromesis/CA-O/releases"><img src="https://img.shields.io/github/downloads/Pyromesis/CA-O/total?style=for-the-badge&label=Descargas&color=0EA5E9" alt="Descargas totales"></a>
  <a href="#licencia"><img src="https://img.shields.io/badge/Licencia-Privada-6B7280?style=for-the-badge" alt="Licencia privada"></a>
</p>

<p align="center">
  <a href="#descarga"><b>Descarga</b></a> ·
  <a href="#capturas"><b>Capturas</b></a> ·
  <a href="#como-funciona"><b>Cómo funciona</b></a> ·
  <a href="#seguridad"><b>Seguridad</b></a> ·
  <a href="#catalogo"><b>Catálogo</b></a> ·
  <a href="#compilar"><b>Compilar</b></a>
</p>

<p align="center">
  <a href="https://www.microsoft.com/windows"><img src="https://img.shields.io/badge/Windows%2011-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows 11"></a>
  <a href="global.json"><img src="https://img.shields.io/badge/.NET%2010-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10"></a>
  <a href="https://microsoft.github.io/microsoft-ui-xaml/"><img src="https://img.shields.io/badge/WinUI%203-00B7C3?style=flat-square&logo=windows&logoColor=white" alt="WinUI 3"></a>
  <a href="https://github.com/Pyromesis/CA-O/releases/tag/v2.3.1"><img src="https://img.shields.io/badge/release-v2.3.1-blue?style=flat-square" alt="Release"></a>
  <a href="#pruebas"><img src="https://img.shields.io/badge/tests-2711%20passed-brightgreen?style=flat-square" alt="Tests"></a>
  <a href="#pruebas"><img src="https://img.shields.io/badge/telemetr%C3%ADa-0-00C2A8?style=flat-square" alt="Sin telemetría"></a>
</p>

<p align="center">
  <img src="capturas/readme/01-panel.jpg" width="920" alt="Panel de CA-O: salud del sistema, CPU, GPU, memoria y disco">
</p>

---

## Qué es CA-O

Una aplicación **100 % nativa** para Windows, escrita en **.NET 10 + WinUI 3**. No es una lista de tweaks: **mide** hardware, térmicas, red, almacenamiento, drivers y postura de seguridad **antes** de recomendar. Las optimizaciones del catálogo se ejecutan con **snapshot previo y verificación**; las reversibles añaden rollback verificado y las irreversibles se marcan explícitamente. Overclock usa sus propios backends, journal y checkpoints.

| | | | |
|:---:|:---:|:---:|:---:|
| **129**<br>optimizaciones transaccionales | **13**<br>páginas nativas | **2.711**<br>tests en verde | **0**<br>telemetría externa |

**La pregunta que guía el diseño:** *¿cuál es la mejor configuración para ESTE Windows, ESTE hardware, ESTE driver, ESTE juego y ESTE objetivo?* — no *¿qué tweaks tiene Internet?*

| Pilar | Qué significa en la práctica |
|---|---|
| **Diagnose** | Proveedores WMI/Registry en paralelo con timeout de 5 s. Si un dato falta, se muestra «no disponible»; nunca se inventa |
| **Optimize** | `RecommendationEngine` asigna **un bucket** por optimización consultando el contexto real del equipo |
| **Benchmark** | Mediana de trials y suelo de ruido del **3 %**. Veredictos: *Mejora medible*, *Sin mejora* o *Regresión*. No se simulan FPS |
| **Recover** | Snapshot antes de mutar, journal por transacción, hash-chain en el historial y verificación post-reversión |
| **Overclock** | Catálogo declarativo de knobs, búsqueda por bisección y delta **no aditivo** (nunca se atribuye el total a un solo ajuste) |

---

<a id="como-funciona"></a>

## Cómo funciona

```mermaid
flowchart LR
    subgraph UI["CA-O.UI · WinUI 3"]
        A1["Panel y diagnóstico"]
        A2["Recomendaciones"]
        A3["Benchmark y overclock"]
    end

    subgraph IPC["IPC autenticado"]
        P["Named Pipe<br/>IpcRequest v2"]
    end

    subgraph SVC["CA-O.Privileged · SYSTEM"]
        V["Validación<br/>nonce · replay · ACL"]
        E["OptimizationEngine<br/>transaccional"]
    end

    WIN[("Windows<br/>Registry · SCM · WMI<br/>powercfg · netsh · BCD")]
    DATA[("Snapshots · journal<br/>history hash-chain")]

    A1 -->|"lecturas"| WIN
    A3 -->|"mediciones"| WIN
    A2 --> P
    P --> V
    V --> E
    E -->|"escrituras"| WIN
    E --> DATA
```

- La UI **siempre eleva** (`requireAdministrator`). Las escrituras de las **optimizaciones del catálogo** cruzan el pipe hacia `SYSTEM`; Overclock usa backends directos NVML/ADLX y políticas de energía con snapshots, journal, checkpoints y puertas anti-cheat propias.
- Sin servicio se conservan diagnóstico, benchmark y las rutas de Overclock soportadas por el hardware; las optimizaciones transaccionales que dependen del servicio quedan en **modo solo lectura**.
- El servicio se configura como `delayed-auto`. Al abrir, la app solo comprueba su estado mediante Ping; el arranque o la reparación se realiza desde **Ajustes → Servicio privilegiado**, o manualmente con `sc.exe start CAO.Privileged`.

### Arranque visible y más fluido (2.3.1)

- Tras la primera activación se restaura siempre la ventana; un `SC_MINIMIZE` inicial no puede dejarla minimizada. La preferencia de minimizar a la bandeja solo actúa después.
- El análisis previo se hidrata en segundo plano y se espera esa misma tarea antes de lanzar otro análisis, sin bloquear el primer frame ni duplicar trabajo.
- La consulta WMI del disco sale del hilo UI y usa una caché por volumen de 10 minutos; las respuestas tardías se descartan al cambiar de página.
- `CAO_STARTUP_LOG` acepta una **ruta de archivo** para registrar etapas y tiempos locales de arranque.

| Etapa medida en la misma máquina | 2.3.0 | 2.3.1 |
|---|---:|---:|
| Ventana activada | 3,49 s | 1,68–2,35 s |
| Panel interactivo | 4,67 s | 2,27–3,23 s |

La ventana quedó en estado `Normal`. Son mediciones locales de arranque, no una promesa universal de rendimiento.

### Una optimización, paso a paso

```mermaid
sequenceDiagram
    autonumber
    participant UI as CA-O.UI
    participant S as CA-O.Privileged
    participant W as Windows
    participant D as Datos

    UI->>S: ApplyOptimization (IpcRequest v2)
    S->>W: PRECHECK + COMPAT
    S->>D: SNAPSHOT (antes de mutar)
    S->>W: APPLY
    S->>W: VERIFY
    alt Verificado
        S->>D: COMMIT (journal + history)
        S-->>UI: OK + TxId
    else Falla o Unknown
        S->>W: ROLLBACK
        S->>W: RE-VERIFY
        S-->>UI: Rollback verificado
    end
```

- **Aplicar recomendados** procesa todos los IDs en orden, aísla cada fallo y continúa; no revierte los éxitos anteriores. La primitiva `MultiOptimizationTransaction`, cuando se usa, sí se detiene en el primer fallo y revierte los commits `Safe`/`Low` anteriores.
- Hay un checkpoint de cancelación después de `SNAPSHOT` y antes de `APPLY`; durante `APPLY`/`VERIFY` se evita cancelar a medias.
- `VerifyAsync` distingue `Passed`, `Failed`, `Unknown` y `NotApplicable`. **`Unknown` nunca equivale a `Passed`**: en reversibles provoca rollback; en irreversibles ya aplicadas puede cerrar con advertencia de verificación no concluyente.

---

<a id="seguridad"></a>

## Seguridad por diseño

```mermaid
flowchart TB
    U(["Usuario"]) -->|"UAC"| UI["CA-O.UI<br/>requireAdministrator"]
    UI -->|"IpcRequest v2<br/>GUID + nonce + 30 s"| PIPE["Named Pipe<br/>ACL restrictiva"]
    PIPE --> SVC["CA-O.Privileged<br/>LocalSystem"]
    SVC -->|"18 operaciones tipadas declaradas"| WIN["Windows"]
    UI -.->|"servicio ausente"| RO["Catálogo: solo lectura<br/>Overclock soportado disponible"]
    SVC -.->|"nunca"| NO["Shell · HTTP · comandos libres"]
```

| Superficie | Control |
|---|---|
| **Canal** | Named Pipe con ACL (`SYSTEM`, `Administrators`, `Interactive`), identidad del cliente por `RunAsClient()` y `SessionId` |
| **Petición** | Protocolo v2, `RequestId` GUID, nonce de 16–128 caracteres, antigüedad máxima de 30 s, adelanto máximo de 1 minuto y tamaño máximo de 64 KB |
| **Replay** | `ReplayCache` de un solo uso con TTL de 15 minutos y aceptación atómica; la frescura de la petición es de 30 s |
| **Operaciones** | Allowlist de **18 operaciones tipadas declaradas**. No existe «ejecutar comando». La limitación de `RecoverTransaction` en 2.3.1 está documentada en el protocolo |
| **Ejecución** | `CommandPolicy` con rutas absolutas de `%SystemRoot%\System32`, 68 claves y argumentos validados por clave; sin shell, PATH lookup, chaining ni redirección |
| **Integridad** | Snapshots con SHA-256, journal por `txid` e historial encadenado por hash |

> `disable-vbs` y los ajustes sensibles se **bloquean** (`CAO-GAME-001`) si se detecta Vanguard, EAC o BattlEye. `ExpertMode` no salta ese bloqueo.

Detalle completo en [SECURITY.md](docs/SECURITY.md) y [THREAT-MODEL.md](docs/THREAT-MODEL.md).

---

<a id="capturas"></a>

## Capturas

> Capturas reales de **CA-O 2.2.21** en Windows 11 a 2560×1440, sin IPs, usuarios ni datos de red personales.

| Analizar | Optimizar |
|:---:|:---:|
| <img src="capturas/readme/02-analizar.jpg" width="600" alt="Analizar: salud por dimensión y benchmark DNS"> | <img src="capturas/readme/03-optimizar.jpg" width="600" alt="Optimizar: tarjetas con evidencia, riesgo y filtros"> |
| Salud 0–100 por dimensión, hallazgos y DNS medido | Buckets, diff Before/After y lote de recomendadas |

| Limpieza | Red gaming |
|:---:|:---:|
| <img src="capturas/readme/04-limpieza.jpg" width="600" alt="Limpieza: temporales, papelera y timer resolution"> | <img src="capturas/readme/05-red-gaming.jpg" width="600" alt="Red gaming: latencia a 21 regiones, monitor y QoS"> |
| Temporales, cachés, DNS y timer de 0,5/1,0 ms | Ping, jitter y pérdida a 21 regiones en tiempo real |

| Solucionar | Drivers |
|:---:|:---:|
| <img src="capturas/readme/06-solucionar.jpg" width="600" alt="Solucionar: audio, vídeo, red y sistema"> | <img src="capturas/readme/07-drivers.jpg" width="600" alt="Drivers: inventario, conflictos y originales del fabricante"> |
| Reparaciones directas con efecto real | Inventario WMI, conflictos y `pnputil` por dispositivo |

| Benchmark | Overclock |
|:---:|:---:|
| <img src="capturas/readme/08-benchmark.jpg" width="600" alt="Benchmark: flujo A/B con suelo de ruido del 3 %"> | <img src="capturas/readme/09-overclock.jpg" width="600" alt="Overclock: tuning por vendor y puerta anti-cheat"> |
| Línea base → aplicar → medir → veredicto | Tuning real por vendor con recovery D4 y anti-cheat |

| Restaurar | Historial |
|:---:|:---:|
| <img src="capturas/readme/10-restaurar.jpg" width="600" alt="Restaurar: snapshots por TransactionId y reversión verificada"> | <img src="capturas/readme/11-historial.jpg" width="600" alt="Historial: timeline auditable con hash-chain"> |
| Snapshot por `TxId` y reversión verificada | Timeline auditable e integridad del hash-chain |

| Ajustes | Tutorial |
|:---:|:---:|
| <img src="capturas/readme/12-ajustes.jpg" width="600" alt="Ajustes: tema, idioma, modo experto, servicio y updates"> | <img src="capturas/readme/13-tutorial.jpg" width="600" alt="Tutorial: tour guiado y capítulos de ayuda"> |
| Tema, idioma, `ExpertMode`, servicio y auto-update | Tour guiado por la app y ayuda contextual |

---

## Páginas

| Página | Qué hace |
|---|---|
| **Panel** | Salud global, CPU/GPU/RAM/disco, estado del servicio y próximo paso |
| **Analizar** | Análisis paralelo, salud 0–100 por dimensión, hallazgos, DPC/ISR y benchmark DNS |
| **Optimizar** | Tarjetas con bucket, evidencia, riesgo, compatibilidad y diff Before/After |
| **Limpieza** | Temporales por optimización, papelera, DNS y timer resolution vía IPC |
| **Red gaming** | Ping/jitter/pérdida a 21 regiones, monitor 1 Hz, traceroute con diagnóstico y QoS |
| **Solucionar** | Audio, Bluetooth, vídeo, Windows Update, reloj, impresión y Explorador |
| **Drivers** | Inventario WMI, conflictos, `pnputil` por dispositivo y originales del fabricante |
| **Benchmark** | Flujo guiado de 5 pasos con mediana y suelo de ruido del 3 % |
| **Overclock** | 6 secciones, tuning real por vendor, recovery D4 y puerta anti-cheat |
| **Restaurar** | Snapshots por `TransactionId`, integridad SHA-256 y reversión verificada |
| **Historial** | Timeline de `history.jsonl`, filtros y verificación del hash-chain |
| **Ajustes** | Tema, idioma, `ExpertMode`, servicio privilegiado, updates y bandeja |
| **Tutorial** | Tour guiado por la app y capítulos de ayuda |

---

<a id="catalogo"></a>

## Catálogo

**129 optimizaciones en producción** + 13 retiradas que permanecen en `AllLegacy` solo para trazabilidad. Cada entrada declara qué cambia, por qué, con qué evidencia, qué riesgo y seguridad afecta, si es reversible y cómo se verifica.

| Área | Ejemplos |
|---|---|
| **Performance** | Efectos visuales, transparencia, indexado, menú, timer, prioridad de primer plano |
| **Gaming** | Game Mode, HAGS, VRR, MMCSS, cola de ratón, precisión 1:1, QoS de juegos |
| **Red** | TCP/UDP, RSS, Nagle, DNS, Wi-Fi, RSC, EEE, roaming y ancho de banda de Windows Update |
| **Almacenamiento** | TRIM, defrag, hibernación, WinSxS, temporales y cachés de apps/juegos |
| **Energía** | Planes, USB/PCIe, Wi-Fi en AC y limpieza de planes huérfanos |
| **Privacidad** | Telemetría, Copilot, widgets, sugerencias y arranque de OneDrive |
| **Arranque** | Apps, servicios y tareas de terceros clasificados por impacto |
| **Sistema** | Punto de restauración, reboot pendiente y auditoría de recuperación |
| **Solucionar** | Audio, BT, compositor, Windows Update, reloj, impresión, Search y Explorador |

**Proyecciones honestas:** 89 en el lote por defecto (`BatchDefault`), 27 reparaciones (`RepairActions`), 4 diagnósticos de solo lectura (`Diagnostics`) y 9 restauraciones (`Restores`). Es una proyección, no un borrado: `All` sigue teniendo 129 y todo ID resuelve.

📖 [Catálogo completo, con evidencia, riesgo y flags](docs/OPTIMIZATION-CATALOG.md)

### Perfiles

| Perfil | Enfoque | Expert |
|---|---|:---:|
| **Safe** | Solo `Recommended` con riesgo `Safe`/`Low` | No |
| **Balanced** | `Recommended` + `Optional` seguros | No |
| **Gaming** | FPS y latencia, respetando anti-cheat | No |
| **Competitive** | Máximo gaming; permite ajustes `Low` de energía/red | No |
| **Productivity** | Equilibrio para trabajo y aplicaciones de escritorio | No |
| **PowerSaver** | Reduce consumo dentro de las reglas del perfil | No |
| **Privacy** | Privacidad y arranque | No |
| **Security** | Solo hardening reversible | No |
| **Maintenance** | Almacenamiento, sistema y reboot | No |
| **Expert** | Expone `Experimental` y `SecuritySensitive` | **Sí** |
| **Custom** | El usuario elige | — |

Ningún perfil es una lista fija: se calculan contra el `SystemContext` real. `Expert` exige confirmación y snapshot, y **no bypassa** los bloqueos críticos.

---

## Stack

| Capa | Tecnología |
|---|---|
| **Runtime** | .NET SDK **10.0.400** (`rollForward: latestFeature`) |
| **UI** | WinUI 3 / Windows App SDK **2.4.0**, Mica y `NavigationView`, sin MSIX obligatorio |
| **MVVM / DI** | CommunityToolkit.Mvvm **8.4.0** + Microsoft.Extensions.DependencyInjection **10.0.0** |
| **Datos** | WMI, Registry API, SCM, `powercfg`, `netsh`, BCD y `fsutil` |
| **Servicio** | `CA-O.Privileged` como `BackgroundService` en `LocalSystem` |
| **Pruebas** | xUnit **2.9.2** · 2.711 tests en 6 suites |
| **CI / release** | CodeQL + `dotnet audit` + Dependabot + dependency review; SBOM CycloneDX generado por los scripts de release |

Los artefactos de release son **self-contained**: no requieren runtime instalado.

---

## Requisitos

| | |
|---|---|
| **SO (app/Setup GUI)** | Windows 10 1809 (17763) o superior, **x64**. Probado en Windows 11 22H2+ |
| **SO (Inno clásico)** | Windows 11 (build 22000) o superior, x64, por `MinVersion=10.0.22000` |
| **Permisos** | Cuenta de administrador con UAC. El servicio corre como `LocalSystem` |
| **Hardware** | 4 GB de RAM, 700 MB para los archivos instalados más espacio temporal para descargar/actualizar y 1280×720 |
| **Desarrollo** | .NET SDK 10.0.400 + Windows 10 SDK 10.0.19041 + VS 2022 17.8 o `dotnet` CLI |

---

<a id="descarga"></a>

## Instalación

| Opción | Archivo | Qué contiene / requiere |
|---|---|---|
| **A · Recomendada** | [CA-O.Setup.exe](https://github.com/Pyromesis/CA-O/releases/latest/download/CA-O.Setup.exe) | Descarga el ZIP completo, verifica su manifiesto firmado y abre el instalador gráfico. Requiere red |
| **B · Offline completo** | [CA-O-2.3.1-win-x64.zip](https://github.com/Pyromesis/CA-O/releases/download/v2.3.1/CA-O-2.3.1-win-x64.zip) | Aplicación, servicio, desinstalador e instalador GUI (**595,1 MiB**). La release lo acompaña de `.sha256` y manifiesto `.json` + `.sig` como assets separados |
| **C · Instalador GUI** | [CA-O-Setup-GUI-x64.zip](https://github.com/Pyromesis/CA-O/releases/latest/download/CA-O-Setup-GUI-x64.zip) | Solo el instalador gráfico (**88,5 MiB**). **No es offline por sí solo**: descarga el payload si no lo encuentra junto al paquete |
| **D · Clásica (Windows 11)** | [CA-O-Instalador.exe](https://github.com/Pyromesis/CA-O/releases/latest/download/CA-O-Instalador.exe) | Inno Setup con app, servicio y atajos (**132,1 MiB**) |
| **E · Portable** | `ui/CA-O.UI.exe` del ZIP completo | Sin instalar el servicio: diagnóstico, benchmark y Overclock soportado; catálogo transaccional en modo solo lectura |

Para una **instalación offline con B**, descomprime el ZIP conservando su estructura y ejecuta como administrador `gui-installer\CA-O.InstallerGui.exe`. El instalador localiza `ui`, `service` y `uninstall` en las carpetas hermanas; no las separes. Comprueba antes el `.sha256`; el manifiesto `.sig` es la verificación de procedencia que aplican el updater y `CA-O.Setup` al descargar.

Las opciones de instalación piden UAC, copian la app a `C:\Program Files\CA-O`, configuran el servicio `delayed-auto` con recuperación y crean los atajos. Log del instalador GUI: `%TEMP%\CA-O-Setup-Gui.log`.

La firma RSA del manifiesto cubre el **ZIP completo**, no convierte los ejecutables en firmas Authenticode. En 2.3.1 los instaladores no tienen firma Authenticode comercial y SmartScreen puede mostrar un aviso.

<details>
<summary><b>Instalación manual del servicio</b></summary>

```powershell
# PowerShell como administrador
powershell -ExecutionPolicy Bypass -File scripts/install-privileged-service.ps1
sc.exe start CAO.Privileged
sc.exe query CAO.Privileged    # STATE: 4 RUNNING
sc.exe qc CAO.Privileged       # START_TYPE: AUTO_START (DELAYED)
```

También puedes usar **Ajustes → Servicio privilegiado → Instalar ahora**: repara el servicio sin necesidad del repositorio.

</details>

**Desinstalación:** con Setup/Installer GUI (opciones A–C), usa `C:\Program Files\CA-O\uninstall\CA-O.Uninstaller.exe` elevado o **Programas y características → CA-O**. Con Inno clásico (D), usa su desinstalador desde Programas y características: esa opción no copia `uninstall\CA-O.Uninstaller.exe`. La desinstalación detiene/elimina el servicio y retira atajos y entrada ARP; los datos locales conservados dependen del flujo.

---

<a id="compilar"></a>

## Desarrollo

```powershell
dotnet restore CA-O.sln
dotnet build CA-O.sln -c Debug
dotnet run --project src/CA-O.UI --configuration Debug

powershell -ExecutionPolicy Bypass -File scripts/verify.ps1         # 12 gates
powershell -ExecutionPolicy Bypass -File scripts/build-release.ps1  # release + SBOM
powershell -ExecutionPolicy Bypass -File scripts/package.ps1        # ZIP + SHA-256 + manifiesto firmado
powershell -ExecutionPolicy Bypass -File scripts/build-inno.ps1     # Inno clásico + SHA-256
powershell -ExecutionPolicy Bypass -File scripts/verify-release.ps1 # hashes + firma del manifiesto
```

- **Firma de releases (obligatoria para actualizar):** el **ZIP completo estable** se publica con `*.manifest.json` y `*.manifest.sig` (RSA-3072, PKCS#1/SHA-256). El updater y `CA-O.Setup` verifican la firma contra las anclas `primary` y `recovery` de `ReleaseTrust` y fallan cerrados si falta, no valida o el asset/versión/tamaño/SHA-256 no coincide. La clave privada vive fuera del repo, protegida con contraseña; `recovery` debe guardarse offline. `package.ps1` firma y `verify-release.ps1` comprueba antes de publicar.
- **Firma Authenticode (opcional y distinta):** `CAO_SIGN_THUMBPRINT` habilita `scripts/sign.ps1` para los ejecutables con timestamp. Es la firma de editor que Windows/SmartScreen evalúan; no sustituye al manifiesto ni garantiza reputación.
- **Versionado:** `Version.props` alimenta MSBuild; `BuildConstants.ProductVersion` alimenta `AppVersion` y los scripts de empaquetado. El gate 9 de `verify.ps1` comprueba que coincidan; no debe afirmarse que `AppVersion` se propaga automáticamente desde `Version.props`.
- **Empaquetado:** `artifacts/release/` contiene `ui`, `service`, `gui-installer`, `uninstall`, `setup` y `SHA256SUMS.txt`. El SBOM se genera aparte en `artifacts/sbom/bom.json`; no se incluye en el ZIP. El ZIP completo añade `.sha256`, `.manifest.json` y `.manifest.sig`.
- **Assets de la release 2.3.1 (9):** ZIP completo + `.sha256` + manifiesto JSON/firma (4), Inno + `.sha256` (2), `CA-O-Setup-GUI-x64.zip` (1), `CA-O.Setup.exe` (1) y `SHA256SUMS.txt` (1). `bom.json` no está entre los assets publicados.

---

## Pruebas

| Suite | Cubre | Tests |
|---|---|:---:|
| `CA-O.Core.Tests` | Catálogo, transacciones, scoring, health, gaming, overclock | **1602** |
| `CA-O.Security.Tests` | IPC, replay, `CommandPolicy`, identidad y flood | **275** |
| `CA-O.Infrastructure.Tests` | Historial, snapshots, WMI, DNS y backends de overclock | **222** |
| `CA-O.UI.Tests` | ViewModels, localización, updater, tours y mascota | **535** |
| `CA-O.Integration.Tests` | E2E, recuperación de journal, capas y docs↔código | **60** |
| `CA-O.Benchmark.Tests` | Mediana, trials y suelo de ruido del 3 % | **17** |
| **Total** | **6 suites en Release** | **2711** |

```powershell
powershell -ExecutionPolicy Bypass -File scripts/test.ps1 -Configuration Release
dotnet test CA-O.sln -c Release
dotnet test CA-O.sln -c Release --filter "FullyQualifiedName~GameCompatibility"
```

`scripts/test.ps1` usa **Debug** por defecto; para reproducir los 2711 tests de la tabla hay que indicar `-Configuration Release`.

---

## Datos y privacidad

<details>
<summary><b>Rutas de persistencia</b></summary>

| Ruta | Contenido |
|---|---|
| `%ProgramData%\CA-O\analysis-state.json` | Último análisis y `LastAnalysisUtc` (schema 3, escritura atómica, `Stale` a 7 días, `VeryStale` a 14 y cuarentena si está corrupto) |
| `%ProgramData%\CA-O\history.jsonl` | Historial encadenado por SHA-256 |
| `%ProgramData%\CA-O\snapshots\{txid}\` | Snapshot + manifiesto + `integrity.json` |
| `%ProgramData%\CA-O\transactions\{txid}.jsonl` | Journal de fases para crash recovery |
| `%AppData%\CA-O\settings.json` | Tema, idioma, `ExpertMode` y estado de UI |
| `%LOCALAPPDATA%\CA-O\logs\` | `cao-ui-structured.log` (JSON) y `cao-ui-crash.log` |

Las ACL de `%ProgramData%\CA-O` se endurecen con `scripts/harden-data-acls.ps1` (`SYSTEM F`, `Administrators M`, `Users RX`).

</details>

**Sin telemetría ni analítica.** La app comprueba actualizaciones automáticamente unos 20 s después de abrir; las descargas de updates/drivers y las mediciones de red tienen alcances distintos. El inventario completo de conexiones y datos locales está en [PRIVACY.md](PRIVACY.md).

---

## Solución de problemas

<details>
<summary><b>Problemas frecuentes</b></summary>

| Síntoma | Causa | Solución |
|---|---|---|
| **La app no abre** | Payload incompleto/corrupto o ejecución sin elevación | Revisa `cao-ui-crash.log`, conserva todo el ZIP self-contained y usa **Ejecutar como administrador**; no hace falta instalar Windows App SDK aparte |
| **La app se abre minimizada** | Comportamiento corregido en 2.3.1 | Actualiza a 2.3.1+. Para diagnosticar, define `CAO_STARTUP_LOG` con una ruta de archivo y revisa las etapas/tiempos registrados |
| **Servicio no disponible** (`CAO-IPC-007/008`) | Servicio detenido o no instalado | `sc.exe start CAO.Privileged` o **Ajustes → Servicio privilegiado → Instalar/Reparar** |
| **Servicio detenido tras reiniciar** | Puede seguir dentro del arranque `delayed-auto` | La apertura normal solo hace Ping. Espera o arráncalo desde Ajustes / con `sc.exe start` |
| **Access denied al arrancar el servicio** | Falta elevación | Ejecuta la consola como administrador |
| **Análisis «no disponible»** | WMI bloqueado o timeout | Revisa `cao-ui-structured.log`; los providers marcan warning, no crashean |
| **Optimización `BLOCKED CAO-GAME-001`** | Anti-cheat detectado | Es intencional. Usa el perfil `Balanced` o retira el anti-cheat |
| **El snapshot no revierte** | Optimización `NotReversible` o reversión fuera de política | No se inventa una restauración; revisa el mensaje y la evidencia conservada |
| **Historial con `corruptedCount`** | Líneas corruptas en `history.jsonl` | `ReadLast` las salta y se muestra un aviso; no hay crash |
| **Error 404 al instalar** | Asset movido o URL obsoleta | Usa el ZIP completo offline o `CA-O.Setup.exe` |

</details>

---

## Documentación

| Documento | Contenido |
|---|---|
| [Arquitectura](docs/ARCHITECTURE.md) | Procesos, capas, motores, ciclo transaccional y persistencia |
| [Seguridad](docs/SECURITY.md) | IPC, autorización, ejecución y cadena de suministro |
| [Modelo de amenazas](docs/THREAT-MODEL.md) | STRIDE, trust boundaries y riesgos residuales |
| [Catálogo](docs/OPTIMIZATION-CATALOG.md) | 129 optimizaciones con evidencia, riesgo y flags |
| [Protocolo IPC](docs/IPC_PROTOCOL.md) | Envelope v2, payloads y cadena de validación |
| [Transacciones](docs/TRANSACTIONS.md) | Fases, estados del journal y recuperación |
| [Contribuir](CONTRIBUTING.md) · [Changelog](CHANGELOG.md) | Flujo de trabajo y cambios por versión |

---

## Reportar un error

Escríbenos a **ca.next.project@gmail.com** con:

- Versión de CA-O (`Ajustes → Sobre CA-O`) y build de Windows (`winver`).
- Qué hacías y pasos para reproducirlo.
- Captura de pantalla si aplica.
- Logs de `%LOCALAPPDATA%\CA-O\logs\` (`cao-ui-structured.log` y `cao-ui-crash.log`).

## Contribuir

Rama `feature/*` desde `main`, tests que fallen sin el parche y `scripts/verify.ps1` en verde. Toda optimización nueva implementa `IOptimization` con `Definition` completa, reversibilidad exacta y `PreviewAsync`; si usa un comando externo, necesita su patrón en `CommandPolicy` y un test anti-inyección. Consulta [CONTRIBUTING.md](CONTRIBUTING.md).

## Licencia

Copyright (c) 2026 CA-NEXT-PROJECT. Todos los derechos reservados.

Proyecto privado: no se concede licencia de uso, copia, modificación ni distribución sin autorización expresa y escrita del titular. El instalador muestra el contrato (EULA) y continuar supone su aceptación.

[LICENSE](LICENSE) · [PRIVACY.md](PRIVACY.md) · [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

---

<p align="center"><i>CA-O 2.3.1 — Diagnóstico primero, evidencia después, transacción siempre.<br>Sin promesas, solo hechos medibles.</i></p>
