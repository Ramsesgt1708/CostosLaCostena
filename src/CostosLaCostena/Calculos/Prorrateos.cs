using CostosLaCostena.Modelo;

namespace CostosLaCostena.Calculos;

/// <summary>
/// Un renglón de una cédula de prorrateo: un cargo (o un departamento de servicio) repartido
/// entre departamentos u órdenes con su coeficiente de estimación (C.E. = importe / base total).
/// </summary>
public sealed record RenglonProrrateo(
    string Concepto,
    decimal Importe,
    string? NombreBase,
    decimal? BaseTotal,
    decimal? Coeficiente,
    IReadOnlyDictionary<string, decimal> Bases,
    IReadOnlyDictionary<string, decimal> Reparto)
{
    public decimal De(string clave) => Reparto.TryGetValue(clave, out var v) ? v : 0;
    public decimal BaseDe(string clave) => Bases.TryGetValue(clave, out var v) ? v : 0;
}

public sealed class ResultadoProrrateos
{
    public required IReadOnlyList<Departamento> Departamentos { get; init; }
    public required IReadOnlyList<RenglonProrrateo> Primario { get; init; }

    /// <summary>Reparto de cada departamento de servicio a los productivos (con su importe en negativo en su propia columna).</summary>
    public required IReadOnlyList<RenglonProrrateo> Secundario { get; init; }

    /// <summary>Un renglón por departamento productivo, repartido entre las órdenes.</summary>
    public required IReadOnlyList<RenglonProrrateo> Final { get; init; }
    public required IReadOnlyList<string> Advertencias { get; init; }

    public decimal TotalCargos => Primario.Sum(r => r.Importe);
    public decimal TotalPrimario(string depto) => Primario.Sum(r => r.De(depto));
    public decimal TotalSecundario(string depto) => TotalPrimario(depto) + Secundario.Sum(r => r.De(depto));
    public decimal CargosIndirectosDe(string ordenId) => Final.Sum(r => r.De(ordenId));
}

/// <summary>Módulo 3: prorrateo primario, secundario (método directo) y final de los cargos indirectos.</summary>
public static class Prorrateos
{
    public static ResultadoProrrateos Calcular(CasoCostos caso, ResultadoNomina nomina)
    {
        var advertencias = new List<string>();
        var deptos = caso.Departamentos.ToList();
        var productivos = caso.Productivos.ToList();

        // Prorrateo primario: la MOI se asigna directo a su departamento; los demás cargos con su base.
        var primario = new List<RenglonProrrateo>
        {
            new("Mano de obra indirecta (MOI)", nomina.TotalMoi, "Asignación directa (nómina)", null, null,
                new Dictionary<string, decimal>(),
                deptos.ToDictionary(d => d.Clave, d => nomina.Sueldos(ClasificacionManoObra.Indirecta, d.Clave))),
        };
        decimal moiSinDepto = nomina.TotalMoi - deptos.Sum(d => nomina.Sueldos(ClasificacionManoObra.Indirecta, d.Clave));
        if (moiSinDepto != 0) advertencias.Add("Hay MOI de puestos sin departamento válido; no se reparte.");

        foreach (var cargo in caso.CargosIndirectos)
        {
            var bases = deptos.ToDictionary(d => d.Clave, d => BaseDepartamento(caso, d, cargo.Base));
            primario.Add(Repartir(cargo.Concepto, cargo.Importe, cargo.Base, bases, advertencias));
        }

        // Prorrateo secundario (método directo): cada servicio se reparte solo entre los productivos.
        var secundario = new List<RenglonProrrateo>();
        foreach (var servicio in caso.Servicios)
        {
            decimal importe = primario.Sum(r => r.De(servicio.Clave));
            var reparto = caso.RepartosServicio.FirstOrDefault(r => r.DepartamentoServicio == servicio.Clave);
            if (reparto is null)
            {
                if (importe != 0) advertencias.Add($"{servicio.Nombre} no tiene base para el prorrateo secundario; su importe no llega a las órdenes.");
                continue;
            }

            var bases = productivos.ToDictionary(d => d.Clave, d => BaseDepartamento(caso, d, reparto.Base));
            var renglon = Repartir(servicio.Nombre, importe, reparto.Base, bases, advertencias);
            var conSalida = new Dictionary<string, decimal>(renglon.Reparto) { [servicio.Clave] = -importe };
            secundario.Add(renglon with { Reparto = conSalida });
        }

        // Prorrateo final: cada departamento productivo se reparte entre las órdenes.
        var final = new List<RenglonProrrateo>();
        foreach (var depto in productivos)
        {
            decimal importe = primario.Sum(r => r.De(depto.Clave)) + secundario.Sum(r => r.De(depto.Clave));
            var bases = caso.Ordenes.ToDictionary(o => o.Id, o => BaseOrden(caso, o, depto, caso.BaseProrrateoFinal));
            final.Add(Repartir($"Depto. \"{depto.Clave}\" {depto.Nombre}", importe, caso.BaseProrrateoFinal, bases, advertencias));
        }

        return new ResultadoProrrateos
        {
            Departamentos = deptos,
            Primario = primario,
            Secundario = secundario,
            Final = final,
            Advertencias = advertencias,
        };
    }

    /// <summary>Bases que se pueden usar en el prorrateo final (las que existen por orden).</summary>
    public static IReadOnlyList<BaseProrrateo> BasesFinales { get; } = [BaseProrrateo.HorasHombre, BaseProrrateo.KilosMateriaPrima];

    private static RenglonProrrateo Repartir(string concepto, decimal importe, BaseProrrateo baseProrrateo,
        Dictionary<string, decimal> bases, List<string> advertencias)
    {
        decimal total = bases.Values.Sum();
        if (total == 0 && importe != 0)
            advertencias.Add($"{concepto}: la base ({baseProrrateo.Nombre()}) suma cero; no se puede repartir.");

        decimal? coeficiente = total == 0 ? null : importe / total;
        var reparto = bases.ToDictionary(b => b.Key, b => total == 0 ? 0 : importe * b.Value / total);
        return new RenglonProrrateo(concepto, importe, baseProrrateo.Nombre(), total, coeficiente, bases, reparto);
    }

    /// <summary>Valor de una base para un departamento.</summary>
    public static decimal BaseDepartamento(CasoCostos caso, Departamento depto, BaseProrrateo b) => b switch
    {
        BaseProrrateo.MetrosCuadrados => depto.MetrosCuadrados,
        BaseProrrateo.Kilowatts => depto.Kilowatts,
        BaseProrrateo.HorasMaquina => depto.HorasMaquina,
        BaseProrrateo.HorasHombre => caso.HorasHombre.Where(h => h.DepartamentoClave == depto.Clave).Sum(h => h.Horas),
        BaseProrrateo.KilosMateriaPrima => caso.MateriasPrimas
            .Where(m => m.DepartamentoConsumo == depto.Clave)
            .SelectMany(m => m.Movimientos)
            .Where(m => m.Tipo == TipoMovimiento.Consumo)
            .Sum(m => m.Cantidad),
        _ => 0,
    };

    /// <summary>Valor de una base para una orden dentro de un departamento productivo.</summary>
    public static decimal BaseOrden(CasoCostos caso, OrdenProduccion orden, Departamento depto, BaseProrrateo b) => b switch
    {
        BaseProrrateo.HorasHombre => caso.HorasHombre.Where(h => h.OrdenId == orden.Id && h.DepartamentoClave == depto.Clave).Sum(h => h.Horas),
        BaseProrrateo.KilosMateriaPrima => caso.MateriasPrimas
            .Where(m => m.DepartamentoConsumo == depto.Clave)
            .SelectMany(m => m.Movimientos)
            .Where(m => m.Tipo == TipoMovimiento.Consumo && m.OrdenId == orden.Id)
            .Sum(m => m.Cantidad),
        _ => 0,
    };
}
