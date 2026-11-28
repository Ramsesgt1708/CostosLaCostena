using CostosLaCostena.Modelo;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Muestra los datos de entrada del caso, agrupados en pestañas.</summary>
public sealed class DatosCasoModulo : UserControl
{
    private readonly CasoCostos _caso;

    public DatosCasoModulo(CasoCostos caso)
    {
        _caso = caso;
        BackColor = Tema.Fondo;

        var pestanas = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            Padding = new Point(16, 6),
        };

        Agregar(pestanas, "Materias primas", MateriasPrimas());
        Agregar(pestanas, "Órdenes", Ordenes());
        Agregar(pestanas, "Personal", Personal());
        Agregar(pestanas, "Horas-Hombre", HorasHombre());
        Agregar(pestanas, "Departamentos", Departamentos());
        Agregar(pestanas, "Cargos indirectos", CargosIndirectos());
        Agregar(pestanas, "Parámetros", Parametros());

        Controls.Add(pestanas);
    }

    private static void Agregar(TabControl pestanas, string titulo, Control contenido)
    {
        var pagina = new TabPage(titulo) { BackColor = Tema.Superficie, Padding = new Padding(20) };
        contenido.Dock = DockStyle.Fill;
        pagina.Controls.Add(contenido);
        pestanas.TabPages.Add(pagina);
    }

    private Control MateriasPrimas()
    {
        var columnas = new TableLayoutPanel { ColumnCount = _caso.MateriasPrimas.Count, RowCount = 1 };
        foreach (var mp in _caso.MateriasPrimas)
        {
            columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _caso.MateriasPrimas.Count));

            var tabla = Tablas.Crear(["Día", "Concepto", $"Cantidad ({mp.Unidad})", "Costo unitario"], 1);
            tabla.Columns[0].FillWeight = 40;
            tabla.Columns[1].FillWeight = 160;
            foreach (var m in mp.Movimientos)
            {
                tabla.Rows.Add(
                    m.Dia,
                    m.Concepto,
                    Tema.Numero(m.Cantidad),
                    m.CostoUnitario is { } costo ? Tema.Dinero(costo) : "—");
            }

            var panel = Tablas.ConTitulo($"{mp.Clave} · {mp.Nombre}", tabla);
            panel.Padding = new Padding(0, 0, 12, 0);
            columnas.Controls.Add(panel);
        }
        return columnas;
    }

    private Control Ordenes()
    {
        var tabla = Tablas.Crear(["Orden", "Lote", "Estado al cierre", "Unidades (latas)"], 1, 2);
        foreach (var o in _caso.Ordenes)
            tabla.Rows.Add(o.Id, o.Lote, o.Estado.Nombre(), Tema.Numero(o.Unidades));
        return tabla;
    }

    private Control Personal()
    {
        var tabla = Tablas.Crear(["Clave", "Puesto", "Tipo", "Departamento", "Trabajadores", "Sueldo bruto mensual"], 1, 2, 3);
        tabla.Columns[1].FillWeight = 220;
        foreach (var p in _caso.Puestos)
        {
            tabla.Rows.Add(
                p.Clave,
                p.Nombre,
                p.Clasificacion == ClasificacionManoObra.Directa ? "MOD" : "MOI",
                _caso.Depto(p.DepartamentoClave).Nombre,
                p.NumeroTrabajadores,
                Tema.Dinero(p.SueldoMensual));
        }
        int total = tabla.Rows.Add(
            "Total", "", "", "",
            _caso.Puestos.Sum(p => p.NumeroTrabajadores),
            Tema.Dinero(_caso.Puestos.Sum(p => p.SueldoMensual)));
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private Control HorasHombre()
    {
        var productivos = _caso.Productivos.ToList();
        var tabla = Tablas.Crear(["Orden", .. productivos.Select(d => $"Depto. \"{d.Clave}\" {d.Nombre}"), "Total HH"]);

        foreach (var o in _caso.Ordenes)
        {
            var horas = productivos.Select(d => Horas(o.Id, d.Clave)).ToList();
            tabla.Rows.Add([o.Id, .. horas.Select(h => Tema.Numero(h)), Tema.Numero(horas.Sum())]);
        }

        var totales = productivos.Select(d => _caso.HorasHombre.Where(h => h.DepartamentoClave == d.Clave).Sum(h => h.Horas)).ToList();
        int fila = tabla.Rows.Add(["Total", .. totales.Select(t => Tema.Numero(t)), Tema.Numero(totales.Sum())]);
        Tablas.MarcarTotal(tabla.Rows[fila]);
        return tabla;
    }

    private decimal Horas(string orden, string depto) =>
        _caso.HorasHombre.Where(h => h.OrdenId == orden && h.DepartamentoClave == depto).Sum(h => h.Horas);

    private Control Departamentos()
    {
        var tabla = Tablas.Crear(["Clave", "Departamento", "Tipo", "m²", "kW", "Horas-Máquina"], 1, 2);
        foreach (var d in _caso.Departamentos)
        {
            tabla.Rows.Add(
                d.Clave,
                d.Nombre,
                d.Tipo == TipoDepartamento.Productivo ? "Productivo" : "Servicio",
                Tema.Numero(d.MetrosCuadrados),
                Tema.Numero(d.Kilowatts),
                d.HorasMaquina > 0 ? Tema.Numero(d.HorasMaquina) : "—");
        }
        int fila = tabla.Rows.Add(
            "Total", "", "",
            Tema.Numero(_caso.Departamentos.Sum(d => d.MetrosCuadrados)),
            Tema.Numero(_caso.Departamentos.Sum(d => d.Kilowatts)),
            Tema.Numero(_caso.Departamentos.Sum(d => d.HorasMaquina)));
        Tablas.MarcarTotal(tabla.Rows[fila]);
        return tabla;
    }

    private Control CargosIndirectos()
    {
        var cargos = Tablas.Crear(["Concepto", "Importe", "Base del prorrateo primario"], 2);
        cargos.Rows.Add("Mano de obra indirecta", Tema.Dinero(MoiTotal()), "Asignación directa (nómina)");
        foreach (var c in _caso.CargosIndirectos)
            cargos.Rows.Add(c.Concepto, Tema.Dinero(c.Importe), c.Base.Nombre());
        int fila = cargos.Rows.Add("Total", Tema.Dinero(MoiTotal() + _caso.CargosIndirectos.Sum(c => c.Importe)), "");
        Tablas.MarcarTotal(cargos.Rows[fila]);

        var servicios = Tablas.Crear(["Departamento de servicio", "Base del prorrateo secundario"], 1);
        foreach (var r in _caso.RepartosServicio)
            servicios.Rows.Add(_caso.Depto(r.DepartamentoServicio).Nombre, r.Base.Nombre());

        var final = Tablas.Crear(["Prorrateo final", "Base"], 1);
        final.Rows.Add("Departamentos productivos → órdenes", _caso.BaseProrrateoFinal.Nombre());

        var filas = new TableLayoutPanel { ColumnCount = 1, RowCount = 3 };
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
        filas.Controls.Add(Tablas.ConTitulo("Cargos indirectos del periodo", cargos));
        filas.Controls.Add(Tablas.ConTitulo("Prorrateo secundario", servicios));
        filas.Controls.Add(Tablas.ConTitulo("Prorrateo final", final));
        return filas;
    }

    private decimal MoiTotal() =>
        _caso.Puestos.Where(p => p.Clasificacion == ClasificacionManoObra.Indirecta).Sum(p => p.SueldoMensual);

    private Control Parametros()
    {
        var er = _caso.EstadoResultados;
        var tabla = Tablas.Crear(["Parámetro", "Valor"]);
        tabla.Rows.Add("Método de valuación para las órdenes", _caso.MetodoParaOrdenes.Nombre());
        tabla.Rows.Add("Margen de utilidad sobre el costo", Tema.Porcentaje(_caso.MargenUtilidad));
        tabla.Rows.Add("Días de nómina", _caso.DiasNomina);
        tabla.Rows.Add("Deducciones de nómina (ISR + IMSS)", Tema.Porcentaje(_caso.TasaDeduccionesNomina));
        tabla.Rows.Add("Ventas netas del periodo", Tema.Dinero(er.VentasNetas));
        tabla.Rows.Add("Gastos de operación", Tema.Dinero(er.GastosOperacion));
        tabla.Rows.Add("ISR", Tema.Porcentaje(er.TasaIsr));
        tabla.Rows.Add("PTU", Tema.Porcentaje(er.TasaPtu));
        return tabla;
    }
}
