using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace CostosLaCostena.UI.Controles;

/// <summary>
/// Botón tipo pastilla para elegir una opción. Los botones con el mismo contenedor
/// se excluyen entre sí (al marcar uno se desmarcan los demás).
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class BotonSegmento : Control
{
    private bool _marcado;
    private bool _encima;
    private readonly Color? _punto;

    public event EventHandler? AlMarcar;

    public BotonSegmento(string texto, Color? punto = null)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = texto;
        _punto = punto;
        Font = Tema.Negrita;
        Cursor = Cursors.Hand;
        Height = Tema.Px(36);
        Margin = Tema.Margen(0, 0, 8, 8);  // también abajo, por si la barra pasa a dos líneas
        Width = TextRenderer.MeasureText(texto, Tema.Negrita).Width + Tema.Px(punto is null ? 36 : 52);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Marcado
    {
        get => _marcado;
        set
        {
            if (_marcado == value) return;
            _marcado = value;
            if (value && Parent is not null)
            {
                foreach (var otro in Parent.Controls.OfType<BotonSegmento>().Where(b => b != this))
                    otro.Marcado = false;
            }
            Invalidate();
            if (value) AlMarcar?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Marcado = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _encima = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Tema.Fondo);

        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var ruta = Tema.Redondeado(r, Height / 2f);
        Color relleno = _marcado ? Tema.Primario : _encima ? Tema.CelesteClaro : Tema.Superficie;
        using (var brocha = new SolidBrush(relleno)) g.FillPath(brocha, ruta);
        if (!_marcado)
        {
            using var borde = new Pen(Tema.Borde);
            g.DrawPath(borde, ruta);
        }

        int x = Tema.Px(18);
        if (_punto is { } color)
        {
            using var brocha = new SolidBrush(color);
            float d = Tema.Px(10f);
            g.FillEllipse(brocha, x, Height / 2f - d / 2, d, d);
            x += Tema.Px(16);
        }
        var texto = new Rectangle(x, 0, Width - x - Tema.Px(14), Height);
        TextRenderer.DrawText(g, Text, Font, texto, _marcado ? Color.White : Tema.TextoPrincipal,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}

/// <summary>Opción del menú lateral, con ícono (Segoe MDL2 Assets) y barra de color cuando está activa.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class BotonMenu : Control
{
    private bool _activo;
    private bool _encima;
    private readonly string _icono;
    private bool _compacto;

    public BotonMenu(string texto, string icono)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = texto;
        _icono = icono;
        Cursor = Cursors.Hand;
        Height = Tema.Px(42);
        Margin = Tema.Margen(0, 0, 0, 4);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Activo
    {
        get => _activo;
        set { _activo = value; Invalidate(); }
    }

    /// <summary>Solo el ícono (menú contraído en ventanas angostas).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Compacto
    {
        get => _compacto;
        set { _compacto = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { _encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _encima = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Tema.Primario);

        if (_activo || _encima)
        {
            using var ruta = Tema.Redondeado(new RectangleF(0, 0, Width - 1, Height - 1), Tema.Px(10f));
            using var brocha = new SolidBrush(Color.FromArgb(_activo ? 38 : 18, Color.White));
            g.FillPath(brocha, ruta);
        }
        if (_activo)
        {
            using var barra = Tema.Redondeado(new RectangleF(0, Tema.Px(10f), Tema.Px(4f), Height - Tema.Px(20f)), Tema.Px(2f));
            using var brocha = new SolidBrush(Tema.Durazno);
            g.FillPath(brocha, barra);
        }

        Color color = _activo ? Color.White : Tema.TextoMenu;
        var zonaIcono = _compacto ? new Rectangle(0, 0, Width, Height) : new Rectangle(Tema.Px(14), 0, Tema.Px(28), Height);
        TextRenderer.DrawText(g, _icono, Tema.Iconos, zonaIcono, color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        if (_compacto) return;
        TextRenderer.DrawText(g, Text, _activo ? Tema.Negrita : Tema.Normal, new Rectangle(Tema.Px(50), 0, Width - Tema.Px(54), Height), color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Botón de acción con contorno (por ejemplo «Agregar renglón» o «Restaurar datos»).</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class BotonAccion : Control
{
    private bool _encima;
    private readonly Color _color;

    public BotonAccion(string texto, Color? color = null)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = texto;
        _color = color ?? Tema.Primario;
        Font = Tema.Negrita;
        Cursor = Cursors.Hand;
        Size = new Size(TextRenderer.MeasureText(texto, Tema.Negrita).Width + Tema.Px(32), Tema.Px(32));
        Margin = Tema.Margen(0, 0, 8, 0);
    }

    protected override void OnMouseEnter(EventArgs e) { _encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _encima = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Tema.Superficie);
        using var ruta = Tema.Redondeado(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Height / 2f);
        if (_encima)
        {
            using var relleno = new SolidBrush(Color.FromArgb(22, _color));
            g.FillPath(relleno, ruta);
        }
        using var borde = new Pen(Color.FromArgb(150, _color));
        g.DrawPath(borde, ruta);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, _color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }
}

/// <summary>Etiqueta en forma de pastilla (por ejemplo, el periodo en el encabezado).</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class Pastilla : Control
{
    private readonly Color _fondo;
    private readonly Color _texto;

    public Pastilla(string texto, Color fondo, Color colorTexto)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = texto;
        _fondo = fondo;
        _texto = colorTexto;
        Font = Tema.Negrita;
        Size = new Size(TextRenderer.MeasureText(texto, Tema.Negrita).Width + Tema.Px(28), Tema.Px(30));
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Width = TextRenderer.MeasureText(Text, Tema.Negrita).Width + Tema.Px(28);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Tema.Superficie);
        using var ruta = Tema.Redondeado(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f);
        using var brocha = new SolidBrush(_fondo);
        g.FillPath(brocha, ruta);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, _texto,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }
}
