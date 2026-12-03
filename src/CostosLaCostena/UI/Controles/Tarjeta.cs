using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace CostosLaCostena.UI.Controles;

/// <summary>Panel blanco con esquinas redondeadas y sombra suave.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public class Tarjeta : Panel
{
    /// <summary>Alto de la sombra, ya escalado a la pantalla.</summary>
    public static readonly int Sombra = Tema.Px(5);
    private static readonly int Radio = Tema.Px(12);
    private readonly int _separacion;

    /// <summary>Separación con que se creó la tarjeta, en píxeles a 100 % (sin escalar).</summary>
    protected int SeparacionBase { get; }

    /// <param name="separacion">Espacio libre debajo de la tarjeta (cuando se apilan con Dock = Top), en píxeles a 100 %.</param>
    public Tarjeta(int separacion = 0)
    {
        SeparacionBase = separacion;
        _separacion = Tema.Px(separacion);
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Tema.Superficie;
        Padding = new Padding(Tema.Px(20), Tema.Px(16), Tema.Px(20), Tema.Px(16) + Sombra + _separacion);
    }

    /// <summary>
    /// Alto total que necesita una tarjeta para mostrar contenido de cierto alto.
    /// <paramref name="altoContenido"/> va en píxeles reales; <paramref name="separacion"/>, a 100 % (como en el constructor).
    /// </summary>
    public static int AltoPara(int altoContenido, bool conTitulo, int separacion = 0) =>
        Tema.Px(16) + (conTitulo ? TituloSeccion.Alto : 0) + altoContenido + Tema.Px(16) + Sombra + Tema.Px(separacion);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Tema.Fondo);

        var cuerpo = new RectangleF(1, 1, Width - 3, Height - Sombra - _separacion - 2);
        for (int i = Sombra; i >= 1; i--)
        {
            using var sombra = Tema.Redondeado(new RectangleF(cuerpo.X, cuerpo.Y + i, cuerpo.Width, cuerpo.Height), Radio);
            using var brocha = new SolidBrush(Color.FromArgb(7, Tema.Primario));
            g.FillPath(brocha, sombra);
        }

        using var ruta = Tema.Redondeado(cuerpo, Radio);
        using var relleno = new SolidBrush(Tema.Superficie);
        using var borde = new Pen(Tema.Borde);
        g.FillPath(relleno, ruta);
        g.DrawPath(borde, ruta);
    }
}

/// <summary>Título de sección con una pastilla roja a la izquierda, como los encabezados del documento.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class TituloSeccion : Label
{
    public static readonly int Alto = Tema.Px(38);

    public TituloSeccion(string texto, Color? acento = null)
    {
        Text = texto;
        Dock = DockStyle.Top;
        Height = Alto;
        Font = Tema.Seccion;
        ForeColor = Tema.Primario;
        Padding = Tema.Margen(14, 0, 0, 8);
        TextAlign = ContentAlignment.TopLeft;
        Acento = acento ?? Tema.Rojo;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Acento { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var ruta = Tema.Redondeado(new RectangleF(0, Tema.Px(3f), Tema.Px(4f), Tema.Px(18f)), Tema.Px(2f));
        using var brocha = new SolidBrush(Acento);
        e.Graphics.FillPath(brocha, ruta);
    }
}
