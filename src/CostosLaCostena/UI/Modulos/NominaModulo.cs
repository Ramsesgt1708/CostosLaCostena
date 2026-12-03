using CostosLaCostena.Calculos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>
/// Módulo 2: nómina general de planta (percepciones, deducciones y neto), sueldos por centro
/// de costos, asiento contable, cuota de MOD por hora-hombre y MOD por orden.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class NominaModulo : ModuloEnVivo
{
    private ResultadoNomina _nomina = null!;

    public NominaModulo(CasoCostos caso) : base(caso) => Iniciar();

    protected override IEnumerable<Control> CrearEditores() =>
    [
        EditoresCaso.Personal(Caso, separacion: 14),
        EditoresCaso.NominaPuestos(Caso, separacion: 14),
        EditoresCaso.ParametrosNomina(Caso, separacion: 14),
        EditoresCaso.HorasHombre(Caso, separacion: 14),
    ];

    protected override IEnumerable<Indicador> CrearIndicadores() =>
    [
        new("Total de percepciones", Tema.Dinero(_nomina.TotalPercepciones)),
        new("Total de deducciones", Tema.Dinero(_nomina.TotalDeducciones), Tema.Guinda),
        new("Neto a pagar", Tema.Dinero(_nomina.TotalNeto)),
        new("Mano de obra directa (MOD)", Tema.Dinero(_nomina.TotalMod), Tema.PrimarioClaro),
        new("Mano de obra indirecta (MOI)", Tema.Dinero(_nomina.TotalMoi), Tema.PrimarioClaro),
    ];

    protected override IEnumerable<Control> CrearResultados()
    {
        _nomina = Nomina.Calcular(Caso);

        if (Advertencias(_nomina.Advertencias) is { } aviso) yield return aviso;
        yield return Bloque($"Nómina general de planta · {Caso.Periodo}", Percepciones());
        yield return Bloque("Deducciones y neto a pagar", Deducciones(), acento: Tema.Guinda);
        yield return Bloque("Pago de sueldos y salarios por centro de costos", SueldosPorCentro());

        var asientos = _nomina.Asientos.Select(a => Bloque($"Asiento {a.Numero} · {a.Concepto}", Asiento(a),
            _nomina.Asientos.Max(x => x.Movimientos.Count) + 1)).ToList();
        yield return DosColumnas(asientos[0], asientos[1], 55);

        yield return Bloque("Cuota de MOD por hora-hombre (C.E. = MOD del departamento ÷ HH)", Cuotas());
        yield return Calculos("Cálculo de la cuota por hora-hombre", _nomina.Cuotas.Select(c =>
            $"Depto. \"{c.Departamento.Clave}\" {c.Departamento.Nombre}:   {Tema.Dinero(c.ImporteMod)} ÷ {Tema.Numero(c.HorasHombre)} HH = {Tema.Dinero4(c.Cuota)} por HH"));
        yield return Bloque("Mano de obra directa (MOD) por orden", ModPorOrden());
    }

    private DataGridView Percepciones()
    {
        var tabla = Tablas.Crear(
            ["Clave", "Puesto", "Tipo", "Trab.", "Salario diario", "Días", "Sueldo normal", "Tiempo extra", "Total percepciones"], 1, 2);
        Tablas.AgruparEncabezados(tabla, (0, 4, "PUESTO"), (4, 2, "SALARIO"), (6, 3, "PERCEPCIONES"));
        AjustarColumnas(tabla, 1);

        foreach (var r in _nomina.Renglones)
        {
            tabla.Rows.Add(r.Puesto.Clave, r.Puesto.Nombre, Tipo(r.Puesto), r.Puesto.NumeroTrabajadores,
                Tema.Dinero(r.SalarioDiario), r.Dias, Tema.Dinero(r.SueldoNormal), Tema.Dinero(r.TiempoExtra), Tema.Dinero(r.TotalPercepciones));
        }
        int total = tabla.Rows.Add("Total", "", "", _nomina.Renglones.Sum(r => r.Puesto.NumeroTrabajadores), "", "",
            Tema.Dinero(_nomina.Renglones.Sum(r => r.SueldoNormal)), Tema.Dinero(_nomina.Renglones.Sum(r => r.TiempoExtra)),
            Tema.Dinero(_nomina.TotalPercepciones));
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private DataGridView Deducciones()
    {
        var tabla = Tablas.Crear(
        [
            "Clave", "Percepciones", $"ISR ({Tema.Porcentaje(Caso.TasaIsrNomina)})", $"IMSS ({Tema.Porcentaje(Caso.TasaImssNomina)})",
            "Sindicato", "Caja ahorro", "Anticipo", "Total", "Neto a pagar",
        ]);
        Tablas.AgruparEncabezados(tabla, (2, 6, "DEDUCCIONES"), (8, 1, "NETO"));
        tabla.Columns[0].FillWeight = 95;
        tabla.Columns[8].FillWeight = 120;
        foreach (var r in _nomina.Renglones)
        {
            tabla.Rows.Add(r.Puesto.Clave, Tema.Dinero(r.TotalPercepciones), Tema.Dinero(r.Isr), Tema.Dinero(r.Imss),
                Tema.Dinero(r.CuotaSindical), Tema.Dinero(r.CajaAhorro), Tema.Dinero(r.Anticipo),
                Tema.Dinero(r.TotalDeducciones), Tema.Dinero(r.NetoPagar));
        }
        var n = _nomina.Renglones;
        int total = tabla.Rows.Add("Total", Tema.Dinero(_nomina.TotalPercepciones), Tema.Dinero(n.Sum(r => r.Isr)), Tema.Dinero(n.Sum(r => r.Imss)),
            Tema.Dinero(n.Sum(r => r.CuotaSindical)), Tema.Dinero(n.Sum(r => r.CajaAhorro)), Tema.Dinero(n.Sum(r => r.Anticipo)),
            Tema.Dinero(_nomina.TotalDeducciones), Tema.Dinero(_nomina.TotalNeto));
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private DataGridView SueldosPorCentro()
    {
        var deptos = Caso.Departamentos.ToList();
        var tabla = Tablas.Crear(["Concepto / Centro de costos", .. deptos.Select(d => $"{d.Nombre.Replace("Materias Primas", "M.P.")} ({d.Clave})"), "Total"]);
        AjustarColumnas(tabla, 0);
        foreach (var (texto, tipo) in new[]
        {
            ("Operarios (MOD)", ClasificacionManoObra.Directa),
            ("Supervisores y auxiliares (MOI)", ClasificacionManoObra.Indirecta),
        })
        {
            tabla.Rows.Add([texto, .. deptos.Select(d => Vacio(_nomina.Sueldos(tipo, d.Clave))), Tema.Dinero(_nomina.Sueldos(tipo))]);
        }
        int total = tabla.Rows.Add(["Total", .. deptos.Select(d => Tema.Dinero(
            _nomina.Sueldos(ClasificacionManoObra.Directa, d.Clave) + _nomina.Sueldos(ClasificacionManoObra.Indirecta, d.Clave))),
            Tema.Dinero(_nomina.TotalPercepciones)]);
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private static DataGridView Asiento(AsientoContable asiento)
    {
        var tabla = Tablas.Crear(["Cuenta", "Cargo", "Abono"]);
        AjustarColumnas(tabla, 0);
        foreach (var m in asiento.Movimientos)
        {
            // Las cuentas abonadas van con sangría, como en el libro diario.
            tabla.Rows.Add(m.Abono is null ? m.Cuenta : "      " + m.Cuenta,
                m.Cargo is { } c ? Tema.Dinero(c) : "", m.Abono is { } a ? Tema.Dinero(a) : "");
        }
        int total = tabla.Rows.Add("Sumas iguales", Tema.Dinero(asiento.TotalCargos), Tema.Dinero(asiento.TotalAbonos));
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private DataGridView Cuotas()
    {
        var tabla = Tablas.Crear(["Departamento productivo", "Sueldos de MOD", "Horas-Hombre", "Cuota por HH"]);
        tabla.Columns[0].FillWeight = 180;
        foreach (var c in _nomina.Cuotas)
            tabla.Rows.Add($"Depto. \"{c.Departamento.Clave}\" {c.Departamento.Nombre}", Tema.Dinero(c.ImporteMod), Tema.Numero(c.HorasHombre), Tema.Dinero4(c.Cuota));
        int total = tabla.Rows.Add("Total", Tema.Dinero(_nomina.Cuotas.Sum(c => c.ImporteMod)), Tema.Numero(_nomina.Cuotas.Sum(c => c.HorasHombre)), "");
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private DataGridView ModPorOrden()
    {
        var cuotas = _nomina.Cuotas;
        var columnas = new List<string> { "Orden" };
        foreach (var c in cuotas) columnas.AddRange(["HH", "Cuota", "MOD"]);
        columnas.Add("Total MOD");
        var tabla = Tablas.Crear([.. columnas]);
        Tablas.AgruparEncabezados(tabla,
            [.. cuotas.Select((c, i) => (1 + i * 3, 3, $"DEPTO. \"{c.Departamento.Clave}\" {c.Departamento.Nombre.ToUpper()}"))]);

        foreach (var orden in Caso.Ordenes)
        {
            var fila = new List<object> { orden.Id };
            foreach (var c in cuotas)
            {
                var m = _nomina.ModPorOrden.First(x => x.OrdenId == orden.Id && x.DepartamentoClave == c.Departamento.Clave);
                fila.AddRange([Tema.Numero(m.Horas), Tema.Dinero4(m.Cuota), Tema.Dinero(m.Importe)]);
            }
            fila.Add(Tema.Dinero(_nomina.ModDe(orden.Id)));
            tabla.Rows.Add([.. fila]);
        }

        var totales = new List<object> { "Total" };
        foreach (var c in cuotas)
        {
            var m = _nomina.ModPorOrden.Where(x => x.DepartamentoClave == c.Departamento.Clave).ToList();
            totales.AddRange([Tema.Numero(m.Sum(x => x.Horas)), "", Tema.Dinero(m.Sum(x => x.Importe))]);
        }
        totales.Add(Tema.Dinero(_nomina.ModPorOrden.Sum(m => m.Importe)));
        int total = tabla.Rows.Add([.. totales]);
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private static string Tipo(Puesto p) => p.Clasificacion == ClasificacionManoObra.Directa ? "MOD" : "MOI";
    private static string Vacio(decimal valor) => valor == 0 ? "—" : Tema.Dinero(valor);
}
