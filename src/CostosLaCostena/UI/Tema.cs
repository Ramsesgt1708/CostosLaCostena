using System.Drawing.Drawing2D;
using System.Globalization;

namespace CostosLaCostena.UI;

/// <summary>
/// Colores, fuentes y formatos de toda la aplicación.
/// La paleta es la del documento del proyecto: azul petróleo de los títulos, rojo de los encabezados,
/// guinda de los estados financieros, celeste de las tablas y durazno/amarillo de las materias primas.
/// </summary>
public static class Tema
{
    // Paleta del documento
    public static readonly Color Primario = Color.FromArgb(11, 66, 99);          // azul petróleo (títulos)
    public static readonly Color PrimarioOscuro = Color.FromArgb(7, 46, 70);
    public static readonly Color PrimarioClaro = Color.FromArgb(28, 92, 130);
    public static readonly Color Rojo = Color.FromArgb(192, 0, 0);               // encabezados de sección
    public static readonly Color Guinda = Color.FromArgb(116, 20, 16);           // estados financieros
    public static readonly Color Celeste = Color.FromArgb(64, 168, 224);         // bordes de tablas
    public static readonly Color CelesteClaro = Color.FromArgb(226, 241, 250);   // relleno de tablas
    public static readonly Color Durazno = Color.FromArgb(242, 164, 127);        // zanahoria
    public static readonly Color Amarillo = Color.FromArgb(240, 196, 70);        // papa

    // Superficies y texto
    public static readonly Color Fondo = Color.FromArgb(242, 246, 249);
    public static readonly Color Superficie = Color.White;
    public static readonly Color Borde = Color.FromArgb(220, 229, 236);
    public static readonly Color TextoPrincipal = Color.FromArgb(28, 37, 46);
    public static readonly Color TextoSecundario = Color.FromArgb(95, 110, 124);
    public static readonly Color TextoMenu = Color.FromArgb(200, 220, 233);
    public static readonly Color FilaAlterna = Color.FromArgb(248, 251, 253);
    public static readonly Color FilaSeleccion = Color.FromArgb(211, 232, 245);
    public static readonly Color FilaTotal = Color.FromArgb(226, 241, 250);
    public static readonly Color CeldaEditable = Color.FromArgb(255, 249, 228);          // datos que el usuario puede cambiar
    public static readonly Color CeldaEditableSeleccion = Color.FromArgb(253, 233, 170);

    public static readonly Font Titulo = new("Segoe UI Semibold", 18f);
    public static readonly Font Subtitulo = new("Segoe UI", 10.5f);
    public static readonly Font Seccion = new("Segoe UI Semibold", 11.5f);
    public static readonly Font Normal = new("Segoe UI", 10f);
    public static readonly Font Negrita = new("Segoe UI Semibold", 10f);
    public static readonly Font Pequena = new("Segoe UI", 9f);
    public static readonly Font Etiqueta = new("Segoe UI Semibold", 8.5f);
    public static readonly Font Cifra = new("Segoe UI Semibold", 22f);
    public static readonly Font Iconos = new("Segoe MDL2 Assets", 12f);

    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

    // ---------- Escala de pantalla ----------
    // Las medidas del diseño están en píxeles a 100 % (96 DPI). Las fuentes (en puntos) ya crecen
    // con la escala de Windows; con Px() las medidas fijas crecen igual y nada se corta a 125 % o 150 %.
    // La app es SystemAware, así que el factor es fijo mientras corre.

    /// <summary>Escala de la pantalla: 1 = 100 %, 1.5 = 150 %.</summary>
    public static readonly float Escala = CalcularEscala();

    public static int Px(int valor) => (int)Math.Round(valor * Escala);
    public static float Px(float valor) => valor * Escala;
    public static Padding Margen(int izquierda, int arriba, int derecha, int abajo) =>
        new(Px(izquierda), Px(arriba), Px(derecha), Px(abajo));
    public static Point Punto(int x, int y) => new(Px(x), Px(y));
    public static Size Tamano(int ancho, int alto) => new(Px(ancho), Px(alto));
    public static Rectangle Rect(int x, int y, int ancho, int alto) => new(Px(x), Px(y), Px(ancho), Px(alto));

    private static float CalcularEscala()
    {
        try
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1f, g.DpiX / 96f);
        }
        catch
        {
            return 1f;
        }
    }

    public static string Dinero(decimal valor) => valor.ToString("$#,##0.00", Cultura);
    public static string Dinero4(decimal valor) => valor.ToString("$#,##0.0000", Cultura);
    public static string Numero(decimal valor) => valor.ToString("#,##0.##", Cultura);
    public static string Porcentaje(decimal valor) => (valor * 100).ToString("0.##", Cultura) + " %";

    /// <summary>Color de cada materia prima, igual que sus tablas en el documento.</summary>
    public static Color ColorMateria(string clave) => clave switch
    {
        "MP-001" => Durazno,
        "MP-003" => Amarillo,
        _ => Celeste,
    };

    /// <summary>Rectángulo con esquinas redondeadas.</summary>
    public static GraphicsPath Redondeado(RectangleF r, float radio)
    {
        float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        if (d <= 0)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
