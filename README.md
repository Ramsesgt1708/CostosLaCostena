# Sistema de Costos por Órdenes de Producción

Aplicación de escritorio (C# · .NET 10 · Windows Forms) que calcula los costos históricos
por órdenes de producción de la **Ensalada de Verduras 410 g** de Conservas La Costeña
(proyecto del 2do parcial, Contabilidad Financiera y de Costos, UPIICSA · 5NM52).

## Ejecutar

- **Profesora / usuario final:** abrir `CostosLaCostena.exe`. No requiere instalar nada.
  Si Windows muestra "Windows protegió su PC", dar clic en *Más información → Ejecutar de todas formas*
  (aparece porque el ejecutable no tiene firma digital).
- **Desarrollo:** `dotnet run --project src/CostosLaCostena`

## Generar el .exe

```
dotnet publish src/CostosLaCostena -p:PublishProfile=ExeUnico
```

El ejecutable queda en `publish/CostosLaCostena.exe` (un solo archivo, incluye .NET).

## Estructura

```
src/CostosLaCostena/
├── Modelo/       Datos de entrada del caso (materias primas, órdenes, departamentos, nómina…)
├── Datos/        CasoLaCostena.cs: los datos del proyecto precargados
├── Calculos/     Lógica de cada módulo (se agrega módulo por módulo)
└── UI/           Ventana principal, tema visual y pantallas de cada módulo
```

Regla del proyecto: los cálculos solo leen los datos del caso y no guardan resultados;
ninguna cifra de resultado se escribe a mano.

## Módulos

| # | Módulo | Estado |
|---|--------|--------|
| – | Inicio y datos del caso | Listo |
| 1 | Tarjetas de almacén (PEPS, UEPS, promedio) | Pendiente |
| 2 | Nómina y mano de obra directa | Pendiente |
| 3 | Prorrateo primario, secundario y final | Pendiente |
| 4 | Costo total de producción por orden | Pendiente |
| 5 | Costo unitario y precio de venta | Pendiente |
| 6 | Estado de resultados | Pendiente |
