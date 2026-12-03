using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;

namespace CostosLaCostena.UI.Edicion;

/// <summary>Una columna de un <see cref="EditorTabla{T}"/>.</summary>
public sealed class Columna<T>
{
    public required string Titulo { get; init; }

    /// <summary>Texto que se muestra en la celda.</summary>
    public required Func<T, string> Mostrar { get; init; }

    /// <summary>Guarda en el modelo lo que escribió el usuario. Sin esto la columna es de solo lectura.
    /// Debe lanzar <see cref="FormatException"/> si el valor no es válido.</summary>
    public Action<T, string>? Asignar { get; init; }

    /// <summary>Si se indica, la celda es una lista desplegable con estas opciones.</summary>
    public Func<IReadOnlyList<string>>? Opciones { get; init; }

    public bool AlinearIzquierda { get; init; }
    public float Peso { get; init; } = 100;
}

/// <summary>
/// Tabla editable enlazada a una lista del modelo. Al confirmar una celda guarda el valor,
/// avisa con <see cref="CasoCostos.NotificarCambio"/> y todas las pantallas recalculan.
/// Las celdas editables se pintan en amarillo claro.
/// </summary>
/// <summary>Lo que los módulos necesitan de cualquier <see cref="EditorTabla{T}"/>.</summary>
public interface IEditorTabla : IRefrescable
{
    DataGridView Tabla { get; }
    int AltoSugerido { get; }
    bool AjustarAlto { get; set; }
}

[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class EditorTabla<T> : Tarjeta, IEditorTabla where T : class
{
    private static readonly int AltoFila = Tema.Px(30);
    private static readonly int AltoBotones = Tema.Px(46);

    private readonly CasoCostos _caso;
    private readonly IList<T> _elementos;
    private readonly IReadOnlyList<Columna<T>> _columnas;
    private readonly Func<T>? _crear;
    private readonly bool _permitirEliminar;
    private readonly Label _mensaje = new();
    private bool _cargando;
    private TextBox? _cuadroEditando;

    public DataGridView Tabla { get; }

    /// <summary>Si es verdadero, la tarjeta cambia de alto al agregar o quitar renglones.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AjustarAlto { get; set; }

    public EditorTabla(string titulo, CasoCostos caso, IList<T> elementos, IReadOnlyList<Columna<T>> columnas,
        Func<T>? crear = null, bool permitirEliminar = false, int separacion = 0, Color? acento = null)
        : base(separacion)
    {
        _caso = caso;
        _elementos = elementos;
        _columnas = columnas;
        _crear = crear;
        _permitirEliminar = permitirEliminar;

        Tabla = CrearTabla();
        Tabla.Dock = DockStyle.Fill;
        Controls.Add(Tabla);
        if (crear is not null || permitirEliminar) Controls.Add(CrearBotones());
        Controls.Add(new TituloSeccion(titulo, acento));

        Llenar();
    }

    public int AltoSugerido =>
        AltoPara(Tabla.ColumnHeadersHeight + Math.Max(1, _elementos.Count) * AltoFila + Tema.Px(2)
                 + (_crear is not null || _permitirEliminar ? AltoBotones : 0),
                 conTitulo: true, SeparacionBase);

    private DataGridView CrearTabla()
    {
        var tabla = Tablas.Crear([]);
        tabla.ReadOnly = false;
        tabla.SelectionMode = DataGridViewSelectionMode.CellSelect;
        tabla.MultiSelect = false;
        tabla.EditMode = DataGridViewEditMode.EditOnEnter;
        tabla.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle();

        foreach (var c in _columnas)
        {
            DataGridViewColumn columna = c.Opciones is not null
                ? new DataGridViewComboBoxColumn
                {
                    FlatStyle = FlatStyle.Flat,
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
                    DisplayStyleForCurrentCellOnly = true,
                }
                : new DataGridViewTextBoxColumn();

            columna.HeaderText = c.Titulo;
            columna.SortMode = DataGridViewColumnSortMode.NotSortable;
            columna.ReadOnly = c.Asignar is null;
            var alineacion = c.AlinearIzquierda || c.Opciones is not null
                ? DataGridViewContentAlignment.MiddleLeft
                : DataGridViewContentAlignment.MiddleRight;
            columna.DefaultCellStyle.Alignment = alineacion;
            columna.HeaderCell.Style.Alignment = alineacion;
            if (c.Asignar is not null)
            {
                columna.DefaultCellStyle.BackColor = Tema.CeldaEditable;
                columna.DefaultCellStyle.SelectionBackColor = Tema.CeldaEditableSeleccion;
            }
            tabla.Columns.Add(columna);
            columna.FillWeight = c.Peso;  // después de agregarla; antes la tabla la ignora
        }

        // El modo Fill no siempre reparte bien el ancho al cambiar de tamaño; se recalcula a partir de los pesos.
        tabla.SizeChanged += (_, _) =>
        {
            if (tabla.Width <= 0) return;
            tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        };
        tabla.CellValidating += AlValidar;
        tabla.EditingControlShowing += (_, e) =>
        {
            SoltarCuadro();
            if (e.Control is TextBox cuadro && tabla.CurrentCell is DataGridViewTextBoxCell)
            {
                _cuadroEditando = cuadro;
                cuadro.TextChanged += AlEscribir;
            }
        };
        tabla.CellEndEdit += (_, e) =>
        {
            SoltarCuadro();
            var fila = tabla.Rows[e.RowIndex];
            fila.Cells[e.ColumnIndex].ErrorText = "";
            _mensaje.Text = "";
            // Si se canceló con Esc, la celda vuelve a mostrar lo que realmente quedó guardado.
            BeginInvoke(() =>
            {
                if (tabla.IsDisposed || fila.Index < 0 || tabla.IsCurrentCellInEditMode) return;
                _cargando = true;
                PintarFila(fila);
                _cargando = false;
            });
        };
        tabla.CurrentCellDirtyStateChanged += (_, _) =>
        {
            // Las listas desplegables se aplican en cuanto se elige una opción.
            if (tabla.CurrentCell is DataGridViewComboBoxCell && tabla.IsCurrentCellDirty)
                tabla.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        tabla.CellValueChanged += AlCambiarLista;
        tabla.DataError += (_, e) => e.ThrowException = false;
        return tabla;
    }

    private Control CrearBotones()
    {
        var fila = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = AltoBotones,
            Padding = Tema.Margen(0, 10, 0, 0),
            BackColor = Tema.Superficie,
            WrapContents = false,
        };

        if (_crear is not null)
        {
            var agregar = new BotonAccion("+  Agregar renglón");
            agregar.Click += (_, _) =>
            {
                _elementos.Add(_crear());
                Llenar();
                _caso.NotificarCambio();
            };
            fila.Controls.Add(agregar);
        }

        if (_permitirEliminar)
        {
            var eliminar = new BotonAccion("Eliminar renglón seleccionado", Tema.Guinda);
            eliminar.Click += (_, _) =>
            {
                if (Tabla.CurrentRow?.Tag is not T elemento) return;
                _elementos.Remove(elemento);
                Llenar();
                _caso.NotificarCambio();
            };
            fila.Controls.Add(eliminar);
        }

        _mensaje.AutoSize = true;
        _mensaje.ForeColor = Tema.Rojo;
        _mensaje.Font = Tema.Negrita;
        _mensaje.Margin = Tema.Margen(10, 7, 0, 0);
        fila.Controls.Add(_mensaje);
        return fila;
    }

    /// <summary>Vuelve a pintar todos los renglones a partir del modelo.</summary>
    public void Llenar()
    {
        _cargando = true;
        Tabla.Rows.Clear();
        foreach (var elemento in _elementos)
        {
            int fila = Tabla.Rows.Add();
            Tabla.Rows[fila].Tag = elemento;
            PintarFila(Tabla.Rows[fila]);
        }
        _cargando = false;
        if (AjustarAlto) Height = AltoSugerido;
    }

    /// <summary>Vuelve a mostrar los valores del modelo (si cambiaron desde otra pantalla o editor).</summary>
    public void Refrescar()
    {
        if (IsDisposed || Tabla.IsCurrentCellInEditMode) return;
        if (Tabla.Rows.Count != _elementos.Count)
        {
            Llenar();
            return;
        }
        _cargando = true;
        foreach (DataGridViewRow fila in Tabla.Rows) PintarFila(fila);
        _cargando = false;
    }

    private void PintarFila(DataGridViewRow fila, int excepto = -1)
    {
        var elemento = (T)fila.Tag!;
        for (int i = 0; i < _columnas.Count; i++)
        {
            if (i == excepto) continue;  // la celda que se está escribiendo
            var celda = fila.Cells[i];
            string texto = _columnas[i].Mostrar(elemento);
            if (celda is DataGridViewComboBoxCell combo)
            {
                combo.Items.Clear();
                foreach (var opcion in _columnas[i].Opciones!()) combo.Items.Add(opcion);
                if (!combo.Items.Contains(texto)) combo.Items.Add(texto);
            }
            celda.Value = texto;
        }
    }

    private void SoltarCuadro()
    {
        if (_cuadroEditando is not null) _cuadroEditando.TextChanged -= AlEscribir;
        _cuadroEditando = null;
    }

    /// <summary>
    /// Mientras se escribe en una celda: si el texto ya es un valor válido se guarda y todo se
    /// recalcula al instante; si no, se indica el problema (y se conserva el último valor válido).
    /// </summary>
    private void AlEscribir(object? sender, EventArgs e)
    {
        if (_cargando || sender is not TextBox cuadro || Tabla.CurrentCell is not { } celda) return;
        var columna = _columnas[celda.ColumnIndex];
        if (columna.Asignar is null || columna.Opciones is not null) return;

        var fila = Tabla.Rows[celda.RowIndex];
        var elemento = (T)fila.Tag!;
        if (cuadro.Text == columna.Mostrar(elemento)) return;

        try
        {
            columna.Asignar(elemento, cuadro.Text);
        }
        catch (FormatException ex)
        {
            celda.ErrorText = ex.Message;
            _mensaje.Text = ex.Message;
            return;
        }

        celda.ErrorText = "";
        _mensaje.Text = "";
        _cargando = true;
        PintarFila(fila, excepto: celda.ColumnIndex);
        _cargando = false;
        _caso.NotificarCambio();
    }

    private void AlValidar(object? sender, DataGridViewCellValidatingEventArgs e)
    {
        var columna = _columnas[e.ColumnIndex];
        if (_cargando || columna.Asignar is null || columna.Opciones is not null) return;

        var fila = Tabla.Rows[e.RowIndex];
        var elemento = (T)fila.Tag!;
        string nuevo = e.FormattedValue?.ToString() ?? "";
        if (nuevo == columna.Mostrar(elemento)) return;

        try
        {
            columna.Asignar(elemento, nuevo);
        }
        catch (FormatException ex)
        {
            e.Cancel = true;
            fila.Cells[e.ColumnIndex].ErrorText = ex.Message;
            _mensaje.Text = ex.Message;
            return;
        }

        _mensaje.Text = "";
        // Se aplica después de que la celda termine de editarse.
        BeginInvoke(() =>
        {
            if (Tabla.IsDisposed || fila.Index < 0) return;
            _cargando = true;
            PintarFila(fila);
            _cargando = false;
            _caso.NotificarCambio();
        });
    }

    private void AlCambiarLista(object? sender, DataGridViewCellEventArgs e)
    {
        if (_cargando || e.RowIndex < 0) return;
        var columna = _columnas[e.ColumnIndex];
        if (columna.Opciones is null || columna.Asignar is null) return;

        var fila = Tabla.Rows[e.RowIndex];
        var elemento = (T)fila.Tag!;
        string elegido = fila.Cells[e.ColumnIndex].Value?.ToString() ?? "";
        if (elegido == columna.Mostrar(elemento)) return;

        columna.Asignar(elemento, elegido);
        BeginInvoke(() =>
        {
            if (Tabla.IsDisposed || fila.Index < 0) return;
            _cargando = true;
            PintarFila(fila);
            _cargando = false;
            _caso.NotificarCambio();
        });
    }
}
