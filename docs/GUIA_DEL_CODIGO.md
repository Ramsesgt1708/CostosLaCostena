# Guía del código: cómo está armado el sistema

Esta guía sirve para explicar el proyecto: de dónde salen los datos, qué archivo hace cada cálculo
y cómo llega el resultado a la pantalla. Los enlaces abren el archivo en la línea indicada.

## 1. La idea en una frase

Los **datos del caso** viven en un solo objeto (`CasoCostos`). Las **funciones de cálculo** leen esos
datos y devuelven resultados, sin guardar nada. Las **pantallas** muestran esos resultados y, cuando
el usuario cambia un dato, vuelven a calcular todo.

```
  Datos/CasoLaCostena.cs        →   Modelo/CasoCostos.cs   →   Calculos/*.cs        →   UI/Modulos/*.cs
  (datos precargados del            (el objeto con todos        (funciones que            (pantallas que
   proyecto)                         los datos de entrada)       calculan)                 muestran)
                                           ↑                                                    │
                                           └──────── el usuario edita una celda ────────────────┘
                                                     (UI/Edicion/*.cs guarda el valor y avisa)
```

## 2. Carpetas

| Carpeta | Qué contiene | Para explicarlo |
|---|---|---|
| [`src/CostosLaCostena/Modelo`](../src/CostosLaCostena/Modelo) | Las "fichas" de los datos: materia prima, orden, departamento, puesto… | *Qué información necesita el sistema* |
| [`src/CostosLaCostena/Datos`](../src/CostosLaCostena/Datos) | Los datos del proyecto ya capturados | *De dónde salen los primeros datos* |
| [`src/CostosLaCostena/Calculos`](../src/CostosLaCostena/Calculos) | Un archivo por tema contable, con funciones `Calcular` | *Dónde se hacen las cuentas* |
| [`src/CostosLaCostena/UI`](../src/CostosLaCostena/UI) | Ventana, menú, tablas y pantallas | *Cómo se ve y cómo se edita* |
| [`tests/CostosLaCostena.Pruebas`](../tests/CostosLaCostena.Pruebas) | Pruebas automáticas con las cifras esperadas | *Cómo comprobamos que está bien* |

## 3. Dónde empieza el programa

[`Program.cs`](../src/CostosLaCostena/Program.cs) es lo primero que se ejecuta (`Main`, línea 9):

1. Prepara el manejo de errores, para que la app avise en lugar de cerrarse.
2. Crea los datos del proyecto con `CasoLaCostena.Crear()`.
3. Abre la ventana principal con esos datos: `Application.Run(new MainForm(...))` (línea 20).

## 4. De dónde salen los primeros datos

Todo lo que el sistema conoce al abrir está en
[`Datos/CasoLaCostena.cs`](../src/CostosLaCostena/Datos/CasoLaCostena.cs), función `Crear()` (línea 11).
Es la "captura" del documento del proyecto:

| Dato del proyecto | Línea |
|---|---|
| Empresa, periodo, margen de utilidad (60 %), días de nómina, tasas de ISR e IMSS | [13–30](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L13) |
| Tarjetas de almacén: movimientos de zanahoria y papa (2.3) | [45](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L45) |
| Órdenes ORD-101, 102 (terminadas) y 103 (en proceso) | [71](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L71) |
| Departamentos A, B (productivos), C, D (servicio) y sus bases: m², kW, HM (2.5.1) | [79](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L79) |
| Personal: puestos, trabajadores y salario diario (2.4) | [88](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L88) |
| Horas-hombre por orden y departamento (2.4.3) | [99](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L99) |
| Cargos indirectos: renta, luz, mantenimiento (2.5) | [107](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L107) |
| Bases del prorrateo secundario (2.5.2) | [115](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L115) |
| Ventas, gastos de operación, ISR y PTU (3.2) | [122](../src/CostosLaCostena/Datos/CasoLaCostena.cs#L122) |

Si cambian un dato aquí y vuelven a compilar, la app abre con ese dato. Dentro de la app también se
pueden cambiar todos estos datos sin tocar el código (las celdas en amarillo claro), y el botón
**Restaurar datos** vuelve a cargar los de este archivo.

## 5. Cómo se guardan los datos (el modelo)

- [`Modelo/CasoCostos.cs`](../src/CostosLaCostena/Modelo/CasoCostos.cs) es el objeto que contiene **todo**:
  parámetros (método de valuación, margen, días, tasas) y las listas de materias primas, órdenes,
  departamentos, puestos, horas-hombre, cargos indirectos y datos del estado de resultados.
  - `Cambio` y `NotificarCambio()` ([línea 55](../src/CostosLaCostena/Modelo/CasoCostos.cs#L55)): el aviso de que
    un dato cambió. Es lo que hace que todo se recalcule en tiempo real.
  - `RestaurarDe()` ([línea 58](../src/CostosLaCostena/Modelo/CasoCostos.cs#L58)): lo que usa el botón Restaurar datos.
- [`Modelo/Entidades.cs`](../src/CostosLaCostena/Modelo/Entidades.cs): cada ficha de datos. Por ejemplo,
  `MovimientoAlmacen` (día, tipo, cantidad, costo, orden), `OrdenProduccion` (lote, estado, unidades),
  `Puesto` (trabajadores, salario diario, tiempo extra, deducciones), `Departamento` (m², kW, HM).
- [`Modelo/Enumeraciones.cs`](../src/CostosLaCostena/Modelo/Enumeraciones.cs): las opciones fijas
  (PEPS / UEPS / Promedio, Compra / Consumo, MOD / MOI, bases de prorrateo…) y su texto en pantalla.

## 6. Dónde se hacen los cálculos

Cada archivo de `Calculos/` tiene una función `Calcular` que **solo lee** los datos y devuelve el
resultado. Van en el mismo orden que el proyecto, y cada paso usa el anterior:

```
 1. ValuacionInventarios  →  materia prima por orden (MPD) e inventario final
 2. Nomina                →  percepciones, deducciones, neto, asientos y MOD por orden
 3. Prorrateos            →  cargos indirectos (usa la MOI de la nómina) por orden
 4-5. CostoProduccion     →  junta 1 + 2 + 3: hoja de costos, costo unitario y precio de venta
 6. EstadosFinancieros    →  estado de costos de producción y de lo vendido, y estado de resultados
```

### Paso 1 · Tarjetas de almacén
[`Calculos/ValuacionInventarios.cs`](../src/CostosLaCostena/Calculos/ValuacionInventarios.cs), `Calcular(materia, metodo)` ([línea 63](../src/CostosLaCostena/Calculos/ValuacionInventarios.cs#L63)).

- Recorre los movimientos por día. Cada entrada (inventario inicial o compra) suma unidades y crea una
  "capa" con su costo.
- En cada consumo:
  - **PEPS** toma las capas más antiguas y **UEPS** las más recientes. Si un consumo abarca dos capas,
    salen dos renglones, como en clase.
  - **Promedio:** cada entrada recalcula el costo medio (saldo ÷ existencia), y el consumo se valúa a ese costo.
- Devuelve la tarjeta con el formato de clase: unidades (entrada, salida, existencia), costos
  (unitario, medio) y valores (debe, haber, saldo).
- También devuelve el **costo enviado a cada orden** (`ConsumoDe`) y el **inventario final**.
- Si se intenta consumir más de lo que hay en existencia, marca error.

### Paso 2 · Nómina y MOD
[`Calculos/Nomina.cs`](../src/CostosLaCostena/Calculos/Nomina.cs), `Calcular(caso)` ([línea 67](../src/CostosLaCostena/Calculos/Nomina.cs#L67)).

- Sueldo normal = trabajadores × salario diario × días. Total de percepciones = sueldo normal + tiempo extra.
- ISR = 5 % y cuota obrera del IMSS = 2.5 % de las percepciones; más cuota sindical, caja de ahorro y
  anticipos. Neto = percepciones − deducciones.
- **Cuota por hora-hombre** de cada departamento productivo = MOD del departamento ÷ horas-hombre del departamento.
- **MOD por orden** = horas-hombre de la orden × cuota, en cada departamento.
- `Asientos` ([línea 122](../src/CostosLaCostena/Calculos/Nomina.cs#L122)) arma los asientos:
  1. Registro y pago de la nómina.
  2. Aplicación de la mano de obra: la MOD a producción en proceso y la MOI a cargos indirectos.

### Paso 3 · Prorrateos
[`Calculos/Prorrateos.cs`](../src/CostosLaCostena/Calculos/Prorrateos.cs), `Calcular(caso, nomina)` ([línea 43](../src/CostosLaCostena/Calculos/Prorrateos.cs#L43)).

- **Primario:**
  - La MOI de la nómina se asigna directo a su departamento.
  - Renta, luz y mantenimiento se reparten entre los 4 departamentos según su base (m², kW, HM), con
    coeficiente = importe ÷ base total.
- **Secundario (método directo):** cada departamento de servicio se reparte solo entre los
  productivos. Almacén se reparte por kg de materia prima; Servicios Generales, por HM.
- **Final:** lo acumulado en cada departamento productivo se reparte entre las órdenes por horas-hombre.
- `CargosIndirectosDe(orden)` da los C.I. de cada orden.
- `BaseDepartamento` y `BaseOrden` ([líneas 118 y 133](../src/CostosLaCostena/Calculos/Prorrateos.cs#L118))
  dicen qué número usar para cada base.

### Pasos 4 y 5 · Costo de producción, costo unitario y precio de venta
[`Calculos/CostoProduccion.cs`](../src/CostosLaCostena/Calculos/CostoProduccion.cs), `Calcular(caso)` ([línea 57](../src/CostosLaCostena/Calculos/CostoProduccion.cs#L57)).

Es el que **junta todo**: llama a los pasos 1, 2 y 3, y arma una `HojaCostos` por orden con:

- **Total procesado** = inventario inicial de P.P. + MPD (de las tarjetas) + MOD (de la nómina) + C.I. (de los prorrateos).
- **C.U.P.** = total procesado ÷ unidades (solo órdenes terminadas).
- **P.V.** = C.U.P. × (1 + margen).
- Ventas, costo de lo vendido e inventario final de producto terminado por orden.

Las órdenes en proceso (ORD-103) quedan como inventario final de producción en proceso.

### Paso 6 · Estados financieros
[`Calculos/EstadosFinancieros.cs`](../src/CostosLaCostena/Calculos/EstadosFinancieros.cs), `Calcular(caso)` ([línea 45](../src/CostosLaCostena/Calculos/EstadosFinancieros.cs#L45)).

- **Estado de costos de producción y de lo vendido** (17 renglones). Va del inventario inicial de
  materia prima hasta el costo de lo vendido, pasando por MPD, costo primo, costo de producción y
  producción terminada.
- **Estado de resultados:** ventas − costo de lo vendido = utilidad bruta; − gastos de operación =
  utilidad de operación; − ISR (30 %) − PTU (10 %) = utilidad neta.
- Las ventas pueden ser las capturadas ($250,000) o P.V. × unidades vendidas.

## 7. Cómo llega a la pantalla

- [`UI/MainForm.cs`](../src/CostosLaCostena/UI/MainForm.cs): la ventana principal, con el menú de la izquierda y el encabezado.
  - La lista de módulos está en `_modulos` ([línea 44](../src/CostosLaCostena/UI/MainForm.cs#L44)).
  - `Navegar` ([línea 312](../src/CostosLaCostena/UI/MainForm.cs#L312)) cambia de pantalla.
- [`UI/Modulos/`](../src/CostosLaCostena/UI/Modulos): una pantalla por módulo.

| Pantalla del menú | Archivo | Calcula con |
|---|---|---|
| Inicio | `InicioModulo.cs` | — |
| Datos del caso | `DatosCasoModulo.cs` | — (solo edición) |
| Tarjetas de almacén | `TarjetasAlmacenModulo.cs` | `ValuacionInventarios` |
| Nómina y MOD | `NominaModulo.cs` | `Nomina` |
| Prorrateos | `ProrrateosModulo.cs` | `Prorrateos` |
| Costo de producción / Costo unitario | `CostoProduccionModulo.cs` | `CostoProduccion` |
| Estado de resultados | `EstadoResultadosModulo.cs` | `EstadosFinancieros` |

Las pantallas de cálculo heredan de
[`ModuloEnVivo.cs`](../src/CostosLaCostena/UI/Modulos/ModuloEnVivo.cs). Cada una solo dice tres cosas:

- `CrearIndicadores()`: las cifras grandes de arriba.
- `CrearResultados()`: las tablas, que llaman a la función `Calcular` correspondiente.
- `CrearEditores()`: los datos editables de abajo.

## 8. Cómo funciona la edición en tiempo real

1. El usuario escribe en una celda amarilla. Las tablas editables son
   [`UI/Edicion/EditorTabla.cs`](../src/CostosLaCostena/UI/Edicion/EditorTabla.cs) (`AlEscribir`,
   [línea 263](../src/CostosLaCostena/UI/Edicion/EditorTabla.cs#L263)); los datos sueltos son
   [`EditorParametros.cs`](../src/CostosLaCostena/UI/Edicion/EditorParametros.cs).
2. El valor se valida con [`Entrada.cs`](../src/CostosLaCostena/UI/Edicion/Entrada.cs) (número positivo,
   porcentaje, entero entre 1 y 31…). Si no es válido, la celda se pone en rojo y se conserva el valor anterior.
3. Si es válido, se guarda en el `CasoCostos` y se llama a `NotificarCambio()`.
4. Cada pantalla abierta escucha ese aviso (`AlCambiar` en `ModuloEnVivo`,
   [línea 98](../src/CostosLaCostena/UI/Modulos/ModuloEnVivo.cs#L98)), vuelve a llamar a `Calcular` y redibuja.

Qué columnas tiene cada tabla editable y a qué dato va cada una está en
[`UI/Edicion/EditoresCaso.cs`](../src/CostosLaCostena/UI/Edicion/EditoresCaso.cs). Por ejemplo,
`Movimientos` ([línea 13](../src/CostosLaCostena/UI/Edicion/EditoresCaso.cs#L13)) define las columnas
Día, Movimiento, Cantidad, Costo unit. y Orden. Cada columna tiene un `Mostrar` (qué texto se ve) y
un `Asignar` (dónde se guarda lo que se escribe).

## 9. Archivos de apariencia (no hacen cálculos)

- [`UI/Tema.cs`](../src/CostosLaCostena/UI/Tema.cs): colores del documento, fuentes, formato de dinero
  ($#,##0.00) y la escala para pantallas a 125 % o 150 %.
- [`UI/Tablas.cs`](../src/CostosLaCostena/UI/Tablas.cs): el estilo común de todas las tablas.
- [`UI/Controles/`](../src/CostosLaCostena/UI/Controles): botones, tarjetas blancas y títulos de sección.
- [`Errores.cs`](../src/CostosLaCostena/Errores.cs): si algo falla, avisa y lo guarda en
  `%LOCALAPPDATA%\CostosLaCostena\errores.log`.

## 10. Cómo comprobamos que las cifras son correctas

En [`tests/CostosLaCostena.Pruebas`](../tests/CostosLaCostena.Pruebas) hay 36 pruebas automáticas.
Cada una calcula algo con los datos del proyecto y lo compara con la cifra hecha a mano. Por ejemplo:

- `Nomina_GeneralDePlanta`: percepciones $99,000, deducciones $7,425, neto $91,575.
- `Costos_TotalProcesadoPorOrden`: la MPD y el total procesado de cada orden.
- `Estados_Resultados`: utilidad neta de $48,000.

Se corren con `dotnet test`. En Visual Studio: menú **Prueba → Ejecutar todas las pruebas**.

## 11. Cómo recorrer el código en Visual Studio

- Abre `CostosLaCostena.slnx`. El **Explorador de soluciones** (Ctrl+Alt+L) muestra las carpetas de esta guía.
- Las pantallas se arman con código, no con el diseñador visual. Por eso, al hacer doble clic en un
  archivo de `UI/` se abre el código (cada clase lleva `[DesignerCategory("Code")]`). Para **verlas**
  hay que correr la app (F5).
- **F12** sobre un nombre (por ejemplo `Nomina.Calcular`) te lleva a donde está definido.
- **Shift+F12** muestra todos los lugares donde se usa (por ejemplo, quién llama a `NotificarCambio`).
- Para ver un cálculo paso a paso:
  1. Pon un punto de interrupción con **F9** en la primera línea de `Nomina.Calcular`.
  2. Corre con **F5** y abre la pantalla de Nómina.
  3. Avanza con **F10** y pasa el mouse sobre las variables para ver sus valores.

## 12. Ejemplo para explicarlo de punta a punta: la MOD de la ORD-101

1. **Dato:** en `CasoLaCostena.Crear()`:
   - los operarios MOD-01 son 4 trabajadores a $200 diarios en el departamento A;
   - la ORD-101 tiene 150 horas-hombre en A.
2. **Cálculo:**
   - `Nomina.Calcular` obtiene la MOD del departamento A: 4 × $200 × 30 días = $24,000.
   - La divide entre las horas-hombre de A (150 + 90 + 60 = 300 HH): cuota = $80 por HH.
   - La multiplica por las 150 HH de la ORD-101: $12,000 de MOD en el departamento A.
3. **Uso:** `CostoProduccion.Calcular` toma ese importe (`nomina.ModDe("ORD-101")`) y lo suma a la hoja de costos de la orden.
4. **Pantalla:** `NominaModulo` lo muestra en "MOD por orden" y `CostoProduccionModulo` en la columna de la ORD-101.
5. **En vivo:** si en la app cambian el salario diario o las horas, `NotificarCambio()` hace que se repitan los pasos 2 a 4 al instante.
