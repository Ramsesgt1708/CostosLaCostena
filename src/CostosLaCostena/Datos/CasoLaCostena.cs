using CostosLaCostena.Modelo;

namespace CostosLaCostena.Datos;

/// <summary>
/// Datos del proyecto del 2do parcial: Ensalada de Verduras 410 g, marzo de 2026.
/// Los datos son hipotéticos y con fines académicos.
/// </summary>
public static class CasoLaCostena
{
    public static CasoCostos Crear()
    {
        var caso = new CasoCostos
        {
            Empresa = "Conservas La Costeña, S. A. de C. V.",
            Producto = "Ensalada de Verduras 410 g",
            Periodo = "Del 01 al 31 de marzo de 2026",
            InicioPeriodo = new DateOnly(2026, 3, 1),
            Escuela = "Instituto Politécnico Nacional · UPIICSA",
            Materia = "Contabilidad Financiera y de Costos",
            Profesora = "Mtra. Erly Martínez Ramírez",
            Secuencia = "5NM52",
            MetodoParaOrdenes = MetodoValuacion.PEPS,
            MargenUtilidad = 0.60m,
            DiasNomina = 30,
            // Deducciones de ley del proyecto: ISR + IMSS = $7,425 sobre $99,000 (7.5 %).
            // El documento no separa los dos importes; se toma 5 % de ISR y 2.5 % de cuota obrera.
            TasaIsrNomina = 0.05m,
            TasaImssNomina = 0.025m,
            BaseProrrateoFinal = BaseProrrateo.HorasHombre,
        };

        caso.Equipo.AddRange(
        [
            "González Becerril Jessica Naomi",
            "Guzman Tello Héctor Ramses",
            "Mendoza Aragón Martha Gabriela",
            "Mendoza Rodríguez Diego Alan",
            "Pedraza Colula Mariano",
            "Rivero Velasco Madison Fernanda",
            "Sánchez Vázquez Magalli Donaji",
        ]);

        // 2.3 Tarjetas de almacén (movimientos de marzo)
        var zanahoria = new MateriaPrima { Clave = "MP-001", Nombre = "Zanahoria fresca", Unidad = "kg", DepartamentoConsumo = "A" };
        zanahoria.Movimientos.AddRange(
        [
            Entrada(1, TipoMovimiento.InventarioInicial, 100, 12m),
            Entrada(5, TipoMovimiento.Compra, 80, 14m),
            Consumo(8, 120, "ORD-101"),
            Entrada(12, TipoMovimiento.Compra, 60, 15m),
            Consumo(21, 50, "ORD-102"),
            Entrada(24, TipoMovimiento.Compra, 90, 16m),
            Consumo(30, 70, "ORD-103"),
        ]);

        var papa = new MateriaPrima { Clave = "MP-003", Nombre = "Papa fresca", Unidad = "kg", DepartamentoConsumo = "A" };
        papa.Movimientos.AddRange(
        [
            Entrada(1, TipoMovimiento.InventarioInicial, 120, 10m),
            Entrada(5, TipoMovimiento.Compra, 100, 12m),
            Consumo(8, 140, "ORD-101"),
            Entrada(12, TipoMovimiento.Compra, 80, 13m),
            Consumo(21, 60, "ORD-102"),
            Entrada(24, TipoMovimiento.Compra, 100, 14m),
            Consumo(30, 80, "ORD-103"),
        ]);
        caso.MateriasPrimas.AddRange([zanahoria, papa]);

        // Órdenes del periodo
        caso.Ordenes.AddRange(
        [
            new OrdenProduccion { Id = "ORD-101", Lote = "Lote #101", Estado = EstadoOrden.Terminada, Unidades = 1200 },
            new OrdenProduccion { Id = "ORD-102", Lote = "Lote #102", Estado = EstadoOrden.Terminada, Unidades = 1000 },
            new OrdenProduccion { Id = "ORD-103", Lote = "Lote #103", Estado = EstadoOrden.EnProceso, Unidades = 800 },
        ]);

        // 2.5.1 Bases del prorrateo primario
        caso.Departamentos.AddRange(
        [
            new Departamento { Clave = "A", Nombre = "Procesamiento", Tipo = TipoDepartamento.Productivo, MetrosCuadrados = 80, Kilowatts = 70, HorasMaquina = 600 },
            new Departamento { Clave = "B", Nombre = "Envasado y Sellado", Tipo = TipoDepartamento.Productivo, MetrosCuadrados = 190, Kilowatts = 80, HorasMaquina = 900 },
            new Departamento { Clave = "C", Nombre = "Almacén de Materias Primas", Tipo = TipoDepartamento.Servicio, MetrosCuadrados = 70, Kilowatts = 25 },
            new Departamento { Clave = "D", Nombre = "Servicios Generales", Tipo = TipoDepartamento.Servicio, MetrosCuadrados = 60, Kilowatts = 25 },
        ]);

        // 2.4 Personal: salario diario por trabajador (sueldo del puesto / trabajadores / 30 días)
        caso.Puestos.AddRange(
        [
            new Puesto { Clave = "MOD-01", Nombre = "Operarios de Corte, Selección y Mezclado", Clasificacion = ClasificacionManoObra.Directa, DepartamentoClave = "A", NumeroTrabajadores = 4, SalarioDiario = 200m },
            new Puesto { Clave = "MOD-02", Nombre = "Operarios de Llenado, Sellado y Equipos Térmicos", Clasificacion = ClasificacionManoObra.Directa, DepartamentoClave = "B", NumeroTrabajadores = 5, SalarioDiario = 240m },
            new Puesto { Clave = "MOI-01", Nombre = "Auxiliares y Responsable de Recepción", Clasificacion = ClasificacionManoObra.Indirecta, DepartamentoClave = "C", NumeroTrabajadores = 2, SalarioDiario = 150m },
            new Puesto { Clave = "MOI-02", Nombre = "Técnicos de Mantenimiento y Auxiliar de Serv. Grales.", Clasificacion = ClasificacionManoObra.Indirecta, DepartamentoClave = "D", NumeroTrabajadores = 2, SalarioDiario = 250m },
            new Puesto { Clave = "MOI-03", Nombre = "Supervisor de Corte y Mezclado", Clasificacion = ClasificacionManoObra.Indirecta, DepartamentoClave = "A", NumeroTrabajadores = 1, SalarioDiario = 200m },
            new Puesto { Clave = "MOI-04", Nombre = "Supervisor de Línea de Envasado y Control", Clasificacion = ClasificacionManoObra.Indirecta, DepartamentoClave = "B", NumeroTrabajadores = 1, SalarioDiario = 300m },
        ]);

        // 2.4.3 Horas-Hombre por lote
        caso.HorasHombre.AddRange(
        [
            Hh("ORD-101", "A", 150), Hh("ORD-101", "B", 220),
            Hh("ORD-102", "A", 90),  Hh("ORD-102", "B", 180),
            Hh("ORD-103", "A", 60),  Hh("ORD-103", "B", 0),
        ]);

        // 2.5 Cargos indirectos del periodo
        caso.CargosIndirectos.AddRange(
        [
            new CargoIndirecto { Concepto = "Renta", Importe = 20_000m, Base = BaseProrrateo.MetrosCuadrados },
            new CargoIndirecto { Concepto = "Luz", Importe = 12_000m, Base = BaseProrrateo.Kilowatts },
            new CargoIndirecto { Concepto = "Mantenimiento", Importe = 15_000m, Base = BaseProrrateo.HorasMaquina },
        ]);

        // 2.5.2 Bases del prorrateo secundario
        caso.RepartosServicio.AddRange(
        [
            new RepartoServicio { DepartamentoServicio = "C", Base = BaseProrrateo.KilosMateriaPrima },
            new RepartoServicio { DepartamentoServicio = "D", Base = BaseProrrateo.HorasMaquina },
        ]);

        // 3.2 Estado de resultados
        caso.EstadoResultados.VentasNetas = 250_000m;
        caso.EstadoResultados.GastosOperacion = 32_860m;
        caso.EstadoResultados.TasaIsr = 0.30m;
        caso.EstadoResultados.TasaPtu = 0.10m;

        return caso;
    }

    private static MovimientoAlmacen Entrada(int dia, TipoMovimiento tipo, decimal cantidad, decimal costo) =>
        new() { Dia = dia, Tipo = tipo, Cantidad = cantidad, CostoUnitario = costo };

    private static MovimientoAlmacen Consumo(int dia, decimal cantidad, string orden) =>
        new() { Dia = dia, Tipo = TipoMovimiento.Consumo, Cantidad = cantidad, OrdenId = orden };

    private static HorasHombreOrden Hh(string orden, string depto, decimal horas) =>
        new() { OrdenId = orden, DepartamentoClave = depto, Horas = horas };
}
