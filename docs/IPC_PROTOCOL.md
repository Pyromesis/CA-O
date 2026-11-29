# Protocolo IPC v2

## Transporte

Named Pipe del servicio `CAO.Privileged` con nombre `CA-O.Privileged.v1` (`IpcConstants.PipeName`), en modo byte. El servidor crea una instancia de pipe por conexión y limita el despacho a cuatro operaciones concurrentes. ACL: SYSTEM Full / Administrators RW / Interactive RW. **Conectar no es autorizar**: la identidad se obtiene con `RunAsClient()` + `WindowsCallerInspector` y cada petición pasa por `IPrivilegedCallerAuthorizer`.

## Envelope

```jsonc
// IpcRequest (Shared/IPC/IpcProtocol.cs) — ProtocolVersion = 2
{
  "protocolVersion": 2,
  "requestId": "guid",                    // único; anti-replay
  "nonce": "0123456789abcdef0123456789abcdef", // 32 hex en el cliente actual
  "createdAtUtc": "...",                  // caduca a los 30 s
  "operation": 0,                          // PrivilegedOperationKind, 0..17
  "payload": { "$payload": "apply", "optimizationId": "disable-vbs" }
}
```

El nonce es una cadena de **16–128 caracteres sin caracteres de control**; el validador no exige que sea hexadecimal. El cliente actual genera 16 bytes y los serializa como 32 caracteres hexadecimales.

Límites duros: request ≤ 64 KB, response ≤ 256 KB (`IpcProtocol.Max*Bytes`). La petición se rechaza si tiene más de 30 s de antigüedad o más de 1 minuto de adelanto respecto al reloj del servicio.

## Operaciones y payloads

El enum declara **18 operaciones**. Cada una tiene su tipo y el validador rechaza cualquier cruce operación/payload:

| Valor | Operation | Payload |
|---:|---|---|
| 0 | `ApplyOptimization` | `ApplyOptimizationPayload` |
| 1 | `RevertOptimization` | `RevertOptimizationPayload` |
| 2 | `VerifyOptimization` | `VerifyOptimizationPayload` |
| 3 | `DetectOptimization` | `DetectOptimizationPayload` |
| 4 | `CaptureSnapshot` | `CaptureSnapshotPayload` |
| 5 | `Ping` | `PingPayload` |
| 6 | `GetServiceStatus` | `GetServiceStatusPayload` |
| 7 | `SetDns` | `SetDnsPayload` |
| 8 | `SetTimerResolution` | `SetTimerResolutionPayload` |
| 9 | `FixDriver` | `DriverFixPayload` |
| 10 | `InstallDriver` | `InstallDriverPayload` |
| 11 | `RemovePhantomDevices` | `RemovePhantomDevicesPayload` |
| 12 | `SearchDriverUpdates` | `SearchDriverUpdatesPayload` |
| 13 | `InstallDriverUpdates` | `InstallDriverUpdatesPayload` |
| 14 | `ExportDriver` | `ExportDriverPayload` |
| 15 | `SearchCatalogDrivers` | `SearchCatalogDriversPayload` |
| 16 | `DownloadCatalogDriver` | `DownloadCatalogDriverPayload` |
| 17 | `RecoverTransaction` | `RecoverTransactionPayload` |

`OptimizationId` solo se valida con la expresión `^[a-z0-9-]{1,80}$` en los cinco payloads de optimización. DNS, timer, drivers, Ping/Status y recuperación tienen sus propios campos y reglas.

> **Discrepancia conocida en 2.3.1:** `RecoverTransaction` y su payload están declarados, pero `IpcRequestValidator` no tiene una rama específica para esa operación y cae en el rechazo genérico de payload antes del dispatch. Por tanto, no debe presentarse como un flujo IPC extremo a extremo verificado hasta corregir esa rama y añadir su prueba de contrato.

## Respuesta

```jsonc
{
  "accepted": true,
  "errorCode": null,
  "safeMessage": "...",
  "detailJson": "..."
}
```

En un rechazo, `accepted` es `false`, `errorCode` contiene un código `CAO-XXX-nnn` y `safeMessage` un mensaje apto para el usuario. `Ping` y `GetServiceStatus` devuelven sus DTO en `detailJson` y se responden como SYSTEM, sin suplantación ni acceso a HKCU.

## Cadena de validación y despacho

1. Lectura con límite de tamaño y deserialización JSON (`CAO-IPC-002`).
2. Identidad del llamante y límite de conexiones por SID.
3. `IpcRequestValidator`: protocolo exacto, RequestId no vacío, nonce, frescura, operación y esquema de payload (`CAO-IPC-001/003/005`).
4. Autorización del token elevado mediante `IPrivilegedCallerAuthorizer` (`CAO-SEC-001..005`).
5. Anti-replay atómico de RequestId y nonce (`CAO-IPC-004`).
6. Ping/Status se responden sin suplantación; el resto se despacha con el token y el SID del llamante propagados para resolver correctamente HKCU y las rutas de perfil.

La frescura de 30 s no es el tiempo de retención del anti-replay: `ReplayCache` acepta cada RequestId/nonce una sola vez durante un TTL predeterminado de **15 minutos**, con capacidad acotada y expulsión de las entradas más antiguas.

Las garantías del validador, la autorización y el anti-replay se prueban en `tests/CA-O.Security.Tests`.
