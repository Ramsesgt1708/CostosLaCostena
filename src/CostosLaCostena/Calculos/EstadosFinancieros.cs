using CostosLaCostena.Modelo;

namespace CostosLaCostena.Calculos;

public enum TipoRenglon
{
    /// <summary>Partida que se suma o se resta.</summary>
    Partida,

    /// <summary>Resultado parcial «(=)».</summary>
    Subtotal,

    /// <summary>Resultado final del estado.</summary>
    Final,
}

/// <summary>Renglón de un estado financiero. El signo es el que se imprime: "(+)", "(-)" o "(=)".</summary>
public sealed record RenglonEstado(string Signo, string Concepto, decimal Importe, TipoRenglon Tipo = TipoRenglon.Partida);

public sealed class EstadoFinanciero
{
    public required string Titulo { get; init; }
    public required IReadOnlyList<RenglonEstado> Renglones { get; init; }
    public decimal Valor(string concepto) => Renglones.First(r => r.Concepto == concepto).Importe;
}

public sealed class ResultadoEstados
{
    public required ResultadoCostos Costos { get; init; }
    public required EstadoFinanciero CostoProduccionVendido { get; init; }
    public required EstadoFinanciero Resultados { get; init; }

    public decimal VentasNetas { get; init; }
    public decimal CostoVendido { get; init; }
    public decimal UtilidadBruta { get; init; }
    public decimal UtilidadOperacion { get; init; }
    public decimal Isr { get; init; }
    public decimal Ptu { get; init; }
    public decimal UtilidadNeta { get; init; }
}

/// <summary>Módulo 6: estado de costos de producción y de lo vendido, y estado de resultados.</summary>
public static class EstadosFinancieros
{
    public static ResultadoEstados Calcular(CasoCostos caso) => Calcular(caso, CostoProduccion.Calcular(caso));

    public static ResultadoEstados Calcular(CasoCostos caso, ResultadoCostos costos)
    {
        var er = caso.EstadoResultados;

        // Materia prima: sale de las tarjetas de almacén con el método elegido.
        decimal inicialMp = costos.Tarjetas.Sum(t => t.Renglones.Where(r => r.Tipo == TipoMovimiento.InventarioInicial).Sum(r => r.Debe ?? 0));
        decimal compras = costos.Tarjetas.Sum(t => t.Renglones.Where(r => r.Tipo == TipoMovimiento.Compra).Sum(r => r.Debe ?? 0));
        decimal disponible = inicialMp + compras;
        decimal finalMp = costos.Tarjetas.Sum(t => t.ValorFinal);
        decimal mpd = disponible - finalMp;
        decimal mod = costos.Total(h => h.ManoObraDirecta);
        decimal costoPrimo = mpd + mod;
        decimal ci = costos.Total(h => h.CargosIndirectos);
        decimal costoPeriodo = costoPrimo + ci;
        decimal inicialPp = costos.Total(h => h.InventarioInicial);
        decimal ppDisponible = costoPeriodo + inicialPp;
        decimal finalPp = costos.EnProceso.Sum(h => h.TotalProcesado);
        decimal terminada = ppDisponible - finalPp;
        decimal inicialPt = er.InventarioInicialTerminados;
        decimal ptDisponible = terminada + inicialPt;
        decimal finalPt = costos.Terminadas.Sum(h => h.InventarioFinalTerminados);
        decimal costoVendido = ptDisponible - finalPt;

        string ordenesProceso = string.Join(", ", costos.EnProceso.Select(h => h.Orden.Lote));
        var costoProduccion = new EstadoFinanciero
        {
            Titulo = "Estado de Costos de Producción y de lo Vendido",
            Renglones =
            [
                new("", "Inventario inicial de materia prima", inicialMp),
                new("(+)", "Compras netas de materia prima", compras),
                new("(=)", "Materia prima disponible", disponible, TipoRenglon.Subtotal),
                new("(-)", "Inventario final de materia prima", finalMp),
                new("(=)", "Materia prima directa utilizada", mpd, TipoRenglon.Subtotal),
                new("(+)", "Mano de obra directa", mod),
                new("(=)", "Costo primo", costoPrimo, TipoRenglon.Subtotal),
                new("(+)", "Cargos indirectos", ci),
                new("(=)", "Costo de producción del periodo", costoPeriodo, TipoRenglon.Subtotal),
                new("(+)", "Inventario inicial de producción en proceso", inicialPp),
                new("(=)", "Producción en proceso disponible", ppDisponible, TipoRenglon.Subtotal),
                new("(-)", ordenesProceso.Length > 0 ? $"Inv. final de producción en proceso ({ordenesProceso})" : "Inv. final de producción en proceso", finalPp),
                new("(=)", "Costo de la producción terminada", terminada, TipoRenglon.Subtotal),
                new("(+)", "Inventario inicial de producción terminada", inicialPt),
                new("(=)", "Producción terminada disponible", ptDisponible, TipoRenglon.Subtotal),
                new("(-)", "Inventario final de producción terminada", finalPt),
                new("(=)", "Costo de lo vendido", costoVendido, TipoRenglon.Final),
            ],
        };

        decimal ventas = er.OrigenVentas == OrigenVentas.PrecioPorUnidades ? costos.Terminadas.Sum(h => h.Ventas) : er.VentasNetas;
        decimal bruta = ventas - costoVendido;
        decimal operacion = bruta - er.GastosOperacion;
        // ISR y PTU sobre la utilidad de operación, como en el proyecto; si hay pérdida no se causan.
        decimal isr = operacion > 0 ? Dinero(operacion * er.TasaIsr) : 0;
        decimal ptu = operacion > 0 ? Dinero(operacion * er.TasaPtu) : 0;
        decimal neta = operacion - isr - ptu;

        var resultados = new EstadoFinanciero
        {
            Titulo = "Estado de Resultados",
            Renglones =
            [
                new("", "Ventas netas", ventas),
                new("(-)", "Costo de lo vendido", costoVendido),
                new("(=)", "Utilidad bruta", bruta, TipoRenglon.Subtotal),
                new("(-)", "Gastos de operación", er.GastosOperacion),
                new("(=)", operacion >= 0 ? "Utilidad de operación" : "Pérdida de operación", operacion, TipoRenglon.Subtotal),
                new("(-)", $"ISR ({er.TasaIsr * 100:0.##} %)", isr),
                new("(-)", $"PTU ({er.TasaPtu * 100:0.##} %)", ptu),
                new("(=)", neta >= 0 ? "Utilidad neta del ejercicio" : "Pérdida neta del ejercicio", neta, TipoRenglon.Final),
            ],
        };

        return new ResultadoEstados
        {
            Costos = costos,
            CostoProduccionVendido = costoProduccion,
            Resultados = resultados,
            VentasNetas = ventas,
            CostoVendido = costoVendido,
            UtilidadBruta = bruta,
            UtilidadOperacion = operacion,
            Isr = isr,
            Ptu = ptu,
            UtilidadNeta = neta,
        };
    }

    private static decimal Dinero(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
