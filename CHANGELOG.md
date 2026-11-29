# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).

## [2.3.1] - 2026-11-29
### Cambiado
- **Arranque visible y más rápido.** La primera activación restaura siempre la ventana, incluso si Windows envía un `SC_MINIMIZE` inicial; la preferencia de minimizar a la bandeja solo actúa después.
- **Menos bloqueo del primer frame.** La lectura fría del análisis previo y la consulta WMI del medio del disco se hacen fuera del hilo UI, con espera coordinada antes de decidir un análisis nuevo y caché compartida por volumen.
- **Diagnóstico de arranque.** `CAO_STARTUP_LOG` permite registrar las etapas y sus tiempos sin cambiar el comportamiento de la app.
### Probado
- Arranque medido antes/después: activación **3,49 s → 2,35 s**; panel interactivo **4,67 s → 3,23 s**. Ventana en estado `Normal`, no minimizada.
- Suite Release: **2711 passed, 0 failed, 0 skipped** (Core 1602, Security 275, Infrastructure 222, UI 535, Integration 60, Benchmark 17).

## [2.3.0] - 2026-11-28
### Añadido
- **Limpieza ampliada con tres entradas acotadas:** informes Crashpad de Chrome/Edge, caché HTTP/Scratch de NuGet y descargas de Gradle. Nunca tocan perfiles, sesiones, paquetes globales ni proyectos.
- **Red gaming amplía la medición, no los tweaks:** comparación A/B con el mismo destino y muestras, bufferbloat remoto a `1.1.1.1` con descarga/subida acotadas y exportación JSON verificada de las mediciones.
- **Cuatro solucionadores nuevos:** reinicio no destructivo de servicios de Windows Update, Microsoft Store, Windows Hello y cámara. Ninguno toca juegos, anti-cheats, permisos ni datos personales.
- **Drivers completa el inventario:** filtro combinado por texto/estado, detalle por dispositivo, exportación CSV y acceso al Administrador de dispositivos.
### Corregido
- Los IDs PnP legítimos con `/` ya no se rechazan; la limpieza de dispositivos fantasma procesa lotes grandes sin superar los límites del IPC y Restaurar usa el timeout Heavy para snapshots.
- Los mensajes reales de éxito viajan ahora por IPC hasta Limpieza y Solucionar en vez de perderse tras un «Completado» genérico.
- La verificación de release comprueba la versión en `Version.props` y exige que `Directory.Build.props` la importe, en vez de buscar una versión duplicada.
### Probado
- Suite Release: **2705 passed, 0 failed, 0 skipped** (Core 1600, Security 275, Infrastructure 222, UI 531, Integration 60, Benchmark 17).

## [2.2.22] - 2026-11-02
### Seguridad
- **El updater ya no confía en el SHA-256 suelto.** Cada ZIP distribuible publica un manifiesto (`schema`, versión, asset, tamaño y SHA-256) firmado con RSA-3072/PKCS#1-SHA-256. La app y `CA-O.Setup` verifican la firma contra las dos anclas públicas autofirmadas compiladas en `CAO.Shared.Updates.ReleaseTrust` (`primary` y `recovery`) y fallan cerrados si falta el manifiesto o la firma, si no validan, o si el asset/versión/tamaño/hash no coinciden. El sidecar `.sha256` queda para verificación manual, no autoriza instalar.
- **Clave de firma protegida y con recuperación.** El PFX se reexportó con contraseña robusta sin cambiar su thumbprint; la contraseña se guarda cifrada con DPAPI y la ACL se aplica con `F` a cada fichero y herencia en la carpeta. Se añadió una segunda raíz `recovery` (RSA-3072) cuya clave privada debe mantenerse offline, para poder publicar una versión de transición si la primaria se pierde o se compromete. `protect-release-key.ps1` reexporta sin rotar la identidad, `show-release-key-password.ps1` recupera la contraseña localmente y `sign-release-manifest.ps1 -KeyRole Recovery` firma con la clave de recuperación.
- **Firma de release y Authenticode se documentan como mecanismos distintos.** La firma RSA del manifiesto prueba procedencia e integridad para CA-O; Authenticode es la firma de editor que Windows/SmartScreen evalúan. Sin certificado comercial puede seguir apareciendo el aviso de SmartScreen: la firma propia no se presenta como sustituto.
### Corregido
- **Presets de overclock fuera de su propio rango.** `nvidia.gpu.powerLimit` y `amd.gpu.powerLimit` declaraban 0–100 % mientras sus perfiles pedían 120 %. Ahora el rango de catálogo es 50–150 % (100 = stock; el backend recorta contra el mínimo/máximo real del driver) y `CatalogValidator` rechaza cualquier preset que no quepa en el rango declarado, con tests que recorren todo el catálogo.
- **Los certificados públicos del backup se quedaban sin permiso efectivo.** `icacls /T` con flags de carpeta `(OI)(CI)F` no concede acceso a los ficheros existentes; los `.cer` y `.cert.base64` podían quedar ilegibles incluso para su dueño. El barrido de ACL usa ahora `F` por fichero y deja `(OI)(CI)F` solo en la carpeta para los ficheros futuros.

## [2.2.21] - 2026-10-27
### Corregido
- **Aplicar una optimización ya no puede retirar el servicio privilegiado de CA-O.** `delay-safe-third-party-service-start` enumeraba todos los servicios automáticos y podía marcar `CAO.Privileged` como inicio retrasado. Ahora el servicio propio se excluye siempre, por nombre canónico, por nombre visible y por procedencia del binario (cualquier ejecutable bajo `Program Files\CA-O`, `ProgramData\CA-O` o el directorio de la app), aunque esté renombrado o instalado en una ruta de desarrollo. `Capture`, `Apply`, `Detect` y `Preview` comparten el mismo filtro, así que tampoco se captura ni se revierte nada del servicio propio.
- **Las optimizaciones de inicio y de tareas programadas también protegen los recursos de CA-O.** `disable-unnecessary-startup-apps` y `disable-heavy-startup-apps` no borran entradas Run de CA-O (por nombre, por ejecutable o por fabricante), y `disable-selected-third-party-background-task` no desactiva tareas propias ni tareas que ejecuten binarios de CA-O.
- **Defensa en profundidad en `ServiceManager`:** las optimizaciones ya no pueden degradar `CAO.Privileged` a Manual/Disabled ni detenerlo; solo se permite mantenerlo automático (normal o retrasado) para reparaciones.
- **"Instalar ahora" ya no borra un servicio sano por tardar en arrancar.** El wrapper de reparación espera hasta 12 s a que `delayed-auto` llegue a RUNNING, repara la configuración en sitio con `sc config` y solo recurre a `stop/delete/create` si la clave está corrupta; la recreación se reintenta y se espera a que termine el borrado marcado por `sc delete`.

## [2.2.20] - 2026-10-17
### Cambiado
- **Toda la app con la misma estructura.** Cada página tenía su propio ancho (unas encogían a su contenido, otras se salían por la derecha) y su propia cabecera; el botón de tour flotaba suelto. Ahora todas comparten un ancho fijo centrado (`PageLayout.FillViewport`) y la misma cabecera: icono con el degradado de la marca, título, subtítulo y tour a la derecha. Tarjetas con esquinas de 12 px.
- **Limpieza reorganizada.** Storage Sense ocupaba una tarjeta del alto de tres casi vacía; la limpieza profunda era una lista de toda la anchura. Nueva tarjeta "Juegos y launchers", mantenimiento agrupado y limpieza profunda en dos columnas. El modo estrecho ya no apila tarjetas una encima de otra.
- **Solucionar rediseñado por síntomas.** Antes eran botones centrados en tarjetas anchísimas; ahora rejilla de dos columnas con el síntoma, qué hace y el botón.
- **Tutorial con el estilo del resto y un capítulo por página** (12 en vez de 7), cada uno con "Ir a la sección" y "Ver su tour".
- **Restaurar solo lista lo que se puede deshacer**, con el nombre legible del cambio. Las limpiezas y reparaciones (sin estado previo) ya no muestran un "Restaurar" que no hacía nada. Historial: filtro, búsqueda y actualizar en una sola barra.
- **Red gaming:** quitada la tarjeta sobre ExitLag.
### Añadido
- **5 optimizaciones de input lag y red:** prioridad al programa en primer plano, RSC desactivado en la NIC, QoS para el chat de voz, Windows Update sin saturar la conexión en segundo plano y menos roaming en Wi-Fi Intel.
- **10 limpiezas nuevas:** Steam, Epic, Battle.net, registros de launchers, restos de instaladores de NVIDIA/AMD, informes de errores de Windows, registros antiguos del sistema, OBS Studio, VS Code y cachés de npm/pip/Yarn.
- **8 arreglos nuevos en Solucionar:** renovar IP, vaciar ARP, reiniciar Wi-Fi, servicios de Xbox/Game Pass, entrada de texto (emojis/IME), reconstruir caché de fuentes, SFC y DISM RestoreHealth. "Restablecer pila de red" visible por fin en la página.
- **Auditoría funcional del catálogo:** cada una de las 122 optimizaciones se ejecuta en la suite contra un registro en memoria y un ejecutor que valida cada comando con la lista blanca real; las de registro se aplican, verifican y revierten de forma exacta.
### Corregido
- **El tour resaltaba lo que no era.** No hacía scroll hasta el control (fuera de pantalla: todo oscuro y nada resaltado), calculaba el foco a mitad de la animación de entrada (desplazado del botón), no seguía al control al hacer scroll y la tarjeta tapaba siempre la esquina inferior izquierda. Ahora trae el control a la vista, lo sigue mientras dura el paso, coloca la tarjeta al lado sin taparlo y, si el objetivo es un texto vacío, resalta su tarjeta. 8 pasos apuntaban a controles normalmente ocultos y se reasignaron; un test nuevo lo vigila. Textos del tour con tildes.
- **Drivers sin firma, versión ni proveedor.** La consulta WMI pedía `ConfigManagerErrorCode`, que no existe en `Win32_PnPSignedDriver`; WMI respondía "Invalid query" y todos los drivers salían "Firma desconocida". Corregida y con test contra WMI real.
- **Detección de portátil del Overclock:** la consulta de batería pedía `InstanceName`, que `Win32_Battery` no tiene.
- **Auto HDR no se podía verificar en Windows 11 24H2+.** Ahora usa `AutoHDREnable` dentro de `DirectXUserGlobalSettings` en build 26100+.
- **Restaurar un ajuste de energía AC fallaba tras reiniciar** (`no-previous-index`): el índice previo solo vivía en memoria. Ahora se guarda en `ProgramData\CA-O\power-previous`.
- **SFC/DISM desde Solucionar** usaban un tiempo de espera de 120 s; ahora el largo (Heavy).
- **`disable-network-throttling` retirada:** era el ajuste NetworkThrottlingIndex vetado por la spec 75/100 con otro nombre y no tiene efecto real en juegos. Revertir y Recuperar aceptan ids retirados para que quien la aplicó pueda deshacerla.
## [2.2.19] - 2026-10-14
### Añadido
- **Página Red gaming.** Ping, jitter y pérdida reales a 21 regiones de AWS (donde alojan Fortnite, PUBG y muchos más), medidos por conexión TCP para que funcione aunque el destino bloquee ping; monitor en vivo una vez por segundo con gráfica, mediana, p95 y picos (acepta la IP:puerto del servidor del juego); traceroute con diagnóstico que dice si el lag nace en tu Wi-Fi/router, en tu proveedor o en la distancia, sin culpar a routers que solo limitan ICMP; y botón para aplicar los ajustes de red seleccionados. Sin promesas: la página explica que las rutas por servidores propios tipo ExitLag necesitan una red de servidores que CA-O no tiene.
- **7 optimizaciones nuevas (catálogo 93 → 100).** Input lag: `enable-global-timer-resolution`, `mmcss-games-task-priority`, `disable-accessibility-hotkeys`, `keyboard-fast-repeat`. Red: `prioritize-game-traffic-qos` (QoS DSCP 46 por ejecutable de 15 juegos online), `disable-network-throttling`, `disable-energy-efficient-ethernet`. Todas registro con snapshot y revert exacto, riesgo Safe/Low, sin tocar juegos ni anti-cheat.
### Corregido
- **El timer resolution no llegaba a los juegos en Windows 11.** Desde Windows 10 2004 la petición solo afecta al proceso que la hace y el servicio no tiene ventana: sin `GlobalTimerResolutionRequests` el botón de 0,5/1,0 ms no hacía nada para el juego. La tarjeta ahora lo detecta y ofrece activarlo.
- **El timer se perdía al reiniciar** y "Predeterminado" no liberaba la petición (fijaba 15,625 ms con set=TRUE). El servicio guarda la resolución elegida y la re-aplica al arrancar (`TimerResolutionKeeper`); "Predeterminado" la libera de verdad y borra lo guardado.
- **Los tests escribían en el crash log real del usuario** (~2 MB de excepciones simuladas en `%LOCALAPPDATA%\CA-O\logs\cao-ui-crash.log` tapando los crashes reales). La suite UI redirige el log a una ruta temporal desde un `ModuleInitializer`.
### Probado
- Suite 1986 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 215, Core 1030, UI 390, Integration 60). Sonda de red verificada en real: regiones por TCP, traceroute y veredicto.
## [2.2.18] - 2026-10-14
### Corregido
- **Overclock compatible con anti-cheat: ya no se bloquea todo.** Tener Vanguard o EasyAntiCheat instalado cerraba cualquier escritura y en un equipo de Valorant/Fortnite no se podia hacer overclock. Nueva puerta `OverclockAntiCheatGate` por mecanismo: solo un driver de kernel propio cierra la fila; la API oficial del driver de la GPU (NVML/ADLX) y el plan de energia de Windows siguen abiertos y la fila dice por que es seguro.
- **Automatico y perfiles filtran por backend en vez de parar en seco.** El auto antes se detenia entero al ver anti-cheat; ahora omite solo los backends de kernel, aplica lo compatible y lo cuenta como omitido con nota de compatibilidad. El tuning por knob comprueba la puerta antes del restore point.
- **Textos honestos.** Resumen, cabecera de juegos y tarjeta de auto dicen que CA-O no carga drivers ni toca el proceso ni los archivos del juego; la pagina de Overclock lo explica con ejemplos (practicas de Valorant, Creativo de Fortnite, evitar clasificatorias durante la prueba).
### Probado
- Suite 1905 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 215, Core 959, UI 380, Integration 60). 13 tests nuevos de la puerta (Valorant/Fortnite listos con Vanguard+EAC, scan fallido no cierra API vendor, backends clasificados, filtro solo-kernel).
## [2.2.17] - 2026-10-14
### Corregido
- **Perfil Rendimiento ya no apaga el turbo.** `KnobValue.FromIndex` dejaba `Scalar` a 0 y el preset agresivo (indice 2) escribia `PERFBOOSTMODE=0`: turbo apagado reportado como exito. El indice se refleja en `Scalar` y Conservador pasa a indice 1 (fabrica), nunca 0.
- **Conservador AMD ya no pone la tarjeta al maximo.** ADLX habla en offset (-10..+15) y el catalogo en % de fabrica (100 = fabrica): escribir 100 directo lo recortaba al maximo. Nueva conversion `ToCatalog/ToDriverPercent` con stock del driver o inferido del rango.
- **Offsets de reloj NVIDIA por fin disponibles.** Las versiones `16|1<<24` y `24|2<<24` no existen en `nvml.h` (una sola `v1` de 24 bytes): el driver devolvia `VERSION_MISMATCH` y los offsets nunca tenian bounds. Unificada a `24|1<<24`.
- **Tuning sin veredicto ya no cuenta como aprobado.** Nueva sonda `NvmlGpuStabilityProbe` (reloj/utilizacion/temperatura/slowdown, 1 Hz): TDR/device-lost es fallo, ventana sin 70 % de carga media es `Pending` -> estado `Unverified` con restore al ultimo bueno. Si el driver recorta al mismo valor, el recorrido corta en `CeilingReached` con el valor real.
- **Registry ya no mezcla vendors.** `AllCatalogKnobs` incluye AMD, una vez que hay GPU se ocultan los knobs de la contraria, `CompositeCeilingSource` concatena techos por vendor, y el rank de CPU deja de usar el orden del enum (PolicyOnly pisaba XTU).
- **Textos honestos.** CPU deja de decir "sin MSR no hay OC": dice que ajusta turbo/frecuencia maxima del plan. Perfiles advierten que son valores fijos sin prueba; el auto avisa que necesita juego/benchmark con carga. Tour de Overclock actualizado.
### Probado
- Suite 1892 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 215, Core 947, UI 379, Integration 60). 19 tests nuevos de correctness (turbo, Pending-no-pass, clamp, NVML version, AMD % stock, sonda GPU, rank CPU).
## [2.2.16] - 2026-10-13
### Corregido
- **El aviso de ajustes pendientes ya dice cuales y como resolverlos.** Nombra cada ajuste pendiente, cuantos son y manda a la seccion 05 ESTABILIDAD con Revertir/Mantener/Descartar, en vez del generico "Resuelvelos primero".
### Probado
- Suite 1873 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 943, UI 377, Integration 60).
## [2.2.15] - 2026-10-13
### Cambiado
- **Temporales: cae todo lo de hace mas de 10 minutos.** Windows Temp, Delivery Optimization, Windows Update, caches de app, CodeCache de navegadores, shaders de GPU y descargador NVIDIA borran con retencion de 10 min (antes 1 dia, y 4 ni miraban la edad). Conservan su umbral con motivo: Outlook 7d, CBS/dumps 30d, Prefetch 30d (vaciarlo empeora el arranque).
### Probado
- Suite 1872 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 943, UI 376, Integration 60). 12 tests nuevos de retencion (frontera 11 cae / 9 se respeta).
## [2.2.14] - 2026-10-13
### Anadido
- **Punto de restauracion obligatorio antes de overclock.** Las tres vias de escritura (perfil, tuning por knob, automatico) crean si o si un punto de restauracion del sistema (`SystemRestore` por WMI) antes de tocar nada; si no se puede crear, no se escribe (ni journal, ni checkpoints, ni driver). Vale tambien ante cancelacion o error.
### Probado
- Suite 1860 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 931, UI 376, Integration 60). 6 tests nuevos de la puerta.
## [2.2.13] - 2026-10-13
### Anadido
- **Overclock automatico con propuesta.** Boton en la tarjeta 00 PERFIL que recorre cada control escribible con biseccion hasta su techo (mismo `TuningEngine`, checkpoints, recovery D4 y puerta anti-cheat; se detiene si hay anti-cheat o ajustes pendientes). Al terminar PROPONE el perfil validado y el usuario pulsa Aplicar: nunca muta silicio sin confirmacion.
- **Tarjeta de perfil solo-accionable.** La telemetria de solo lectura vive en su Expander plegado fuera de la tarjeta; la tarjeta lista solo controles escribibles con su motivo visible.
### Probado
- Suite 1854 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 931, UI 370, Integration 60). 7 tests nuevos de auto-tuning.
## [2.2.12] - 2026-10-13
### Anadido
- **Tour guiado en cada pagina.** Boton "Tour de esta pagina" en la cabecera de las 11 paginas (83 pasos detallados en total: cada seccion y control explicados, ES/EN, con overlay, Siguiente/Atras/Omitir). Reutiliza el motor del tour general sin tocarlo (`TourCoordinator.StartWith`, `PageTourCatalog`); el tour general y sus flags siguen intactos.
### Probado
- Suite 1847 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 931, UI 363, Integration 60). 122 tests nuevos de tours por pagina.
## [2.2.11] - 2026-10-13
### Corregido
- **Aplicar perfil de Overclock ya cambia hardware de verdad en esta maquina.** Tres defectos encadenados lo dejaban en nada visible: el gate NVML marcaba escribibles los offsets de reloj GeForce que el driver rechaza sin bounds publicos (la fila prometia y el apply fallaba por eje); la lectura de CPU tomaba el Minimum de `powercfg` (0 %) en vez del indice AC actual y su verify fallaba siempre aunque el valor se hubiera aplicado; el gate de power limit aceptaba anchor 0/0 que read/write rechazan. Ahora el gate y el write path comparten la misma fuente de verdad: lo no escribible sale como `Bloqueado por driver` con motivo en la fila y no se encola.
### Probado
- Suite 1725 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 202, Core 931, UI 241, Integration 60).
## [2.2.10] - 2026-10-12
### Anadido
- Filas de tuning de Overclock con descripcion: cada control muestra que hace el ajuste (`OverclockTuningRow.Description`, template `x:Bind`).
- Mascota durante el tuning: `Working` al empezar, `Celebrate` al validar, `Idle` al terminar/fallar (mapeo puro `MoodForTuning`, escritura que nunca lanza).
### Corregido
- **Aplicar perfil ya no miente cuando el driver trae el valor de fabrica.** Si el valor actual coincide con el preset (`SameValue`, epsilon relativo), el ajuste se cuenta como "Ya estaba" en vez de "aplicado": el resumen pasa a 3 vias `Aplicados / Ya estaban / No se pudo` (es/en).
### Probado
- Suite 1721 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 199, Core 930, UI 241, Integration 60).
## [2.2.9] - 2026-10-11
### Anadido
- Tarjeta 00 PERFIL en Overclock: selector Conservador/Equilibrado/Rendimiento con Aplicar (escribe los presets a todos los controles disponibles, con snapshot previo, journal y checkpoints por ajuste) y Restaurar valores.
### Probado
- Suite 1710 passed, 0 failed (Security 274, Benchmark 17, Infrastructure 195, Core 930, UI 234, Integration 60).


## [2.2.8] - 2026-10-11

### Corregido
- **Overclock ya no puede quedarse colgado en "Sondeando hardware".** El bucle por ajuste corria entero en el hilo UI con llamadas nativas sin timeout (NVML/WMI): si una no volvia, la pagina quedaba en sondeo eterno sin filas y sin log. Ahora el loop va en background con timeout de 30 s por ajuste; el que agota pasa a fila degradada (`overclock-row-timed-out`, no accionable) y el sondeo siempre termina.
- **Limpieza de temporales informa lo omitido y vacia carpetas vacias.** El mensaje dice cuantos ficheros elimino y cuantos omitio (recientes de menos de 1 dia o en uso); ademas borra las carpetas vacias que quedaban (antes solo borraba ficheros y el %TEMP% parecia intacto).
- **Retencion automatica de zips de release.** `package.ps1` conserva solo la version en curso en `artifacts/` para que no se acumulen gigas de versiones viejas.

### Probado
- Suite completa: **1705 passed, 0 failed** en Release (2.2.7: 1701; +2 timeouts de filas Overclock, +2 tests de carpetas vacias).

## [2.2.7] - 2026-10-11

### Anadido
- **Registrador black-box de pasos de Overclock.** `CrashLog.Step(stage)` escribe una marca por fase del sondeo (`refresh.probe-start`, `probe-done`, `rows-done`, `readings-done`, `games-done`, `delta-done`, `ceilings-done`, `recoveries-done`, `done`/`failed`) en el mismo `cao-ui-crash.log`. Si la pestana vuelve a fallar en un equipo, el log dice el paso exacto en vez de un crash mudo.

### Probado
- Suite completa en Release (2 CrashLogStepTests nuevos).

## [2.2.6] - 2026-10-11

### Corregido
- **Abrir Overclock crasheaba la app instalada (0xc0000005 durante el sondeo).** Dos defectos en el interop de GPU: las firmas NVAPI de `NvInterop.cs` estaban inventadas (handle de 4 bytes donde el driver escribe un struct de 64) y `NvmlInterop` truncaba el puntero del dispositivo a 32 bits, que en x64 apunta a memoria no mapeada. Borrados `NvInterop.cs` y `NvidiaNvapiBackend.cs`; nuevo `NvidiaGpuBackend.cs` solo-NVML con handle `IntPtr` de extremo a extremo (Id `nvidia-nvapi` sin cambios). Regresion cubierta por `NvmlInteropSafetyTests` (tamanos de struct, guard sin tokens NVAPI, probe real en hardware).

### Probado
- Suite completa: **1699 passed, 0 failed** en Release (2.2.5: 1695; +4 tests de seguridad del interop NVML). Probe real ejecutado en RTX 4060 Ti sin AV, dos verdes consecutivos.

## [2.2.5] - 2026-10-11

### Corregido
- **La pestana Overclock no abria (XamlParseException al navegar).** `OverclockPage.xaml` aplicaba el estilo `CaoHeaderAccentBarStyle` (TargetType Border) a un `Rectangle`; el compilador XAML no detecta el desajuste y la pagina reventaba en `InitializeComponent`, dejando el frame en la pagina anterior. Ahora usa `Border` como las otras 10 paginas. Regresion cubierta por `XamlStyleTargetTests` (3 tests que comparan cada Style usado contra el TargetType de DesignTokens).

### Probado
- Suite completa: **1695 passed, 0 failed** en Release (2.2.4: 1692; +3 tests de estilos XAML).

## [2.2.4] - 2026-10-11

### Anadido
- **Pestana Overclock** (`OverclockPage`, ruta `overclock`; Benchmark intacto). 6 secciones: procesador, graficos, memoria, juegos, estabilidad, resultado. i18n es-ES/en-US.
- **Catalogo declarativo de 11 knobs** (6 NVIDIA, 2 CPU por politica, 2 memoria solo lectura, 1 AMD) con riesgo, evidencia y dependencias; ningun knob con evidencia `Unknown`.
- **Escritura real donde el vendor la permite**: NVIDIA via NVML (relojes + potencia), AMD via ADLX (potencia), CPU via `powercfg` + flujo guiado XTU/IPF. Limites honestos: sin MSR no hay OC de reloj de CPU; sin SPD no hay timings de memoria.
- **Tuning con biseccion + recovery D4**: checkpoint antes de cada paso; 1er arranque sucio avisa (Revertir/Mantener/Descartar), 2do consecutivo revierte a LastKnownGood.
- **Delta honesto**: solo total del perfil (mediana, suelo 3 %) + techo por eje; prohibido atribuir delta por knob.
- **Puerta anti-cheat en perfiles de juego**: KernelLevel bloquea siempre; sin `LaunchOptions` ni `ProcessPriority` por construccion.
- **Docs**: README, ARCHITECTURE, OPTIMIZATION-CATALOG y CHANGELOG documentan Overclock.
- **Item Overclock en el menu lateral** (`MainWindow.xaml` + `navItems`): la ruta existia desde F1 pero el NavigationView hardcodeado no la mostraba.

### Probado
- Suite completa: **1692 passed, 0 failed** en Release (referencia 2.2.3: 1278; Overclock aporta +414).

## [2.2.3] - 2026-10-07

Bajada de correccion tras una auditoria completa del pipeline UI -> IPC -> servicio -> Core (21 rondas). Todos los hallazgos quedaron cerrados: ninguno sigue pendiente.

### Corregido
- **"Limpiar temporales" no limpiaba y se quedaba cargando.** Causa raiz unica: `CrashRecoveryService.HasPendingRecovery()` consultaba el estado en vivo de cada transaccion incompleta del journal ANTES de comprobar si esa transaccion habia llegado siquiera a la fase `Apply`. Con 88 entradas obsoletas reales y un recorrido recursivo completo del arbol de ficheros por entrada (15.000+ ficheros en el TEMP del usuario), el guard tardaba minutos; la UI caducaba antes (90 s), el cliente abandonaba la lectura, la transaccion nunca se creaba y el progreso indeterminado se quedaba arriba para siempre. Ahora el guard comprueba la fase primero y se detiene en la primera transaccion bloqueante.
- **"Aplicar recomendados" fallaba siempre.** Misma causa: el guard se comia el techo de 60 s del lote y el error se reportaba como "Servicio no disponible" cuando el servicio estaba perfectamente vivo.
- **La suplantacion de hilo no sobrevive a un `await`.** `WindowsIdentity.RunImpersonated` restaura el token cuando el delegado devuelve su Task, no cuando la Task completa, de modo que a partir del primer `await` del despacho todo continuaba como SYSTEM: `RegistryAccessor` abria el HKCU equivocado y las limpiezas de caché resolvian el perfil equivocado. El SID del llamante se propaga ahora en un `AsyncLocal` (`CallerContext`) y se resuelve de forma explicita (`CallerProfile`, `HKEY_USERS\<sid>`).
- **Cada apply exitoso dejaba una transaccion abierta para siempre.** El journal registraba `Commit` ANTES de las fases de benchmark y ninguna fase de benchmark es terminal, asi que la entrada nunca se cerraba: el journal crecia sin limite (88 de 98 entradas medidas) y el guard se arrastraba con el. `Commit` se journaliza ahora al final.
- **El lote de recomendados paraba en el primer fallo** y sin aislamiento por item: un timeout abortaba el resto y el mensaje mentia. Ahora cada item va protegido, el lote nunca se corta por un fallo y el resumen dice cuantos se aplicaron de cuantos.
- **Un segundo dialogo cerraba la aplicacion.** El overlay pertenece a cada `Page` y no cubre el NavigationView, asi que se podia abrir "Limpiar todo" mientras corria el lote de recomendados; el `ShowAsync` perdedor lanzaba dentro de un `async void` sin try. Los 34 dialogos pasan ahora por un helper con exclusion y try.
- **Enumeracion recursiva insegura en 6 ficheros de limpieza de cache.** `SearchOption.AllDirectories` lanza en el primer subarbol sin acceso (y el listado entero se pierde) y sigue las junctions sin techo de tiempo, en un proceso SYSTEM. Ahora `EnumerationOptions` con `IgnoreInaccessible` y sin reparse points.
- **El mutex de snapshots perdia la exclusion en silencio** al agotarse la espera (se descartaba el `bool` de `WaitOne`), y el journal de transacciones no tenia poda ni reutilizaba el parseo.
- **Todos los fallos llegaban a la UI como `CAO-TXN-003`.** El servicio descartaba el codigo real del motor, asi que `CAO-TXN-004`, `CAO-SEC-020`, `CAO-GAME-001`, `not-admin` y `no-restore-point` eran indistinguibles para el usuario.
- **Los espejos manuales de `TimeoutProfile` en las paginas caducaban antes que el servicio** (90 s y 60 s frente a los 21 min reales del cliente).
- **La ventana de Ajustes se congelaba hasta 13 s** por `sc.exe` en el hilo de UI; el analisis del Dashboard se congelaba por el barrido del journal en el hilo de UI.
- **El servicio nunca escribia sus propios errores en su log** y si los mandaba enteros al cliente (rutas, claves de registro, HRESULT).
- **Falsos "ya aplicado"** en las limpiezas: si no habia nada que inspeccionar (Directorio de la aplicacion ausente, subarbol sin acceso) `Detect` respondia "aplicado" y la limpieza quedaba como un no-op con apariencia de exito. Tambien la limpieza de caché de navegadores solo cubria el perfil `Default`.
- **El lote mostraba la barra clavada** en el porcentaje anterior mientras un id pesado tardaba hasta 20 min, indistinguible de un cuelgue.

### Anadido
- **Recuperacion de transacciones.** `OptimizationEngine.RecoverAsync` mas la operacion IPC `RecoverTransaction` y una tarjeta nueva en Restaurar con botones *Revertir* y *Descartar*. Antes, si `HasPendingRecovery` era verdadero, apply y revert fallaban con `CAO-TXN-004` y no habia ninguna salida: el equipo quedaba inutilizable. Si el rollback falla, la transaccion NO se cierra para poder reintentar o descartar.
- El servicio revisa al arrancar si hay recuperaciones pendientes y lo deja en su log (`RecoveryStartupReporter`), sin revertir: revertir es mutar el sistema y debe ser decision del usuario, no un efecto secundario de un reinicio.
- **El codigo de error real viaja al cliente** y la recuperacion muestra solo decisiones bloqueantes (antes el Dashboard y Restaurar anunciaban operaciones incompletas de forma permanente sin que existiera nada pendiente).

### Cambiado
- Estructura del registro de recuperaciones: ahora lleva TransactionId, id de optimizacion y decision, que es lo que necesita el boton para actuar sobre una transaccion concreta.
- 5 ids de limpieza de temporales se declaran pesados (recorren el arbol entero), con un unico techo de tiempo compartido en vez de copias por pagina.
- 62 tests nuevos (1216 -> 1278).

### Eliminado
- `docs/mascot.md` y la especificacion de diseno de UI: documentacion de proceso, no del producto.

## [2.2.2] - 2026-10-03

### Corregido
- El servicio privilegiado no arrancaba en una instalación nueva ni en la actualización de una existente: el payload se publicaba framework-dependent (`--self-contained false`) y ningún instalador incluye el runtime de .NET, así que el apphost abortaba con "You must install .NET to run this application" antes de llamar a `StartServiceCtrlDispatcher` y el SCM reportaba `StartService ERROR 1053` con `ESTADO_DE_SALIDA_DE_WIN32 1` aunque el servicio estuviera correctamente registrado. `CA-O.Privileged` es ahora `<SelfContained>true</SelfContained>` y los tres scripts de publish publican el servicio con `--self-contained true /p:PublishSingleFile=false /p:PublishTrimmed=false`.
- Actualizar ya deja el servicio operativo en máquinas sin .NET instalado: los dos instaladores detienen y borran el servicio previo, copian el payload self-contained en `<install>\service`, lo re-registran (`delayed-auto` + `sc failure reset= 86400`) y arrancan el servicio.

### Añadido
- Verificación de payload self-contained en `build-release.ps1`, `install.ps1` y `publish-privileged-service.ps1`: si falta `coreclr.dll` en el publish del servicio, el script falla y el release no se puede construir.
- 5 tests de regresión de contrato de empaquetado en `tests/CA-O.Integration.Tests/PrivilegedServicePackagingTests.cs`: el csproj declara `SelfContained`, ningún script de publish pasa `--self-contained false` y `build-release.ps1` comprueba `coreclr.dll`.

## [2.2.1] - 2026-10-02

### Añadido
- Minimizar a la bandeja: cerrar (X) y minimizar envían la ventana a la bandeja (`CloseToTray`/`MinimizeToTray`, activados por defecto y persistentes), con menú Abrir/minimizar/cerrar/Salir y single-instance (la 2ª instancia restaura la 1ª y sale). Nueva tarjeta "Bandeja del sistema" en Ajustes (es/en). `TrayIconManager` Win32 puro, sin WinForms.

### Corregido
- Icono de bandeja invisible (slot gris con tooltip "CA-O" en el flyout de iconos ocultos): `EnsureCreated`/`Show` ya nunca hacen `NIM_ADD` sin `NIF_ICON`, y `ResolveIcon` encadena fallbacks (small → large → `LoadImage` 16/32 → icono del exe → `IDI_APPLICATION`) con log en `%LocalAppData%\CA-O\logs`.
- ICO regenerado: badge teal sobre fondo sólido 100 % opaco (`scripts/regenerate-app-icon.py`, 7 tamaños 16–256), sin cambios en taskbar ni TitleBar.

## [2.2.0] - 2026-09-29

### Añadido
- 8 optimizaciones nuevas: `ntfs-disable-last-access`, `disable-fast-startup`, `cleanup-gpu-shader-cache`, `cleanup-nvidia-downloader-cache`, `analyze-component-store` (diagnóstico), `cleanup-print-spooler-jobs`, `disable-edge-prelaunch` y `set-boot-timeout` (solo multiboot; NotApplicable en arranque único).
- Limpieza de RAM (`cleanup-memory-ram`): EmptyWorkingSet por proceso + purga de standby en SYSTEM, con mensajes honestos (efecto temporal, no acelera).
- El benchmark de DNS ya mide y aplica el par mismo-proveedor (primario + secundario consistente) con botón "Aplicar par DNS".

### Cambiado
- Servicio privilegiado persistente: arranque `delayed-auto` en los 6 puntos de instalación, AutoCheck que reintenta `unavailable` cada 60 s y readiness con ping hasta 8 s tras instalar/arrancar.
- Estado del servicio real en la UI: `unavailable` (pipe ausente) ya no colapsa a `rejected`.
- Catálogo: 93 optimizaciones (Batch 65, Repair 15, Diagnostic 4, Restore 9). Fusionadas las 3 tarjetas de Storage Sense en una y Minidump absorbido por la limpieza extendida de crash dumps.
- Eliminadas `disable-dynamic-tick` (placebo), `configure-gaming-power-mode-ac` (duplicada de maximum-power-plan) y `gaming-display-refresh-rate-audit` (sin efecto).

### Corregido
- `disable-nic-power-saving-ac` comprueba batería real en precondiciones; `maximum-power-plan` reutiliza el esquema existente en vez de duplicar planes huérfanos; `restore-default-gpu-preference` revierte token a token; `SetBootTimeout` cuenta también el encabezado en español y usa `Regex.Count`.

## [2.1.36] - 2026-09-26

### Corregido
- La mascota del Panel parpadeaba al cambiar de mood y en cada ciclo de animación: `CaoCat.Present()` escribía el `Source` directamente sobre la imagen visible (un fotograma con superficie sin componer = parpadeo). Ahora pinta el fotograma 0 en ambas caras del doble-buffer antes de mostrar y la cara oculta usa opacidad 0.01 en vez de 0 para forzar composición continua.

## [2.1.35] - 2026-09-23

### Añadido
- Contacto de soporte: nueva sección "Reportar un error" en el README y bloque "¿Encontraste un error?" en la tarjeta "Sobre CA-O" de Ajustes, con botón directo al correo ca.next.project@gmail.com (asunto pre-rellenado "CA-O - Reporte de error"). El README indica qué incluir: versión de la app, build de Windows, pasos, captura y rutas de logs.
- Pack legal completo: `LICENSE` ampliada a EULA privada (© 2026 CA-NEXT-PROJECT, uso bajo responsabilidad, garantía "tal cual", ley española), `PRIVACY.md` (sin telemetría; únicas conexiones: releases de GitHub, catálogo de Microsoft, speedtest bajo demanda y correo de soporte) y `THIRD-PARTY-NOTICES.md` (inventario de dependencias con licencias). Tarjeta "Sobre CA-O" en Ajustes con enlaces a Licencia/Privacidad/Terceros y sección `## Licencia` del README con los tres documentos.

## [2.1.34] - 2026-09-23

### Corregido
- Auto-updater: la falta de firma Authenticode ya no bloquea la instalación. El proyecto no dispone de certificado de firma; la confianza se apoya en la verificación SHA-256 del ZIP contra el sidecar `.sha256` del release. La firma se sigue comprobando de forma informativa (se informa si existe y es válida) pero ya no impide descargar ni instalar. (`SettingsPage`: el aviso "no tiene firma Authenticode válida y no se ejecutará" pasa a informativo y el flujo continúa.)

## [2.1.33] - 2026-09-23

### Corregido
- Las optimizaciones de un solo uso ya no reaparecen como pendientes tras reabrir la app: nuevo flag `OneShot` + ledger persistente (`one-shot-ledger.json` en `%ProgramData%\CA-O`) que el motor marca al aplicar y consulta al recomendar. Cubiertos los 6 casos con `Detect` no observable (resetbase DISM, 3 ajustes PowerAc, congestión TCP, flush DNS).
- `PowerAcSettingOptimization` ahora detecta y captura estado real en vez de `NotApplied`/vacío; el revert ya no inventa el índice previo (`"1"`) sino que falla honesto si no hay evidencia, y normaliza hex correctamente.
- `SnapshotComparison` compara también las notas estables del snapshot (antes el rollback de power siempre daba "verificado" sin observar nada) y trata valor-ausente-en-ambos-lados como coincidencia exacta (el revert perfecto ya no se reporta como fallo).
- `MaximumPowerPlan` ya no fabrica `Balanced` como plan previo ni duplica el plan equivocado al fallar; `StartupRunKey` captura solo lo pendiente y su revert ya no lanza con snapshots corruptos.
- Endurecida la persistencia: escrituras atómicas (tmp+move) en settings/benchmarks/snapshots, cuarentena `.corrupt-*` en vez de borrar historial, caché de cola + rotación del `history.jsonl`, y ledger one-shot con lock.
- La UI ya no se bloquea sin salida (límite de reintentos en el análisis inicial + botón "Ahora no"), los diálogos de drivers resuelven sus plantillas sin `KeyNotFoundException`, y el análisis ya no re-mide en el hilo UI.

### Mejorado
- Mascota del Panel/Benchmark rehecha: ahora es la silueta de un gato **animada fotograma a fotograma** (flipbook de 8 PNG por mood) en lugar del gato vectorial aproximado. Misma API (`CaoCat`, `Mood`/`SetMood`, `CatMoodCatalog`) y 5 moods con arte propio: Idle (respira, la cola se mece), Working (golpecitos con la pata), Celebrate (salto), Warn (orejas atrás, cola erizada) y Sleep (dormido, cola enrollada). Dos conjuntos de arte (silueta oscura/clara) que siguen el tema de la ventana, lienzo 256² con alineación de suelo para que la animación no tiemble, y `ReducedMotion` congela el fotograma 0.
- Arte generado con el motor local de Open Generative AI (`stable-diffusion.cpp` + DreamShaper 8) encadenando img2img frame a frame, y limpiado a silueta plana con GDI+ (mayor componente conexa, relleno de huecos, alfa suavizado). Nuevo `scripts/generate-mascot-frames.ps1` reproducible y reanudable, con reintento automático en CPU si la VRAM está ocupada. Detalles en `docs/mascot.md`.
- `MascotFlipbookTests` comprueba el catálogo puro y que los 80 PNG existen, son 256×256 y están en el tema y mood correctos.

### Corregido
- La mascota se quedaba en el fotograma 0 sin animar: `CaoCat` cargaba los frames por ruta absoluta de archivo (frágil fuera de dev) y tragaba todos los errores en silencio. Ahora carga con URI `ms-appx:///` primero con fallback a archivo, `ApplyMood` es idempotente (reaplicar el mismo tema/mood no reinicia el ciclo) y los fallos van al log `Debug` sin romper el contrato de nunca fallar.

## [2.1.32] - 2026-09-16

### Seguridad
- Endurecimiento del canal IPC privilegiado contra denegación de servicio local: throttle por SID (30 conexiones/minuto) que bloquea el patrón slow-loris (un usuario no autorizado podía abrir muchas conexiones lentas y ocupar el despacho del servicio en bucle). El gate de despacho ahora solo protege la mutación, no la lectura lenta.
- Anti pipe-squatting: la UI verifica que el servidor del pipe sea dueño SYSTEM en sesión 0 con binario bajo `Program Files\CA-O` antes de enviar nada. Un malware de usuario estándar podía crear el pipe antes que el servicio al arrancar y falsificar respuestas (DoS + espionaje de IDs). Si falla, se rechaza con `CAO-IPC-008` y se indica cómo reinstalar el servicio.
- Timeouts de respuesta acotados en el cliente IPC (90 s por defecto, 21 min en operaciones pesadas de drivers/DISM/defrag): un servicio colgado a mitad de respuesta ya no deja la UI colgada hasta el timeout del llamador. La cancelación del usuario sigue respetándose.
- `ServiceManager` valida el nombre del servicio antes de tocar `HKLM\Services`: los traversal (`..\`) y metacaracteres se rechazan, y los start types `Boot`/`System` no se permiten (solo Automatic/Manual/Disabled). Nuevos tests `ServiceManagerValidationTests`.
- `RegistryAccessor`: el handle estático de HKLM nunca se dispone (solo la subclave); corrime fugas de handles en escrituras HKLM.
- `RevertAsync` ahora cruza las mismas barreras que `ApplyAsync`: sin mutaciones con recuperación pendiente ni en modo solo lectura.
- Validación IPv4 estricta antes de aplicar un par DNS; descarga de paquetes de catálogo de drivers con tope anti-bomba (1,5 GB).

### Mejorado
- UI más atractiva y con profundidad real: `ThemeShadow` en tarjetas héroe/acción/elevadas, rail de acento vertical en el Centro de Control del Panel, y micro-interacción de hover (`UiAnimations.CardHover`) en las tarjetas de módulos y de recomendaciones. Respeta ReducedMotion y no compite con la animación de entrada.
- `OPTIMIZATION_INVENTORY.md` reescrito: las 88 optimizaciones están en producción (Registry/powercfg/netsh/schtasks/DISM reales), 0 stubs. El documento antiguo listaba 48 entradas como "STUB" de forma obsoleta.

### Corregido
- Mojibake en `SolucionarPage.xaml.cs` (acentos corruptos en comentarios): el guard de codificación `EncodingConsistencyTests` fallaba y ahora pasa. Suite completa 991/991 tests en verde.

## [2.1.31] - 2026-09-15

### Corregido
- La app mostraba "2.1.29" en Panel/Ajustes/barra lateral aunque estuviera actualizada: `AppVersion.Semantic` estaba hardcodeado y nunca se subió con los releases 2.1.30/2.1.31. Ahora deriva siempre de `BuildConstants.ProductVersion` (un solo bump por release), con test de consistencia `AppVersionConsistencyTests` que lo impide en el futuro. El detector de updates (`AppUpdater`) ya usaba la fuente correcta, así que ahora lo mostrado y lo comprobado coinciden.
- Pipeline de release: `build-release.ps1` ya no genera un alias `CA-O-Instalador.exe` a partir de `CA-O.Setup.exe`. Ese alias compartía nombre (pero no contenido) con el instalador Inno y provocó que el release 2.1.30 publicara el Inno viejo (2.1.28) junto al ZIP nuevo. `SetupSingleExeName` queda documentado como propiedad exclusiva del instalador Inno (`scripts/build-inno.ps1`).
- Release 2.1.31 recompilado desde cero (UI + servicio + setup + instalador Inno) con la versión correcta en todos los artefactos; el release 2.1.30 se retira.

## [2.1.30] - 2026-09-15

### Corregido
- Servicio privilegiado perdido tras reinicio: "Instalar ahora" fallaba con "No se pudo crear el script de instalación" porque dependía de `scripts/install-privileged-service.ps1` (solo existe en dev). Ahora repara directo con `sc.exe` desde `Program Files\CA-O\service` y `Comprobar` intenta `sc start` (el servicio es `demand` por diseño).
- IPC: códigos de error con texto `CAO-IPC-004` erróneo en timeouts/pipe → `007/008`; lectura del pipe acotada anti-OOM; `ReplayCache` atómico con lock; nonce mínimo 16 caracteres.
- Instaladores: Zip-Slip + topes de descarga en `CA-O.Setup` e `InstallerGui`; eliminado fallback de downgrade a v2.1.5; `CA-O.iss` avisa si `sc create` falla; desinstalador cierra procesos y verifica borrado del servicio.
- Wrapper PowerShell: escapa comillas simples en rutas y borra el script temporal de `%TEMP%`.

## [2.1.29] - 2026-09-13

### Corregido
- El botón "Instalar ahora" (Servicio privilegiado) abría PowerShell, mostraba letras rojas y se cerraba sin arrancar el servicio: el wrapper generado por la UI tenía escapes `\$` que producían sintaxis de PowerShell inválida (`\$identity = ...` no se puede asignar). Salía del script antes de llegar a `sc.exe start`, así que el servicio quedaba instalado pero nunca iniciado (SCM exit 1077). Ahora genera PowerShell válido y la ventana se queda abierta con `Read-Host` para poder leer el resultado.
- La verificación del servicio reportaba "rechazado" cuando en realidad el servicio estaba detenido o no instalado: el health check usaba `DetectOptimization` en vez de `Ping`, y un pipe inalcanzable (CAO-IPC-007/008) caía en `rejected` en vez de `unavailable`. Ahora usa `PingAsync` y distingue `connected` / `unavailable` (servicio detenido o ausente) / `rejected` (servicio responde pero deniega la llamada). Aplicado en Ajustes y en la sonda de arranque (`MainWindow`).
- Rutas absolutas de otra máquina (`C:\Users\berna\...`) en `install-and-launch.ps1` y en los fallbacks de búsqueda del script de instalación: ahora se derivan del propio repositorio (`$PSScriptRoot` / `Environment.CurrentDirectory`).

## [2.1.28] - 2026-09-12

### Seguridad
- Auto-update endurecido: solo HTTPS, tope de descarga (anunciado + 64 MB, techo 2 GB, borra parciales), topes anti-bomba en extracción (entradas y bytes), y verificación SHA-256 contra el sidecar publicado (aborta y borra si no coincide; avisa si el release no trae hash). `package.ps1` ya genera el sidecar del ZIP estable.
- Validador IPC: payload nulo ahora es rechazo limpio `CAO-IPC-002` (antes NRE interno).
- Crash-log con rotación (512 KB → .bak) y tope de 10 niveles inner: un bucle de crash ya no llena el disco.

## [2.1.27] - 2026-09-12

### Añadido
- Limpieza de cachés de apps en Limpieza: Discord, Spotify y Slack (solo Cache/Code Cache/GPUCache + Browser; nunca sesiones ni música offline; con la app abierta se omite). Nueva optimización `cleanup-app-caches` (catálogo 87→88), con botón y en Limpieza rápida.

### Corregido
- Fantasmas con `?` y `[serie]` (USBSTOR `_??_`, Apple `[DX3D...]`) tumbaban el lote: ya son legítimos, con test de IDs reales.

## [2.1.26] - 2026-09-12

### Corregido
- Limpieza de fantasmas rechazada otra vez (CAO-IPC-002): los IDs DLNA `SWD\...\UUID:...` llevan dos puntos, vetados por el validador. Ahora `:` es legítimo y la UI pre-filtra con las mismas reglas: un ID raro se omite con aviso en vez de tumbar el lote.

## [2.1.25] - 2026-09-12

### Eliminado
- 2 duplicados exactos retirados del catálogo (87 activos): `optimize-hdd-media-aware` (idéntico a `optimize-system-drive`, mismo `defrag C: /O`) y `set-best-performance-ac` (idéntico a `maximum-power-plan`, mismo plan). Siguen trazables en legacy; la UI apunta a las canónicas.

### Corregido
- Solapes aclarados con referencias cruzadas en tooltips: Game Bar DVR vs capturas en segundo plano, inicio agresivo vs pesadas, transparencias vs efectos visuales, y escalera defrag (/O rápido, ReTrim aislado, desfragmentación profunda con umbral).

## [2.1.24] - 2026-09-11

### Añadido
- Medio físico visible: Panel y Analizar muestran HDD/SSD por volumen (datos que ya medía el detector de desfragmentación).
- 8 optimizaciones nuevas (catálogo 81→89): Nagle/ACK inmediato, sin escaneos Wi-Fi (Expert), ratón 1:1 sin aceleración, cola de ratón 32, MMCSS al juego, desfragmentar solo HDD (SSD jamás), limpiar caché de Windows Update, tick estable bcdedit.

### Corregido
- Instalar drivers de Windows Update fallaba (CAO-TXN-003): la colección se creaba con `session.CreateUpdateCollection`, que no existe en WUApi; ahora usa su ProgID propio (`Microsoft.Update.UpdateColl`), con test vivo de regresión.
- Scripts de instalación no corrían en PowerShell 5.1 (UTF-8 sin BOM mal leído como ANSI): ahora con BOM; verificado que parsean.

## [2.1.23] - 2026-09-10

### Añadido
- Respaldo de drivers: exporta los archivos reales (INF+SYS+DLL+CAT) a `%ProgramData%\CA-O\DriverBackup` con `pnputil /export-driver` y abre la carpeta. Botón Respaldar por dispositivo. Nueva op IPC `ExportDriver`.
- Descarga oficial del Catálogo de Microsoft: busca por HWID (con fallbacks a VEN&DEV y nombre), descarga el .cab firmado (solo hosts Microsoft), extrae con expand.exe y ofrece los .inf para instalar con el flujo verificado. El botón INF… ahora da a elegir Descargar oficial / archivo local. Nuevas ops IPC `SearchCatalogDrivers` + `DownloadCatalogDriver`.
- Actualizar todo: un clic actualiza todos los drivers con problema (busca la oferta más nueva, omite si ya es la misma versión, descarga, instala, resume). Punto de restauración único previo.
- Botón ID por fila: copia el HWID y muestra el enlace oficial del catálogo. El .inf se auto-elige por coincidencia de HWID cuando hay varios.

### Corregido
- Limpieza de fantasmas rechazada (CAO-IPC-002): los IDs con `{GUID}` (HID Bluetooth, volúmenes, WPD) no pasaban el validador y tumbaban todo el lote. Las llaves ya son legítimas.

## [2.1.22] - 2026-09-10

### Añadido
- Pestaña Drivers con memoria: al cambiar de pestaña se conservan escaneo, fantasmas y resultados (página cacheada).
- Limpieza de fantasmas: lista los no presentes y los desinstala en bloque con confirmación; el servicio solo toca lo no arrancado y omite lo visible (doble fail-safe). Nueva op IPC `RemovePhantomDevices`.
- Actualización de drivers vía Windows Update: buscar ofertas `Type='Driver'`, elegir con casillas, descargar e instalar con punto de restauración previo y aviso de reinicio. Nuevas ops IPC `SearchDriverUpdates` + `InstallDriverUpdates` (IDs GUID re-validados contra búsqueda fresca).
- 30+ tests nuevos (validador, allowlist pnputil, engine, mapeo WU, fantasmas).

### Corregido
- Textos obsoletos de Drivers ("vía WMI", "solo diagnóstico"): ahora SetupAPI + WMI con acciones reales.

## [2.1.21] - 2026-09-10

### Añadido
- Inventario total de drivers vía SetupAPI (paridad con Administrador de dispositivos): presentes + ocultos/fantasma, con y sin controlador, firmados o no. WMI (`Win32_PnPSignedDriver`) queda como enriquecimiento (versión/fecha/firma/INF). En este equipo: 163 → 214 dispositivos; los código 28 (sin driver) ahora sí aparecen con fix Re-detectar/Reinstalar.
- Tests nuevos de inventario SetupAPI (enumeración viva, merge, fechas, multi-sz): 11 tests.
- Title bar nativa de Windows 11: contenido extendido (`ExtendsContentIntoTitleBar` + control `TitleBar` con icono), caption buttons transparentes sobre Mica que siguen al tema, y barra superior adelgazada (el logo vive ahora en la title bar).
- Transición de navegación entre páginas y contador animado en el índice global del Panel (respetan movimiento reducido).
- Etiquetas humanas en español/inglés para estado (`No aplicado`, `Reinicio pendiente`…), compatibilidad (`Sin conflictos conocidos`…), riesgo (`Seguro`, `Crítico`), seguridad (`Solo privacidad`…), severidad, dimensiones y ámbito de cambios en vista previa. Antes se veían los nombres crudos del enum.

### Corregido
- Ajustes mostraba "Modo Expert" dos veces seguidas (etiqueta estática + header del ToggleSwitch).
- El Panel nunca contaba hallazgos críticos (comparaba contra `"Error"`, valor que no existe en `DiagnosticSeverity`); ahora cuenta `Critical`/`Warning` por enum.

## [2.1.20] - 2026-09-10

### Añadido
- Instalador de un solo `.exe` (`CA-O-Instalador.exe`, Inno Setup): asistente con licencia, destino e iconos; deriva al setup gráfico con ventana de progreso (sin consola) y firma de editor CA; si no hay payload local, descarga el paquete con streaming desde `latest`.
- Setup con ventana de progreso WinForms y reintentos al copiar.

### Corregido
- Instalación/actualización con la app o el servicio en marcha: se cierra la UI y se detiene/elimina el servicio antes de copiar (con remate forzoso de remanentes) — fin del fallo por DLL bloqueada; limpieza de la clave ARP pre-Inno duplicada.
- Apertura de la app tras instalar (error 740): lanzamiento con ShellExecute para que el UAC aparezca como debe.

## [2.1.19] - 2026-09-09

### Corregido
- Update que "descargaba pero cerraba la app sin aplicar": el handler tocaba UI tras `ConfigureAwait(false)` (hilo fondo) y el `catch` volvía a tocar UI → excepción no manejada → cierre. Ahora las continuaciones del flujo vuelven al hilo UI.
- Mark-of-the-Web: se desbloquea el ZIP y el árbol extraído (Zone.Identifier) para que SmartScreen no frene el instalador en silencio; el handoff exige ventana real del instalador (hasta 25 s) antes de ofrecer cerrar la app.

## [2.1.18] - 2026-09-09

### Añadido
- Nueva pestaña **Drivers**: inventario WMI (nombre, clase, fabricante, versión, fecha, firma), contadores (detectados/con problema/sin firmar/sin controlador), conflictos con significado en español y filtro por texto. Solo lectura.
- **Corrección por dispositivo**: Habilitar (código 22), Re-detectar (código 28) y Reinstalar (`pnputil`, con confirmación), siempre verificado contra la lista de problemas.
- **Originales del fabricante**: detección del equipo (fabricante/modelo/serie enmascarada), enlace oficial copiable (Dell por serie, Lenovo, HP, ASUS, Acer, MSI, Gigabyte, Samsung, Surface, Huawei, Xiaomi; catálogo Microsoft de fallback) e instalación de INF descargados con verificación.
- Nueva operación IPC `FixDriver` + `InstallDriver` (validadas) y comandos `pnputil` en allowlist con Instance ID/Ruta INF estrictos (695 tests).

## [2.1.17] - 2026-09-09

### Corregido
- Auto-update que "descargaba pero no aplicaba": la app verifica que el instalador siga vivo tras lanzarlo (si muere al abrir, informa con código de salida + ruta del log en vez de cerrar la app); el instalador arranca aunque falle el evento `Activated` (fallback a los 8 s, una sola vez) y su timeout sube de 10 a 30 min para discos lentos con antivirus.

## [2.1.16] - 2026-09-09

### Corregido
- `restart/recover-windows-explorer`: el Apply ya no lanza excepciones — cada paso (detener, esperar salida, relanzar) reporta su causa real (`kill-failed`, `exit-timeout`, `relaunch-failed`) en vez del genérico "Error inesperado"; si el shell no termina de cerrarse se falla honesto antes de relanzar.
- Menú colapsado: el pie de estado (sistema/servicio/build) se oculta a 52 px — antes se envolvía en una columna ilegible. El estado sigue en la barra superior.

## [2.1.15] - 2026-09-09

### Corregido
- Auto-update: la extracción muestra progreso real (archivo x de y, %) en vez de espera indeterminada de minutos; si el instalador no abre, la app ya no se cierra sola — pide confirmación y muestra la ruta manual del paquete.
- Extracción endurecida contra Zip-Slip (las entradas fuera del destino se rechazan).

## [2.1.14] - 2026-09-09

### Añadido
- Nuevo `recover-windows-explorer`: trae de vuelta barra y escritorio sin matar nada (idempotente, solo actúa si falta el shell). Botón "Recuperar Explorador" en Solucionar.

### Corregido
- Reinicio del Explorador: si la vía servicio falla o está desactualizada, la UI aplica fallback local en tu sesión (relanza `explorer.exe`); nunca más silencio + sin escritorio. Lógica del shell centralizada en `ExplorerShell` (espera de salida/arranque hasta 30 s).
- Ajustes muestra "Servicio desactualizado (x.y.z)" cuando el servicio instalado no coincide con la app, con botón para reinstalarlo: los fixes viven en el servicio y antes se ejecutaba el binario viejo sin avisar.

## [2.1.13] - 2026-09-09

### Corregido
- `disable-hibernate` ya no falla la verificación con CAO-TXN-003: Detect/Verify leen el estado vivo (`HKLM\...\Power\HibernateEnabled`) en vez del valor inyectado `powercfg /a`, que en el servicio siempre era `true` y provocaba rollback (la hibernación se reactivaba sola).
- `restart-windows-explorer` ya no deja sin escritorio: tras `taskkill` relanza `explorer.exe` en la sesión interactiva (token WTS + `CreateProcessAsUser` en `winsta0\default`) y falla con mensaje honesto + instrucciones (Ctrl+Mayús+Esc → explorer.exe) si no vuelve. Verify exige shell en sesión > 0.
- Servicio `CAO.Privileged` multi-instancia concurrente (4 despachos): antes una sola conexión secuencial hacía que cualquier operación lenta (restore point, reinicio explorer) dejara al resto sin poder ni conectar → `flush-dns-cache` y demás fallaban con CAO-IPC-007/004.

## [2.1.12] - 2026-09-08

### Corregido
- Actualización en la app ya no congela la ventana ("sin responder"): la descarga del paquete (~400 MB) corre fuera del hilo UI (`ConfigureAwait(false)` + `Task.Run`), el progreso se limita (≥0,5 % o ≥500 ms) para no inundar el dispatcher, y la extracción ZIP evita `Task.Run` anidado. `CheckAsync` tampoco continúa en el hilo UI.

## [2.1.11] - 2026-09-08

### Corregido
- DNS: el benchmark ya no mezcla proveedores entre primario y secundario (p. ej. nunca ISP `2000.21.200.10` + Cloudflare `1.1.1.1`). El secundario es siempre del mismo proveedor: `1.1.1.1→1.0.0.1`, `8.8.8.8→8.8.4.4`, `9.9.9.9→149.112.112.112`; ISP/red local → hermano mismo `/24` o un solo DNS si no hay hermano.
- `OptimizationEngine.SetDnsAsync` normaliza pares mezclados heredados (snapshots antiguos) antes de aplicar, con rollback exacto si la verificación falla.
- `IpcRequestValidator` valida 1–2 IPs en el payload `SetDns`.

## [2.0.0] - 2026-08-25

Reconstrucción total como plataforma nativa Windows (WinUI 3 + .NET 10).

### Añadido
- Solución .NET 10 con cinco proyectos: Shared, Core, Infrastructure, Privileged (servicio Windows) y UI (WinUI 3 / Windows App SDK 2.4.x, Mica + NavigationView).
- Servicio privilegiado con IPC Named Pipes autenticado: ACL restrictiva, validación de esquema, nonces anti-replay, timeouts, lista blanca de operaciones y auditoría completa.
- Contrato transaccional completo por optimización: PRECHECK → SNAPSHOT → APPLY → VERIFY → COMMIT con rollback automático; snapshots persistidos antes de mutar (crash recovery).
- Motor de recomendaciones analyze-first con buckets Recommended/Optional/Experimental/SecuritySensitive/NotApplicable y puntuación compuesta 0–100 (sin claims numéricos sin medición).
- Perfiles Safe/Balanced/Gaming/Competitive/Privacy/Security/Maintenance/Expert/Custom consultando hardware, build, térmicas, batería y anti-cheats.
- Guarda anti-cheat: detección de Vanguard/EAC/BattlEye/FACEIT/Ricochet y bloqueo por defecto de cambios que reducen seguridad.
- Diagnósticos reales: red (latencia/jitter/pérdida), benchmark DNS multi-resolver, bufferbloat idle vs loaded, muestreo DPC/ISR por contadores, drivers con problema/firma, almacenamiento, térmicas ACPI, entrada (sin capturar contenido).
- Benchmark in-process reproducible CPU/memoria/disco con línea base persistida, comparación A/B y suelo de ruido del 3 %.
- Historial JSONL auditable en `%ProgramData%\CA-O\history.jsonl` (schema spec 74) tolerante a líneas corruptas.
- UI: Panel (salud/hallazgos/buckets), Analizar, Optimizar (tarjetas completas spec 79), Gaming (anti-cheat + Reflex/Anti-Lag guidance), Diagnóstico, Benchmark, Restaurar (snapshots), Historial, Ajustes (Expert mode con advertencia, tema claro/oscuro/sistema, es-ES/en-US).
- Suites de prueba: 144 tests (contratos de catálogo spec 92, transacciones, perfiles/bloqueos, seguridad IPC adversarial, persistencia, DNS).
- Scripts build/test/verify/sign/package/build-release + CI GitHub Actions con CodeQL y Dependabot.

### Eliminado
- Stack anterior Next.js/Electron/Node por completo (spec 2: cero dependencias web).

### Seguridad
- Ningún comando arbitrario puede llegar al servicio; catálogo estático probado contra inyección.
- Clasificación honesta de toda la evidencia: ninguna optimización queda con Evidence/Risk/Compatibility sin clasificar (contrato automatizado).
