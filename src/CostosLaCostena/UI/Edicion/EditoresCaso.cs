using CostosLaCostena.Modelo;

namespace CostosLaCostena.UI.Edicion;

/// <summary>
/// Editores ya configurados para cada parte del caso. Los usan «Datos del caso» y
/// los módulos de cálculo (para cambiar sus datos sin salir de la pantalla).
/// </summary>
public static class EditoresCaso
{
    private const string SinValor = "—";

    public static EditorTabla<MovimientoAlmacen> Movimientos(CasoCostos caso, MateriaPrima materia, int separacion = 0) =>
        new($"Movimientos de almacén · {materia.Clave} {materia.Nombre} ({materia.Unidad})", caso, materia.Movimientos,
        [
            new() { Titulo = "Día", Peso = 48, Mostrar = m => m.Dia.ToString(), Asignar = (m, t) => m.Dia = Entrada.Entero(t, 1, 31) },
            new()
            {
                Titulo = "Movimiento", Peso = 140,
                Mostrar = m => m.Tipo.Nombre(),
                Opciones = () => Nombres<TipoMovimiento>(t => t.Nombre()),
                Asignar = (m, t) =>
                {
                    m.Tipo = Desde<TipoMovimiento>(t, x => x.Nombre());
                    if (m.Tipo == TipoMovimiento.Consumo) m.CostoUnitario = null;
                    else m.OrdenId = null;
                },
            },
            new() { Titulo = "Cantidad", Peso = 86, Mostrar = m => Tema.Numero(m.Cantidad), Asignar = (m, t) => m.Cantidad = Entrada.Positivo(t) },
            new()
            {
                Titulo = "Costo unit.", Peso = 100,
                Mostrar = m => m.Tipo == TipoMovimiento.Consumo ? SinValor : m.CostoUnitario is { } c ? Tema.Dinero(c) : "",
                Asignar = (m, t) =>
                {
                    if (m.Tipo == TipoMovimiento.Consumo) throw new FormatException("Los consumos se valúan con el método; no llevan costo.");
                    m.CostoUnitario = Entrada.NoNegativo(t);
                },
            },
            new()
            {
                Titulo = "Orden", Peso = 94,
                Mostrar = m => m.OrdenId ?? SinValor,
                Opciones = () => [SinValor, .. caso.Ordenes.Select(o => o.Id)],
                Asignar = (m, t) =>
                {
                    if (t == SinValor) { m.OrdenId = null; return; }
                    m.OrdenId = t;
                    m.Tipo = TipoMovimiento.Consumo;
                    m.CostoUnitario = null;
                },
            },
        ],
        crear: () => new MovimientoAlmacen
        {
            Dia = materia.Movimientos.Count == 0 ? 1 : materia.Movimientos.Max(m => m.Dia),
            Tipo = TipoMovimiento.Compra,
            Cantidad = 1,
            CostoUnitario = 0,
        },
        permitirEliminar: true, separacion: separacion, acento: Tema.ColorMateria(materia.Clave));

    public static EditorTabla<OrdenProduccion> Ordenes(CasoCostos caso, int separacion = 0) =>
        new("Órdenes de producción del periodo", caso, caso.Ordenes,
        [
            new() { Titulo = "Orden", AlinearIzquierda = true, Mostrar = o => o.Id },
            new() { Titulo = "Lote", AlinearIzquierda = true, Mostrar = o => o.Lote, Asignar = (o, t) => o.Lote = Entrada.Texto(t) },
            new()
            {
                Titulo = "Estado al cierre",
                Mostrar = o => o.Estado.Nombre(),
                Opciones = () => Nombres<EstadoOrden>(e => e.Nombre()),
                Asignar = (o, t) => o.Estado = Desde<EstadoOrden>(t, e => e.Nombre()),
            },
            new() { Titulo = "Unidades (latas)", Mostrar = o => Tema.Numero(o.Unidades), Asignar = (o, t) => o.Unidades = Entrada.Entero(t, 0, 10_000_000) },
            new()
            {
                Titulo = "Unidades vendidas",
                Mostrar = o => o.Estado == EstadoOrden.Terminada ? Tema.Numero(o.Vendidas) : "—",
                Asignar = (o, t) =>
                {
                    if (o.Estado != EstadoOrden.Terminada) throw new FormatException("Solo las órdenes terminadas se venden.");
                    int vendidas = Entrada.Entero(t, 0, 10_000_000);
                    if (vendidas > o.Unidades) throw new FormatException($"No puede ser mayor que las {o.Unidades} latas producidas.");
                    o.UnidadesVendidas = vendidas == o.Unidades ? null : vendidas;
                },
            },
            new() { Titulo = "Inv. inicial de P.P.", Mostrar = o => Tema.Dinero(o.InventarioInicialProceso), Asignar = (o, t) => o.InventarioInicialProceso = Entrada.NoNegativo(t) },
        ], separacion: separacion);

    public static EditorTabla<Puesto> Personal(CasoCostos caso, int separacion = 0) =>
        new("Puestos de la planta (nómina mensual)", caso, caso.Puestos,
        [
            new() { Titulo = "Clave", Peso = 70, AlinearIzquierda = true, Mostrar = p => p.Clave, Asignar = (p, t) => p.Clave = Entrada.Texto(t) },
            new() { Titulo = "Puesto", Peso = 280, AlinearIzquierda = true, Mostrar = p => p.Nombre, Asignar = (p, t) => p.Nombre = Entrada.Texto(t) },
            new()
            {
                Titulo = "Tipo", Peso = 60,
                Mostrar = p => p.Clasificacion == ClasificacionManoObra.Directa ? "MOD" : "MOI",
                Opciones = () => ["MOD", "MOI"],
                Asignar = (p, t) => p.Clasificacion = t == "MOD" ? ClasificacionManoObra.Directa : ClasificacionManoObra.Indirecta,
            },
            new()
            {
                Titulo = "Departamento", Peso = 160,
                Mostrar = p => caso.Departamentos.FirstOrDefault(d => d.Clave == p.DepartamentoClave)?.Nombre ?? p.DepartamentoClave,
                Opciones = () => caso.Departamentos.Select(d => d.Nombre).ToList(),
                Asignar = (p, t) => p.DepartamentoClave = caso.Departamentos.First(d => d.Nombre == t).Clave,
            },
            new() { Titulo = "Trabajadores", Peso = 100, Mostrar = p => p.NumeroTrabajadores.ToString(), Asignar = (p, t) => p.NumeroTrabajadores = Entrada.Entero(t, 0, 10_000) },
            new() { Titulo = "Salario diario", Peso = 100, Mostrar = p => Tema.Dinero(p.SalarioDiario), Asignar = (p, t) => p.SalarioDiario = Entrada.NoNegativo(t) },
        ],
        crear: () => new Puesto
        {
            Clave = $"P-{caso.Puestos.Count + 1:00}",
            Nombre = "Nuevo puesto",
            Clasificacion = ClasificacionManoObra.Indirecta,
            DepartamentoClave = caso.Departamentos[0].Clave,
            NumeroTrabajadores = 1,
        },
        permitirEliminar: true, separacion: separacion);

    /// <summary>Matriz órdenes × departamentos productivos.</summary>
    public static EditorTabla<OrdenProduccion> HorasHombre(CasoCostos caso, int separacion = 0)
    {
        var columnas = new List<Columna<OrdenProduccion>> { new() { Titulo = "Orden", AlinearIzquierda = true, Mostrar = o => o.Id } };
        foreach (var depto in caso.Productivos)
        {
            columnas.Add(new()
            {
                Titulo = $"Depto. \"{depto.Clave}\" {depto.Nombre}",
                Mostrar = o => Tema.Numero(Horas(caso, o.Id, depto.Clave)),
                Asignar = (o, t) => AsignarHoras(caso, o.Id, depto.Clave, Entrada.NoNegativo(t)),
            });
        }
        columnas.Add(new()
        {
            Titulo = "Total HH",
            Mostrar = o => Tema.Numero(caso.HorasHombre.Where(h => h.OrdenId == o.Id).Sum(h => h.Horas)),
        });
        return new("Horas-Hombre de MOD por orden", caso, caso.Ordenes, columnas, separacion: separacion);
    }

    public static EditorTabla<Departamento> Departamentos(CasoCostos caso, int separacion = 0) =>
        new("Departamentos y bases del prorrateo primario", caso, caso.Departamentos,
        [
            new() { Titulo = "Clave", Peso = 50, AlinearIzquierda = true, Mostrar = d => d.Clave },
            new() { Titulo = "Departamento", Peso = 200, AlinearIzquierda = true, Mostrar = d => d.Nombre, Asignar = (d, t) => d.Nombre = Entrada.Texto(t) },
            new() { Titulo = "Tipo", Peso = 90, AlinearIzquierda = true, Mostrar = d => d.Tipo == TipoDepartamento.Productivo ? "Productivo" : "Servicio" },
            new() { Titulo = "m²", Mostrar = d => Tema.Numero(d.MetrosCuadrados), Asignar = (d, t) => d.MetrosCuadrados = Entrada.NoNegativo(t) },
            new() { Titulo = "kW", Mostrar = d => Tema.Numero(d.Kilowatts), Asignar = (d, t) => d.Kilowatts = Entrada.NoNegativo(t) },
            new() { Titulo = "Horas-Máquina", Mostrar = d => Tema.Numero(d.HorasMaquina), Asignar = (d, t) => d.HorasMaquina = Entrada.NoNegativo(t) },
        ], separacion: separacion);

    public static EditorTabla<CargoIndirecto> CargosIndirectos(CasoCostos caso, int separacion = 0) =>
        new("Cargos indirectos del periodo (la MOI sale de la nómina)", caso, caso.CargosIndirectos,
        [
            new() { Titulo = "Concepto", Peso = 160, AlinearIzquierda = true, Mostrar = c => c.Concepto, Asignar = (c, t) => c.Concepto = Entrada.Texto(t) },
            new() { Titulo = "Importe", Mostrar = c => Tema.Dinero(c.Importe), Asignar = (c, t) => c.Importe = Entrada.NoNegativo(t) },
            new()
            {
                Titulo = "Base del prorrateo primario", Peso = 160,
                Mostrar = c => c.Base.Nombre(),
                Opciones = () => Nombres<BaseProrrateo>(b => b.Nombre()),
                Asignar = (c, t) => c.Base = Desde<BaseProrrateo>(t, b => b.Nombre()),
            },
        ],
        crear: () => new CargoIndirecto { Concepto = "Nuevo cargo", Importe = 0, Base = BaseProrrateo.MetrosCuadrados },
        permitirEliminar: true, separacion: separacion);

    public static EditorTabla<RepartoServicio> RepartosServicio(CasoCostos caso, int separacion = 0) =>
        new("Prorrateo secundario: base de cada departamento de servicio", caso, caso.RepartosServicio,
        [
            new() { Titulo = "Departamento de servicio", Peso = 160, AlinearIzquierda = true, Mostrar = r => caso.Depto(r.DepartamentoServicio).Nombre },
            new()
            {
                Titulo = "Base del prorrateo secundario", Peso = 160,
                Mostrar = r => r.Base.Nombre(),
                Opciones = () => Nombres<BaseProrrateo>(b => b.Nombre()),
                Asignar = (r, t) => r.Base = Desde<BaseProrrateo>(t, b => b.Nombre()),
            },
        ], separacion: separacion);

    public static EditorParametros Parametros(CasoCostos caso, int separacion = 0) =>
        new("Parámetros del caso", caso,
        [
            new() { Etiqueta = "Empresa", Mostrar = () => caso.Empresa, Asignar = t => caso.Empresa = Entrada.Texto(t) },
            new() { Etiqueta = "Producto", Mostrar = () => caso.Producto, Asignar = t => caso.Producto = Entrada.Texto(t) },
            .. CamposCostos(caso),
            .. CamposNomina(caso),
            .. CamposResultados(caso),
        ], separacion);

    public static EditorParametros ParametrosNomina(CasoCostos caso, int separacion = 0) =>
        new("Parámetros de la nómina", caso, CamposNomina(caso), separacion);

    public static EditorParametros ParametrosCostos(CasoCostos caso, int separacion = 0) =>
        new("Parámetros del costeo", caso, CamposCostos(caso), separacion);

    public static EditorParametros ParametrosResultados(CasoCostos caso, int separacion = 0) =>
        new("Datos del estado de resultados", caso, CamposResultados(caso), separacion);

    private static List<Campo> CamposCostos(CasoCostos caso) =>
    [
        new()
        {
            Etiqueta = "Método de valuación para las órdenes",
            Mostrar = () => caso.MetodoParaOrdenes.Nombre(),
            Opciones = () => Nombres<MetodoValuacion>(m => m.Nombre()),
            Asignar = t => caso.MetodoParaOrdenes = Desde<MetodoValuacion>(t, m => m.Nombre()),
            Ayuda = "Con este método se costea la materia prima de cada orden.",
        },
        new()
        {
            Etiqueta = "Base del prorrateo final",
            Mostrar = () => caso.BaseProrrateoFinal.Nombre(),
            Opciones = () => Calculos.Prorrateos.BasesFinales.Select(b => b.Nombre()).ToList(),
            Asignar = t => caso.BaseProrrateoFinal = Desde<BaseProrrateo>(t, b => b.Nombre()),
        },
        new() { Etiqueta = "Margen de utilidad sobre el costo", Mostrar = () => Tema.Porcentaje(caso.MargenUtilidad), Asignar = t => caso.MargenUtilidad = Entrada.Porcentaje(t), Ayuda = "P.V. = C.U.P. × (1 + margen). Ejemplo: 60 %" },
    ];

    private static List<Campo> CamposNomina(CasoCostos caso) =>
    [
        new() { Etiqueta = "Días trabajados (nómina)", Mostrar = () => caso.DiasNomina.ToString(), Asignar = t => caso.DiasNomina = Entrada.Entero(t, 1, 31), Ayuda = "Sueldo normal = trabajadores × salario diario × días." },
        new() { Etiqueta = "Retención de ISR (nómina)", Mostrar = () => Tema.Porcentaje(caso.TasaIsrNomina), Asignar = t => caso.TasaIsrNomina = Entrada.Porcentaje(t), Ayuda = "Sobre el total de percepciones." },
        new() { Etiqueta = "Cuota obrera IMSS (nómina)", Mostrar = () => Tema.Porcentaje(caso.TasaImssNomina), Asignar = t => caso.TasaImssNomina = Entrada.Porcentaje(t), Ayuda = "Sobre el total de percepciones." },
    ];

    private static List<Campo> CamposResultados(CasoCostos caso)
    {
        var er = caso.EstadoResultados;
        return
        [
            new()
            {
                Etiqueta = "Ventas del estado de resultados",
                Mostrar = () => er.OrigenVentas.Nombre(),
                Opciones = () => Nombres<OrigenVentas>(o => o.Nombre()),
                Asignar = t => er.OrigenVentas = Desde<OrigenVentas>(t, o => o.Nombre()),
                Ayuda = "Capturadas (como en el proyecto) o calculadas con el precio de venta.",
            },
            new() { Etiqueta = "Ventas netas capturadas", Mostrar = () => Tema.Dinero(er.VentasNetas), Asignar = t => er.VentasNetas = Entrada.NoNegativo(t) },
            new() { Etiqueta = "Inv. inicial de producción terminada", Mostrar = () => Tema.Dinero(er.InventarioInicialTerminados), Asignar = t => er.InventarioInicialTerminados = Entrada.NoNegativo(t) },
            new() { Etiqueta = "Gastos de operación", Mostrar = () => Tema.Dinero(er.GastosOperacion), Asignar = t => er.GastosOperacion = Entrada.NoNegativo(t) },
            new() { Etiqueta = "ISR", Mostrar = () => Tema.Porcentaje(er.TasaIsr), Asignar = t => er.TasaIsr = Entrada.Porcentaje(t), Ayuda = "Sobre la utilidad de operación." },
            new() { Etiqueta = "PTU", Mostrar = () => Tema.Porcentaje(er.TasaPtu), Asignar = t => er.TasaPtu = Entrada.Porcentaje(t), Ayuda = "Sobre la utilidad de operación." },
        ];
    }

    /// <summary>Percepciones y deducciones de cada puesto (formato de nómina).</summary>
    public static EditorTabla<Puesto> NominaPuestos(CasoCostos caso, int separacion = 0) =>
        new("Tiempo extra y otras deducciones por puesto (importes del periodo)", caso, caso.Puestos,
        [
            new() { Titulo = "Clave", Peso = 70, AlinearIzquierda = true, Mostrar = p => p.Clave },
            new() { Titulo = "Puesto", Peso = 260, AlinearIzquierda = true, Mostrar = p => p.Nombre },
            new() { Titulo = "Tiempo extra", Peso = 95, Mostrar = p => Tema.Dinero(p.TiempoExtra), Asignar = (p, t) => p.TiempoExtra = Entrada.NoNegativo(t) },
            new() { Titulo = "Cuota sindical", Peso = 95, Mostrar = p => Tema.Dinero(p.CuotaSindical), Asignar = (p, t) => p.CuotaSindical = Entrada.NoNegativo(t) },
            new() { Titulo = "Caja de ahorro", Peso = 95, Mostrar = p => Tema.Dinero(p.CajaAhorro), Asignar = (p, t) => p.CajaAhorro = Entrada.NoNegativo(t) },
            new() { Titulo = "Anticipo", Peso = 90, Mostrar = p => Tema.Dinero(p.AnticipoSueldos), Asignar = (p, t) => p.AnticipoSueldos = Entrada.NoNegativo(t) },
        ], separacion: separacion);

    private static decimal Horas(CasoCostos caso, string orden, string depto) =>
        caso.HorasHombre.Where(h => h.OrdenId == orden && h.DepartamentoClave == depto).Sum(h => h.Horas);

    private static void AsignarHoras(CasoCostos caso, string orden, string depto, decimal horas)
    {
        caso.HorasHombre.RemoveAll(h => h.OrdenId == orden && h.DepartamentoClave == depto);
        caso.HorasHombre.Add(new HorasHombreOrden { OrdenId = orden, DepartamentoClave = depto, Horas = horas });
    }

    private static IReadOnlyList<string> Nombres<TEnum>(Func<TEnum, string> nombre) where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Select(nombre).ToList();

    private static TEnum Desde<TEnum>(string texto, Func<TEnum, string> nombre) where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().First(v => nombre(v) == texto);
}
