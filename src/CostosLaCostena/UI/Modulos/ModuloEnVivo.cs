using System.Drawing.Drawing2D;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Cifra clave que se muestra arriba del módulo y cambia al instante con los datos.</summary>
public sealed record Indicador(string Titulo, string Valor, Color? Color = null);

/// <summary>
/// Base de los módulos de cálculo. Arriba muestra indicadores que se actualizan en vivo;
/// debajo, los resultados (que se vuelven a construir con cada cambio) y al final los datos
/// editables del módulo, que se conservan para no perder lo que se está escribiendo.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public abstract class ModuloEnVivo : UserControl
{
    protected static readonly int AltoFila = Tablas.AltoFila;
    private const int Separacion = 14;  // a 100 %; Tarjeta la escala

    /// <summary>Ancho mínimo del contenido; por debajo aparece la barra horizontal.</summary>
    public static readonly int AnchoMinimo = Tema.Px(820);

    protected readonly CasoCostos Caso;
    private readonly Panel _panel = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Tema.Fondo };
    private readonly FlowLayoutPanel _indicadores = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,  // si no caben en una línea, pasan a la siguiente
        BackColor = Tema.Fondo,
        Padding = Tema.Margen(0, 0, 0, 4),
    };
    private readonly List<Control> _editores = [];

    protected ModuloEnVivo(CasoCostos caso)
    {
        Caso = caso;
        BackColor = Tema.Fondo;
        // En ventanas angostas aparece desplazamiento horizontal en lugar de aplastar las tablas.
        _panel.AutoScrollMinSize = new Size(AnchoMinimo, 0);
        Controls.Add(_panel);
        Controls.Add(_indicadores);
    }

    /// <summary>Se llama al final del constructor de cada módulo.</summary>
    protected void Iniciar()
    {
        var titulo = new Label
        {
            Text = "DATOS DE ESTE MÓDULO · las celdas en amarillo claro se pueden editar y todo se recalcula al instante",
            Dock = DockStyle.Top,
            Height = Tema.Px(34),
            Font = Tema.Etiqueta,
            ForeColor = Tema.TextoSecundario,
            TextAlign = ContentAlignment.BottomLeft,
            Padding = Tema.Margen(4, 0, 0, 8),
        };
        _editores.Add(titulo);
        foreach (var editor in CrearEditores())
        {
            editor.Dock = DockStyle.Top;
            switch (editor)
            {
                case EditorParametros p:
                    p.Height = p.AltoSugerido;
                    break;
                case IEditorTabla t:
                    t.Tabla.ScrollBars = ScrollBars.None;
                    t.Tabla.MouseWheel += DesplazarContenedor;
                    t.AjustarAlto = true;
                    editor.Height = t.AltoSugerido;
                    break;
            }
            _editores.Add(editor);
        }

        Mostrar();
        Caso.Cambio += AlCambiar;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Caso.Cambio -= AlCambiar;
        base.Dispose(disposing);
    }

    /// <summary>Editores de los datos que usa el módulo (se crean una sola vez).</summary>
    protected abstract IEnumerable<Control> CrearEditores();

    /// <summary>Calcula y devuelve los bloques de resultados, de arriba hacia abajo.</summary>
    protected abstract IEnumerable<Control> CrearResultados();

    /// <summary>Cifras clave del módulo.</summary>
    protected abstract IEnumerable<Indicador> CrearIndicadores();

    private void AlCambiar(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        foreach (var editor in _editores.OfType<IRefrescable>()) editor.Refrescar();
        Mostrar();
    }

    private void Mostrar()
    {
        var desplazamiento = _panel.AutoScrollPosition;
        _panel.SuspendLayout();
        foreach (Control c in _panel.Controls.Cast<Control>().ToList())
        {
            if (_editores.Contains(c)) continue;
            _panel.Controls.Remove(c);
            c.Dispose();
        }

        List<Control> bloques;
        List<Indicador> indicadores;
        try
        {
            bloques = CrearResultados().ToList();
            indicadores = CrearIndicadores().ToList();
        }
        catch (InvalidOperationException ex)
        {
            bloques = [Aviso("No se pudo calcular con los datos actuales:\n" + ex.Message, error: true)];
            indicadores = [];
        }

        // Con Dock = Top el último control del panel queda arriba: primero los editores (abajo)…
        for (int i = _editores.Count - 1; i >= 0; i--)
        {
            if (_editores[i].Parent != _panel) _panel.Controls.Add(_editores[i]);
            _panel.Controls.SetChildIndex(_editores[i], _panel.Controls.Count - 1);
        }
        // …y encima los resultados.
        for (int i = bloques.Count - 1; i >= 0; i--)
        {
            bloques[i].Dock = DockStyle.Top;
            _panel.Controls.Add(bloques[i]);
        }

        _panel.ResumeLayout();
        _panel.AutoScrollPosition = new Point(-desplazamiento.X, -desplazamiento.Y);
        MostrarIndicadores(indicadores);
    }

    private void MostrarIndicadores(List<Indicador> indicadores)
    {
        _indicadores.SuspendLayout();
        foreach (Control c in _indicadores.Controls.Cast<Control>().ToList()) c.Dispose();
        _indicadores.Controls.Clear();
        foreach (var indicador in indicadores) _indicadores.Controls.Add(new TarjetaIndicador(indicador));
        _indicadores.ResumeLayout();
    }

    // ---------- Ayudas para construir los resultados ----------

    /// <summary>Tarjeta con título y una tabla de alto exacto (sin barra de desplazamiento propia).</summary>
    protected Tarjeta Bloque(string titulo, DataGridView tabla, int? filas = null, Color? acento = null)
    {
        int alto = tabla.ColumnHeadersHeight + (filas ?? tabla.Rows.Count) * AltoFila + Tema.Px(2);
        tabla.ScrollBars = ScrollBars.None;
        tabla.MouseWheel += DesplazarContenedor;
        var tarjeta = Tablas.ConTitulo(titulo, tabla, Separacion, acento);
        tarjeta.Dock = DockStyle.Top;
        tarjeta.Height = Tarjeta.AltoPara(alto, conTitulo: true, Separacion);
        return tarjeta;
    }

    /// <summary>Dos bloques lado a lado con el mismo alto.</summary>
    protected static Control DosColumnas(Control izquierda, Control derecha, float pesoIzquierda = 50)
    {
        int alto = Math.Max(izquierda.Height, derecha.Height);
        izquierda.Dock = DockStyle.Fill;
        derecha.Dock = DockStyle.Fill;
        izquierda.Margin = Tema.Margen(0, 0, 8, 0);
        derecha.Margin = Tema.Margen(8, 0, 0, 0);
        var columnas = new TableLayoutPanel { Dock = DockStyle.Top, Height = alto, ColumnCount = 2, BackColor = Tema.Fondo };
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, pesoIzquierda));
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - pesoIzquierda));
        columnas.Controls.Add(izquierda, 0, 0);
        columnas.Controls.Add(derecha, 1, 0);
        return columnas;
    }

    /// <summary>Tarjeta con renglones de texto, por ejemplo los cálculos de los coeficientes.</summary>
    protected Tarjeta Calculos(string titulo, IEnumerable<string> renglones)
    {
        var lista = renglones.ToList();
        var texto = new Label
        {
            Text = string.Join("\n", lista),
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
            Padding = Tema.Margen(14, 0, 0, 0),
        };
        var tarjeta = Tablas.ConTitulo(titulo, texto, Separacion);
        tarjeta.Dock = DockStyle.Top;
        tarjeta.Height = Tarjeta.AltoPara(lista.Count * Tema.Normal.Height + Tema.Px(8), conTitulo: true, Separacion);
        return tarjeta;
    }

    /// <summary>Recuadro de advertencias (por ejemplo una base que suma cero). Devuelve null si no hay.</summary>
    protected static Control? Advertencias(IEnumerable<string> advertencias)
    {
        var lista = advertencias.Distinct().ToList();
        return lista.Count == 0 ? null : Aviso("Revisa los datos:\n• " + string.Join("\n• ", lista), error: false);
    }

    protected static Control Aviso(string texto, bool error)
    {
        int renglones = texto.Count(c => c == '\n') + 1;
        var contenedor = new Panel { Dock = DockStyle.Top, Height = renglones * (Tema.Negrita.Height + Tema.Px(4)) + Tema.Px(30), BackColor = Tema.Fondo, Padding = Tema.Margen(0, 0, 0, 12) };
        var aviso = new Label
        {
            Text = texto,
            Dock = DockStyle.Fill,
            Font = Tema.Negrita,
            ForeColor = error ? Tema.Rojo : Color.FromArgb(138, 90, 0),
            BackColor = error ? Color.FromArgb(253, 232, 232) : Color.FromArgb(255, 244, 214),
            Padding = Tema.Margen(14, 8, 14, 8),
        };
        contenedor.Controls.Add(aviso);
        return contenedor;
    }

    /// <summary>Las columnas de números toman el ancho de su contenido; las indicadas llenan el resto.</summary>
    protected static void AjustarColumnas(DataGridView tabla, params int[] columnasRelleno)
    {
        foreach (DataGridViewColumn columna in tabla.Columns)
        {
            if (columnasRelleno.Contains(columna.Index)) columna.MinimumWidth = Tema.Px(110);
            else columna.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        }
    }

    /// <summary>La rueda del mouse sobre una tabla desplaza todo el módulo.</summary>
    protected void DesplazarContenedor(object? sender, MouseEventArgs e)
    {
        if (e is HandledMouseEventArgs h) h.Handled = true;
        int y = -_panel.AutoScrollPosition.Y - e.Delta;
        _panel.AutoScrollPosition = new Point(-_panel.AutoScrollPosition.X, Math.Max(0, y));
    }

    protected static string Parentesis(decimal valor) => valor < 0 ? $"({Tema.Dinero(-valor)})" : Tema.Dinero(valor);

    /// <summary>Tarjeta pequeña con una cifra clave.</summary>
    private sealed class TarjetaIndicador : Control
    {
        private readonly Indicador _indicador;

        public TarjetaIndicador(Indicador indicador)
        {
            _indicador = indicador;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            int ancho = Math.Max(TextRenderer.MeasureText(indicador.Titulo, Tema.Pequena).Width,
                                 TextRenderer.MeasureText(indicador.Valor, FuenteValor).Width);
            Size = new Size(Math.Max(Tema.Px(150), ancho + Tema.Px(34)), Tema.Px(72));
            Margin = Tema.Margen(0, 0, 12, 10);
        }

        private static readonly Font FuenteValor = new("Segoe UI Semibold", 15f);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Tema.Fondo);
            using (var ruta = Tema.Redondeado(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Tema.Px(10f)))
            using (var fondo = new SolidBrush(Tema.Superficie))
            using (var borde = new Pen(Tema.Borde))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }
            var color = _indicador.Color ?? Tema.Primario;
            using (var barra = Tema.Redondeado(new RectangleF(0.5f, Tema.Px(12f), Tema.Px(4f), Height - Tema.Px(24f)), Tema.Px(2f)))
            using (var brocha = new SolidBrush(color))
                g.FillPath(brocha, barra);
            TextRenderer.DrawText(g, _indicador.Titulo, Tema.Pequena, Tema.Punto(16, 11), Tema.TextoSecundario);
            TextRenderer.DrawText(g, _indicador.Valor, FuenteValor, Tema.Punto(14, 32), color);
        }
    }
}
