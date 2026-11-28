using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Modulos;

namespace CostosLaCostena.UI;

/// <summary>Ventana principal: menú de módulos a la izquierda y el módulo activo a la derecha.</summary>
public sealed class MainForm : Form
{
    private sealed record Modulo(string Menu, string Titulo, string Descripcion, Func<Control> Crear);

    private readonly CasoCostos _caso;
    private readonly List<Modulo> _modulos;
    private readonly List<Button> _botones = [];
    private readonly Label _titulo = new();
    private readonly Label _descripcion = new();
    private readonly Panel _contenido = new();
    private readonly ToolStripStatusLabel _estado = new();

    public MainForm(CasoCostos caso)
    {
        _caso = caso;
        _modulos =
        [
            new("Inicio", "Sistema de Costos por Órdenes de Producción",
                $"{caso.Empresa} · {caso.Producto}",
                () => new InicioModulo(_caso, () => Navegar(1))),

            new("Datos del caso", "Datos del caso",
                "Información capturada del proyecto que alimenta todos los cálculos.",
                () => new DatosCasoModulo(_caso)),

            new("1. Tarjetas de almacén", "1. Valuación de materias primas",
                "Tarjetas de almacén de zanahoria y papa con PEPS, UEPS y promedio ponderado móvil.",
                () => new PendienteModulo(
                    "Tarjeta de almacén de cada materia prima con los tres métodos.",
                    "Costo de los materiales enviados a cada orden.",
                    "Valor del inventario final y comparación entre métodos.")),

            new("2. Nómina y MOD", "2. Nómina y mano de obra directa",
                "Nómina de planta, sueldos por centro de costos y MOD por orden con base en horas-hombre.",
                () => new PendienteModulo(
                    "Nómina general de planta: percepciones, deducciones y neto a pagar.",
                    "Sueldos y salarios por centro de costos (MOD y MOI).",
                    "Cuota por hora-hombre de cada departamento productivo y MOD por orden.")),

            new("3. Prorrateos", "3. Prorrateo de cargos indirectos",
                "Distribución de los cargos indirectos a departamentos y órdenes.",
                () => new PendienteModulo(
                    "Prorrateo primario: MOI, renta, luz y mantenimiento por departamento.",
                    "Prorrateo secundario: reparto de Almacén y Servicios Generales.",
                    "Prorrateo final: cargos indirectos por orden con base en horas-hombre.")),

            new("4. Costo de producción", "4. Costo total de producción",
                "Hoja de costos por orden: materia prima directa + mano de obra directa + cargos indirectos.",
                () => new PendienteModulo(
                    "Materia prima directa por orden (según el método de valuación).",
                    "MOD y cargos indirectos por orden.",
                    "Total procesado por orden y del periodo.")),

            new("5. Costo unitario", "5. Costo unitario por orden",
                "Costo unitario de producción y precio de venta de las órdenes terminadas.",
                () => new PendienteModulo(
                    "C.U.P. de cada orden terminada.",
                    "Precio de venta con el margen de utilidad.",
                    "Inventario final de producción en proceso.")),

            new("6. Estado de resultados", "6. Estado de resultados",
                "Resultado del periodo a partir del costo de lo vendido.",
                () => new PendienteModulo(
                    "Ventas netas, costo de lo vendido y utilidad bruta.",
                    "Gastos de operación y utilidad de operación.",
                    "ISR, PTU y utilidad neta del ejercicio.")),
        ];

        Text = "Sistema de Costos por Órdenes de Producción";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1320, 840);
        MinimumSize = new Size(1080, 680);
        BackColor = Tema.Fondo;
        Font = Tema.Normal;

        Controls.Add(CrearContenido());
        Controls.Add(CrearEncabezado());
        Controls.Add(CrearMenu());
        Controls.Add(CrearBarraEstado());

        Navegar(0);
    }

    private Control CrearMenu()
    {
        var menu = new Panel { Dock = DockStyle.Left, Width = 270, BackColor = Tema.Primario };

        var botones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12, 8, 12, 8),
            AutoScroll = true,
        };

        for (int i = 0; i < _modulos.Count; i++)
        {
            int indice = i;
            var boton = new Button
            {
                Text = _modulos[i].Menu,
                Width = 244,
                Height = 44,
                Margin = new Padding(0, 0, 0, 4),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                ForeColor = Tema.TextoSobrePrimario,
                Font = Tema.Normal,
                Cursor = Cursors.Hand,
            };
            boton.FlatAppearance.BorderSize = 0;
            boton.FlatAppearance.MouseOverBackColor = Tema.PrimarioClaro;
            boton.Click += (_, _) => Navegar(indice);
            _botones.Add(boton);
            botones.Controls.Add(boton);

            if (i == 1)
            {
                botones.Controls.Add(new Label
                {
                    Text = "CÁLCULOS",
                    Width = 244,
                    Height = 34,
                    TextAlign = ContentAlignment.BottomLeft,
                    Padding = new Padding(12, 0, 0, 4),
                    ForeColor = Color.FromArgb(150, 190, 170),
                    Font = Tema.Pequena,
                });
            }
        }

        var cabecera = new Panel { Dock = DockStyle.Top, Height = 96, Padding = new Padding(24, 20, 12, 0) };
        cabecera.Controls.Add(new Label
        {
            Text = _caso.Producto,
            Dock = DockStyle.Top,
            Height = 24,
            ForeColor = Color.FromArgb(170, 205, 188),
            Font = Tema.Pequena,
        });
        cabecera.Controls.Add(new Label
        {
            Text = "Costos por Órdenes",
            Dock = DockStyle.Top,
            Height = 34,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 15f),
        });

        var pie = new Label
        {
            Text = $"{_caso.Escuela}\nSecuencia {_caso.Secuencia}",
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(24, 0, 12, 12),
            ForeColor = Color.FromArgb(150, 190, 170),
            Font = Tema.Pequena,
        };

        menu.Controls.Add(botones);
        menu.Controls.Add(pie);
        menu.Controls.Add(cabecera);
        return menu;
    }

    private Control CrearEncabezado()
    {
        var encabezado = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            BackColor = Tema.Superficie,
            Padding = new Padding(32, 18, 32, 0),
        };
        encabezado.Paint += (_, e) =>
            e.Graphics.DrawLine(new Pen(Tema.Borde), 0, encabezado.Height - 1, encabezado.Width, encabezado.Height - 1);

        _descripcion.Dock = DockStyle.Top;
        _descripcion.Height = 26;
        _descripcion.Font = Tema.Subtitulo;
        _descripcion.ForeColor = Tema.TextoSecundario;

        _titulo.Dock = DockStyle.Top;
        _titulo.Height = 36;
        _titulo.Font = Tema.Titulo;
        _titulo.ForeColor = Tema.TextoPrincipal;

        encabezado.Controls.Add(_descripcion);
        encabezado.Controls.Add(_titulo);
        return encabezado;
    }

    private Control CrearContenido()
    {
        _contenido.Dock = DockStyle.Fill;
        _contenido.Padding = new Padding(32, 24, 32, 24);
        _contenido.BackColor = Tema.Fondo;
        return _contenido;
    }

    private Control CrearBarraEstado()
    {
        var barra = new StatusStrip { BackColor = Tema.Superficie, SizingGrip = false };
        barra.Items.Add(_estado);
        return barra;
    }

    private void Navegar(int indice)
    {
        var modulo = _modulos[indice];

        for (int i = 0; i < _botones.Count; i++)
        {
            bool activo = i == indice;
            _botones[i].BackColor = activo ? Tema.PrimarioClaro : Tema.Primario;
            _botones[i].Font = activo ? Tema.Negrita : Tema.Normal;
        }

        _titulo.Text = modulo.Titulo;
        _descripcion.Text = modulo.Descripcion;

        SuspendLayout();
        foreach (Control anterior in _contenido.Controls) anterior.Dispose();
        _contenido.Controls.Clear();
        var control = modulo.Crear();
        control.Dock = DockStyle.Fill;
        _contenido.Controls.Add(control);
        ResumeLayout();

        _estado.Text = $"{_caso.Empresa}  ·  {_caso.Periodo}  ·  Método de valuación para órdenes: {_caso.MetodoParaOrdenes.Nombre()}";
    }
}
