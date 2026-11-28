namespace CostosLaCostena.UI;

/// <summary>Crea tablas (DataGridView) con el mismo estilo en todos los módulos.</summary>
public static class Tablas
{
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
            ColumnHeadersHeight = 38,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
        };

        tabla.RowTemplate.Height = 30;
        tabla.HandleCreated += (_, _) => tabla.BeginInvoke(tabla.ClearSelection);
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tabla.ColumnHeadersDefaultCellStyle.Font = Tema.Negrita;
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
        tabla.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        tabla.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        tabla.DefaultCellStyle.Font = Tema.Normal;
        tabla.DefaultCellStyle.ForeColor = Tema.TextoPrincipal;
        tabla.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 232, 222);
        tabla.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;
        tabla.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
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

    /// <summary>Marca un renglón como total (negritas y fondo).</summary>
    public static void MarcarTotal(DataGridViewRow fila)
    {
        fila.DefaultCellStyle.Font = Tema.Negrita;
        fila.DefaultCellStyle.BackColor = Color.FromArgb(232, 240, 235);
    }

    /// <summary>Encabezado + tabla, listo para acomodarse dentro de un panel.</summary>
    public static Control ConTitulo(string titulo, Control contenido)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 12) };
        var etiqueta = new Label
        {
            Text = titulo,
            Dock = DockStyle.Top,
            Height = 32,
            Font = Tema.Seccion,
            ForeColor = Tema.Primario,
        };
        panel.Controls.Add(contenido);
        panel.Controls.Add(etiqueta);
        return panel;
    }
}
