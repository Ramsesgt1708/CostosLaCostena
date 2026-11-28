using System.Globalization;

namespace CostosLaCostena.UI;

/// <summary>Colores, fuentes y formatos usados en toda la aplicación.</summary>
public static class Tema
{
    public static readonly Color Primario = Color.FromArgb(30, 77, 58);       // verde oscuro
    public static readonly Color PrimarioClaro = Color.FromArgb(48, 108, 84);
    public static readonly Color Acento = Color.FromArgb(224, 122, 31);       // naranja zanahoria
    public static readonly Color Fondo = Color.FromArgb(245, 246, 244);
    public static readonly Color Superficie = Color.White;
    public static readonly Color Borde = Color.FromArgb(222, 226, 222);
    public static readonly Color TextoPrincipal = Color.FromArgb(33, 37, 41);
    public static readonly Color TextoSecundario = Color.FromArgb(102, 112, 107);
    public static readonly Color TextoSobrePrimario = Color.FromArgb(232, 242, 236);
    public static readonly Color FilaAlterna = Color.FromArgb(247, 250, 248);

    public static readonly Font Titulo = new("Segoe UI Semibold", 18f);
    public static readonly Font Subtitulo = new("Segoe UI", 10.5f);
    public static readonly Font Seccion = new("Segoe UI Semibold", 12f);
    public static readonly Font Normal = new("Segoe UI", 10f);
    public static readonly Font Negrita = new("Segoe UI Semibold", 10f);
    public static readonly Font Pequena = new("Segoe UI", 9f);

    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

    public static string Dinero(decimal valor) => valor.ToString("$#,##0.00", Cultura);
    public static string Dinero4(decimal valor) => valor.ToString("$#,##0.0000", Cultura);
    public static string Numero(decimal valor) => valor.ToString("#,##0.##", Cultura);
    public static string Porcentaje(decimal valor) => (valor * 100).ToString("0.##", Cultura) + " %";
}
