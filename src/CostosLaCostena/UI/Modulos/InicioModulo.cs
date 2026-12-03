using System.Drawing.Drawing2D;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Portada: banner del proyecto, cifras del caso, equipo y cómo usar el sistema.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class InicioModulo : UserControl
{
    private static readonly Font FuenteBanner = new("Segoe UI Semibold", 20f);
    private static readonly Font FuenteBannerSub = new("Segoe UI", 11f);

    private readonly CasoCostos _caso;

    public InicioModulo(CasoCostos caso, Action irADatos)
    {
        _caso = caso;
        BackColor = Tema.Fondo;

        var pila = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Tema.Fondo, AutoScrollMinSize = new Size(ModuloEnVivo.AnchoMinimo, 0) };

        // Con Dock = Top el último control agregado queda arriba.
        pila.Controls.Add(FilaInferior(irADatos));
        pila.Controls.Add(Espacio(16));
        pila.Controls.Add(Cifras());
        pila.Controls.Add(Espacio(16));
        pila.Controls.Add(Banner());
        Controls.Add(pila);
    }

    private static Control Espacio(int alto) => new Panel { Dock = DockStyle.Top, Height = Tema.Px(alto) };

    private Control Banner()
    {
        var banner = new Panel { Dock = DockStyle.Top, Height = Tema.Px(128), BackColor = Tema.Fondo };
        banner.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0, 0, banner.Width - 1, banner.Height - 1);
            using var ruta = Tema.Redondeado(r, Tema.Px(14f));
            using var degradado = new LinearGradientBrush(r, Tema.Primario, Tema.PrimarioClaro, LinearGradientMode.Horizontal);
            g.FillPath(degradado, ruta);

            // Círculos decorativos con los colores de las materias primas.
            g.SetClip(ruta);
            using (var a = new SolidBrush(Color.FromArgb(60, Tema.Durazno))) g.FillEllipse(a, banner.Width - Tema.Px(230), Tema.Px(-60), Tema.Px(200), Tema.Px(200));
            using (var b = new SolidBrush(Color.FromArgb(55, Tema.Amarillo))) g.FillEllipse(b, banner.Width - Tema.Px(120), Tema.Px(40), Tema.Px(160), Tema.Px(160));
            g.ResetClip();

            var bandera = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            int ancho = banner.Width - Tema.Px(60);
            TextRenderer.DrawText(g, _caso.Empresa, FuenteBanner, new Rectangle(Tema.Px(30), Tema.Px(22), ancho, Tema.Px(44)), Color.White, bandera);
            TextRenderer.DrawText(g, $"{_caso.Producto}   ·   {_caso.Periodo}   ·   Costos históricos por órdenes de producción",
                FuenteBannerSub, new Rectangle(Tema.Px(32), Tema.Px(70), ancho, Tema.Px(30)), Color.FromArgb(215, 232, 243), bandera);
        };
        banner.Resize += (_, _) => banner.Invalidate();
        return banner;
    }

    private Control Cifras()
    {
        var cifras = new (string Valor, string Texto, Color Acento)[]
        {
            (_caso.Ordenes.Count.ToString(), "Órdenes de producción", Tema.Primario),
            (_caso.MateriasPrimas.Count.ToString(), "Materias primas valuadas", Tema.Durazno),
            (_caso.Departamentos.Count.ToString(), "Departamentos de la planta", Tema.Amarillo),
            (_caso.Puestos.Sum(p => p.NumeroTrabajadores).ToString(), "Trabajadores en nómina", Tema.Guinda),
        };

        var fila = new TableLayoutPanel { Dock = DockStyle.Top, Height = Tema.Px(112), ColumnCount = cifras.Length, BackColor = Tema.Fondo };
        for (int i = 0; i < cifras.Length; i++)
        {
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cifras.Length));
            var (valor, texto, acento) = cifras[i];

            var tarjeta = new Tarjeta { Dock = DockStyle.Fill, Margin = Tema.Margen(i == 0 ? 0 : 8, 0, i == cifras.Length - 1 ? 0 : 8, 0) };
            tarjeta.Padding = new Padding(Tema.Px(26), Tema.Px(14), Tema.Px(16), Tema.Px(16) + Tarjeta.Sombra);
            tarjeta.Controls.Add(new Label { Text = texto, Dock = DockStyle.Top, Height = Tema.Px(24), Font = Tema.Normal, ForeColor = Tema.TextoSecundario });
            tarjeta.Controls.Add(new Label { Text = valor, Dock = DockStyle.Top, Height = Tema.Px(44), Font = Tema.Cifra, ForeColor = Tema.Primario });
            tarjeta.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var barra = Tema.Redondeado(new RectangleF(Tema.Px(12f), Tema.Px(18f), Tema.Px(5f), Tema.Px(50f)), Tema.Px(2.5f));
                using var brocha = new SolidBrush(acento);
                e.Graphics.FillPath(brocha, barra);
            };
            fila.Controls.Add(tarjeta, i, 0);
        }
        return fila;
    }

    private Control FilaInferior(Action irADatos)
    {
        var proyecto = TarjetaTexto("Proyecto",
            $"{_caso.Escuela}\n" +
            $"{_caso.Materia}\n" +
            $"{_caso.Profesora}\n" +
            $"Secuencia {_caso.Secuencia}\n" +
            $"Método de valuación: {_caso.MetodoParaOrdenes.Nombre()}");

        var uso = TarjetaTexto("Cómo usar el sistema",
            "1.  Revisa en «Datos del caso» la información del proyecto.\n" +
            "2.  Recorre los módulos de cálculo en orden; cada uno usa los resultados del anterior.\n" +
            "3.  Todas las cifras se calculan solas a partir de los datos; ninguna está escrita a mano.");

        var boton = new BotonSegmento("Ver datos del caso  →") { Dock = DockStyle.Bottom };
        boton.Click += (_, _) => irADatos();
        var filaBoton = new Panel { Dock = DockStyle.Bottom, Height = Tema.Px(40), BackColor = Tema.Superficie };
        boton.Dock = DockStyle.Left;
        filaBoton.Controls.Add(boton);
        uso.Controls.Add(filaBoton); // índice más alto: se acomoda antes que el texto (Dock = Fill)

        var equipo = TarjetaTexto("Equipo", string.Join("\n", _caso.Equipo));

        var fila = new TableLayoutPanel { Dock = DockStyle.Top, Height = Tema.Px(250), ColumnCount = 3, BackColor = Tema.Fondo };
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        proyecto.Margin = Tema.Margen(0, 0, 8, 0);
        uso.Margin = Tema.Margen(8, 0, 8, 0);
        equipo.Margin = Tema.Margen(8, 0, 0, 0);
        fila.Controls.Add(proyecto, 0, 0);
        fila.Controls.Add(uso, 1, 0);
        fila.Controls.Add(equipo, 2, 0);
        return fila;
    }

    private static Tarjeta TarjetaTexto(string titulo, string texto)
    {
        var tarjeta = new Tarjeta { Dock = DockStyle.Fill };
        tarjeta.Controls.Add(new Label
        {
            Text = texto,
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
            Padding = Tema.Margen(14, 0, 0, 0),
        });
        tarjeta.Controls.Add(new TituloSeccion(titulo));
        return tarjeta;
    }
}
