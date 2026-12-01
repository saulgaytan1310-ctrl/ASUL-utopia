# Flujo económico de ASUL v4

Esta guía recorre un flujo completo: registrar ciudadanía, organización, empleo, producción, oferta, presupuesto público y un ciclo mensual.

```csharp
using ASUL.Core.Economy;
using ASUL.Core.Population;
using ASUL.Core.Simulation;

var simulation = new SimulationEngine(seed: 123, initialPopulation: 0);

var citizen = new Citizen("Alex", 25, "Agricultura", 5000m);
simulation.Population.AddCitizen(citizen);
simulation.Neighborhoods.AssignCitizen(
    simulation.Neighborhoods.Neighborhoods[0].Id, citizen);

var cooperative = new EconomicOrganization(
    "Cooperativa Alimentaria",
    OrganizationType.WorkerCooperative,
    initialCapital: 20000m);
simulation.Organizations.AddOrganization(cooperative);

simulation.LaborMarket.Hire(
    simulation.Population,
    simulation.Organizations,
    citizen.Id,
    cooperative.Id,
    monthlySalary: 2500m,
    weeklyHours: 40,
    startPeriod: 1);

// La producción descuenta los costes antes de crear existencias.
bool produced = cooperative.TryProduce(
    GoodType.Food, quantity: 10m, unitProductionCost: 100m);

// La oferta entra en vigor en el siguiente periodo no procesado.
simulation.Marketplace.PublishOffer(
    simulation.Organizations, cooperative, GoodType.Food, unitPrice: 180m,
    effectiveFromPeriod: simulation.Economy.LastProcessedPeriod + 1);

// El presupuesto público se alimenta por transferencia desde el tesoro.
simulation.Economy.AddFunds(1000m);
bool transferred = simulation.Economy.TransferToPublicBudget(
    simulation.PublicBudget, 500m);

simulation.PublicServices.ConfigureCapacity(
    PublicServiceType.Water, monthlyCapacity: 1, costPerResident: 100m);

// El motor procesa el ciclo al llegar al día 30.
simulation.Start();
for (int day = 0; day < 30; day++)
    simulation.AdvanceDay();
simulation.Pause();

var economyReport = simulation.LastMonthlyReport;
var serviceReport = simulation.LastPublicServiceReport;
var needsReport = simulation.BasicNeeds.LastReport;
var consumptionReport = simulation.LastConsumptionReport;
var historicalMonths = simulation.History.Records;
```

## Contratación desde la interfaz

En el panel de administración se puede seleccionar una persona adulta sin contrato activo, elegir una organización registrada y definir salario mensual y jornada semanal (1 a 60 horas). El contrato comienza en el siguiente periodo económico no procesado. Al terminarlo, el mes indicado como `EndPeriod` conserva el salario mensual completo, porque el modelo trabaja con periodos mensuales y no prorratea días. Los salarios impagos continúan como atrasos y se intentan pagar desde la caja de la organización en ciclos posteriores.

## Secuencia real del motor

`SimulationEngine.AdvanceDay()` ejecuta una sola vez por cada periodo mensual:

1. Nómina, ingresos recurrentes, impuestos e ingreso básico.
2. Servicios públicos con la capacidad y el presupuesto restantes.
3. Evaluación de asequibilidad previa al consumo.
4. Compras reales de paquetes no cubiertos por servicios públicos.
5. Ajuste heurístico de salud y felicidad según cobertura ponderada.
6. Registro de indicadores mensuales agregados.

No invoques el ciclo manualmente además de avanzar el reloj; los managers rechazan retrocesos y evitan procesar dos veces el mismo periodo.

## Interpretar los informes

- `BasicNeeds.LastReport`: capacidad de compra estimada antes del consumo; no descuenta dinero.
- `LastPublicServiceReport`: plazas públicas financiadas y residentes atendidos.
- `LastConsumptionReport`: compras, saldo anterior/posterior, cobertura y necesidades no cubiertas.
- `LastMonthlyReport`: ingresos, nómina, impuestos, ingreso básico y atrasos.
- `History.Records`: serie agregada para comparar periodos.

Una compra solo aparece si existía oferta vigente, inventario y saldo. Una plaza pública solo aparece si existía capacidad y el presupuesto podía financiarla.
