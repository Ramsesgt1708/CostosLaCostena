using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Controles;

namespace CostosLaCostena.UI.Edicion;

/// <summary>Un dato suelto del caso (no una tabla), por ejemplo el margen de utilidad.</summary>
public sealed class Campo
{
    public required string Etiqueta { get; init; }
    public required Func<string> Mostrar { get; init; }

    /// <summary>Guarda el valor; lanza <see cref="FormatException"/> si no es válido.</summary>
    public required Action<string> Asignar { get; init; }

    /// <summary>Si se indica, el campo es una lista desplegable.</summary>
    public Func<IReadOnlyList<string>>? Opciones { get; init; }

    public string Ayuda { get; init; } = "";
}

/// <summary>
/// Formulario de datos sueltos. Los cambios se aplican mientras se escribe:
/// si el valor es válido se recalcula todo al instante; si no, el campo se marca en rojo.
/// </summary>
/// <summary>Editor que puede volver a leer el modelo cuando otro editor lo cambia.</summary>
public interface IRefrescable
{
    void Refrescar();
}

[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class EditorParametros : Tarjeta, IRefrescable
{
    private static readonly int AltoRenglon = Tema.Px(40);
    private static readonly Color FondoError = Color.FromArgb(253, 226, 226);

    private readonly CasoCostos _caso;
    private readonly int _renglones;
    private readonly List<(Campo Campo, Control Control)> _controles = [];
    private bool _cargando;

    public EditorParametros(string titulo, CasoCostos caso, IReadOnlyList<Campo> campos, int separacion = 0)
        : base(separacion)
    {
        _caso = caso;
        _renglones = campos.Count;

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = campos.Count,
            BackColor = Tema.Superficie,
            Padding = Tema.Margen(14, 0, 0, 0),
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Tema.Px(300)));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Tema.Px(260)));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < campos.Count; i++)
        {
            tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, AltoRenglon));
            var campo = campos[i];
            var ayuda = new Label
            {
                Text = campo.Ayuda,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Tema.Pequena,
                ForeColor = Tema.TextoSecundario,
            };

            tabla.Controls.Add(new Label
            {
                Text = campo.Etiqueta,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Tema.Normal,
                ForeColor = Tema.TextoPrincipal,
            }, 0, i);
            var control = campo.Opciones is null ? CuadroTexto(campo, ayuda) : Lista(campo);
            _controles.Add((campo, control));
            tabla.Controls.Add(control, 1, i);
            tabla.Controls.Add(ayuda, 2, i);
        }

        Controls.Add(tabla);
        Controls.Add(new TituloSeccion(titulo));
    }

    public int AltoSugerido => AltoPara(_renglones * AltoRenglon + Tema.Px(4), conTitulo: true, SeparacionBase);

    /// <summary>Muestra los valores actuales del modelo (sin tocar el campo que se está escribiendo).</summary>
    public void Refrescar()
    {
        if (IsDisposed) return;
        _cargando = true;
        foreach (var (campo, control) in _controles)
        {
            if (control.Focused || control.BackColor == FondoError) continue;
            string valor = campo.Mostrar();
            if (control is ComboBox lista) lista.SelectedItem = valor;
            else if (control.Text != valor) control.Text = valor;
        }
        _cargando = false;
    }

    private Control CuadroTexto(Campo campo, Label ayuda)
    {
        var cuadro = new TextBox
        {
            Text = campo.Mostrar(),
            Width = Tema.Px(240),
            Font = Tema.Normal,
            BackColor = Tema.CeldaEditable,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Left,
            Margin = Tema.Margen(0, 6, 0, 0),
        };
        string textoAyuda = campo.Ayuda;

        // Se aplica mientras se escribe, sin esperar a salir del campo.
        cuadro.TextChanged += (_, _) =>
        {
            if (_cargando) return;
            try
            {
                campo.Asignar(cuadro.Text);
                cuadro.BackColor = Tema.CeldaEditable;
                ayuda.ForeColor = Tema.TextoSecundario;
                ayuda.Text = textoAyuda;
                _caso.NotificarCambio();
            }
            catch (FormatException ex)
            {
                cuadro.BackColor = FondoError;
                ayuda.ForeColor = Tema.Rojo;
                ayuda.Text = ex.Message;
            }
        };
        // Al salir se muestra con formato (por ejemplo "$250,000.00") si el valor es válido.
        cuadro.Leave += (_, _) =>
        {
            if (cuadro.BackColor != FondoError) cuadro.Text = campo.Mostrar();
        };
        return cuadro;
    }

    private Control Lista(Campo campo)
    {
        var lista = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = Tema.Px(240),
            Font = Tema.Normal,
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.CeldaEditable,
            Anchor = AnchorStyles.Left,
            Margin = Tema.Margen(0, 6, 0, 0),
        };
        foreach (var opcion in campo.Opciones!()) lista.Items.Add(opcion);
        lista.SelectedItem = campo.Mostrar();
        lista.SelectedIndexChanged += (_, _) =>
        {
            if (_cargando) return;
            if (lista.SelectedItem is not string elegido || elegido == campo.Mostrar()) return;
            campo.Asignar(elegido);
            _caso.NotificarCambio();
        };
        return lista;
    }
}
