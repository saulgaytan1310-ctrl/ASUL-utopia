# Arquitectura de ASUL v5

## Proyectos

- `ASUL.Core`: entidades, reglas de dominio y coordinación de la simulación. No depende de Blazor ni de persistencia JSON.
- `ASUL.Infrastructure`: serialización y repositorio de snapshots JSON, por ruta o por flujo.
- `ASUL.Web`: interfaz Blazor WebAssembly, administración de escenario, descarga/carga de partidas y visualización esquemática.
- `ASUL.Core.Tests`: pruebas unitarias, de integración, invariantes y persistencia.

## Módulos de dominio

- `Population`: ciudadanos, ingresos, saldos, deuda fiscal, salud, felicidad y estado laboral.
- `Society`: barrios y asignación territorial.
- `Households`: hogares voluntarios y asignación a viviendas con capacidad.
- `Democracy`: elecciones, mandatos, Congreso, Consejo Ejecutivo y Contraloría.
- `Accountability`: declaraciones, bitácora pública, cargos y flujo de auditoría.
- `CivicWork`: servicio comunitario con exenciones.
- `Competition`: investigaciones de abuso, sanciones y revisión de fusiones.
- `Needs`: catálogo, asequibilidad previa, compras de paquetes mensuales, cobertura pública y necesidades no cubiertas.
- `Economy`: tesoro, impuestos, ingreso básico, organizaciones, empleo, producción, ofertas, transacciones y presupuesto público.
- `Government`: propuestas y asambleas iniciales.
- `Constitution`: derechos fundamentales y revisión constitucional inicial.
- `Justice`: mediación restaurativa con consentimiento individual, procedimientos formales, jurados, jueces, apelaciones y medidas de protección.
- `Environment`: propuestas de extracción consentida, trazabilidad material y restauración.
- `Institutions`: Consejo Científico, bioética, igualdad de género, permisos de espacio público y tribunal constitucional.
- `Technology`: registro público de IA y requisitos de supervisión humana.
- `Statistics`: indicadores instantáneos y serie histórica mensual agregada.
- `Simulation`: calendario diario, integración de ciclos y snapshots versionados.

## Dependencias

`ASUL.Core` contiene las reglas y es independiente de la interfaz. `ASUL.Infrastructure` depende de `ASUL.Core` para reconstruir estados. `ASUL.Web` depende de Core e Infrastructure. Los tests validan Core, persistencia y los contratos usados por la interfaz.

## Secuencia mensual

Un tick equivale a un día. Cada día divisible entre 30 ejecuta el siguiente flujo, una sola vez por periodo:

1. **Nómina:** las organizaciones pagan desde su caja los salarios debidos; el saldo pendiente continúa registrado.
2. **Ingresos recurrentes:** cada ciudadano recibe el ingreso mensual configurado una vez por periodo.
3. **Impuestos:** se calcula el impuesto progresivo sobre el ingreso recurrente y la nómina efectivamente cobrada; los pagos parciales conservan deuda fiscal.
4. **Ingreso básico:** el tesoro distribuye el importe establecido solo si puede cubrir el coste total y los ciudadanos pueden recibir el abono sin desbordamiento.
5. **Servicios públicos:** se asignan plazas según prioridad, capacidad y saldo disponible del presupuesto público.
6. **Asequibilidad:** se calcula la capacidad previa de compra con el saldo posterior al ciclo económico.
7. **Consumo:** cada residente intenta adquirir los paquetes no cubiertos públicamente, respetando orden del catálogo, ofertas vigentes, inventario y dinero.
8. **Condición social:** se aplica la heurística documentada de salud y felicidad según el cumplimiento ponderado.
9. **Historial:** se guarda un resumen agregado del mes para comparar tendencias.

Los managers conservan el último periodo procesado y hacen idempotente la repetición del mismo número de periodo. El motor rechaza retrocesos.

## Separación de conceptos

- **Asequibilidad:** cuánto del coste de referencia podría cubrir el saldo. No crea transacciones ni descuenta dinero.
- **Consumo efectivo:** compras con transacciones y transferencias monetarias verificables.
- **Servicio público:** plaza registrada y financiada por el presupuesto; sustituye el paquete privado de esa categoría para el residente atendido.
- **Bienestar:** resultado de una heurística explícita; no se presenta como evaluación médica.

## Oferta y mercado

Una oferta identifica vendedor, bien, precio unitario y periodo de entrada en vigor. Se conserva una secuencia de precios por vendedor, bien y periodo; en cada periodo solo se aplica la última oferta cuya vigencia ya comenzó. Al comprar, el mercado ordena ofertas por menor precio, permite cantidades parciales y crea una transacción por cada vendedor utilizado. La operación acredita la caja del vendedor y descuenta el saldo del comprador.

La producción es agregada: cantidad por coste unitario. El coste se descuenta de la caja y la cantidad entra al inventario. La interfaz permite contratar adultos, asignar salario y jornada, y terminar contratos; los pagos se ejecutan desde la caja de la organización y conservan atrasos. La nómina usa periodos mensuales completos: si un contrato termina durante un periodo, conserva el salario de ese periodo y no genera salario en los siguientes. Todavía no hay recetas, materias primas ni productividad por trabajador.

## Servicios públicos

La entrega mensual está limitada por capacidad y fondos. El orden prioritario es agua, energía, salud básica, vivienda social, educación, transporte público y cuidados infantiles. Si el presupuesto no puede cubrir una plaza de una prioridad superior, no se asignan plazas a prioridades inferiores durante ese ciclo. La selección de residentes rota cada mes sobre el orden estable de la población.

`Environment` permanece en el enum y en el registro de gasto para compatibilidad conceptual, pero no se trata como un servicio individual por residente. Su financiación se desarrollará como proyectos y restauración ambiental.

## Historial agregado

`SimulationHistory` conserva un registro compacto por mes: empleo, desempleo, promedios de salud y felicidad, asequibilidad, cumplimiento de necesidades, servicios prestados, compras, ventas, impuestos, nómina, atrasos, tesoro, presupuesto y organizaciones. No duplica nombres ni saldos individuales.

El historial exige periodos consecutivos a partir del primer registro que contenga. En una partida migrada desde v3, no se inventan registros de meses pasados; la serie comienza en el siguiente cierre mensual procesado en v4.

## Persistencia

El snapshot se escribe con `SchemaVersion = 5`. Además de los datos v4 guarda hogares, vivienda, democracia, rendición de cuentas, trabajo comunitario, competencia, ambiente, justicia restaurativa y formal, Consejo Científico, bioética, igualdad, permisos, revisión constitucional, IA y flujo de auditoría. El cargador acepta versiones 1 a 5. Al migrar versiones anteriores no inventa entregas públicas, consumo, historia, parentescos, mandatos o consentimientos que el formato antiguo no almacenaba. La edad de cada ciudadano no cambia en el momento de carga; el envejecimiento continúa desde el marcador demográfico persistido.

El cargador valida:

- balances contables de organizaciones y presupuesto;
- contratos, empleadores y referencias;
- ofertas y organizaciones existentes;
- periodos entre economía, servicios y consumo;
- integridad interna de informes;
- coherencia entre residentes atendidos y cantidades de cobertura pública en el informe de consumo;
- serie histórica, continuidad y coincidencia con el último ciclo económico.

## Principios de diseño

- No crear dinero, inventario, servicio ni transacción de forma implícita.
- Mantener derechos fundamentales fuera de los parámetros económicos.
- Declarar los supuestos experimentales y sus límites.
- Probar primero cada regla y después su integración mensual.
- Conservar la trazabilidad de operaciones que afectan dinero o acceso.
