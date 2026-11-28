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
    public string Escuela { get; set; } = "";
    public string Materia { get; set; } = "";
    public string Profesora { get; set; } = "";
    public string Secuencia { get; set; } = "";
    public List<string> Equipo { get; } = [];

    // Parámetros
    public MetodoValuacion MetodoParaOrdenes { get; set; } = MetodoValuacion.PEPS;
    public decimal MargenUtilidad { get; set; }
    public int DiasNomina { get; set; }
    public decimal TasaDeduccionesNomina { get; set; }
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
}
