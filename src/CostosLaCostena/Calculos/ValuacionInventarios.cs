using CostosLaCostena.Modelo;

namespace CostosLaCostena.Calculos;

/// <summary>
/// Un renglón de la tarjeta de almacén, con el formato visto en clase:
/// Unidades (entrada, salida, existencia), Costos (unitario, medio) y Valores (debe, haber, saldo).
/// </summary>
public sealed record RenglonTarjeta(
    int Dia,
    string Referencia,
    TipoMovimiento Tipo,
    string? OrdenId,
    decimal? Entrada,
    decimal? Salida,
    decimal Existencia,
    decimal? CostoUnitario,
    decimal? CostoMedio,
    decimal? Debe,
    decimal? Haber,
    decimal Saldo);

/// <summary>Unidades que quedan en almacén a un mismo costo.</summary>
public sealed record CapaInventario(decimal Cantidad, decimal CostoUnitario, decimal Importe);

/// <summary>Material enviado a una orden de producción.</summary>
public sealed record ConsumoOrden(string OrdenId, decimal Cantidad, decimal Importe);

public sealed class TarjetaAlmacen
{
    public required MateriaPrima MateriaPrima { get; init; }
    public required MetodoValuacion Metodo { get; init; }
    public required IReadOnlyList<RenglonTarjeta> Renglones { get; init; }

    /// <summary>Cómo está integrado el inventario final (en promedio es una sola capa).</summary>
    public required IReadOnlyList<CapaInventario> ExistenciaFinal { get; init; }

    public decimal TotalEntradas => Renglones.Sum(r => r.Debe ?? 0);
    public decimal TotalSalidas => Renglones.Sum(r => r.Haber ?? 0);
    public decimal UnidadesFinales => Renglones.Count == 0 ? 0 : Renglones[^1].Existencia;
    public decimal ValorFinal => Renglones.Count == 0 ? 0 : Renglones[^1].Saldo;

    public IReadOnlyList<ConsumoOrden> ConsumosPorOrden =>
        Renglones
            .Where(r => r.OrdenId is not null)
            .GroupBy(r => r.OrdenId!)
            .Select(g => new ConsumoOrden(g.Key, g.Sum(r => r.Salida ?? 0), g.Sum(r => r.Haber ?? 0)))
            .ToList();

    public ConsumoOrden ConsumoDe(string ordenId) =>
        ConsumosPorOrden.FirstOrDefault(c => c.OrdenId == ordenId) ?? new ConsumoOrden(ordenId, 0, 0);
}

/// <summary>Elabora la tarjeta de almacén de una materia prima con PEPS, UEPS o promedio ponderado móvil.</summary>
public static class ValuacionInventarios
{
    private sealed class Capa(decimal cantidad, decimal costo)
    {
        public decimal Cantidad { get; set; } = cantidad;
        public decimal Costo { get; } = costo;
    }

    public static TarjetaAlmacen Calcular(MateriaPrima materia, MetodoValuacion metodo)
    {
        var renglones = new List<RenglonTarjeta>();
        var capas = new List<Capa>();
        decimal existencia = 0;
        decimal saldo = 0;

        // OrderBy es estable: si hay dos movimientos el mismo día se respeta el orden capturado.
        foreach (var mov in materia.Movimientos.OrderBy(m => m.Dia))
        {
            if (mov.Tipo != TipoMovimiento.Consumo)
            {
                decimal costo = mov.CostoUnitario
                    ?? throw new InvalidOperationException($"{materia.Nombre}: la entrada del día {mov.Dia} no tiene costo unitario.");
                decimal importe = mov.Cantidad * costo;

                existencia += mov.Cantidad;
                saldo += importe;
                capas.Add(new Capa(mov.Cantidad, costo));

                // En promedio, cada entrada genera un nuevo costo medio.
                decimal? medio = metodo == MetodoValuacion.Promedio ? saldo / existencia : null;
                renglones.Add(new RenglonTarjeta(mov.Dia, mov.Concepto, mov.Tipo, null,
                    mov.Cantidad, null, existencia, costo, medio, importe, null, saldo));
                continue;
            }

            if (mov.Cantidad > existencia)
            {
                throw new InvalidOperationException(
                    $"{materia.Nombre}: el día {mov.Dia} se intentan consumir {mov.Cantidad} {materia.Unidad} " +
                    $"pero solo hay {existencia} en existencia.");
            }

            if (metodo == MetodoValuacion.Promedio)
            {
                decimal promedio = saldo / existencia;
                // Se redondea el importe a centavos; si sale todo, se saca el saldo exacto.
                decimal importe = mov.Cantidad == existencia
                    ? saldo
                    : Math.Round(mov.Cantidad * promedio, 2, MidpointRounding.AwayFromZero);

                existencia -= mov.Cantidad;
                saldo -= importe;
                renglones.Add(new RenglonTarjeta(mov.Dia, mov.Concepto, mov.Tipo, mov.OrdenId,
                    null, mov.Cantidad, existencia, null, promedio, null, importe, saldo));
                continue;
            }

            // PEPS toma de la capa más antigua; UEPS de la más reciente.
            // Si el consumo abarca varias capas se registra un renglón por cada una, como en clase.
            var partes = new List<(decimal Cantidad, decimal Costo)>();
            decimal pendiente = mov.Cantidad;
            while (pendiente > 0)
            {
                var capa = metodo == MetodoValuacion.PEPS ? capas[0] : capas[^1];
                decimal tomar = Math.Min(pendiente, capa.Cantidad);
                partes.Add((tomar, capa.Costo));
                capa.Cantidad -= tomar;
                pendiente -= tomar;
                if (capa.Cantidad == 0) capas.Remove(capa);
            }

            for (int i = 0; i < partes.Count; i++)
            {
                var (cantidad, costo) = partes[i];
                decimal importe = cantidad * costo;
                existencia -= cantidad;
                saldo -= importe;
                string referencia = partes.Count > 1 ? $"{mov.Concepto} ({i + 1}/{partes.Count})" : mov.Concepto;
                renglones.Add(new RenglonTarjeta(mov.Dia, referencia, mov.Tipo, mov.OrdenId,
                    null, cantidad, existencia, null, costo, null, importe, saldo));
            }
        }

        IReadOnlyList<CapaInventario> existenciaFinal = metodo == MetodoValuacion.Promedio
            ? existencia > 0 ? [new CapaInventario(existencia, saldo / existencia, saldo)] : []
            : capas.Select(c => new CapaInventario(c.Cantidad, c.Costo, c.Cantidad * c.Costo)).ToList();

        return new TarjetaAlmacen
        {
            MateriaPrima = materia,
            Metodo = metodo,
            Renglones = renglones,
            ExistenciaFinal = existenciaFinal,
        };
    }
}
