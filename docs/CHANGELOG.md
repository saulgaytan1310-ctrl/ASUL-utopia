# Cambios por versión

## v5 — Hogares, instituciones, justicia y sostenibilidad social

- Se añadieron hogares voluntarios, viviendas con capacidad y co-residencia sin inferir parentesco.
- Se incorporó envejecimiento anual simulado cada 360 días y un marcador que impide cambios de edad retroactivos al migrar snapshots previos.
- Se añadieron elecciones vecinales, mandatos, revocación, Congreso, Consejo Ejecutivo y Contraloría ciudadana con renovación escalonada.
- Se incorporaron votaciones de leyes en asambleas y mecanismo de consulta cuando una mayoría de asambleas rechaza la propuesta.
- Se añadió rendición de cuentas con activos publicados y versionados, límite salarial, contratos públicos, bitácora encadenada, auditorías a dos personas, accesos/cambios registrados, doble firma y revisión externa aleatoria.
- Se añadió servicio comunitario con rangos de horas, tareas y exenciones; la elegibilidad no bloquea ingreso básico ni derechos esenciales.
- Se añadieron expedientes de competencia, límite de multas, tratamiento de autodenuncia cooperante y revisión de fusiones.
- Se incorporaron propuestas de extracción con estudio y consentimiento informado de todas las comunidades afectadas, pasaportes materiales y proyectos de restauración.
- Se amplió justicia con consentimiento individual y revocable durante mediación, procesos formales, tribunal profesional, jurado, escalas penales configuradas, apelación y protección a víctimas.
- Se añadieron Consejo Científico consultivo, bioética, registro de IA, paridad de candidaturas, auditorías de impacto presupuestario y permisos de espacio público.
- Se incorporó revisión constitucional de medidas que puedan restringir derechos fundamentales.
- Se conectaron formularios v5 al dashboard y se amplió la persistencia a snapshot versión 5 compatible con v1-v4.
- Se añadieron 29 pruebas `[Fact]` específicas de v5, además de validaciones de persistencia e invariantes. La suite define 172 casos (166 `[Fact]` y 6 `[InlineData]`); el resultado debe verificarse ejecutando `dotnet test`.
- Se documentaron supuestos de modelado y funciones que todavía no constituyen una simulación completa.

## v4 — Consumo efectivo, servicios públicos e historial mensual

- Se añadieron ofertas programadas por vendedor, bien y periodo. Los cambios futuros de precio conservan la oferta anterior hasta su fecha de entrada en vigor; solo organizaciones registradas pueden publicar y los empates se resuelven de forma determinista.
- Se incorporó compra al vendedor más barato, con compra parcial limitada por saldo e inventario.
- Se añadió prestación pública mensual limitada por capacidad y presupuesto; la asignación respeta prioridades y rota entre residentes.
- Se conectaron siete necesidades básicas con paquetes del mercado y con los servicios públicos que pueden cubrirlas.
- Se añadió consumo efectivo, gasto por residente, unidades compradas, cobertura pública y necesidades no cubiertas.
- Se añadió contratación y terminación de contratos desde la interfaz web, con selección de adultos y organizaciones registradas.
- La nómina mensual incluye el salario del periodo en el que termina el contrato; los periodos posteriores no generan nuevo salario y los atrasos permanecen exigibles.
- Las ofertas conservan una secuencia de precios por periodo y los snapshots validan esa secuencia sin duplicados.
- Se incorporó una heurística experimental para actualizar salud y felicidad a partir del cumplimiento ponderado, con limitaciones documentadas.
- Se añadió historial agregado de cada mes para empleo, desempleo, salud, felicidad, asequibilidad, consumo, servicios, impuestos, nómina, tesoro, presupuesto y organizaciones.
- Se añadieron paneles de consumo, servicios, historial y administración del escenario en Blazor.
- Se implementó descarga y carga de partidas JSON desde el navegador.
- El snapshot se actualizó a versión 4; continúa aceptando versiones 1, 2 y 3 sin inventar consumo, servicios o historia anterior.
- Se reforzó la validación de snapshots para detectar incoherencias entre servicios entregados y cobertura pública consignada.

## v3 — Canasta básica y asequibilidad

- Se añadió el catálogo configurable de siete necesidades con costes experimentales para adultos y menores.
- Se incorporó evaluación de asequibilidad por persona y métricas agregadas.
- Se separó la capacidad de compra del consumo real: evaluar no descuenta dinero ni crea transacciones.
- Se incorporó evaluación mensual, estadísticas, panel web y snapshot versión 3.

## v2 — Economía integrada

- Organizaciones privadas, cooperativas y públicas.
- Contratos laborales, pagos de nómina y atrasos.
- Producción agregada, inventarios, compraventa y presupuesto público.
- Persistencia JSON y mayor cobertura de pruebas.

## v1 — Fundamentos

- Solución .NET 10, motor, ciudadanos, barrios, reloj diario y módulos institucionales iniciales.
