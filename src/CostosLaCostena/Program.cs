using CostosLaCostena.Datos;
using CostosLaCostena.UI;

namespace CostosLaCostena;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(CasoLaCostena.Crear()));
    }
}
