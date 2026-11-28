using CostosLaCostena.Modelo;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Portada: datos del proyecto, equipo y cómo usar el sistema.</summary>
public sealed class InicioModulo : UserControl
{
    public InicioModulo(CasoCostos caso, Action irADatos)
    {
        BackColor = Tema.Fondo;

        var columnas = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        var proyecto = Tarjeta("Proyecto",
            $"{caso.Empresa}\n" +
            $"Producto: {caso.Producto}\n" +
            $"Periodo: {caso.Periodo}\n" +
            $"Sistema de costeo: costos históricos por órdenes de producción\n\n" +
            $"{caso.Escuela}\n" +
            $"Materia: {caso.Materia}\n" +
            $"Profesora: {caso.Profesora}\n" +
            $"Secuencia: {caso.Secuencia}");

        var uso = Tarjeta("Cómo usar el sistema",
            "1.  Revisa en «Datos del caso» la información del proyecto.\n" +
            "2.  Recorre los módulos de cálculo en orden: cada uno usa los\n" +
            "     resultados del anterior.\n" +
            "3.  Todos los importes se calculan automáticamente a partir de\n" +
            "     los datos; ninguna cifra está escrita a mano.");

        var boton = new Button
        {
            Text = "Ver datos del caso  →",
            Height = 44,
            Width = 220,
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.Acento,
            ForeColor = Color.White,
            Font = Tema.Negrita,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 4, 0, 0),
        };
        boton.FlatAppearance.BorderSize = 0;
        boton.Click += (_, _) => irADatos();

        var filaBoton = new Panel { Dock = DockStyle.Top, Height = 52 };
        filaBoton.Controls.Add(boton);

        // Con Dock = Top el último control agregado queda arriba.
        var izquierda = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 16, 0) };
        izquierda.Controls.Add(filaBoton);
        izquierda.Controls.Add(Separador());
        izquierda.Controls.Add(uso);
        izquierda.Controls.Add(Separador());
        izquierda.Controls.Add(proyecto);

        var derecha = new Panel { Dock = DockStyle.Fill };
        derecha.Controls.Add(Tarjeta("Equipo", string.Join("\n", caso.Equipo)));

        columnas.Controls.Add(izquierda, 0, 0);
        columnas.Controls.Add(derecha, 1, 0);
        Controls.Add(columnas);
    }

    private static Control Separador() => new Panel { Dock = DockStyle.Top, Height = 16 };

    private static Panel Tarjeta(string titulo, string texto)
    {
        int lineas = texto.Split('\n').Length;
        var tarjeta = new Panel
        {
            BackColor = Tema.Superficie,
            Dock = DockStyle.Top,
            Height = 72 + lineas * 20,
            Padding = new Padding(24, 18, 24, 16),
        };
        tarjeta.Paint += (_, e) =>
            e.Graphics.DrawRectangle(new Pen(Tema.Borde), 0, 0, tarjeta.Width - 1, tarjeta.Height - 1);
        tarjeta.Resize += (_, _) => tarjeta.Invalidate();

        tarjeta.Controls.Add(new Label
        {
            Text = texto,
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
        });
        tarjeta.Controls.Add(new Label
        {
            Text = titulo,
            Dock = DockStyle.Top,
            Height = 34,
            Font = Tema.Seccion,
            ForeColor = Tema.Primario,
        });
        return tarjeta;
    }
}
