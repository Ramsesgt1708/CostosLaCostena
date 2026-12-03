using CostosLaCostena.Datos;
using CostosLaCostena.UI;

namespace CostosLaCostena;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Cualquier error inesperado se muestra y se guarda en un archivo, en lugar de cerrar la app sin aviso.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Errores.Mostrar(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) Errores.Registrar(ex);
        };

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(CasoLaCostena.Crear()));
    }
}
