using CostosLaCostena.Calculos;
using CostosLaCostena.Datos;
using CostosLaCostena.Modelo;

namespace CostosLaCostena.Pruebas;

/// <summary>
/// Cifras esperadas calculadas a mano con los movimientos de marzo de la tarjeta de almacén (sección 2.3).
/// </summary>
public class ValuacionInventariosPruebas
{
    private static readonly CasoCostos Caso = CasoLaCostena.Crear();
    private static MateriaPrima Zanahoria => Caso.MateriasPrimas.Single(m => m.Clave == "MP-001");
    private static MateriaPrima Papa => Caso.MateriasPrimas.Single(m => m.Clave == "MP-003");

    public static TheoryData<string, MetodoValuacion, decimal, decimal, decimal, decimal, decimal> Esperados => new()
    {
        // materia, método, ORD-101, ORD-102, ORD-103, inventario final (kg), inventario final ($)
        { "MP-001", MetodoValuacion.PEPS,     1_480.00m, 700.00m, 1_040.00m,  90, 1_440.00m },
        { "MP-003", MetodoValuacion.PEPS,     1_440.00m, 720.00m, 1_020.00m, 120, 1_660.00m },
        { "MP-001", MetodoValuacion.UEPS,     1_600.00m, 750.00m, 1_120.00m,  90, 1_190.00m },
        { "MP-003", MetodoValuacion.UEPS,     1_600.00m, 780.00m, 1_120.00m, 120, 1_340.00m },
        { "MP-001", MetodoValuacion.Promedio, 1_546.67m, 697.22m, 1_057.05m,  90, 1_359.06m },
        { "MP-003", MetodoValuacion.Promedio, 1_527.27m, 717.27m, 1_038.18m, 120, 1_557.28m },
    };

    [Theory]
    [MemberData(nameof(Esperados))]
    public void CostoPorOrdenEInventarioFinal(string clave, MetodoValuacion metodo,
        decimal ord101, decimal ord102, decimal ord103, decimal kgFinal, decimal valorFinal)
    {
        var materia = Caso.MateriasPrimas.Single(m => m.Clave == clave);
        var tarjeta = ValuacionInventarios.Calcular(materia, metodo);

        Assert.Equal(ord101, tarjeta.ConsumoDe("ORD-101").Importe);
        Assert.Equal(ord102, tarjeta.ConsumoDe("ORD-102").Importe);
        Assert.Equal(ord103, tarjeta.ConsumoDe("ORD-103").Importe);
        Assert.Equal(kgFinal, tarjeta.UnidadesFinales);
        Assert.Equal(valorFinal, tarjeta.ValorFinal);
        Assert.Equal(valorFinal, tarjeta.ExistenciaFinal.Sum(c => c.Importe));
    }

    [Theory]
    [InlineData(MetodoValuacion.PEPS)]
    [InlineData(MetodoValuacion.UEPS)]
    [InlineData(MetodoValuacion.Promedio)]
    public void EntradasMenosSalidasIgualAInventarioFinal(MetodoValuacion metodo)
    {
        foreach (var materia in Caso.MateriasPrimas)
        {
            var tarjeta = ValuacionInventarios.Calcular(materia, metodo);
            Assert.Equal(tarjeta.TotalEntradas - tarjeta.TotalSalidas, tarjeta.ValorFinal);
        }
    }

    [Fact]
    public void KilosConsumidosSonLosDeLaTarjeta()
    {
        var zanahoria = ValuacionInventarios.Calcular(Zanahoria, MetodoValuacion.PEPS);
        var papa = ValuacionInventarios.Calcular(Papa, MetodoValuacion.PEPS);

        Assert.Equal([120m, 50m, 70m], zanahoria.ConsumosPorOrden.Select(c => c.Cantidad));
        Assert.Equal([140m, 60m, 80m], papa.ConsumosPorOrden.Select(c => c.Cantidad));
    }

    [Fact]
    public void PepsSeparaElConsumoPorCapas()
    {
        var tarjeta = ValuacionInventarios.Calcular(Zanahoria, MetodoValuacion.PEPS);
        var ord101 = tarjeta.Renglones.Where(r => r.OrdenId == "ORD-101").ToList();

        Assert.Equal(2, ord101.Count);
        Assert.Equal((100m, 12m), (ord101[0].Salida!.Value, ord101[0].CostoMedio!.Value));
        Assert.Equal((20m, 14m), (ord101[1].Salida!.Value, ord101[1].CostoMedio!.Value));
    }

    [Fact]
    public void ConsumoMayorALaExistenciaMarcaError()
    {
        var materia = new MateriaPrima { Clave = "X", Nombre = "Prueba", Unidad = "kg", DepartamentoConsumo = "A" };
        materia.Movimientos.Add(new MovimientoAlmacen { Dia = 1, Tipo = TipoMovimiento.InventarioInicial, Cantidad = 10, CostoUnitario = 5 });
        materia.Movimientos.Add(new MovimientoAlmacen { Dia = 2, Tipo = TipoMovimiento.Consumo, Cantidad = 11, OrdenId = "ORD-1" });

        Assert.Throws<InvalidOperationException>(() => ValuacionInventarios.Calcular(materia, MetodoValuacion.PEPS));
    }
}
