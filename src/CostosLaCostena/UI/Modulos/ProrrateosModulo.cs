using CostosLaCostena.Calculos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Módulo 3: prorrateo primario, secundario y final de los cargos indirectos.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class ProrrateosModulo : ModuloEnVivo
{
    private ResultadoProrrateos _p = null!;

    public ProrrateosModulo(CasoCostos caso) : base(caso) => Iniciar();

    protected override IEnumerable<Control> CrearEditores() =>
    [
        EditoresCaso.CargosIndirectos(Caso, separacion: 14),
        EditoresCaso.Departamentos(Caso, separacion: 14),
        EditoresCaso.RepartosServicio(Caso, separacion: 14),
        EditoresCaso.ParametrosCostos(Caso, separacion: 14),
        EditoresCaso.HorasHombre(Caso, separacion: 14),
    ];

    protected override IEnumerable<Indicador> CrearIndicadores()
    {
        yield return new("Total de cargos indirectos", Tema.Dinero(_p.TotalCargos));
        foreach (var f in _p.Final)
            yield return new($"{f.Concepto} · C.E.", f.Coeficiente is { } ce ? $"{Tema.Dinero4(ce)} por {Unidad(Caso.BaseProrrateoFinal)}" : "—", Tema.PrimarioClaro);
    }

    protected override IEnumerable<Control> CrearResultados()
    {
        _p = Prorrateos.Calcular(Caso, Nomina.Calcular(Caso));

        if (Advertencias(_p.Advertencias) is { } aviso) yield return aviso;
        yield return Bloque("Bases para el prorrateo", Bases());
        yield return Bloque("Coeficientes de estimación del prorrateo primario (C.E. = cargo ÷ base total)", Coeficientes(_p.Primario.Skip(1)));
        yield return Bloque("Prorrateo primario y secundario", PrimarioYSecundario());
        if (_p.Secundario.Count > 0)
            yield return Bloque("Coeficientes de estimación del prorrateo secundario", Coeficientes(_p.Secundario));
        yield return Bloque($"Prorrateo final · base: {Caso.BaseProrrateoFinal.Nombre()}", Final());
        yield return Bloque("Coeficientes de estimación del prorrateo final", Coeficientes(_p.Final));
        yield return Calculos("Cálculo del prorrateo final", _p.Final.SelectMany(LineasFinal));
    }

    private DataGridView Bases()
    {
        var bases = Enum.GetValues<BaseProrrateo>();
        var tabla = Tablas.Crear(["Departamento", "Tipo", .. bases.Select(Unidad)], 1);
        tabla.Columns[0].FillWeight = 170;
        foreach (var d in _p.Departamentos)
        {
            tabla.Rows.Add([$"{d.Nombre} ({d.Clave})", d.Tipo == TipoDepartamento.Productivo ? "Productivo" : "Servicio",
                .. bases.Select(b => Numero(Prorrateos.BaseDepartamento(Caso, d, b)))]);
        }
        int total = tabla.Rows.Add(["Total", "", .. bases.Select(b => Tema.Numero(_p.Departamentos.Sum(d => Prorrateos.BaseDepartamento(Caso, d, b))))]);
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private static DataGridView Coeficientes(IEnumerable<RenglonProrrateo> renglones)
    {
        var tabla = Tablas.Crear(["Concepto", "Importe", "Base", "Total de la base", "C.E."], 2);
        tabla.Columns[0].FillWeight = 160;
        tabla.Columns[2].FillWeight = 150;
        foreach (var r in renglones)
        {
            tabla.Rows.Add(r.Concepto, Tema.Dinero(r.Importe), r.NombreBase,
                r.BaseTotal is { } b ? Tema.Numero(b) : "", r.Coeficiente is { } ce ? Tema.Dinero4(ce) : "—");
        }
        return tabla;
    }

    private DataGridView PrimarioYSecundario()
    {
        var deptos = _p.Departamentos;
        var tabla = Tablas.Crear(["Concepto / Depto.", .. deptos.Select(d => $"\"{d.Clave}\" {Abreviar(d)}"), "Total"]);
        AjustarColumnas(tabla, 0);

        foreach (var r in _p.Primario)
            tabla.Rows.Add([r.Concepto, .. deptos.Select(d => Vacio(r.De(d.Clave))), Tema.Dinero(r.Importe)]);
        int fila = tabla.Rows.Add(["Total prorrateo primario", .. deptos.Select(d => Tema.Dinero(_p.TotalPrimario(d.Clave))), Tema.Dinero(_p.TotalCargos)]);
        Tablas.MarcarTotal(tabla.Rows[fila]);

        foreach (var r in _p.Secundario)
        {
            fila = tabla.Rows.Add([r.Concepto, .. deptos.Select(d => r.De(d.Clave) != 0 ? Parentesis(r.De(d.Clave)) : "—"), Tema.Dinero(0)]);
            tabla.Rows[fila].DefaultCellStyle.ForeColor = Tema.Guinda;
        }
        fila = tabla.Rows.Add(["Total prorrateo secundario", .. deptos.Select(d => Tema.Dinero(_p.TotalSecundario(d.Clave))),
            Tema.Dinero(deptos.Sum(d => _p.TotalSecundario(d.Clave)))]);
        Tablas.MarcarTotal(tabla.Rows[fila]);
        return tabla;
    }

    private DataGridView Final()
    {
        var ordenes = Caso.Ordenes;
        var tabla = Tablas.Crear(["Concepto / Orden", .. ordenes.Select(o => $"{o.Id} ({(o.Estado == EstadoOrden.Terminada ? "T" : "PP")})"), "Total"]);
        tabla.Columns[0].FillWeight = 170;
        foreach (var r in _p.Final)
            tabla.Rows.Add([r.Concepto, .. ordenes.Select(o => Vacio(r.De(o.Id))), Tema.Dinero(r.Importe)]);
        int fila = tabla.Rows.Add(["Total C.I.", .. ordenes.Select(o => Tema.Dinero(_p.CargosIndirectosDe(o.Id))), Tema.Dinero(_p.Final.Sum(r => r.Importe))]);
        Tablas.MarcarTotal(tabla.Rows[fila]);
        return tabla;
    }

    private IEnumerable<string> LineasFinal(RenglonProrrateo r)
    {
        string unidad = Unidad(Caso.BaseProrrateoFinal);
        yield return $"{r.Concepto}:   C.E. = {Tema.Dinero(r.Importe)} ÷ {Tema.Numero(r.BaseTotal ?? 0)} {unidad} = " +
                     (r.Coeficiente is { } ce ? $"{Tema.Dinero4(ce)} por {unidad}" : "no se puede calcular (base en cero)");
        foreach (var o in Caso.Ordenes)
            yield return $"        {o.Id}: {Tema.Numero(r.BaseDe(o.Id))} {unidad} × {Tema.Dinero4(r.Coeficiente ?? 0)} = {Tema.Dinero(r.De(o.Id))}";
    }

    private static string Unidad(BaseProrrateo b) => b switch
    {
        BaseProrrateo.HorasHombre => "HH",
        BaseProrrateo.KilosMateriaPrima => "kg MP",
        BaseProrrateo.HorasMaquina => "HM",
        BaseProrrateo.MetrosCuadrados => "m²",
        BaseProrrateo.Kilowatts => "kW",
        _ => "",
    };

    /// <summary>Primera palabra del nombre: Procesamiento, Envasado, Almacén, Servicios…</summary>
    private static string Abreviar(Departamento d) => d.Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? d.Clave;
    private static string Vacio(decimal valor) => valor == 0 ? "—" : Tema.Dinero(valor);
    private static string Numero(decimal valor) => valor == 0 ? "—" : Tema.Numero(valor);
}
