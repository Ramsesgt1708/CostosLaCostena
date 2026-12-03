using CostosLaCostena.Calculos;
using CostosLaCostena.Modelo;
using CostosLaCostena.UI.Edicion;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Módulo 6: estado de costos de producción y de lo vendido, y estado de resultados.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class EstadoResultadosModulo : ModuloEnVivo
{
    private ResultadoEstados _e = null!;

    public EstadoResultadosModulo(CasoCostos caso) : base(caso) => Iniciar();

    protected override IEnumerable<Control> CrearEditores() =>
    [
        EditoresCaso.ParametrosResultados(Caso, separacion: 14),
        EditoresCaso.Ordenes(Caso, separacion: 14),
        EditoresCaso.ParametrosCostos(Caso, separacion: 14),
    ];

    protected override IEnumerable<Indicador> CrearIndicadores() =>
    [
        new("Ventas netas", Tema.Dinero(_e.VentasNetas)),
        new("Costo de lo vendido", Tema.Dinero(_e.CostoVendido), Tema.Guinda),
        new("Utilidad bruta", Tema.Dinero(_e.UtilidadBruta)),
        new("Utilidad de operación", Tema.Dinero(_e.UtilidadOperacion)),
        new(_e.UtilidadNeta >= 0 ? "Utilidad neta del ejercicio" : "Pérdida neta del ejercicio", Tema.Dinero(_e.UtilidadNeta),
            _e.UtilidadNeta >= 0 ? Tema.Guinda : Tema.Rojo),
    ];

    protected override IEnumerable<Control> CrearResultados()
    {
        _e = EstadosFinancieros.Calcular(Caso);
        if (Advertencias(_e.Costos.Advertencias) is { } aviso) yield return aviso;

        var costos = Estado(_e.CostoProduccionVendido);
        var resultados = Estado(_e.Resultados);
        yield return DosColumnas(costos, resultados, 56);
        yield return Calculos("Notas", Notas());
    }

    private IEnumerable<string> Notas()
    {
        var er = Caso.EstadoResultados;
        yield return $"La materia prima se valúa con {_e.Costos.Metodo.Nombre()} a partir de las tarjetas de almacén.";
        yield return er.OrigenVentas == OrigenVentas.Capturadas
            ? $"Las ventas netas son las capturadas ({Tema.Dinero(er.VentasNetas)}). Puedes calcularlas con P.V. × unidades vendidas en los datos de abajo."
            : "Las ventas netas se calculan con el precio de venta de cada orden terminada × unidades vendidas.";
        yield return "El ISR y la PTU se calculan sobre la utilidad de operación, como en el proyecto.";
    }

    /// <summary>Estado financiero con el formato del documento: encabezado guinda y subtotales en negritas.</summary>
    private Control Estado(EstadoFinanciero estado)
    {
        var tabla = Tablas.Crear(["Concepto", "Importe"]);
        tabla.Columns[0].FillWeight = 260;
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Tema.Guinda;
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Guinda;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Tema.Superficie;

        foreach (var r in estado.Renglones)
        {
            string concepto = r.Signo.Length > 0 ? $"{r.Signo} {r.Concepto}" : r.Concepto;
            int fila = tabla.Rows.Add(concepto, Tema.Dinero(r.Importe));
            var estilo = tabla.Rows[fila].DefaultCellStyle;
            if (r.Tipo == TipoRenglon.Subtotal)
            {
                estilo.Font = Tema.Negrita;
                estilo.BackColor = Color.FromArgb(244, 244, 244);
            }
            else if (r.Tipo == TipoRenglon.Final)
            {
                estilo.Font = Tema.Negrita;
                estilo.ForeColor = Tema.Guinda;
                estilo.BackColor = Color.FromArgb(250, 232, 230);
            }
        }

        // Encabezado del estado: empresa, nombre y periodo.
        var encabezado = new Label
        {
            Text = $"{Caso.Empresa}\n{Caso.Periodo}\nCifras en pesos mexicanos",
            Dock = DockStyle.Top,
            Height = Tema.Px(68),
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
            Padding = Tema.Margen(14, 0, 0, 8),
        };
        var contenido = new Panel { BackColor = Tema.Superficie };
        tabla.Dock = DockStyle.Fill;
        contenido.Controls.Add(tabla);
        contenido.Controls.Add(encabezado);

        int alto = encabezado.Height + tabla.ColumnHeadersHeight + estado.Renglones.Count * AltoFila + Tema.Px(2);
        tabla.ScrollBars = ScrollBars.None;
        tabla.MouseWheel += DesplazarContenedor;
        var tarjeta = Tablas.ConTitulo(estado.Titulo, contenido, 14, Tema.Guinda);
        tarjeta.Height = Controles.Tarjeta.AltoPara(alto, conTitulo: true, 14);
        return tarjeta;
    }
}
