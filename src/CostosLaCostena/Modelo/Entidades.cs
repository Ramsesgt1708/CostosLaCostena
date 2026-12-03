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

    /// <summary>Costo que la orden traía de periodos anteriores (inventario inicial de producción en proceso).</summary>
    public decimal InventarioInicialProceso { get; set; }

    /// <summary>Latas vendidas de una orden terminada; <c>null</c> = se vendieron todas.</summary>
    public int? UnidadesVendidas { get; set; }

    public int Vendidas => Estado == EstadoOrden.Terminada ? Math.Min(UnidadesVendidas ?? Unidades, Unidades) : 0;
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

/// <summary>
/// Puesto de la nómina de planta. El salario diario es por trabajador; los demás importes
/// (tiempo extra y deducciones que no son de ley) son del total de trabajadores del puesto.
/// </summary>
public sealed class Puesto
{
    public required string Clave { get; set; }
    public required string Nombre { get; set; }
    public ClasificacionManoObra Clasificacion { get; set; }
    public required string DepartamentoClave { get; set; }
    public int NumeroTrabajadores { get; set; }
    public decimal SalarioDiario { get; set; }

    // Percepciones adicionales
    public decimal TiempoExtra { get; set; }

    // Deducciones que no dependen de una tasa
    public decimal CuotaSindical { get; set; }
    public decimal CajaAhorro { get; set; }
    public decimal AnticipoSueldos { get; set; }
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
    /// <summary>Si las ventas se capturan o se calculan con P.V. × unidades vendidas.</summary>
    public OrigenVentas OrigenVentas { get; set; } = OrigenVentas.Capturadas;
    public decimal VentasNetas { get; set; }
    public decimal InventarioInicialTerminados { get; set; }
    public decimal GastosOperacion { get; set; }
    public decimal TasaIsr { get; set; }
    public decimal TasaPtu { get; set; }
}
