namespace CostosLaCostena.Modelo;

/// <summary>Un renglón de la tarjeta de almacén: inventario inicial, compra o consumo a una orden.</summary>
public sealed class MovimientoAlmacen
{
    public int Dia { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Cantidad { get; set; }

    /// <summary>Solo para entradas (inventario inicial y compras).</summary>
    public decimal? CostoUnitario { get; set; }

    /// <summary>Solo para consumos: orden a la que se envió el material.</summary>
    public string? OrdenId { get; set; }

    public string Concepto => Tipo == TipoMovimiento.Consumo && OrdenId is not null
        ? $"Consumo {OrdenId}"
        : Tipo.Nombre();
}

public sealed class MateriaPrima
{
    public required string Clave { get; set; }
    public required string Nombre { get; set; }
    public required string Unidad { get; set; }

    /// <summary>Departamento productivo que recibe este material (base del prorrateo del Almacén).</summary>
    public required string DepartamentoConsumo { get; set; }

    public List<MovimientoAlmacen> Movimientos { get; } = [];
}

public sealed class OrdenProduccion
{
    public required string Id { get; set; }
    public required string Lote { get; set; }
    public EstadoOrden Estado { get; set; }

    /// <summary>Latas terminadas (si la orden está terminada) o en proceso al cierre.</summary>
    public int Unidades { get; set; }
}

public sealed class Departamento
{
    public required string Clave { get; set; }
    public required string Nombre { get; set; }
    public TipoDepartamento Tipo { get; set; }
    public decimal MetrosCuadrados { get; set; }
    public decimal Kilowatts { get; set; }
    public decimal HorasMaquina { get; set; }
}

/// <summary>Puesto de la nómina de planta. El sueldo es el bruto mensual de todos los trabajadores del puesto.</summary>
public sealed class Puesto
{
    public required string Clave { get; set; }
    public required string Nombre { get; set; }
    public ClasificacionManoObra Clasificacion { get; set; }
    public required string DepartamentoClave { get; set; }
    public int NumeroTrabajadores { get; set; }
    public decimal SueldoMensual { get; set; }
}

/// <summary>Horas-Hombre de MOD aplicadas por un departamento productivo a una orden.</summary>
public sealed class HorasHombreOrden
{
    public required string OrdenId { get; set; }
    public required string DepartamentoClave { get; set; }
    public decimal Horas { get; set; }
}

/// <summary>Cargo indirecto que se reparte en el prorrateo primario (la MOI se asigna directo desde la nómina).</summary>
public sealed class CargoIndirecto
{
    public required string Concepto { get; set; }
    public decimal Importe { get; set; }
    public BaseProrrateo Base { get; set; }
}

/// <summary>Cómo se reparte un departamento de servicio en el prorrateo secundario.</summary>
public sealed class RepartoServicio
{
    public required string DepartamentoServicio { get; set; }
    public BaseProrrateo Base { get; set; }
}

public sealed class DatosEstadoResultados
{
    public decimal VentasNetas { get; set; }
    public decimal GastosOperacion { get; set; }
    public decimal TasaIsr { get; set; }
    public decimal TasaPtu { get; set; }
}
