# Transacciones y Recuperación

## Flujo normal y orden de persistencia

```
PRECHECK → COMPATIBILITY → SNAPSHOT → APPLY → VERIFY → BENCHMARK → COMMIT
```

- **PRECHECK / COMPATIBILITY:** comprueba precondiciones específicas y contexto (build, térmico, batería, SSD y anti-cheat) antes de mutar.
- **SNAPSHOT:** captura y persiste el estado antes de aplicar. Existe un checkpoint de cancelación después del snapshot y antes de `APPLY`; si se cancela ahí, el snapshot se elimina y no hay ninguna mutación.
- **APPLY:** se ejecuta con `CancellationToken.None` para no dejar un cambio a medias.
- **VERIFY:** se ejecuta siempre, también en acciones irreversibles. Un `Unknown` se reintenta antes de decidir.
- **BENCHMARK:** se ejecuta después de una aplicación y verificación correctas. Su fallo se registra, pero no invalida el cambio.
- **COMMIT:** en el flujo normal, el evento terminal se añade **después** del benchmark para que la última línea del journal cierre realmente la transacción. La decisión de aceptar el cambio ya se tomó en `VERIFY`; el benchmark no la revierte. **Excepción:** una irreversible con `Unknown` persistente tras `Apply` puede cerrar con `Commit` antes de cualquier benchmark, con el aviso descrito abajo.

## Estados terminales del journal

`Commit` · `RolledBack` · `Failed` · `CancelledBeforeApply` · `RecoveryCompleted`.

Una transacción es **INCOMPLETA** cuando su **último evento añadido** no es terminal. «Último» significa la última línea en orden de append, no el evento con el reloj más reciente. No basta con buscar si alguna vez apareció un evento terminal.

## Rollback verificado

Tras revertir se recaptura el estado y se compara con el original mediante `SnapshotComparison`:

| Nivel | Significado | RollbackVerified |
|---|---|---|
| `ExactMatch` | Existencia, kind y valor idénticos | ✅ `true` |
| `Equivalent` | Valores iguales, kind heredado sin información | ⚠️ `false` |
| `Mismatch` / `Unknown` | Difiere o es indeterminado | ❌ `false` |

El snapshot persistido solo se elimina cuando la reversión fue `ExactMatch`. La comparación incluye las notas estables de `RawNotes` e ignora las volátiles (marcas temporales y contadores); un valor ausente en ambos lados (`Kind=None`/`None`) cuenta como coincidencia exacta.

La misma garantía se impone en reversión individual (`RevertAsync`), reversión por lotes (`RollbackCommittedAsync`) y recuperación (`RecoverAsync`). Que `RollbackAsync` devuelva éxito no basta: si la captura nueva no es `ExactMatch`, la operación se reporta como fallida y el snapshot se conserva para reintentar.

## Verificación `Unknown` e irreversibles

`Unknown` **no equivale a `VerificationStatus.Passed`**:

- En una optimización **reversible**, un `Unknown` persistente provoca rollback y no se devuelve éxito.
- En una **irreversible** cuyo `Apply` ya terminó, no hay rollback automático posible. Tras los reintentos, un `Unknown` persistente puede cerrar con `Commit` y un aviso explícito de «verificación no concluyente»; no se presenta como verificación superada.
- Un `Failed` en una irreversible produce una transacción `Failed` con `CAO-VERIFY-nnn`, conserva el snapshot como evidencia y no intenta una reversión inexistente.

## Lotes

Hay dos comportamientos que no deben confundirse:

- El botón **Aplicar recomendados** de `OptimizePage` procesa todos los IDs en orden, aísla cada fallo y continúa; no revierte los éxitos anteriores.
- La primitiva `MultiOptimizationTransaction.RunAsync` se detiene en el primer fallo y recorre en orden inverso los commits anteriores, revirtiendo automáticamente solo los de riesgo `Safe`/`Low` y registrando cualquier fallo de rollback.

## Recuperación

Fuente de verdad: `ITransactionJournal` (`%ProgramData%\CA-O\transactions\{txid}.jsonl`).

1. Al arrancar, el servicio escanea journals cuyo último evento no sea terminal.
2. Por cada uno resuelve el snapshot por `TransactionId` y compara el estado vivo.
3. El `Scan()` actual decide: `SafeToIgnore` / `RollbackRequired` / `Corrupted` / `Unknown`. Otros valores del enum no se presentan aquí como resultados emitidos por ese recorrido.
4. Las decisiones serias bloquean nuevas mutaciones (`HasPendingRecovery`, `CAO-TXN-004`).
5. Tras una reversión real verificada, `MarkRecovered` cierra el journal con `RecoveryCompleted`.

> **Limitación IPC conocida en 2.3.1:** el enum y el payload `RecoverTransaction` existen, pero el validador genérico rechaza esa operación antes de llegar al case de despacho. El modelo de recuperación del motor sí existe; la operación IPC no debe anunciarse como extremo a extremo verificada hasta corregir esa rama y probarla. Véase [IPC_PROTOCOL.md](IPC_PROTOCOL.md).

## Auditoría

El historial `history.jsonl` registra los resultados de las operaciones con su hash-chain SHA-256. El journal conserva las transiciones necesarias para recuperación, incluidos `TransactionId`, fase, resultado/error y, cuando están disponibles, `RequestedBySid`/`RequestedByName`. No se journaliza literalmente cada fase exitosa ni se almacenan secretos o entrada personal del usuario.
