# Política de privacidad — CA-O

Titular: CA-NEXT-PROJECT · Contacto: ca.next.project@gmail.com
Última actualización: 2026-11-29. Versión vigente para CA-O 2.3.1 y siguientes.

## Resumen

CA-O **no incluye telemetría ni analítica**: no envía datos de uso al Titular,
no usa cuentas, cookies, publicidad ni rastreadores. Sus datos de diagnóstico
(snapshots, registros, benchmarks, ajustes) se guardan **solo en su equipo**.

## Datos que se quedan en su equipo

- Snapshots del sistema, historial de cambios, benchmarks, ajustes y registros
  de la aplicación, guardados localmente (carpetas de la aplicación,
  `%ProgramData%\CA-O` y `%LOCALAPPDATA%\CA-O\logs`). Usted puede borrar
  los datos locales eliminando esas carpetas; el alcance de la desinstalación
  depende del instalador utilizado.
- Si define `CAO_STARTUP_LOG` con una ruta de archivo, CA-O añade allí las
  etapas del arranque y sus tiempos. Es un diagnóstico opcional y local, no
  una variable booleana ni un envío de telemetría.
- Ninguno de estos datos sale del equipo por iniciativa de CA-O.
- Los informes JSON de Red gaming y CSV del inventario de drivers se crean solo
  cuando usted los exporta y se guardan donde usted elija (o en Documentos si
  el selector falla). Compartirlos es una decisión suya; el CSV puede contener
  identificadores de hardware.

## Únicas conexiones de red (todas con un fin visible para usted)

| Conexión | Cuándo | Qué se transmite |
|---|---|---|
| `api.github.com` + `github.com` (releases oficiales) | Comprobación automática unos 20 s después de abrir; también al buscar o descargar una actualización | La comprobación solicita versión/disponibilidad; la descarga del paquete solo se produce al iniciar la instalación/actualización. Su IP será visible para GitHub/Microsoft como en cualquier visita web. |
| `catalog.update.microsoft.com` | Solo si usted pide descargar un driver | Descarga del paquete oficial de Microsoft que usted eligió. |
| `dynamodb.<región>.amazonaws.com` | Solo si usted pulsa «Medir regiones» | Conexiones TCP de latencia/jitter/pérdida a las regiones AWS elegidas; no se envían archivos ni datos personales. |
| `1.1.1.1` y `speed.cloudflare.com` | Solo al confirmar la prueba de bufferbloat | Ping y tráfico de medición acotado (aprox. 40 MB entre descarga y subida); no se envían archivos ni datos personales. |
| Servidores DNS públicos y destinos que usted escriba | Solo al ejecutar un benchmark DNS, monitor o traceroute | Consultas DNS, conexiones TCP o ICMP de medición a ese destino. Usted decide el host y el puerto. |
| Páginas de soporte de fabricantes (Dell, Lenovo, HP…) | Solo si usted abre el enlace | Se abre su navegador; rigen las políticas de esas webs. |
| Correo a ca.next.project@gmail.com | Solo si usted escribe | Recibimos lo que usted decida enviarnos (descripción, versión, logs si los adjunta). |

No hay ningún otro envío de datos. CA-O no escanea su actividad, no lee sus
archivos personales y no vende ni cede datos a terceros (no los recoge).

## Sus derechos (RGPD / LOPDGDD)

Como no recogemos datos personales en servidores (todo es local salvo el
correo que usted nos envíe), puede ejercer acceso, rectificación, supresión,
oposición, limitación y portabilidad escribiendo a
ca.next.project@gmail.com. Si adjunta registros a un reporte de error y luego
quiere que los eliminemos, díganoslo por esa vía.

## Menores

CA-O es una herramienta de administración del sistema y no está dirigida a
menores de edad.

## Cambios

Publicaremos aquí cualquier cambio e indicaremos la fecha. El uso continuado
tras un cambio implica su aceptación.
