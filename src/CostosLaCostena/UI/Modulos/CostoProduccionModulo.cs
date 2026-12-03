using CostosLaCostena.Calculos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Módulo 4: costo total de producción por orden (MPD + MOD + C.I.).</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class CostoProduccionModulo : ModuloEnVivo
{
    private ResultadoCostos _c = null!;

    public CostoProduccionModulo(CasoCostos caso) : base(caso) => Iniciar();

    protected override IEnumerable<Control> CrearEditores() =>
    [
        EditoresCaso.Ordenes(Caso, separacion: 14),
        EditoresCaso.ParametrosCostos(Caso, separacion: 14),
    ];

    protected override IEnumerable<Indicador> CrearIndicadores() =>
    [
        new($"Materia prima directa ({_c.Metodo.Nombre()})", Tema.Dinero(_c.Total(h => h.MateriaPrimaDirecta)), Tema.Durazno),
        new("Mano de obra directa", Tema.Dinero(_c.Total(h => h.ManoObraDirecta)), Tema.PrimarioClaro),
        new("Cargos indirectos", Tema.Dinero(_c.Total(h => h.CargosIndirectos)), Tema.PrimarioClaro),
        new("Total procesado", Tema.Dinero(_c.Total(h => h.TotalProcesado))),
    ];

    protected override IEnumerable<Control> CrearResultados()
    {
        _c = CostoProduccion.Calcular(Caso);
        if (Advertencias(_c.Advertencias) is { } aviso) yield return aviso;
        yield return Bloque($"Materia prima directa por orden · {_c.Metodo.Nombre()}", MateriaPrima(_c), acento: Tema.Durazno);
        yield return Bloque("Costo total procesado por orden", CostoTotal(_c));
    }

    internal static DataGridView MateriaPrima(ResultadoCostos c)
    {
        var columnas = new List<string> { "Orden" };
        foreach (var mp in c.MateriasPrimas) columnas.AddRange([$"Cantidad ({mp.Unidad})", "Importe"]);
        columnas.AddRange(["Total kg (MPU)", "Total MPD"]);
        var tabla = Tablas.Crear([.. columnas]);
        Tablas.AgruparEncabezados(tabla,
        [
            .. c.MateriasPrimas.Select((mp, i) => (1 + i * 2, 2, mp.Nombre.ToUpper())),
            (1 + c.MateriasPrimas.Count * 2, 2, "TOTAL"),
        ]);

        foreach (var h in c.Hojas)
        {
            var fila = new List<object> { h.Orden.Id };
            foreach (var m in h.Materiales) fila.AddRange([Tema.Numero(m.Cantidad), Tema.Dinero(m.Importe)]);
            fila.AddRange([Tema.Numero(h.KilosMateriaPrima), Tema.Dinero(h.MateriaPrimaDirecta)]);
            tabla.Rows.Add([.. fila]);
        }
        var total = new List<object> { "Total" };
        for (int i = 0; i < c.MateriasPrimas.Count; i++)
            total.AddRange([Tema.Numero(c.Hojas.Sum(h => h.Materiales[i].Cantidad)), Tema.Dinero(c.Hojas.Sum(h => h.Materiales[i].Importe))]);
        total.AddRange([Tema.Numero(c.Total(h => h.KilosMateriaPrima)), Tema.Dinero(c.Total(h => h.MateriaPrimaDirecta))]);
        Tablas.MarcarTotal(tabla.Rows[tabla.Rows.Add([.. total])]);
        return tabla;
    }

    /// <summary>Costo total procesado con el formato del proyecto (orden por columna).</summary>
    internal static DataGridView CostoTotal(ResultadoCostos c, bool conUnitario = false)
    {
        var hojas = c.Hojas;
        var tabla = Tablas.Crear(["Concepto / Orden", .. hojas.Select(h => $"{h.Orden.Id} ({(h.Terminada ? "T" : "PP")})"), "Total"]);
        tabla.Columns[0].FillWeight = 190;

        void Renglon(string concepto, Func<HojaCostos, decimal> valor, bool total = false, bool detalle = false)
        {
            int fila = tabla.Rows.Add([concepto, .. hojas.Select(h => detalle ? $"({Tema.Dinero(valor(h))})" : Tema.Dinero(valor(h))), Tema.Dinero(c.Total(valor))]);
            if (total) Tablas.MarcarTotal(tabla.Rows[fila]);
            if (detalle) tabla.Rows[fila].DefaultCellStyle.ForeColor = Tema.TextoSecundario;
        }

        Renglon("Inv. inicial de P.P.", h => h.InventarioInicial);
        Renglon($"MPD ({c.Metodo.Nombre()})", h => h.MateriaPrimaDirecta);
        for (int i = 0; i < c.MateriasPrimas.Count; i++)
        {
            int k = i;
            Renglon("      " + c.MateriasPrimas[i].Nombre, h => h.Materiales[k].Importe, detalle: true);
        }
        Renglon("MOD (mano de obra directa)", h => h.ManoObraDirecta);
        Renglon("C.I. (cargos indirectos)", h => h.CargosIndirectos);
        Renglon("Total procesado", h => h.TotalProcesado, total: true);

        if (conUnitario)
        {
            tabla.Rows.Add(["(÷) Unidades terminadas", .. hojas.Select(h => h.Terminada ? Tema.Numero(h.Orden.Unidades) : "—"),
                Tema.Numero(c.Terminadas.Sum(h => h.Orden.Unidades))]);
            int fila = tabla.Rows.Add(["C.U.P. (costo unitario)", .. hojas.Select(h => h.CostoUnitario is { } u ? Tema.Dinero4(u) : "IFPP"), ""]);
            Tablas.MarcarTotal(tabla.Rows[fila]);
            fila = tabla.Rows.Add([$"P.V. ({Tema.Porcentaje(c.Hojas.FirstOrDefault()?.Margen ?? 0)} de utilidad)",
                .. hojas.Select(h => h.PrecioVenta is { } pv ? Tema.Dinero4(pv) : "IFPP"), ""]);
            tabla.Rows[fila].DefaultCellStyle.Font = Tema.Negrita;
            tabla.Rows[fila].DefaultCellStyle.ForeColor = Tema.Guinda;
        }
        return tabla;
    }
}

/// <summary>Módulo 5: costo unitario de producción y precio de venta de las órdenes terminadas.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class CostoUnitarioModulo : ModuloEnVivo
{
    private ResultadoCostos _c = null!;

    public CostoUnitarioModulo(CasoCostos caso) : base(caso) => Iniciar();

    protected override IEnumerable<Control> CrearEditores() =>
    [
        EditoresCaso.Ordenes(Caso, separacion: 14),
        EditoresCaso.ParametrosCostos(Caso, separacion: 14),
    ];

    protected override IEnumerable<Indicador> CrearIndicadores()
    {
        foreach (var h in _c.Terminadas)
        {
            yield return new($"C.U.P. {h.Orden.Id}", h.CostoUnitario is { } u ? Tema.Dinero4(u) : "—");
            yield return new($"P.V. {h.Orden.Id}", h.PrecioVenta is { } pv ? Tema.Dinero4(pv) : "—", Tema.Guinda);
        }
        yield return new("Inv. final de producción en proceso", Tema.Dinero(_c.EnProceso.Sum(h => h.TotalProcesado)), Tema.PrimarioClaro);
    }

    protected override IEnumerable<Control> CrearResultados()
    {
        _c = CostoProduccion.Calcular(Caso);
        if (Advertencias(_c.Advertencias) is { } aviso) yield return aviso;
        yield return Bloque("Tabla de costos (resumen de costos por orden)", CostoProduccionModulo.CostoTotal(_c, conUnitario: true));
        yield return Calculos("Determinación del costo unitario por orden", Lineas());
        yield return Bloque("Ventas y costo de lo vendido por orden", Ventas(), acento: Tema.Guinda);
    }

    private IEnumerable<string> Lineas()
    {
        foreach (var h in _c.Hojas)
        {
            if (h.CostoUnitario is { } u)
            {
                yield return $"{h.Orden.Id} (terminada, {Tema.Numero(h.Orden.Unidades)} unidades):   C.U.P. = {Tema.Dinero(h.TotalProcesado)} ÷ {Tema.Numero(h.Orden.Unidades)} = {Tema.Dinero4(u)}";
                yield return $"        P.V. = {Tema.Dinero4(u)} × {1 + h.Margen:0.####} = {Tema.Dinero4(h.PrecioVenta ?? 0)}";
            }
            else if (!h.Terminada)
            {
                yield return $"{h.Orden.Id} (en proceso): queda como inventario final de producción en proceso por {Tema.Dinero(h.TotalProcesado)}.";
            }
        }
    }

    private DataGridView Ventas()
    {
        var tabla = Tablas.Crear(["Orden", "Unidades vendidas", "P.V.", "Ventas", "C.U.P.", "Costo de lo vendido", "Unidades en almacén", "Inv. final de P.T."]);
        Tablas.AgruparEncabezados(tabla, (1, 3, "VENTAS"), (4, 2, "COSTO DE LO VENDIDO"), (6, 2, "PRODUCTO TERMINADO"));
        foreach (var h in _c.Terminadas)
        {
            tabla.Rows.Add(h.Orden.Id, Tema.Numero(h.UnidadesVendidas), Tema.Dinero4(h.PrecioVenta ?? 0), Tema.Dinero(h.Ventas),
                Tema.Dinero4(h.CostoUnitario ?? 0), Tema.Dinero(h.CostoVendido),
                Tema.Numero(h.Orden.Unidades - h.UnidadesVendidas), Tema.Dinero(h.InventarioFinalTerminados));
        }
        var t = _c.Terminadas.ToList();
        int fila = tabla.Rows.Add("Total", Tema.Numero(t.Sum(h => h.UnidadesVendidas)), "", Tema.Dinero(t.Sum(h => h.Ventas)), "",
            Tema.Dinero(t.Sum(h => h.CostoVendido)), Tema.Numero(t.Sum(h => h.Orden.Unidades - h.UnidadesVendidas)), Tema.Dinero(t.Sum(h => h.InventarioFinalTerminados)));
        Tablas.MarcarTotal(tabla.Rows[fila]);
        return tabla;
    }
}
