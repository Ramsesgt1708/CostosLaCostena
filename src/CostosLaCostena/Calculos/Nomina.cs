using System.Globalization;
using CostosLaCostena.Modelo;

namespace CostosLaCostena.Calculos;

/// <summary>Un renglón de la nómina general de planta.</summary>
public sealed record RenglonNomina(
    Puesto Puesto,
    decimal SalarioDiario,
    int Dias,
    decimal SueldoNormal,
    decimal TiempoExtra,
    decimal Isr,
    decimal Imss,
    decimal CuotaSindical,
    decimal CajaAhorro,
    decimal Anticipo)
{
    public decimal TotalPercepciones => SueldoNormal + TiempoExtra;
    public decimal TotalDeducciones => Isr + Imss + CuotaSindical + CajaAhorro + Anticipo;
    public decimal NetoPagar => TotalPercepciones - TotalDeducciones;
}

/// <summary>Cuota de MOD por hora-hombre de un departamento productivo.</summary>
public sealed record CuotaHoraHombre(Departamento Departamento, decimal ImporteMod, decimal HorasHombre, decimal Cuota);

/// <summary>MOD aplicada a una orden en un departamento.</summary>
public sealed record ModOrden(string OrdenId, string DepartamentoClave, decimal Horas, decimal Cuota, decimal Importe);

/// <summary>Un movimiento de un asiento contable.</summary>
public sealed record MovimientoAsiento(string Cuenta, decimal? Cargo, decimal? Abono);

public sealed record AsientoContable(string Numero, string Concepto, IReadOnlyList<MovimientoAsiento> Movimientos)
{
    public decimal TotalCargos => Movimientos.Sum(m => m.Cargo ?? 0);
    public decimal TotalAbonos => Movimientos.Sum(m => m.Abono ?? 0);
}

public sealed class ResultadoNomina
{
    public required IReadOnlyList<RenglonNomina> Renglones { get; init; }
    public required IReadOnlyList<CuotaHoraHombre> Cuotas { get; init; }
    public required IReadOnlyList<ModOrden> ModPorOrden { get; init; }
    public required IReadOnlyList<AsientoContable> Asientos { get; init; }
    public required IReadOnlyList<string> Advertencias { get; init; }

    public decimal TotalPercepciones => Renglones.Sum(r => r.TotalPercepciones);
    public decimal TotalDeducciones => Renglones.Sum(r => r.TotalDeducciones);
    public decimal TotalNeto => Renglones.Sum(r => r.NetoPagar);
    public decimal TotalMod => Sueldos(ClasificacionManoObra.Directa);
    public decimal TotalMoi => Sueldos(ClasificacionManoObra.Indirecta);

    /// <summary>Sueldos y salarios (total de percepciones) de un tipo de mano de obra en un departamento.</summary>
    public decimal Sueldos(ClasificacionManoObra tipo, string? departamento = null) =>
        Renglones.Where(r => r.Puesto.Clasificacion == tipo && (departamento is null || r.Puesto.DepartamentoClave == departamento))
                 .Sum(r => r.TotalPercepciones);

    public decimal ModDe(string ordenId) => ModPorOrden.Where(m => m.OrdenId == ordenId).Sum(m => m.Importe);
}

/// <summary>
/// Módulo 2: nómina general de planta, sueldos por centro de costos, asiento contable
/// y mano de obra directa por orden con base en horas-hombre.
/// </summary>
public static class Nomina
{
    public static ResultadoNomina Calcular(CasoCostos caso)
    {
        var advertencias = new List<string>();

        var renglones = caso.Puestos.Select(p =>
        {
            decimal normal = p.NumeroTrabajadores * p.SalarioDiario * caso.DiasNomina;
            decimal percepciones = normal + p.TiempoExtra;
            return new RenglonNomina(
                p, p.SalarioDiario, caso.DiasNomina, normal, p.TiempoExtra,
                Dinero(percepciones * caso.TasaIsrNomina),
                Dinero(percepciones * caso.TasaImssNomina),
                p.CuotaSindical, p.CajaAhorro, p.AnticipoSueldos);
        }).ToList();

        foreach (var r in renglones.Where(r => r.NetoPagar < 0))
            advertencias.Add($"{r.Puesto.Clave}: las deducciones son mayores que las percepciones.");

        // Cuota de MOD por hora-hombre en cada departamento productivo.
        var cuotas = new List<CuotaHoraHombre>();
        foreach (var depto in caso.Productivos)
        {
            decimal mod = renglones.Where(r => r.Puesto.Clasificacion == ClasificacionManoObra.Directa && r.Puesto.DepartamentoClave == depto.Clave)
                                   .Sum(r => r.TotalPercepciones);
            decimal horas = caso.HorasHombre.Where(h => h.DepartamentoClave == depto.Clave).Sum(h => h.Horas);
            if (horas == 0 && mod != 0)
                advertencias.Add($"Depto. \"{depto.Clave}\" tiene MOD por {mod.ToString("$#,##0.00", CultureInfo.InvariantCulture)} pero 0 horas-hombre: no se puede aplicar a las órdenes.");
            cuotas.Add(new CuotaHoraHombre(depto, mod, horas, horas == 0 ? 0 : mod / horas));
        }

        foreach (var p in caso.Puestos.Where(p => p.Clasificacion == ClasificacionManoObra.Directa
                                                  && caso.Departamentos.Any(d => d.Clave == p.DepartamentoClave && d.Tipo == TipoDepartamento.Servicio)))
            advertencias.Add($"{p.Clave} es MOD pero está en un departamento de servicio; su sueldo no se aplica a las órdenes.");

        var modPorOrden = new List<ModOrden>();
        foreach (var orden in caso.Ordenes)
        {
            foreach (var cuota in cuotas)
            {
                decimal horas = caso.HorasHombre.Where(h => h.OrdenId == orden.Id && h.DepartamentoClave == cuota.Departamento.Clave).Sum(h => h.Horas);
                modPorOrden.Add(new ModOrden(orden.Id, cuota.Departamento.Clave, horas, cuota.Cuota, horas * cuota.Cuota));
            }
        }

        return new ResultadoNomina
        {
            Renglones = renglones,
            Cuotas = cuotas,
            ModPorOrden = modPorOrden,
            Asientos = Asientos(renglones),
            Advertencias = advertencias,
        };
    }

    /// <summary>Registro de la nómina y aplicación de la mano de obra a la producción.</summary>
    private static List<AsientoContable> Asientos(List<RenglonNomina> renglones)
    {
        decimal percepciones = renglones.Sum(r => r.TotalPercepciones);
        decimal mod = renglones.Where(r => r.Puesto.Clasificacion == ClasificacionManoObra.Directa).Sum(r => r.TotalPercepciones);
        decimal moi = percepciones - mod;

        var registro = new List<MovimientoAsiento> { new("Mano de obra (sueldos y salarios)", percepciones, null) };
        AgregarAbono(registro, "ISR retenido por pagar", renglones.Sum(r => r.Isr));
        AgregarAbono(registro, "IMSS cuota obrera por pagar", renglones.Sum(r => r.Imss));
        AgregarAbono(registro, "Cuotas sindicales por pagar", renglones.Sum(r => r.CuotaSindical));
        AgregarAbono(registro, "Acreedores diversos (caja de ahorro)", renglones.Sum(r => r.CajaAhorro));
        AgregarAbono(registro, "Deudores diversos (anticipo de sueldos)", renglones.Sum(r => r.Anticipo));
        AgregarAbono(registro, "Bancos (neto pagado)", renglones.Sum(r => r.NetoPagar));

        var aplicacion = new List<MovimientoAsiento>();
        if (mod != 0) aplicacion.Add(new("Producción en proceso (MOD)", mod, null));
        if (moi != 0) aplicacion.Add(new("Cargos indirectos (MOI)", moi, null));
        aplicacion.Add(new("Mano de obra (sueldos y salarios)", null, percepciones));

        return
        [
            new("1", "Registro y pago de la nómina", registro),
            new("2", "Aplicación de la mano de obra", aplicacion),
        ];
    }

    private static void AgregarAbono(List<MovimientoAsiento> asiento, string cuenta, decimal importe)
    {
        if (importe != 0) asiento.Add(new(cuenta, null, importe));
    }

    private static decimal Dinero(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
