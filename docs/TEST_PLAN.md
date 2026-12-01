# Plan de pruebas de ASUL v5

## Reglas de calidad

- Cada regla nueva debe tener pruebas de éxito, límites y rechazo.
- Las transferencias deben conservar saldos y no crear dinero.
- Producción, ventas, compras, servicios, ingresos e impuestos deben respetar existencias, capacidad y saldo.
- Los procesos mensuales deben ser idempotentes por periodo.
- Los snapshots deben conservar el estado y rechazar invariantes contables o periodos contradictorios.
- La carga de versiones antiguas no debe inventar historia, consumo ni prestación pública que no existían.
- Las métricas de interfaz deben derivarse de informes del motor, no de datos simulados en el front-end.

## Cobertura

### Economía, trabajo y mercado

- Impuestos progresivos y deuda fiscal.
- Ingresos y nómina por periodo, pagos parciales y atrasos.
- Producción limitada por caja.
- Ventas limitadas por inventario y comprador.
- Orden de ofertas por precio y nombre de vendedor como desempate determinista.
- Historial de precios por vendedor/bien/periodo, sin borrar la oferta anterior al programar un cambio futuro.
- Rechazo de ofertas publicadas por organizaciones no registradas.
- Persistencia de precios programados futuros.
- Tesoro y transferencia al presupuesto público.

### Servicios públicos

- Capacidad configurada y capacidad real demandada.
- Presupuesto insuficiente y prioridades estrictas.
- Idempotencia por periodo.
- Rotación de residentes.
- Elegibilidad por edad para educación y cuidados.
- Rechazo de la categoría ambiental como entrega individual.
- Persistencia y validación de beneficiarios y costes.

### Necesidades y consumo

- Catálogo adulto/menor y orden de prioridad.
- Evaluación de asequibilidad sin descontar dinero.
- Compra con oferta, inventario y saldo.
- Compra parcial y necesidades no cubiertas.
- Sustitución de compra privada cuando hay servicio público.
- Idempotencia y coherencia temporal entre servicios y consumo.
- Validación de importes y razones agregadas en informes.
- Aplicación acotada de la heurística de salud/felicidad.

### Hogares y demografía

- Hogares sin parentesco inferido; una persona no puede pertenecer a dos hogares.
- Capacidad de vivienda, co-residencia de hogares y balance de ocupación al agregar o retirar residentes.
- Envejecimiento cada 360 días y rechazo de edades fuera de rango.
- Migración v4 sin envejecimiento retroactivo.

### Democracia y rendición de cuentas

- Elegibilidad, registro de papeletas, abstenciones, revocación y vigencia de mandatos.
- Elección del Congreso y del Consejo Ejecutivo aun cuando el Congreso tenga menos de cinco integrantes.
- Sortero inicial y renovación escalonada de la Contraloría.
- Límite salarial, historial de declaraciones patrimoniales y publicación de contratos.
- Integridad de la bitácora encadenada y doble firma de auditoría sobre una misma versión del informe.
- Rechazo de acceso/cambios por personas no asignadas y revisión externa sin volver a muestrear auditorías.

### Trabajo comunitario, competencia y ambiente

- Exenciones y límites de horas de servicio comunitario.
- Tope de multas de competencia, inmunidad por primera autodenuncia cooperante y reducción por cooperación.
- Aprobación informada de todos los barrios afectados antes de extracción.
- Balance de recurso extraído/restaurado y persistencia de pasaportes materiales.

### Justicia e instituciones

- Consentimiento individual de cada parte, retirada del consentimiento durante mediación y exclusión de casos graves.
- Asignación de jueces/jurado, veredicto, escala legal, apelación y prohibición de pena de muerte.
- Consentimiento y revisión clínica bioética, paridad, auditoría de impacto presupuestario y salvaguardas de IA.
- Carril de emergencia, neutralidad de permisos de espacio público, silencio positivo sujeto a condiciones y apelación.
- Revisión constitucional con panel y motivación.

### Historial y persistencia

- Un registro agregado por cierre mensual.
- Periodos consecutivos e idempotencia de registros.
- Rechazo de indicadores fuera de rango o agregados contradictorios.
- Guardado/carga de historial.
- Rechazo de snapshots cuyo historial no llega al último ciclo.
- Compatibilidad con snapshots v1, v2, v3 y v4; migración a snapshot v5.
- Rechazo de cobertura pública que contradice la lista de residentes atendidos.

## Ejecución local

```powershell
dotnet restore .\ASUL.slnx
dotnet build .\ASUL.slnx
dotnet test .\ASUL.slnx --logger "console;verbosity=normal"
```

El código de pruebas de esta entrega define 166 pruebas `[Fact]` y seis filas `[InlineData]`: **172 casos de prueba definidos**, de los cuales 29 `[Fact]` se añadieron para v5. Esta cifra describe los casos presentes en el código, no un resultado de ejecución. El resultado real solo se confirma al ejecutar `dotnet test` con el SDK .NET 10 instalado.

## Limitación de verificación de la entrega

El entorno donde se preparó el ZIP no dispone del SDK de .NET. Se pueden revisar la estructura, XML de proyectos, sintaxis de JavaScript, referencias y coherencia estática, pero no afirmar que `dotnet build` o `dotnet test` se ejecutaron allí. La compilación y la suite deben validarse en el equipo de desarrollo antes de integrar la versión.
