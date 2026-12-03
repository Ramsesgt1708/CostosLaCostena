using CostosLaCostena.Datos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;
using CostosLaCostena.UI.Modulos;

namespace CostosLaCostena.UI;

/// <summary>Ventana principal: menú de módulos a la izquierda y el módulo activo a la derecha.</summary>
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
                () => new PendienteModulo(
                    "Nómina general de planta: percepciones, deducciones y neto a pagar.",
                    "Sueldos y salarios por centro de costos (MOD y MOI).",
                    "Cuota por hora-hombre de cada departamento productivo y MOD por orden.")),

            new("Prorrateos", "", "3. Prorrateo de cargos indirectos",
                "Distribución de los cargos indirectos a departamentos y órdenes.",
                () => new PendienteModulo(
                    "Prorrateo primario: MOI, renta, luz y mantenimiento por departamento.",
                    "Prorrateo secundario: reparto de Almacén y Servicios Generales.",
                    "Prorrateo final: cargos indirectos por orden con base en horas-hombre.")),

            new("Costo de producción", "", "4. Costo total de producción",
                "Hoja de costos por orden: materia prima directa + mano de obra directa + cargos indirectos.",
                () => new PendienteModulo(
                    "Materia prima directa por orden (según el método de valuación).",
                    "MOD y cargos indirectos por orden.",
                    "Total procesado por orden y del periodo.")),

            new("Costo unitario", "", "5. Costo unitario por orden",
                "Costo unitario de producción y precio de venta de las órdenes terminadas.",
                () => new PendienteModulo(
                    "C.U.P. de cada orden terminada.",
                    "Precio de venta con el margen de utilidad.",
                    "Inventario final de producción en proceso.")),

            new("Estado de resultados", "", "6. Estado de resultados",
                "Resultado del periodo a partir del costo de lo vendido.",
                () => new PendienteModulo(
                    "Ventas netas, costo de lo vendido y utilidad bruta.",
                    "Gastos de operación y utilidad de operación.",
                    "ISR, PTU y utilidad neta del ejercicio.")),
        ];

        Text = "Sistema de Costos por Órdenes de Producción";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1320, 860);
        MinimumSize = new Size(1100, 680);
        BackColor = Tema.Fondo;
        Font = Tema.Normal;

        Controls.Add(CrearContenido());
        Controls.Add(CrearEncabezado());
        Controls.Add(CrearMenu());

        Navegar(0);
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

    private Control CrearMenu()
    {
        var menu = new Panel { Dock = DockStyle.Left, Width = 264, BackColor = Tema.Primario };

        var botones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 6, 14, 8),
            BackColor = Tema.Primario,
        };

        for (int i = 0; i < _modulos.Count; i++)
        {
            int indice = i;
            var boton = new BotonMenu(_modulos[i].Menu, _modulos[i].Icono) { Width = 236 };
            boton.Click += (_, _) => Navegar(indice);
            _botones.Add(boton);
            botones.Controls.Add(boton);

            if (i == 1)
            {
                botones.Controls.Add(new Label
                {
                    Text = "CÁLCULOS",
                    Width = 236,
                    Height = 34,
                    TextAlign = ContentAlignment.BottomLeft,
                    Padding = new Padding(14, 0, 0, 6),
                    ForeColor = Color.FromArgb(130, 168, 192),
                    Font = new Font("Segoe UI Semibold", 8.5f),
                });
            }
        }

        var marca = new Panel { Dock = DockStyle.Top, Height = 108, BackColor = Tema.Primario };
        marca.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // Logotipo: un círculo con los colores de la zanahoria y la papa.
            using (var a = new SolidBrush(Tema.Durazno)) g.FillPie(a, 26, 30, 40, 40, 90, 180);
            using (var b = new SolidBrush(Tema.Amarillo)) g.FillPie(b, 26, 30, 40, 40, 270, 180);
            using (var c = new SolidBrush(Tema.Primario)) g.FillEllipse(c, 36, 40, 20, 20);
            TextRenderer.DrawText(g, "Costos por Órdenes", FuenteMarca, new Point(76, 28), Color.White);
            TextRenderer.DrawText(g, _caso.Producto, Tema.Pequena, new Point(78, 55), Tema.TextoMenu);
            using var linea = new Pen(Color.FromArgb(40, Color.White));
            g.DrawLine(linea, 24, marca.Height - 1, marca.Width - 24, marca.Height - 1);
        };

        var pie = new Label
        {
            Text = $"{_caso.Escuela}\nSecuencia {_caso.Secuencia}",
            Dock = DockStyle.Bottom,
            Height = 58,
            Padding = new Padding(26, 0, 12, 14),
            ForeColor = Color.FromArgb(130, 168, 192),
            Font = Tema.Pequena,
            TextAlign = ContentAlignment.BottomLeft,
        };

        menu.Controls.Add(botones);
        menu.Controls.Add(pie);
        menu.Controls.Add(marca);
        return menu;
    }

    private Control CrearEncabezado()
    {
        var encabezado = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = Tema.Superficie,
            Padding = new Padding(32, 20, 32, 1),
        };
        encabezado.Paint += (_, e) =>
        {
            using var linea = new Pen(Tema.Borde);
            e.Graphics.DrawLine(linea, 0, encabezado.Height - 1, encabezado.Width, encabezado.Height - 1);
        };

        var pastillas = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = Tema.Superficie,
        };
        _pastillaPeriodo = new Pastilla("", Tema.CelesteClaro, Tema.Primario) { Margin = new Padding(0, 0, 8, 0) };
        _pastillaMetodo = new Pastilla("", Color.FromArgb(250, 232, 230), Tema.Guinda) { Margin = new Padding(0, 0, 14, 0) };
        var restaurar = new BotonAccion("↺  Restaurar datos") { Margin = Padding.Empty };
        restaurar.Click += (_, _) => Restaurar();
        pastillas.Controls.Add(_pastillaPeriodo);
        pastillas.Controls.Add(_pastillaMetodo);
        pastillas.Controls.Add(restaurar);
        ActualizarEncabezado();

        _descripcion.Dock = DockStyle.Top;
        _descripcion.Height = 26;
        _descripcion.Font = Tema.Subtitulo;
        _descripcion.ForeColor = Tema.TextoSecundario;
        _descripcion.AutoEllipsis = true;

        _titulo.Dock = DockStyle.Top;
        _titulo.Height = 38;
        _titulo.Font = Tema.Titulo;
        _titulo.ForeColor = Tema.Primario;
        _titulo.AutoEllipsis = true;

        encabezado.Controls.Add(_descripcion);
        encabezado.Controls.Add(_titulo);
        encabezado.Controls.Add(pastillas);
        return encabezado;
    }

    private Control CrearContenido()
    {
        _contenido.Dock = DockStyle.Fill;
        _contenido.Padding = new Padding(28, 20, 28, 16);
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
