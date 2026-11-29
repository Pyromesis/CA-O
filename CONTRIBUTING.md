# Contribuir a CA-O

## Reglas de oro

1. **Evidencia o no recomendación**: un cambio sin evidencia moderna verificable entra como Experimental (o no entra). Nunca como Recommended.
2. **Sin claims numéricos**: prohibido prometer FPS/latencia en descripciones; el contrato de tests lo rechaza.
3. **Transaccional obligatorio**: toda optimización nueva del catálogo debe soportar Detect/Capture/Apply/Revert y clasificación completa (Evidence/Risk/SecurityImpact/Compatibility), o declarar honestamente su irreversibilidad.
4. **Seguridad no es moneda de cambio**: si reduces seguridad, eres SecurityTradeoff + ExpertOnly, y con anti-cheat presente quedas bloqueado por defecto.
5. **Privilegio mínimo**: la UI eleva por manifiesto (`app.manifest` `requireAdministrator`). Las mutaciones del catálogo cruzan el pipe al servicio `SYSTEM` manteniendo el modelo auditado; Overclock usa backends directos específicos con snapshots, journal, checkpoints y puertas anti-cheat propias, no comandos arbitrarios. Las operaciones nuevas del servicio requieren un payload `ITypedPayload` fuerte + validador + test adversarial.

## Flujo

1. Fork/rama desde `main`.
2. Cambios con tests que fallen sin tu parche.
3. `powershell -File scripts\verify.ps1` en verde (12 gates: build Release, todos los tests, contratos, empaquetado, hashes, SBOM, versión y seguridad).
4. PR describiendo evidencia del cambio y su impacto de seguridad/compatibilidad.
5. Si cambian metadatos, conteos o arquitectura, actualizar en el mismo PR los documentos afectados y ejecutar `DocumentationCodeConsistencyTests`.

## Añadir una optimización al catálogo

1. Crear clase en `src\CA-O.Core\Optimizations\<Categoría>\` implementando `IOptimization` (o extender `RegistryOptimizationBase`).
2. Definición completa: Id kebab-case único, NameEs/En, DescriptionEs/En, TooltipEs, Category, ExpectedImpact, Evidence, Risk, Compatibility, SecurityImpact, Flags.
3. El contrato (`OptimizationCatalogContractTests`) valida automáticamente: unicidad, metadatos completos, reversibilidad documentada, marcas de seguridad y ausencia de claims.
4. Si requiere comandos externos, añadir una clave `SystemCommandKey` y su forma exacta de argumentos a `CommandPolicy`, con casos de prueba. `SystemCommandGateway` es el funnel actual; `ElevatedCommandCatalog` está obsoleto y no debe usarse como autoridad nueva.
5. Registrarla en `OptimizationCatalog` y, si corresponde, en las proyecciones de `CatalogProjections`.
6. Documentarla en `docs/OPTIMIZATION-CATALOG.md` sin duplicar filas y actualizar los conteos afectados.

## Añadir una operación IPC

1. Añadir el miembro **al final** de `PrivilegedOperationKind` para no cambiar los valores wire existentes.
2. Crear el payload `ITypedPayload`, su discriminador JSON y la rama específica en `IpcRequestValidator`.
3. Implementar el dispatch y las validaciones de tamaño/ruta/identidad aplicables.
4. Añadir pruebas de aceptación, payload cruzado, autorización y replay; documentar la operación en `docs/IPC_PROTOCOL.md`.

## Estilo

- Nullable habilitado; analizadores .NET en nivel latest-recommended.
- Sin comentarios innecesarios; nombres que se expliquen solos.
- Mensajes de usuario SIEMPRE vía `Localizer` (es-ES + en-US).
