using CostosLaCostena.Calculos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>
/// Módulo 1: tarjetas de almacén con PEPS, UEPS y promedio ponderado móvil.
/// Arriba están los movimientos editables de la materia prima; al cambiarlos (aquí o en
/// «Datos del caso») las tarjetas se recalculan al instante.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class TarjetasAlmacenModulo : UserControl
{
    private static readonly int AltoFila = Tablas.AltoFila;

    private readonly CasoCostos _caso;
    private readonly Panel _resultados = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Tema.Fondo };
    private MateriaPrima _materia;
    private MetodoValuacion _metodo;
    private EditorTabla<MovimientoAlmacen>? _editor;

    public TarjetasAlmacenModulo(CasoCostos caso)
    {
        _caso = caso;
        _materia = caso.MateriasPrimas[0];
        _metodo = caso.MetodoParaOrdenes;
        BackColor = Tema.Fondo;
        _resultados.AutoScrollMinSize = new Size(ModuloEnVivo.AnchoMinimo, 0);

        Controls.Add(_resultados);
        Controls.Add(CrearSelectores());
        CrearEditor();
        Mostrar();
        _caso.Cambio += AlCambiarCaso;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _caso.Cambio -= AlCambiarCaso;
        base.Dispose(disposing);
    }

    private void AlCambiarCaso(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        // Si se agregó o quitó un movimiento desde otra pantalla, el editor se vuelve a llenar.
        if (_editor is not null && _editor.Tabla.RowCount != _materia.Movimientos.Count) _editor.Llenar();
        Mostrar();
    }

    /// <summary>Editor de los movimientos de la materia prima elegida (se conserva entre recálculos).</summary>
    private void CrearEditor()
    {
        _editor?.Dispose();
        _editor = EditoresCaso.Movimientos(_caso, _materia, separacion: 14);
        _editor.AjustarAlto = true;
        _editor.Dock = DockStyle.Top;
        _editor.Height = _editor.AltoSugerido;
        _editor.Tabla.ScrollBars = ScrollBars.None;
        _editor.Tabla.MouseWheel += DesplazarContenedor;
    }

    private Control CrearSelectores()
    {
        // Si los selectores no caben en una línea, pasan a la siguiente.
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = Tema.Margen(0, 0, 0, 10),
            BackColor = Tema.Fondo,
        };

        // Cada grupo va en su propio contenedor para que sus opciones se excluyan solo entre sí.
        // La etiqueta va dentro de su grupo para que, si no cabe, pase a la siguiente línea junto con sus opciones.
        var materias = Grupo();
        materias.Controls.Add(Etiqueta("Materia prima:"));
        foreach (var mp in _caso.MateriasPrimas)
            materias.Controls.Add(Opcion(mp.Nombre, mp == _materia, () => { _materia = mp; CrearEditor(); }, Tema.ColorMateria(mp.Clave)));

        var metodos = Grupo();
        metodos.Controls.Add(Etiqueta("Método:"));
        foreach (var metodo in Enum.GetValues<MetodoValuacion>())
            metodos.Controls.Add(Opcion(metodo.Nombre(), metodo == _metodo, () => _metodo = metodo));

        materias.Margin = Tema.Margen(0, 0, 22, 0);
        barra.Controls.Add(materias);
        barra.Controls.Add(metodos);
        return barra;
    }

    private static FlowLayoutPanel Grupo() => new()
    {
        AutoSize = true,
        WrapContents = false,
        Margin = Padding.Empty,
        BackColor = Tema.Fondo,
    };

    private static Label Etiqueta(string texto, int margenIzquierdo = 0) => new()
    {
        Text = texto,
        AutoSize = true,
        Font = Tema.Negrita,
        ForeColor = Tema.TextoSecundario,
        Margin = Tema.Margen(margenIzquierdo, 9, 10, 0),
    };

    private BotonSegmento Opcion(string texto, bool marcado, Action alElegir, Color? punto = null)
    {
        var opcion = new BotonSegmento(texto, punto) { Marcado = marcado };
        opcion.AlMarcar += (_, _) =>
        {
            alElegir();
            Mostrar();
        };
        return opcion;
    }

    private void Mostrar()
    {
        var desplazamiento = _resultados.AutoScrollPosition;
        _resultados.SuspendLayout();
        // El editor no se quita del panel: así no pierde el foco mientras se escribe en él.
        foreach (Control c in _resultados.Controls.Cast<Control>().ToList())
        {
            if (c == _editor) continue;
            _resultados.Controls.Remove(c);
            c.Dispose();
        }

        try
        {
            var tarjeta = ValuacionInventarios.Calcular(_materia, _metodo);

            // Con Dock = Top el último control agregado queda arriba.
            var bloques = new List<Control>
            {
                Bloque($"Tarjeta de almacén · {_materia.Clave} {_materia.Nombre} · {_metodo.Nombre()}", TablaTarjeta(tarjeta),
                    acento: Tema.ColorMateria(_materia.Clave)),
                FilaResumen(tarjeta),
                Bloque("Comparación de métodos · materia prima enviada a producción", Comparacion()),
                Nota(),
            };
            for (int i = bloques.Count - 1; i >= 0; i--) _resultados.Controls.Add(bloques[i]);
        }
        catch (InvalidOperationException ex)
        {
            _resultados.Controls.Add(new Label
            {
                Text = "No se pudo elaborar la tarjeta:\n" + ex.Message,
                Dock = DockStyle.Top,
                Height = Tema.Px(60),
                ForeColor = Color.Firebrick,
                Font = Tema.Negrita,
            });
        }

        // El editor va hasta arriba (con Dock = Top el último agregado queda primero).
        if (_editor is not null)
        {
            if (_editor.Parent != _resultados) _resultados.Controls.Add(_editor);
            _resultados.Controls.SetChildIndex(_editor, _resultados.Controls.Count - 1);
        }
        _resultados.ResumeLayout();
        _resultados.AutoScrollPosition = new Point(-desplazamiento.X, -desplazamiento.Y);
    }

    private DataGridView TablaTarjeta(TarjetaAlmacen t)
    {
        string u = _materia.Unidad;
        var tabla = Tablas.Crear(
            ["Fecha", "Referencia", $"Entrada", "Salida", "Existencia", "Unitario", "Medio", "Debe", "Haber", "Saldo"], 1);
        Tablas.AgruparEncabezados(tabla,
            (0, 2, "MOVIMIENTO"),
            (2, 3, $"UNIDADES ({u})"),
            (5, 2, "COSTOS"),
            (7, 3, "VALORES"));
        // Las columnas de números toman el ancho de su contenido; la referencia ocupa lo que sobra.
        foreach (DataGridViewColumn columna in tabla.Columns)
            if (columna.Index != 1) columna.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        tabla.Columns[1].MinimumWidth = Tema.Px(120);

        Func<decimal, string> medio = _metodo == MetodoValuacion.Promedio ? Tema.Dinero4 : Tema.Dinero;

        foreach (var r in t.Renglones)
        {
            int fila = tabla.Rows.Add(
                _caso.InicioPeriodo.AddDays(r.Dia - 1).ToString("dd/MM/yy"),
                r.Referencia,
                Cantidad(r.Entrada),
                Cantidad(r.Salida),
                Tema.Numero(r.Existencia),
                r.CostoUnitario is { } cu ? Tema.Dinero(cu) : "",
                r.CostoMedio is { } cm ? medio(cm) : "",
                r.Debe is { } d ? Tema.Dinero(d) : "",
                r.Haber is { } h ? Tema.Dinero(h) : "",
                Tema.Dinero(r.Saldo));

            if (r.Tipo == TipoMovimiento.Consumo)
                tabla.Rows[fila].Cells[1].Style.ForeColor = Tema.Guinda;
        }

        int total = tabla.Rows.Add(
            "Totales", "",
            Tema.Numero(t.Renglones.Sum(r => r.Entrada ?? 0)),
            Tema.Numero(t.Renglones.Sum(r => r.Salida ?? 0)),
            Tema.Numero(t.UnidadesFinales),
            "", "",
            Tema.Dinero(t.TotalEntradas),
            Tema.Dinero(t.TotalSalidas),
            Tema.Dinero(t.ValorFinal));
        Tablas.MarcarTotal(tabla.Rows[total]);
        return tabla;
    }

    private Control FilaResumen(TarjetaAlmacen t)
    {
        var porOrden = Tablas.Crear(["Orden", $"Cantidad ({_materia.Unidad})", "Costo enviado"]);
        foreach (var c in t.ConsumosPorOrden)
            porOrden.Rows.Add(c.OrdenId, Tema.Numero(c.Cantidad), Tema.Dinero(c.Importe));
        int fila = porOrden.Rows.Add("Total", Tema.Numero(t.ConsumosPorOrden.Sum(c => c.Cantidad)), Tema.Dinero(t.TotalSalidas));
        Tablas.MarcarTotal(porOrden.Rows[fila]);

        string etiquetaCosto = _metodo == MetodoValuacion.Promedio ? "Costo promedio" : "Costo unitario";
        var inventario = Tablas.Crear(["Integración", $"Cantidad ({_materia.Unidad})", etiquetaCosto, "Importe"]);
        for (int i = 0; i < t.ExistenciaFinal.Count; i++)
        {
            var capa = t.ExistenciaFinal[i];
            string nombre = _metodo == MetodoValuacion.Promedio ? "Existencia" : $"Capa {i + 1}";
            Func<decimal, string> costo = _metodo == MetodoValuacion.Promedio ? Tema.Dinero4 : Tema.Dinero;
            inventario.Rows.Add(nombre, Tema.Numero(capa.Cantidad), costo(capa.CostoUnitario), Tema.Dinero(capa.Importe));
        }
        fila = inventario.Rows.Add("Inventario final", Tema.Numero(t.UnidadesFinales), "", Tema.Dinero(t.ValorFinal));
        Tablas.MarcarTotal(inventario.Rows[fila]);

        int filas = Math.Max(porOrden.Rows.Count, inventario.Rows.Count);
        var izquierda = Bloque("Costo de los materiales enviados a cada orden", porOrden, filas);
        var derecha = Bloque("Inventario final", inventario, filas);
        izquierda.Dock = DockStyle.Fill;
        derecha.Dock = DockStyle.Fill;
        izquierda.Margin = Tema.Margen(0, 0, 8, 0);
        derecha.Margin = Tema.Margen(8, 0, 0, 0);

        var columnas = new TableLayoutPanel { Dock = DockStyle.Top, Height = izquierda.Height, ColumnCount = 2, BackColor = Tema.Fondo };
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        columnas.Controls.Add(izquierda, 0, 0);
        columnas.Controls.Add(derecha, 1, 0);
        return columnas;
    }

    private DataGridView Comparacion()
    {
        var tabla = Tablas.Crear(
            ["Método", .. _caso.MateriasPrimas.Select(m => m.Nombre), "Total a producción", "Inventario final"]);
        tabla.Columns[0].FillWeight = 190;

        foreach (var metodo in Enum.GetValues<MetodoValuacion>())
        {
            var tarjetas = _caso.MateriasPrimas.Select(m => ValuacionInventarios.Calcular(m, metodo)).ToList();
            string nombre = metodo == _caso.MetodoParaOrdenes ? $"{metodo.Nombre()}  (usado en las órdenes)" : metodo.Nombre();
            int fila = tabla.Rows.Add(
            [
                nombre,
                .. tarjetas.Select(t => Tema.Dinero(t.TotalSalidas)),
                Tema.Dinero(tarjetas.Sum(t => t.TotalSalidas)),
                Tema.Dinero(tarjetas.Sum(t => t.ValorFinal)),
            ]);
            if (metodo == _caso.MetodoParaOrdenes) Tablas.MarcarTotal(tabla.Rows[fila]);
        }
        return tabla;
    }

    private Control Nota() => new Label
    {
        Text = $"Las órdenes de producción se costean con {_caso.MetodoParaOrdenes.Nombre()}. " +
               "UEPS se presenta solo con fines académicos: la NIF C-4 y la NIC 2 no lo permiten para valuar inventarios.",
        Dock = DockStyle.Top,
        Height = Tema.Px(40),
        Padding = Tema.Margen(4, 0, 0, 0),
        Font = Tema.Pequena,
        ForeColor = Tema.TextoSecundario,
    };

    /// <summary>Título + tabla con la altura exacta de sus filas (sin barra de desplazamiento propia).</summary>
    private Tarjeta Bloque(string titulo, DataGridView tabla, int? filas = null, Color? acento = null)
    {
        const int separacion = 14;
        int alto = tabla.ColumnHeadersHeight + (filas ?? tabla.Rows.Count) * AltoFila + Tema.Px(2);
        tabla.ScrollBars = ScrollBars.None;
        tabla.MouseWheel += DesplazarContenedor;

        var tarjeta = Tablas.ConTitulo(titulo, tabla, separacion, acento);
        tarjeta.Dock = DockStyle.Top;
        tarjeta.Height = Tarjeta.AltoPara(alto, conTitulo: true, separacion);
        return tarjeta;
    }

    /// <summary>La rueda del mouse sobre una tabla desplaza todo el módulo.</summary>
    private void DesplazarContenedor(object? sender, MouseEventArgs e)
    {
        if (e is HandledMouseEventArgs h) h.Handled = true;
        int y = -_resultados.AutoScrollPosition.Y - e.Delta;
        _resultados.AutoScrollPosition = new Point(-_resultados.AutoScrollPosition.X, Math.Max(0, y));
    }

    private static string Cantidad(decimal? valor) => valor is { } v ? Tema.Numero(v) : "";
}
