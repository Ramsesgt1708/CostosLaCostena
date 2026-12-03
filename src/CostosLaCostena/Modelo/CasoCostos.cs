namespace CostosLaCostena.Modelo;

/// <summary>
/// Todos los datos de entrada del caso. Los módulos de Calculos/ leen de aquí
/// y nunca guardan resultados: si cambia un dato, todo se vuelve a calcular.
/// </summary>
public sealed class CasoCostos
{
    // Encabezado
    public required string Empresa { get; set; }
    public required string Producto { get; set; }
    public required string Periodo { get; set; }

    /// <summary>Primer día del periodo; los movimientos guardan solo el día del mes.</summary>
    public DateOnly InicioPeriodo { get; set; }
    public string Escuela { get; set; } = "";
    public string Materia { get; set; } = "";
    public string Profesora { get; set; } = "";
    public string Secuencia { get; set; } = "";
    public List<string> Equipo { get; } = [];

    // Parámetros
    public MetodoValuacion MetodoParaOrdenes { get; set; } = MetodoValuacion.PEPS;
    public decimal MargenUtilidad { get; set; }
    /// <summary>Días trabajados que se pagan en la nómina del periodo.</summary>
    public int DiasNomina { get; set; }

    /// <summary>Retención de ISR sobre el total de percepciones.</summary>
    public decimal TasaIsrNomina { get; set; }

    /// <summary>Cuota obrera del IMSS sobre el total de percepciones.</summary>
    public decimal TasaImssNomina { get; set; }
    public BaseProrrateo BaseProrrateoFinal { get; set; } = BaseProrrateo.HorasHombre;

    // Datos
    public List<MateriaPrima> MateriasPrimas { get; } = [];
    public List<OrdenProduccion> Ordenes { get; } = [];
    public List<Departamento> Departamentos { get; } = [];
    public List<Puesto> Puestos { get; } = [];
    public List<HorasHombreOrden> HorasHombre { get; } = [];
    public List<CargoIndirecto> CargosIndirectos { get; } = [];
    public List<RepartoServicio> RepartosServicio { get; } = [];
    public DatosEstadoResultados EstadoResultados { get; } = new();

    public IEnumerable<Departamento> Productivos => Departamentos.Where(d => d.Tipo == TipoDepartamento.Productivo);
    public IEnumerable<Departamento> Servicios => Departamentos.Where(d => d.Tipo == TipoDepartamento.Servicio);
    public Departamento Depto(string clave) => Departamentos.First(d => d.Clave == clave);

    /// <summary>
    /// Se dispara cada vez que el usuario modifica un dato. Todas las pantallas de cálculo
    /// se suscriben para recalcular en ese momento.
    /// </summary>
    public event EventHandler? Cambio;

    public void NotificarCambio() => Cambio?.Invoke(this, EventArgs.Empty);

    /// <summary>Reemplaza todos los datos por los de <paramref name="original"/> (botón «Restaurar datos»).</summary>
    public void RestaurarDe(CasoCostos original)
    {
        Empresa = original.Empresa;
        Producto = original.Producto;
        Periodo = original.Periodo;
        InicioPeriodo = original.InicioPeriodo;
        Escuela = original.Escuela;
        Materia = original.Materia;
        Profesora = original.Profesora;
        Secuencia = original.Secuencia;
        MetodoParaOrdenes = original.MetodoParaOrdenes;
        MargenUtilidad = original.MargenUtilidad;
        DiasNomina = original.DiasNomina;
        TasaIsrNomina = original.TasaIsrNomina;
        TasaImssNomina = original.TasaImssNomina;
        BaseProrrateoFinal = original.BaseProrrateoFinal;

        Reemplazar(Equipo, original.Equipo);
        Reemplazar(MateriasPrimas, original.MateriasPrimas);
        Reemplazar(Ordenes, original.Ordenes);
        Reemplazar(Departamentos, original.Departamentos);
        Reemplazar(Puestos, original.Puestos);
        Reemplazar(HorasHombre, original.HorasHombre);
        Reemplazar(CargosIndirectos, original.CargosIndirectos);
        Reemplazar(RepartosServicio, original.RepartosServicio);

        EstadoResultados.OrigenVentas = original.EstadoResultados.OrigenVentas;
        EstadoResultados.VentasNetas = original.EstadoResultados.VentasNetas;
        EstadoResultados.InventarioInicialTerminados = original.EstadoResultados.InventarioInicialTerminados;
        EstadoResultados.GastosOperacion = original.EstadoResultados.GastosOperacion;
        EstadoResultados.TasaIsr = original.EstadoResultados.TasaIsr;
        EstadoResultados.TasaPtu = original.EstadoResultados.TasaPtu;

        NotificarCambio();
    }

    private static void Reemplazar<T>(List<T> destino, List<T> origen)
    {
        destino.Clear();
        destino.AddRange(origen);
    }
}
