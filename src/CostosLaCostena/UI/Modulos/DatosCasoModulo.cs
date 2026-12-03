using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>
/// Datos de entrada del caso, agrupados por sección. Todo lo que está en amarillo claro se puede
/// cambiar; al confirmar un valor, todos los módulos de cálculo se actualizan al instante.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class DatosCasoModulo : UserControl
{
    private readonly CasoCostos _caso;
    private readonly Panel _seccion = new() { Dock = DockStyle.Fill, BackColor = Tema.Fondo };

    public DatosCasoModulo(CasoCostos caso)
    {
        _caso = caso;
        BackColor = Tema.Fondo;

        var secciones = new (string Nombre, Func<Control> Crear)[]
        {
            ("Materias primas", MateriasPrimas),
            ("Órdenes", () => EditoresCaso.Ordenes(_caso)),
            ("Personal", () => EditoresCaso.Personal(_caso)),
            ("Horas-Hombre", () => EditoresCaso.HorasHombre(_caso)),
            ("Departamentos", () => EditoresCaso.Departamentos(_caso)),
            ("Cargos indirectos", CargosIndirectos),
            ("Parámetros", Parametros),
        };

        // Si las secciones no caben en una línea, pasan a la siguiente.
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = Tema.Margen(0, 0, 0, 8),
            BackColor = Tema.Fondo,
        };
        foreach (var (nombre, crear) in secciones)
        {
            var boton = new BotonSegmento(nombre);
            boton.AlMarcar += (_, _) => Mostrar(crear());
            barra.Controls.Add(boton);
        }

        Controls.Add(_seccion);
        Controls.Add(Leyenda());
        Controls.Add(barra);
        ((BotonSegmento)barra.Controls[0]).Marcado = true;
    }

    /// <summary>Indica qué se puede editar.</summary>
    internal static Control Leyenda()
    {
        var leyenda = new Panel { Dock = DockStyle.Bottom, Height = Tema.Px(30), BackColor = Tema.Fondo };
        leyenda.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var muestra = new RectangleF(Tema.Px(2f), Tema.Px(9f), Tema.Px(26f), Tema.Px(14f));
            using (var ruta = Tema.Redondeado(muestra, Tema.Px(4f)))
            using (var fondo = new SolidBrush(Tema.CeldaEditable))
            using (var borde = new Pen(Tema.Amarillo))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }
            var zona = new Rectangle(Tema.Px(36), 0, leyenda.Width - Tema.Px(36), leyenda.Height);
            TextRenderer.DrawText(g,
                "Las celdas en amarillo claro se pueden editar. Los cálculos de todos los módulos se actualizan al instante mientras escribes.",
                Tema.Pequena, zona, Tema.TextoSecundario,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
        leyenda.Resize += (_, _) => leyenda.Invalidate();
        return leyenda;
    }

    private void Mostrar(Control contenido)
    {
        _seccion.SuspendLayout();
        foreach (Control c in _seccion.Controls) c.Dispose();
        _seccion.Controls.Clear();
        contenido.Dock = DockStyle.Fill;
        _seccion.Controls.Add(contenido);
        _seccion.ResumeLayout();
    }

    private Control MateriasPrimas()
    {
        var columnas = new TableLayoutPanel { ColumnCount = _caso.MateriasPrimas.Count, RowCount = 1, BackColor = Tema.Fondo };
        foreach (var mp in _caso.MateriasPrimas)
        {
            columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _caso.MateriasPrimas.Count));
            var tarjeta = EditoresCaso.Movimientos(_caso, mp);
            tarjeta.Dock = DockStyle.Fill;
            bool primera = columnas.Controls.Count == 0;
            tarjeta.Margin = Tema.Margen(primera ? 0 : 8, 0, primera ? 8 : 0, 0);
            columnas.Controls.Add(tarjeta);
        }
        return columnas;
    }

    private Control CargosIndirectos()
    {
        var filas = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, BackColor = Tema.Fondo };
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 64));
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        foreach (Control tarjeta in new Control[]
        {
            EditoresCaso.CargosIndirectos(_caso, separacion: 10),
            EditoresCaso.RepartosServicio(_caso),
        })
        {
            tarjeta.Dock = DockStyle.Fill;
            tarjeta.Margin = Padding.Empty;
            filas.Controls.Add(tarjeta);
        }
        return filas;
    }

    private Control Parametros()
    {
        var contenedor = new Panel { AutoScroll = true, BackColor = Tema.Fondo };
        var editor = EditoresCaso.Parametros(_caso);
        editor.Dock = DockStyle.Top;
        editor.Height = editor.AltoSugerido;
        contenedor.Controls.Add(editor);
        return contenedor;
    }
}
