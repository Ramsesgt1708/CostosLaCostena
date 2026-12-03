using CostosLaCostena.Datos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;
using CostosLaCostena.UI.Modulos;

namespace CostosLaCostena.UI;

/// <summary>Ventana principal: menú de módulos a la izquierda y el módulo activo a la derecha.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class MainForm : Form
{
    private static readonly Font FuenteMarca = new("Segoe UI Semibold", 13.5f);

    private sealed record Modulo(string Menu, string Icono, string Titulo, string Descripcion, Func<Control> Crear);

    private readonly CasoCostos _caso;
    private readonly List<Modulo> _modulos;
    private readonly List<BotonMenu> _botones = [];
    private readonly Label _titulo = new();
    private readonly Label _descripcion = new();
    private readonly Panel _contenido = new();
    private Pastilla? _pastillaPeriodo;
    private Pastilla? _pastillaMetodo;
    private int _actual;

    // Menú lateral y encabezado adaptables al tamaño de la ventana.
    private static readonly int AnchoMenu = Tema.Px(264);
    private static readonly int AnchoMenuCompacto = Tema.Px(76);
    /// <summary>Por debajo de este ancho de ventana el menú muestra solo íconos.</summary>
    private static readonly int AnchoParaMenuCompleto = Tema.Px(1180);
    private readonly Panel _menu = new();
    private readonly FlowLayoutPanel _listaMenu = new();
    private readonly Panel _marca = new();
    private readonly Label _pie = new();
    private readonly Label _etiquetaCalculos = new();
    private readonly ToolTip _ayuda = new();
    private readonly Panel _encabezado = new();
    private readonly FlowLayoutPanel _pastillas = new();
    private bool _compacto;

    public MainForm(CasoCostos caso)
    {
        _caso = caso;
        // Íconos: fuente Segoe MDL2 Assets (incluida en Windows 10 y 11).
        _modulos =
        [
            new("Inicio", "", "Sistema de Costos por Órdenes de Producción",
                $"{caso.Empresa} · {caso.Producto}",
                () => new InicioModulo(_caso, () => Navegar(1))),

            new("Datos del caso", "", "Datos del caso",
                "Información capturada del proyecto que alimenta todos los cálculos.",
                () => new DatosCasoModulo(_caso)),

            new("Tarjetas de almacén", "", "1. Valuación de materias primas",
                "Tarjetas de almacén de zanahoria y papa con PEPS, UEPS y promedio ponderado móvil.",
                () => new TarjetasAlmacenModulo(_caso)),

            new("Nómina y MOD", "", "2. Nómina y mano de obra directa",
                "Nómina de planta, sueldos por centro de costos y MOD por orden con base en horas-hombre.",
                () => new NominaModulo(_caso)),

            new("Prorrateos", "", "3. Prorrateo de cargos indirectos",
                "Distribución de los cargos indirectos a departamentos y órdenes.",
                () => new ProrrateosModulo(_caso)),

            new("Costo de producción", "", "4. Costo total de producción",
                "Hoja de costos por orden: materia prima directa + mano de obra directa + cargos indirectos.",
                () => new CostoProduccionModulo(_caso)),

            new("Costo unitario", "", "5. Costo unitario por orden",
                "Costo unitario de producción y precio de venta de las órdenes terminadas.",
                () => new CostoUnitarioModulo(_caso)),

            new("Estado de resultados", "", "6. Estado de resultados",
                "Estado de costos de producción y de lo vendido, y estado de resultados del periodo.",
                () => new EstadoResultadosModulo(_caso)),
        ];

        Text = "Sistema de Costos por Órdenes de Producción";
        BackColor = Tema.Fondo;
        Font = Tema.Normal;

        // Abre maximizada; al restaurarla queda de un tamaño que cabe en la pantalla.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(Math.Min(Tema.Px(1320), area.Width - Tema.Px(40)), Math.Min(Tema.Px(860), area.Height - Tema.Px(40)));
        MinimumSize = new Size(Math.Min(Tema.Px(760), area.Width), Math.Min(Tema.Px(520), area.Height));
        WindowState = FormWindowState.Maximized;

        Controls.Add(CrearContenido());
        Controls.Add(CrearEncabezado());
        Controls.Add(CrearMenu());

        Navegar(0);
        AjustarDisposicion();
        // Lo que se muestra en el encabezado también sigue a los datos.
        _caso.Cambio += (_, _) => ActualizarEncabezado();
    }

    private void ActualizarEncabezado()
    {
        if (_pastillaPeriodo is null || _pastillaMetodo is null) return;
        _pastillaPeriodo.Text = $"Periodo: {_caso.InicioPeriodo.ToString("MMMM yyyy", Tema.Cultura)}";
        _pastillaMetodo.Text = $"Valuación: {_caso.MetodoParaOrdenes.Nombre()}";
        if (_actual == 0) _descripcion.Text = $"{_caso.Empresa} · {_caso.Producto}";
    }

    /// <summary>Vuelve a cargar los datos originales del proyecto, descartando los cambios.</summary>
    private void Restaurar()
    {
        var respuesta = MessageBox.Show(this,
            "Se descartarán todos los cambios y se cargarán de nuevo los datos originales del proyecto.\n\n¿Deseas continuar?",
            "Restaurar datos del proyecto", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (respuesta != DialogResult.Yes) return;
        _caso.RestaurarDe(CasoLaCostena.Crear());
        Navegar(_actual);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        // Fuera del acomodo en curso: cambiar el ancho del menú dentro de él no reacomoda el encabezado.
        if (IsHandleCreated) BeginInvoke(AjustarDisposicion);
        else AjustarDisposicion();
    }

    /// <summary>Acomoda el menú y el encabezado según el ancho disponible.</summary>
    private void AjustarDisposicion()
    {
        if (IsDisposed || _listaMenu.Controls.Count == 0 || WindowState == FormWindowState.Minimized) return;

        bool compacto = ClientSize.Width < AnchoParaMenuCompleto;
        if (compacto != _compacto)
        {
            _compacto = compacto;
            SuspendLayout();
            _menu.Width = compacto ? AnchoMenuCompacto : AnchoMenu;
            _listaMenu.Padding = compacto ? Tema.Margen(8, 6, 8, 8) : Tema.Margen(14, 6, 14, 8);
            _pie.Visible = !compacto;
            _etiquetaCalculos.Text = compacto ? "" : "CÁLCULOS";
            _etiquetaCalculos.Height = compacto ? Tema.Px(14) : Tema.Px(34);
            _marca.Height = compacto ? Tema.Px(84) : Tema.Px(108);
            foreach (var boton in _botones)
            {
                boton.Compacto = compacto;
                _ayuda.SetToolTip(boton, compacto ? boton.Text : null);
            }
            _marca.Invalidate();
            ResumeLayout(true);
        }
        AjustarAnchoBotones();
        AjustarPastillas();
    }

    /// <summary>Si no hay espacio para el título, se ocultan las pastillas de periodo y método.</summary>
    private void AjustarPastillas()
    {
        if (_pastillaPeriodo is not null && _pastillaMetodo is not null)
        {
            int disponible = _encabezado.ClientSize.Width - _encabezado.Padding.Horizontal;
            int pastillas = _pastillaPeriodo.Width + _pastillaMetodo.Width + Tema.Px(22);
            int restaurar = _pastillas.Controls[^1].Width + Tema.Px(12);
            bool caben = disponible - restaurar - pastillas >= Tema.Px(440);
            _pastillaPeriodo.Visible = caben;
            _pastillaMetodo.Visible = caben;
        }
    }

    /// <summary>Los botones del menú ocupan todo el ancho (menos la barra de desplazamiento si aparece).</summary>
    private void AjustarAnchoBotones()
    {
        int ancho = _listaMenu.ClientSize.Width - _listaMenu.Padding.Horizontal;
        if (ancho <= 0) return;
        foreach (Control c in _listaMenu.Controls)
            if (c.Width != ancho) c.Width = ancho;
    }

    private Control CrearMenu()
    {
        _menu.Dock = DockStyle.Left;
        _menu.Width = AnchoMenu;
        _menu.BackColor = Tema.Primario;

        _listaMenu.Dock = DockStyle.Fill;
        _listaMenu.FlowDirection = FlowDirection.TopDown;
        _listaMenu.WrapContents = false;
        _listaMenu.AutoScroll = true;  // si la ventana es baja, el menú se desplaza en lugar de cortarse
        _listaMenu.Padding = Tema.Margen(14, 6, 14, 8);
        _listaMenu.BackColor = Tema.Primario;
        _listaMenu.ClientSizeChanged += (_, _) => AjustarAnchoBotones();

        for (int i = 0; i < _modulos.Count; i++)
        {
            int indice = i;
            var boton = new BotonMenu(_modulos[i].Menu, _modulos[i].Icono) { Width = Tema.Px(236) };
            boton.Click += (_, _) => Navegar(indice);
            _botones.Add(boton);
            _listaMenu.Controls.Add(boton);

            if (i == 1)
            {
                _etiquetaCalculos.Text = "CÁLCULOS";
                _etiquetaCalculos.Width = Tema.Px(236);
                _etiquetaCalculos.Height = Tema.Px(34);
                _etiquetaCalculos.TextAlign = ContentAlignment.BottomLeft;
                _etiquetaCalculos.Padding = Tema.Margen(14, 0, 0, 6);
                _etiquetaCalculos.ForeColor = Color.FromArgb(130, 168, 192);
                _etiquetaCalculos.Font = Tema.Etiqueta;
                _listaMenu.Controls.Add(_etiquetaCalculos);
            }
        }

        _marca.Dock = DockStyle.Top;
        _marca.Height = Tema.Px(108);
        _marca.BackColor = Tema.Primario;
        _marca.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // Logotipo: un círculo con los colores de la zanahoria y la papa.
            int d = Tema.Px(40);
            int x = _compacto ? (_marca.Width - d) / 2 : Tema.Px(26);
            int y = Tema.Px(_compacto ? 22 : 30);
            using (var a = new SolidBrush(Tema.Durazno)) g.FillPie(a, x, y, d, d, 90, 180);
            using (var b = new SolidBrush(Tema.Amarillo)) g.FillPie(b, x, y, d, d, 270, 180);
            using (var c = new SolidBrush(Tema.Primario)) g.FillEllipse(c, x + d / 4, y + d / 4, d / 2, d / 2);
            if (!_compacto)
            {
                int texto = x + d + Tema.Px(10);
                var bandera = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
                TextRenderer.DrawText(g, "Costos por Órdenes", FuenteMarca,
                    new Rectangle(texto, y - Tema.Px(4), _marca.Width - texto - Tema.Px(12), FuenteMarca.Height), Color.White, bandera);
                TextRenderer.DrawText(g, _caso.Producto, Tema.Pequena,
                    new Rectangle(texto + Tema.Px(2), y + Tema.Px(25), _marca.Width - texto - Tema.Px(14), Tema.Pequena.Height), Tema.TextoMenu, bandera);
            }
            using var linea = new Pen(Color.FromArgb(40, Color.White));
            int margen = Tema.Px(_compacto ? 12 : 24);
            g.DrawLine(linea, margen, _marca.Height - 1, _marca.Width - margen, _marca.Height - 1);
        };
        _marca.Resize += (_, _) => _marca.Invalidate();

        _pie.Text = $"{_caso.Escuela}\nSecuencia {_caso.Secuencia}";
        _pie.Dock = DockStyle.Bottom;
        _pie.Height = Tema.Pequena.Height * 2 + Tema.Px(22);
        _pie.Padding = Tema.Margen(26, 0, 12, 14);
        _pie.ForeColor = Color.FromArgb(130, 168, 192);
        _pie.Font = Tema.Pequena;
        _pie.TextAlign = ContentAlignment.BottomLeft;
        _pie.AutoEllipsis = true;

        _menu.Controls.Add(_listaMenu);
        _menu.Controls.Add(_pie);
        _menu.Controls.Add(_marca);
        return _menu;
    }

    private Control CrearEncabezado()
    {
        // Alto según las fuentes, para que el título no se corte con ninguna escala de pantalla.
        _titulo.Height = Tema.Titulo.Height + Tema.Px(6);
        _descripcion.Height = Tema.Subtitulo.Height + Tema.Px(6);

        _encabezado.Dock = DockStyle.Top;
        _encabezado.Height = Tema.Px(18) + _titulo.Height + _descripcion.Height + Tema.Px(10);
        _encabezado.BackColor = Tema.Superficie;
        _encabezado.Padding = Tema.Margen(32, 18, 32, 1);
        _encabezado.Paint += (_, e) =>
        {
            using var linea = new Pen(Tema.Borde);
            e.Graphics.DrawLine(linea, 0, _encabezado.Height - 1, _encabezado.Width, _encabezado.Height - 1);
        };
        _encabezado.Resize += (_, _) => AjustarPastillas();

        _pastillas.Dock = DockStyle.Right;
        _pastillas.AutoSize = true;
        _pastillas.WrapContents = false;
        _pastillas.Padding = new Padding(Tema.Px(12), Math.Max(0, (_titulo.Height - Tema.Px(32)) / 2), 0, 0);
        _pastillas.BackColor = Tema.Superficie;
        _pastillaPeriodo = new Pastilla("", Tema.CelesteClaro, Tema.Primario) { Margin = Tema.Margen(0, 0, 8, 0) };
        _pastillaMetodo = new Pastilla("", Color.FromArgb(250, 232, 230), Tema.Guinda) { Margin = Tema.Margen(0, 0, 14, 0) };
        var restaurar = new BotonAccion("↺  Restaurar datos") { Margin = Padding.Empty };
        restaurar.Click += (_, _) => Restaurar();
        _pastillas.Controls.Add(_pastillaPeriodo);
        _pastillas.Controls.Add(_pastillaMetodo);
        _pastillas.Controls.Add(restaurar);
        ActualizarEncabezado();

        _descripcion.Dock = DockStyle.Top;
        _descripcion.Font = Tema.Subtitulo;
        _descripcion.ForeColor = Tema.TextoSecundario;
        _descripcion.AutoEllipsis = true;

        _titulo.Dock = DockStyle.Top;
        _titulo.Font = Tema.Titulo;
        _titulo.ForeColor = Tema.Primario;
        _titulo.AutoEllipsis = true;

        _encabezado.Controls.Add(_descripcion);
        _encabezado.Controls.Add(_titulo);
        _encabezado.Controls.Add(_pastillas);
        return _encabezado;
    }

    private Control CrearContenido()
    {
        _contenido.Dock = DockStyle.Fill;
        _contenido.Padding = Tema.Margen(24, 18, 24, 12);
        _contenido.BackColor = Tema.Fondo;
        return _contenido;
    }

    private void Navegar(int indice)
    {
        var modulo = _modulos[indice];
        _actual = indice;

        for (int i = 0; i < _botones.Count; i++)
            _botones[i].Activo = i == indice;

        _titulo.Text = modulo.Titulo;
        _descripcion.Text = modulo.Descripcion;

        SuspendLayout();
        foreach (Control anterior in _contenido.Controls) anterior.Dispose();
        _contenido.Controls.Clear();
        var control = modulo.Crear();
        control.Dock = DockStyle.Fill;
        _contenido.Controls.Add(control);
        ResumeLayout();
    }
}
