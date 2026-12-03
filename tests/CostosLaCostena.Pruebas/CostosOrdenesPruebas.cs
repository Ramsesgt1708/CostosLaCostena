using CostosLaCostena.Calculos;
using CostosLaCostena.Datos;
using CostosLaCostena.Modelo;

namespace CostosLaCostena.Pruebas;

/// <summary>
/// Cifras calculadas a mano con los datos del proyecto (papa con los consumos de la tarjeta:
/// 140, 60 y 80 kg). Nómina, cuotas y prorrateos coinciden con el documento del proyecto.
/// </summary>
public class CostosOrdenesPruebas
{
    private static CasoCostos Caso() => CasoLaCostena.Crear();

    [Fact]
    public void Nomina_GeneralDePlanta()
    {
        var n = Nomina.Calcular(Caso());
        Assert.Equal(99_000m, n.TotalPercepciones);
        Assert.Equal(60_000m, n.TotalMod);
        Assert.Equal(39_000m, n.TotalMoi);
        Assert.Equal(7_425m, n.TotalDeducciones);
        Assert.Equal(91_575m, n.TotalNeto);
        Assert.Empty(n.Advertencias);
    }

    [Fact]
    public void Nomina_AsientosCuadran()
    {
        var n = Nomina.Calcular(Caso());
        foreach (var asiento in n.Asientos)
            Assert.Equal(asiento.TotalCargos, asiento.TotalAbonos);
        Assert.Equal(99_000m, n.Asientos[0].TotalCargos);
    }

    [Theory]
    [InlineData("A", 80)]
    [InlineData("B", 90)]
    public void Nomina_CuotaPorHoraHombre(string depto, decimal cuota) =>
        Assert.Equal(cuota, Nomina.Calcular(Caso()).Cuotas.Single(c => c.Departamento.Clave == depto).Cuota);

    [Theory]
    [InlineData("ORD-101", 31_800)]
    [InlineData("ORD-102", 23_400)]
    [InlineData("ORD-103", 4_800)]
    public void Nomina_ModPorOrden(string orden, decimal mod) =>
        Assert.Equal(mod, Nomina.Calcular(Caso()).ModDe(orden));

    [Fact]
    public void Nomina_DiasYDeduccionesSeRecalculan()
    {
        var caso = Caso();
        caso.DiasNomina = 15;
        caso.Puestos[0].CuotaSindical = 500;
        var n = Nomina.Calcular(caso);
        Assert.Equal(49_500m, n.TotalPercepciones);
        Assert.Equal(49_500m * 0.075m + 500, n.TotalDeducciones);
    }

    [Theory]
    [InlineData("A", 20_200, 42_000)]
    [InlineData("B", 32_300, 44_000)]
    [InlineData("C", 14_000, 0)]
    [InlineData("D", 19_500, 0)]
    public void Prorrateos_PrimarioYSecundario(string depto, decimal primario, decimal secundario)
    {
        var caso = Caso();
        var p = Prorrateos.Calcular(caso, Nomina.Calcular(caso));
        Assert.Equal(primario, p.TotalPrimario(depto));
        Assert.Equal(secundario, p.TotalSecundario(depto));
        Assert.Equal(86_000m, p.TotalCargos);
    }

    [Theory]
    [InlineData("ORD-101", 45_200)]
    [InlineData("ORD-102", 32_400)]
    [InlineData("ORD-103", 8_400)]
    public void Prorrateos_Final(string orden, decimal ci)
    {
        var caso = Caso();
        var p = Prorrateos.Calcular(caso, Nomina.Calcular(caso));
        Assert.Equal(ci, p.CargosIndirectosDe(orden));
        Assert.Equal(140m, p.Final[0].Coeficiente);
        Assert.Equal(110m, p.Final[1].Coeficiente);
    }

    [Theory]
    [InlineData("ORD-101", 2_920, 79_920)]
    [InlineData("ORD-102", 1_420, 57_220)]
    [InlineData("ORD-103", 2_060, 15_260)]
    public void Costos_TotalProcesadoPorOrden(string orden, decimal mpd, decimal total)
    {
        var hoja = CostoProduccion.Calcular(Caso()).Hojas.Single(h => h.Orden.Id == orden);
        Assert.Equal(mpd, hoja.MateriaPrimaDirecta);
        Assert.Equal(total, hoja.TotalProcesado);
    }

    [Fact]
    public void Costos_UnitarioYPrecioDeVenta()
    {
        var hojas = CostoProduccion.Calcular(Caso()).Hojas;
        Assert.Equal(66.6m, hojas[0].CostoUnitario);
        Assert.Equal(106.56m, hojas[0].PrecioVenta);
        Assert.Equal(57.22m, hojas[1].CostoUnitario);
        Assert.Equal(91.552m, hojas[1].PrecioVenta);
        Assert.Null(hojas[2].CostoUnitario); // ORD-103 sigue en proceso
    }

    [Fact]
    public void Estados_CostoDeProduccionYDeLoVendido()
    {
        var e = EstadosFinancieros.Calcular(Caso()).CostoProduccionVendido;
        Assert.Equal(2_400m, e.Valor("Inventario inicial de materia prima"));
        Assert.Equal(7_100m, e.Valor("Compras netas de materia prima"));
        Assert.Equal(3_100m, e.Valor("Inventario final de materia prima"));
        Assert.Equal(6_400m, e.Valor("Materia prima directa utilizada"));
        Assert.Equal(66_400m, e.Valor("Costo primo"));
        Assert.Equal(152_400m, e.Valor("Costo de producción del periodo"));
        Assert.Equal(137_140m, e.Valor("Costo de la producción terminada"));
        Assert.Equal(137_140m, e.Valor("Costo de lo vendido"));
    }

    [Fact]
    public void Estados_Resultados()
    {
        var r = EstadosFinancieros.Calcular(Caso());
        Assert.Equal(250_000m, r.VentasNetas);
        Assert.Equal(112_860m, r.UtilidadBruta);
        Assert.Equal(80_000m, r.UtilidadOperacion);
        Assert.Equal(24_000m, r.Isr);
        Assert.Equal(8_000m, r.Ptu);
        Assert.Equal(48_000m, r.UtilidadNeta);
    }

    [Fact]
    public void Estados_VentasConPrecioYUnidadesVendidas()
    {
        var caso = Caso();
        caso.EstadoResultados.OrigenVentas = OrigenVentas.PrecioPorUnidades;
        caso.Ordenes[0].UnidadesVendidas = 600;
        var r = EstadosFinancieros.Calcular(caso);
        Assert.Equal(600 * 106.56m + 1_000 * 91.552m, r.VentasNetas);
        Assert.Equal(600 * 66.6m, r.CostoProduccionVendido.Valor("Inventario final de producción terminada"));
        Assert.Equal(137_140m - 600 * 66.6m, r.CostoVendido);
    }

    [Fact]
    public void Costos_CambianConElMetodo()
    {
        var caso = Caso();
        caso.MetodoParaOrdenes = MetodoValuacion.UEPS;
        var e = EstadosFinancieros.Calcular(caso).CostoProduccionVendido;
        var mpd = e.Valor("Materia prima directa utilizada");
        Assert.NotEqual(6_400m, mpd);
        Assert.Equal(mpd, CostoProduccion.Calcular(caso).Total(h => h.MateriaPrimaDirecta));
    }

    [Fact]
    public void Prorrateos_BaseEnCeroAvisa()
    {
        var caso = Caso();
        caso.HorasHombre.Clear();
        var p = Prorrateos.Calcular(caso, Nomina.Calcular(caso));
        Assert.NotEmpty(p.Advertencias);
        Assert.Equal(0m, p.CargosIndirectosDe("ORD-101"));
    }
}
