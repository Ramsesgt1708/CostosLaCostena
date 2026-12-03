namespace CostosLaCostena;

/// <summary>
/// Registro de errores inesperados: se guardan en %LOCALAPPDATA%\CostosLaCostena\errores.log
/// y se avisan al usuario sin cerrar la aplicación.
/// </summary>
public static class Errores
{
    public static string Archivo { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CostosLaCostena", "errores.log");

    private static bool _mostrando;

    /// <summary>Guarda el error en el archivo. Nunca lanza excepciones.</summary>
    public static void Registrar(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Archivo)!);
            File.AppendAllText(Archivo, $"==== {DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Si no se puede escribir el registro no hay nada más que hacer.
        }
    }

    /// <summary>Registra el error y lo muestra. Si ya hay un aviso abierto, solo lo registra.</summary>
    public static void Mostrar(Exception ex)
    {
        Registrar(ex);
        if (_mostrando) return;
        _mostrando = true;
        try
        {
            MessageBox.Show(
                "Ocurrió un error inesperado y esa última acción no se completó, pero la aplicación sigue abierta.\n\n" +
                $"Detalle: {ex.Message}\n\n" +
                "Si se repite, revisa el dato que acabas de cambiar o usa «Restaurar datos».\n" +
                $"El detalle técnico se guardó en:\n{Archivo}",
                "Costos La Costeña", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch
        {
            // Sin ventana disponible (por ejemplo al cerrar): basta con el registro.
        }
        finally
        {
            _mostrando = false;
        }
    }
}
