namespace CostosLaCostena.Modelo;

/// <summary>Tipo de renglón en la tarjeta de almacén.</summary>
public enum TipoMovimiento
{
    InventarioInicial,
    Compra,
    Consumo,
}

/// <summary>Métodos de valuación de inventarios vistos en clase.</summary>
public enum MetodoValuacion
{
    PEPS,
    UEPS,
    Promedio,
}

public enum EstadoOrden
{
    Terminada,
    EnProceso,
}

public enum OrigenVentas
{
    Capturadas,
    PrecioPorUnidades,
}

public enum TipoDepartamento
{
    Productivo,
    Servicio,
}

public enum ClasificacionManoObra
{
    Directa,
    Indirecta,
}

/// <summary>Bases que se usan para calcular los coeficientes de estimación (C.E.) de los prorrateos.</summary>
public enum BaseProrrateo
{
    MetrosCuadrados,
    Kilowatts,
    HorasMaquina,
    KilosMateriaPrima,
    HorasHombre,
}

public static class Textos
{
    public static string Nombre(this MetodoValuacion m) => m switch
    {
        MetodoValuacion.PEPS => "PEPS",
        MetodoValuacion.UEPS => "UEPS",
        MetodoValuacion.Promedio => "Promedio ponderado móvil",
        _ => m.ToString(),
    };

    public static string Nombre(this BaseProrrateo b) => b switch
    {
        BaseProrrateo.MetrosCuadrados => "m²",
        BaseProrrateo.Kilowatts => "kW",
        BaseProrrateo.HorasMaquina => "Horas-Máquina (HM)",
        BaseProrrateo.KilosMateriaPrima => "kg de materia prima utilizada",
        BaseProrrateo.HorasHombre => "Horas-Hombre (HH)",
        _ => b.ToString(),
    };

    public static string Nombre(this EstadoOrden e) => e switch
    {
        EstadoOrden.Terminada => "Terminada",
        EstadoOrden.EnProceso => "En proceso",
        _ => e.ToString(),
    };

    public static string Nombre(this OrigenVentas o) => o switch
    {
        OrigenVentas.Capturadas => "Capturadas",
        OrigenVentas.PrecioPorUnidades => "P.V. × unidades vendidas",
        _ => o.ToString(),
    };

    public static string Nombre(this TipoMovimiento t) => t switch
    {
        TipoMovimiento.InventarioInicial => "Inventario inicial",
        TipoMovimiento.Compra => "Compra",
        TipoMovimiento.Consumo => "Consumo",
        _ => t.ToString(),
    };
}
