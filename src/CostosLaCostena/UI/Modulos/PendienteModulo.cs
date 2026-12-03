using CostosLaCostena.UI.Controles;

namespace CostosLaCostena.UI.Modulos;

/// <summary>Lugar reservado para un módulo que todavía no se programa.</summary>
[System.ComponentModel.DesignerCategory("Code")]  // se arma en código; no abrir en el diseñador
public sealed class PendienteModulo : UserControl
{
    public PendienteModulo(params string[] mostrara)
    {
        BackColor = Tema.Fondo;

        var tarjeta = new Tarjeta
        {
            Size = new Size(Tema.Px(660), Tarjeta.AltoPara(mostrara.Length * Tema.Px(28) + Tema.Px(8), conTitulo: true)),
            Location = new Point(0, 0),
        };
        tarjeta.Controls.Add(new Label
        {
            Text = string.Join("\n", mostrara.Select(m => "•   " + m)),
            Dock = DockStyle.Fill,
            Font = Tema.Normal,
            ForeColor = Tema.TextoPrincipal,
            Padding = Tema.Margen(14, 4, 0, 0),
        });
        tarjeta.Controls.Add(new TituloSeccion("Módulo en construcción · mostrará:", Tema.Durazno));
        Controls.Add(tarjeta);
    }
}
