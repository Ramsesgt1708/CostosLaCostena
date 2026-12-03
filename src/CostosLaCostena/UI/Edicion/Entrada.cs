using System.Globalization;

namespace CostosLaCostena.UI.Edicion;

/// <summary>
/// Convierte lo que escribe el usuario en números. Acepta "$1,200.50", "1200.5", "60 %", etc.
/// Si el texto no es válido lanza <see cref="FormatException"/> con un mensaje para mostrar.
/// </summary>
public static class Entrada
{
    public static decimal Decimal(string? texto)
    {
        string limpio = (texto ?? "").Replace("$", "").Replace(",", "").Replace("%", "").Trim();
        if (limpio.Length == 0) throw new FormatException("Escribe un número.");
        if (!decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor))
            throw new FormatException($"«{texto}» no es un número válido.");
        return valor;
    }

    public static decimal Positivo(string? texto)
    {
        decimal valor = Decimal(texto);
        if (valor <= 0) throw new FormatException("Debe ser mayor que cero.");
        return valor;
    }

    public static decimal NoNegativo(string? texto)
    {
        decimal valor = Decimal(texto);
        if (valor < 0) throw new FormatException("No puede ser negativo.");
        return valor;
    }

    public static int Entero(string? texto, int minimo, int maximo)
    {
        decimal valor = Decimal(texto);
        if (valor != Math.Truncate(valor)) throw new FormatException("Debe ser un número entero.");
        if (valor < minimo || valor > maximo) throw new FormatException($"Debe estar entre {minimo} y {maximo}.");
        return (int)valor;
    }

    /// <summary>"60" o "60 %" → 0.60</summary>
    public static decimal Porcentaje(string? texto)
    {
        decimal valor = Decimal(texto);
        if (valor < 0 || valor > 100) throw new FormatException("Debe estar entre 0 y 100 %.");
        return valor / 100m;
    }

    public static string Texto(string? texto)
    {
        string limpio = (texto ?? "").Trim();
        if (limpio.Length == 0) throw new FormatException("No puede quedar vacío.");
        return limpio;
    }
}
