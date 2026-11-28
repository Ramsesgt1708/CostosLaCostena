namespace CostosLaCostena.UI.Modulos;

/// <summary>Lugar reservado para un módulo que todavía no se programa.</summary>
public sealed class PendienteModulo : UserControl
{
    public PendienteModulo(params string[] mostrara)
    {
        BackColor = Tema.Fondo;

        var tarjeta = new Panel
        {
            BackColor = Tema.Superficie,
            Size = new Size(640, 90 + mostrara.Length * 30),
            Location = new Point(0, 0),
            Padding = new Padding(28, 24, 28, 20),
        };
        tarjeta.Paint += (_, e) =>
            e.Graphics.DrawRectangle(new Pen(Tema.Borde), 0, 0, tarjeta.Width - 1, tarjeta.Height - 1);

        var lista = new Label
        {
            Text = string.Join("\n", mostrara.Select(m => "•  " + m)),
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
        };
        var titulo = new Label
        {
            Text = "Módulo en construcción. Mostrará:",
            Dock = DockStyle.Top,
            Height = 36,
            Font = Tema.Seccion,
            ForeColor = Tema.Acento,
        };

        tarjeta.Controls.Add(lista);
        tarjeta.Controls.Add(titulo);
        Controls.Add(tarjeta);
    }
}
