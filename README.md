# Sistema de Costos por Órdenes de Producción

Aplicación de escritorio (C# · .NET 10 · Windows Forms) que calcula los costos históricos
por órdenes de producción de la **Ensalada de Verduras 410 g** de Conservas La Costeña
(proyecto del 2do parcial, Contabilidad Financiera y de Costos, UPIICSA · 5NM52).

## Ejecutar

- **Profesora / usuario final:** abrir `CostosLaCostena.exe`. No requiere instalar nada.
  Si Windows muestra "Windows protegió su PC", dar clic en *Más información → Ejecutar de todas formas*
  (aparece porque el ejecutable no tiene firma digital).
- **Desarrollo:** `dotnet run --project src/CostosLaCostena`
- **Si ocurre un error:** la aplicación lo avisa sin cerrarse y guarda el detalle en
  `%LOCALAPPDATA%\CostosLaCostena\errores.log`.

## Generar el .exe

```
dotnet publish src/CostosLaCostena -p:PublishProfile=ExeUnico
```

El ejecutable queda en `publish/CostosLaCostena.exe` (un solo archivo, incluye .NET).

## Estructura

Para explicar cómo está armado (de dónde salen los datos, qué función calcula cada cosa y cómo
llega a la pantalla), ver [docs/GUIA_DEL_CODIGO.md](docs/GUIA_DEL_CODIGO.md).

```
src/CostosLaCostena/
├── Modelo/       Datos de entrada del caso (materias primas, órdenes, departamentos, nómina…)
├── Datos/        CasoLaCostena.cs: los datos del proyecto precargados
├── Calculos/     Lógica de cada módulo (se agrega módulo por módulo)
└── UI/           Ventana principal, tema visual y pantallas de cada módulo
    └── Edicion/  Tablas y formularios editables que recalculan en tiempo real
tests/CostosLaCostena.Pruebas/   Pruebas automáticas (xUnit) con las cifras esperadas
```

## Pruebas

```
dotnet test
```

Comprueban los resultados de cada módulo contra cifras calculadas a mano.

Regla del proyecto: los cálculos solo leen los datos del caso y no guardan resultados;
ninguna cifra de resultado se escribe a mano.

## Datos editables y recálculo en tiempo real

La aplicación abre con los datos del proyecto ya cargados, pero **cualquier dato se puede cambiar**
(las celdas en amarillo claro): movimientos de almacén, órdenes, personal, horas-hombre,
departamentos, cargos indirectos y parámetros (método de valuación, margen, ISR, PTU…).
Mientras se escribe, todos los cálculos se actualizan al instante. Si el valor no es válido,
la celda se marca en rojo con el motivo y se conserva el último valor correcto.
El botón **Restaurar datos** vuelve a cargar los datos originales del proyecto.

Cómo está hecho (regla para todos los módulos):

- `CasoCostos.Cambio` avisa cada vez que cambia un dato (`NotificarCambio()`).
- Los editores de `UI/Edicion` (`EditorTabla`, `EditorParametros`, `EditoresCaso`) guardan
  el valor en el modelo y llaman a `NotificarCambio()`.
- Cada módulo de cálculo se suscribe a `Cambio` (y se desuscribe al cerrarse), vuelve a
  calcular desde el modelo e incluye los editores de los datos que usa.

## Módulos

| # | Módulo | Estado |
|---|--------|--------|
| – | Inicio y datos del caso | Listo |
| 1 | Tarjetas de almacén (PEPS, UEPS, promedio) | Listo |
| 2 | Nómina (percepciones, deducciones, neto, asiento) y MOD por orden | Listo |
| 3 | Prorrateo primario, secundario (método directo) y final | Listo |
| 4 | Costo total de producción por orden | Listo |
| 5 | Costo unitario, precio de venta y costo de lo vendido | Listo |
| 6 | Estado de costos de producción y de lo vendido, y estado de resultados | Listo |

## Supuestos de cálculo

- **Nómina:** sueldo normal = trabajadores × salario diario × días trabajados. El ISR y la cuota
  obrera del IMSS se calculan como porcentaje del total de percepciones (5 % y 2.5 %, que suman
  los $7,425 de deducciones del proyecto; el documento no separa ambos importes). Tiempo extra,
  cuota sindical, caja de ahorro y anticipos se capturan por puesto.
- **Prorrateo secundario:** método directo; cada departamento de servicio se reparte solo entre
  los productivos (Almacén por kg de materia prima utilizada, Servicios Generales por HM).
- **Prorrateo final y MOD:** por horas-hombre de cada orden en cada departamento productivo.
- **Estado de resultados:** ISR y PTU sobre la utilidad de operación, como en el proyecto. Las
  ventas pueden ser las capturadas ($250,000) o P.V. × unidades vendidas.
- Con los consumos de papa de la tarjeta (140, 60 y 80 kg) la MPD es $6,400 y la utilidad neta
  $48,000; el documento usa 130, 90 y 100 kg, por eso sus cifras de MPD y costo difieren.
