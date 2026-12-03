using CostosLaCostena.UI.Controles;

namespace CostosLaCostena.UI;

/// <summary>Crea tablas (DataGridView) con el mismo estilo en todos los módulos.</summary>
public static class Tablas
{
    /// <summary>Alto de cada renglón y de los encabezados, ya escalados a la pantalla.</summary>
    public static readonly int AltoFila = Tema.Px(30);
    public static readonly int AltoEncabezado = Tema.Px(40);

    /// <summary>
    /// Tabla de solo lectura. La primera columna se alinea a la izquierda y las demás a la derecha
    /// (cantidades e importes); usa <paramref name="columnasTexto"/> para otras columnas de texto.
    /// </summary>
    public static DataGridView Crear(string[] columnas, params int[] columnasTexto)
    {
        var tabla = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Tema.Superficie,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Tema.Borde,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = AltoEncabezado,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
        };

        // Línea celeste bajo los encabezados, como las tablas del documento.
        tabla.Paint += (_, e) =>
        {
            using var linea = new Pen(Tema.Celeste, Tema.Px(2f));
            int y = tabla.ColumnHeadersHeight - 1;
            e.Graphics.DrawLine(linea, 0, y, tabla.Width, y);
        };

        tabla.RowTemplate.Height = AltoFila;
        tabla.HandleCreated += (_, _) => tabla.BeginInvoke(tabla.ClearSelection);
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Tema.CelesteClaro;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Tema.Primario;
        tabla.ColumnHeadersDefaultCellStyle.Font = Tema.Negrita;
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.CelesteClaro;
        tabla.ColumnHeadersDefaultCellStyle.Padding = Tema.Margen(6, 0, 6, 0);
        tabla.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        tabla.DefaultCellStyle.Font = Tema.Normal;
        tabla.DefaultCellStyle.ForeColor = Tema.TextoPrincipal;
        tabla.DefaultCellStyle.SelectionBackColor = Tema.FilaSeleccion;
        tabla.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;
        tabla.DefaultCellStyle.Padding = Tema.Margen(6, 0, 6, 0);
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Tema.FilaAlterna;

        for (int i = 0; i < columnas.Length; i++)
        {
            int indice = tabla.Columns.Add($"c{i}", columnas[i]);
            var columna = tabla.Columns[indice];
            columna.SortMode = DataGridViewColumnSortMode.NotSortable;
            bool esTexto = i == 0 || columnasTexto.Contains(i);
            var alineacion = esTexto ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
            columna.DefaultCellStyle.Alignment = alineacion;
            columna.HeaderCell.Style.Alignment = alineacion;
        }

        return tabla;
    }

    /// <summary>
    /// Agrega una banda de encabezados agrupados sobre los encabezados normales
    /// (por ejemplo UNIDADES / COSTOS / VALORES, como en la tarjeta de almacén de clase).
    /// </summary>
    public static void AgruparEncabezados(DataGridView tabla, params (int Inicio, int Columnas, string Texto)[] grupos)
    {
        int alturaBanda = Tema.Px(30);
        tabla.ColumnHeadersHeight = AltoEncabezado + alturaBanda;
        tabla.ColumnHeadersDefaultCellStyle.Padding = new Padding(Tema.Px(6), alturaBanda, Tema.Px(6), 0);
        var colorBanda = Tema.Primario;

        tabla.Paint += (_, e) =>
        {
            using var fondo = new SolidBrush(colorBanda);
            using var linea = new Pen(Color.FromArgb(90, Color.White));
            foreach (var (inicio, columnas, texto) in grupos)
            {
                var primera = tabla.GetCellDisplayRectangle(inicio, -1, false);
                var ultima = tabla.GetCellDisplayRectangle(inicio + columnas - 1, -1, false);
                var banda = new Rectangle(primera.X, 0, ultima.Right - primera.X, alturaBanda);
                e.Graphics.FillRectangle(fondo, banda);
                e.Graphics.DrawLine(linea, banda.X, banda.Bottom - 1, banda.Right, banda.Bottom - 1);
                e.Graphics.DrawLine(linea, banda.Right - 1, 0, banda.Right - 1, alturaBanda);
                TextRenderer.DrawText(e.Graphics, texto, Tema.Negrita, banda, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        };
        tabla.ColumnWidthChanged += (_, _) => tabla.Invalidate();
        tabla.Scroll += (_, _) => tabla.Invalidate();
    }

    /// <summary>Marca un renglón como total (negritas y fondo).</summary>
    public static void MarcarTotal(DataGridViewRow fila)
    {
        fila.DefaultCellStyle.Font = Tema.Negrita;
        fila.DefaultCellStyle.ForeColor = Tema.Primario;
        fila.DefaultCellStyle.BackColor = Tema.FilaTotal;
    }

    /// <summary>Tarjeta con título y contenido (normalmente una tabla).</summary>
    public static Tarjeta ConTitulo(string titulo, Control contenido, int separacion = 0, Color? acento = null)
    {
        var tarjeta = new Tarjeta(separacion) { Dock = DockStyle.Fill };
        contenido.Dock = DockStyle.Fill;
        tarjeta.Controls.Add(contenido);
        tarjeta.Controls.Add(new TituloSeccion(titulo, acento));
        return tarjeta;
    }
}
