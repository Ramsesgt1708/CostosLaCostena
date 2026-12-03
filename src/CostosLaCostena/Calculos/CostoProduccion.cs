using CostosLaCostena.Modelo;

namespace CostosLaCostena.Calculos;

/// <summary>Hoja de costos de una orden de producción.</summary>
public sealed class HojaCostos
{
    public required OrdenProduccion Orden { get; init; }
    public required decimal InventarioInicial { get; init; }

    /// <summary>Materia prima directa de cada material (en el orden de <see cref="CasoCostos.MateriasPrimas"/>).</summary>
    public required IReadOnlyList<ConsumoOrden> Materiales { get; init; }
    public required decimal ManoObraDirecta { get; init; }
    public required decimal CargosIndirectos { get; init; }
    public required decimal Margen { get; init; }

    public decimal MateriaPrimaDirecta => Materiales.Sum(m => m.Importe);
    public decimal KilosMateriaPrima => Materiales.Sum(m => m.Cantidad);
    public decimal CostoIncurrido => MateriaPrimaDirecta + ManoObraDirecta + CargosIndirectos;
    public decimal TotalProcesado => InventarioInicial + CostoIncurrido;
    public bool Terminada => Orden.Estado == EstadoOrden.Terminada;

    /// <summary>Costo unitario de producción (solo órdenes terminadas con unidades).</summary>
    public decimal? CostoUnitario => Terminada && Orden.Unidades > 0 ? TotalProcesado / Orden.Unidades : null;
    public decimal? PrecioVenta => CostoUnitario * (1 + Margen);

    public int UnidadesVendidas => Orden.Vendidas;
    public decimal Ventas => (PrecioVenta ?? 0) * UnidadesVendidas;
    public decimal CostoVendido => (CostoUnitario ?? 0) * UnidadesVendidas;

    /// <summary>Latas terminadas que quedan en el almacén de producto terminado.</summary>
    public decimal InventarioFinalTerminados => Terminada ? TotalProcesado - CostoVendido : 0;
}

public sealed class ResultadoCostos
{
    public required MetodoValuacion Metodo { get; init; }
    public required IReadOnlyList<MateriaPrima> MateriasPrimas { get; init; }
    public required IReadOnlyList<TarjetaAlmacen> Tarjetas { get; init; }
    public required IReadOnlyList<HojaCostos> Hojas { get; init; }
    public required ResultadoNomina Nomina { get; init; }
    public required ResultadoProrrateos Prorrateos { get; init; }
    public required IReadOnlyList<string> Advertencias { get; init; }

    public decimal Total(Func<HojaCostos, decimal> campo) => Hojas.Sum(campo);
    public IEnumerable<HojaCostos> Terminadas => Hojas.Where(h => h.Terminada);
    public IEnumerable<HojaCostos> EnProceso => Hojas.Where(h => !h.Terminada);
}

/// <summary>
/// Módulos 4 y 5: costo total de producción por orden (MPD + MOD + C.I.),
/// costo unitario y precio de venta de las órdenes terminadas.
/// </summary>
public static class CostoProduccion
{
    /// <summary>Calcula todo el caso. Lanza <see cref="InvalidOperationException"/> si una tarjeta de almacén no cuadra.</summary>
    public static ResultadoCostos Calcular(CasoCostos caso)
    {
        var tarjetas = caso.MateriasPrimas.Select(m => ValuacionInventarios.Calcular(m, caso.MetodoParaOrdenes)).ToList();
        var nomina = Nomina.Calcular(caso);
        var prorrateos = Prorrateos.Calcular(caso, nomina);

        var hojas = caso.Ordenes.Select(o => new HojaCostos
        {
            Orden = o,
            InventarioInicial = o.InventarioInicialProceso,
            Materiales = tarjetas.Select(t => t.ConsumoDe(o.Id)).ToList(),
            ManoObraDirecta = nomina.ModDe(o.Id),
            CargosIndirectos = prorrateos.CargosIndirectosDe(o.Id),
            Margen = caso.MargenUtilidad,
        }).ToList();

        var advertencias = new List<string>();
        var ordenes = caso.Ordenes.Select(o => o.Id).ToHashSet();
        foreach (var mp in caso.MateriasPrimas)
        {
            decimal sinOrden = mp.Movimientos
                .Where(m => m.Tipo == TipoMovimiento.Consumo && (m.OrdenId is null || !ordenes.Contains(m.OrdenId)))
                .Sum(m => m.Cantidad);
            if (sinOrden > 0)
                advertencias.Add($"{mp.Nombre}: {sinOrden:0.##} {mp.Unidad} consumidos sin una orden válida no se cargan a ninguna orden.");
        }
        foreach (var h in hojas.Where(h => h.Terminada && h.Orden.Unidades == 0))
            advertencias.Add($"{h.Orden.Id} está terminada pero tiene 0 unidades: no se puede calcular su costo unitario.");
        foreach (var h in hojas.Where(h => h.Terminada && h.Orden.UnidadesVendidas > h.Orden.Unidades))
            advertencias.Add($"{h.Orden.Id}: se capturaron más unidades vendidas que producidas; se toman {h.Orden.Unidades}.");

        return new ResultadoCostos
        {
            Metodo = caso.MetodoParaOrdenes,
            MateriasPrimas = caso.MateriasPrimas,
            Tarjetas = tarjetas,
            Hojas = hojas,
            Nomina = nomina,
            Prorrateos = prorrateos,
            Advertencias = [.. nomina.Advertencias, .. prorrateos.Advertencias, .. advertencias],
        };
    }
}
