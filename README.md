# ASUL — Simulación social

**Versión de desarrollo: v5 · .NET 10 · C# · Blazor WebAssembly**

ASUL es una simulación social basada en agentes. Su objetivo es poner a prueba, con reglas explícitas y resultados observables, las instituciones y principios de la sociedad propuesta: economía mixta, cooperativas, ingreso básico, servicios esenciales, democracia participativa, derechos fundamentales y sostenibilidad.

No es un constructor de ciudades ni una demostración que presuponga que el sistema funciona. Los recursos son limitados; la falta de inventario, capacidad de servicio o presupuesto puede producir necesidades no cubiertas.

## Qué incorpora la v5

La v5 amplía la simulación v4 sin eliminar su economía, consumo, servicios públicos ni historial mensual. Incluye los siguientes módulos nuevos o ampliados:

- **Hogares y vivienda:** hogares voluntarios sin asumir parentescos, viviendas con capacidad y co-residencia de varios hogares cuando hay espacio disponible.
- **Demografía:** envejecimiento simulado cada 360 días. La migración de partidas v4 no cambia retroactivamente las edades.
- **Democracia:** elecciones vecinales, mandatos, revocación, Congreso, Consejo Ejecutivo de cinco integrantes, Contraloría ciudadana de siete integrantes y consulta de leyes rechazadas por la mayoría de asambleas.
- **Rendición de cuentas:** declaraciones patrimoniales versionadas, límite salarial, contratos públicos, auditorías con dos auditores, accesos y cambios trazables, dos firmas, denuncias anónimas y revisión externa aleatoria del 10%.
- **Trabajo comunitario:** participación de 10 a 20 horas semanales para personas desempleadas, con exenciones explícitas y sin retirar ingreso básico, vivienda, salud ni educación.
- **Competencia:** expedientes por abuso o colusión, tope de multa de 17% de ventas afectadas, colaboración de denunciantes y revisión de fusiones.
- **Ambiente y extracción:** propuestas de extracción con estudio divulgado y aprobación informada de todas las comunidades afectadas, registro de extracción, pasaportes materiales y restauración.
- **Justicia:** mediación individualmente consentida, justicia formal con fiscalía, defensa, sorteo de jueces y jurados, escalas legales de sanción, apelaciones y medidas de protección.
- **Instituciones complementarias:** Consejo Científico consultivo, revisión bioética, auditoría presupuestaria de género y paridad de listas, permisos de espacio público y registro público de sistemas de IA con supervisión humana.
- **Revisión constitucional:** impugnaciones y revisión colegiada de restricciones a derechos.
- **Persistencia:** snapshot versión 5; lectura de versiones 1 a 5, con migración que conserva la historia existente y no inventa datos retrospectivos.
- **Interfaz:** panel v5 para operar estos módulos desde el navegador, además del dashboard económico de v4.

Los detalles, supuestos implementados y límites no cubiertos están documentados en [`docs/V5-MODEL-SCOPE.md`](docs/V5-MODEL-SCOPE.md).

## Qué conserva de la v4

### Economía y mercado

- Ciudadanos con saldo, ingresos, impuestos, deuda fiscal y estado laboral.
- Empresas privadas, cooperativas de trabajadores y empresas públicas.
- Capital, costes de producción, inventario, ventas e historial de transacciones.
- Ofertas de mercado con precio explícito e historial de vigencia: los cambios futuros no modifican retroactivamente el precio actual.
- Publicación restringida a organizaciones registradas y orden determinista de vendedores cuando los precios empatan.
- Compras al vendedor más barato disponible; se permiten compras parciales si el saldo o inventario no alcanza.
- Contratos de trabajo, nómina, pagos parciales y salarios pendientes.
- Panel para contratar adultos, terminar contratos y consultar salarios pendientes desde el navegador.
- Tesoro común, ingreso básico y presupuesto público separado.

### Necesidades y consumo efectivo

- Catálogo configurable de siete necesidades: alimentación, agua, vivienda, energía, salud, educación y transporte.
- Costes experimentales diferenciados para adultos y menores.
- Evaluación de asequibilidad antes del consumo.
- Compra real de paquetes mensuales usando ofertas, inventario y saldo del ciudadano.
- Registro de cantidades compradas, entregadas públicamente y no cubiertas.
- Orden de compra determinado por la prioridad del catálogo.
- Efectos limitados de salud y felicidad basados en una heurística experimental documentada; no son diagnósticos ni un modelo clínico.

### Servicios públicos

- Capacidad mensual por servicio y coste presupuestario por residente atendido.
- Servicios priorizados y restringidos por el presupuesto disponible.
- Criterios de elegibilidad para educación y cuidados infantiles.
- Rotación mensual de prioridad entre residentes, preservando el orden de población del guardado.
- El servicio público atendido sustituye la compra privada del mismo paquete para ese residente.
- Medio ambiente permanece como categoría de futura financiación de proyectos, no como servicio individual por residente.

### Historial, interfaz y guardado

- Historial agregado de indicadores por mes, conservado al guardar y cargar.
- Dashboard con paneles de mercado, consumo, servicios, evolución social y administración del escenario.
- Alta de organizaciones, producción inicial y publicación de ofertas desde la interfaz.
- Configuración de capacidades de servicio y transferencia de presupuesto desde el tesoro.
- Descarga y carga de partidas JSON desde el navegador.
- Snapshot versión 5, con lectura compatible con snapshots v1, v2, v3 y v4.

## Estructura

```text
ASUL/
├── ASUL.slnx
├── Directory.Build.props
├── docs/
├── scripts/
├── src/
│   ├── ASUL.Core/
│   │   ├── Accountability/
│   │   ├── CivicWork/
│   │   ├── Competition/
│   │   ├── Constitution/
│   │   ├── Democracy/
│   │   ├── Economy/
│   │   ├── Environment/
│   │   ├── Government/
│   │   ├── Households/
│   │   ├── Institutions/
│   │   ├── Justice/
│   │   ├── Needs/
│   │   ├── Population/
│   │   ├── Simulation/
│   │   ├── Society/
│   │   ├── Statistics/
│   │   └── Technology/
│   ├── ASUL.Infrastructure/
│   └── ASUL.Web/
└── tests/
    └── ASUL.Core.Tests/
```

## Requisitos

- .NET 10 SDK.
- VS Code u otro editor compatible.
- Navegador moderno.

## Restaurar, compilar y probar

Desde la carpeta raíz que contiene `ASUL.slnx`:

```powershell
dotnet restore .\ASUL.slnx
dotnet build .\ASUL.slnx
dotnet test .\ASUL.slnx --logger "console;verbosity=normal"
```

La suite define **172 casos de prueba**: 166 pruebas `[Fact]` y 6 filas parametrizadas `[InlineData]`. De estos, 29 pruebas `[Fact]` cubren módulos v5. El número describe los casos definidos en el código, no un resultado de ejecución: ejecuta `dotnet test` en tu equipo para validar esta copia antes de considerarla compilada y probada.

También puedes ejecutar el script incluido:

```powershell
.\scripts\build-and-test.ps1
```

## Ejecutar la interfaz

```powershell
dotnet run --project .\src\ASUL.Web\ASUL.Web.csproj
```

Abre la URL local que indique el servidor. La interfaz es Blazor WebAssembly y representa una vista esquemática de los barrios, no todavía una ciudad 2D con ciudadanos animados.

## Flujo de uso de la economía en la interfaz

1. Crea una empresa o cooperativa y define su capital inicial.
2. Elige un bien o paquete mensual.
3. Define cantidad, coste unitario de producción y precio de venta.
4. La organización paga la producción desde su capital; si no alcanza, no puede publicar existencias que no produjo.
5. Publica una oferta que entra en vigor en el siguiente periodo económico; los cambios de precio futuros no borran el precio vigente.
6. Contrata residentes adultos y, cuando corresponda, termina sus contratos desde el panel laboral. La nómina se paga desde la caja de la organización y conserva los atrasos.
7. Configura capacidad y coste de los servicios públicos.
8. Transfiere fondos desde el tesoro común al presupuesto público.
9. Avanza hasta el siguiente cierre mensual. El motor procesa nóminas, ingresos, impuestos, ingreso básico, servicios, asequibilidad, compras y registro histórico.

## Reglas de integridad principales

- Ninguna compra puede crear inventario o dinero.
- Una organización no puede producir con capital insuficiente ni vender existencias que no posee.
- Una compra descuenta al comprador y acredita al vendedor.
- Los servicios públicos consumen presupuesto; una capacidad configurada sin fondos no implica atención.
- La compra privada solo se registra si existe una oferta vigente, existencias y saldo suficiente.
- La evaluación de asequibilidad no descuenta dinero; el consumo posterior sí.
- Repetir el mismo periodo no vuelve a cobrar ingresos, impuestos, nóminas, servicios ni consumo.
- Los derechos fundamentales no se convierten en parámetros que puedan desactivarse desde la interfaz.
- La carga de snapshots valida invariantes contables, periodos y coherencia entre servicios y consumo.

## Límites conocidos

- Los paquetes mensuales son unidades abstractas y fraccionables, no kilogramos, litros, horas o metros cuadrados; sus costes son supuestos experimentales editables.
- El motor aún no calcula precios endógenos, elasticidad de demanda, materias primas conectadas a recetas, capacidad productiva por instalación, productividad laboral, depreciación ni logística.
- La prestación pública se modela como entrega financiada y limitada por capacidad; no representa todavía instalaciones, personal, calidad ni redes físicas.
- Salud y felicidad reaccionan a una heurística de cumplimiento de necesidades; no son indicadores clínicos.
- Los hogares son agrupaciones voluntarias y la vivienda registra capacidad y co-residencia, pero no se infieren parentescos y aún no hay nacimientos, mortalidad, tutela ni dinámica migratoria.
- Las fórmulas electorales no definidas por la propuesta original se documentan como supuestos experimentales. Los órganos no tienen aún todas las reglas administrativas, de recusación y conflictos de interés.
- Justicia, auditoría, ambiente, bioética e IA son modelos de simulación: no sustituyen personal acreditado, procedimientos reales, seguridad criptográfica externa, análisis ecológico físico ni auditorías técnicas de modelos de IA.
- La vista territorial es una representación esquemática de barrios, no un mapa geográfico ni una simulación animada individual de todos los edificios y residentes.

Consulta `docs/` para supuestos, fórmulas, secuencia mensual, persistencia, pruebas, lista de aceptación y hoja de ruta.
