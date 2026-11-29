using SP = ScottPlot;

namespace SistemaContable.Presentacion.View.Reportes
{
    internal static class GeneradorGraficos
    {
        private const int Ancho = 1400;
        private const int Alto = 560;

        private static readonly SP.Color Verde = SP.Color.FromHex("#16A34A");
        private static readonly SP.Color Rojo = SP.Color.FromHex("#DC2626");
        private static readonly SP.Color Azul = SP.Color.FromHex("#2563EB");

        /// <summary>Barras horizontales (el primer elemento queda arriba).</summary>
        public static byte[] BarrasHorizontales(string titulo, string[] etiquetas, double[] valores, bool esIngreso)
        {
            var plt = new SP.Plot();
            plt.Title(titulo);

            int n = valores.Length;
            var barras = new SP.Bar[n];
            for (int i = 0; i < n; i++)
            {
                barras[i] = new SP.Bar
                {
                    Position = n - 1 - i,              // el mayor arriba
                    Value = valores[i],
                    FillColor = esIngreso ? Verde : Rojo,
                    Label = valores[i].ToString("N2")
                };
            }

            var grafico = plt.Add.Bars(barras);
            grafico.Horizontal = true;
            grafico.ValueLabelStyle.FontSize = 14;

            var ticks = etiquetas.Select((texto, i) => new SP.Tick(n - 1 - i, texto)).ToArray();
            plt.Axes.Left.TickGenerator = new SP.TickGenerators.NumericManual(ticks);
            plt.Axes.Left.MajorTickStyle.Length = 0;
            plt.Axes.Margins(left: 0);

            return plt.GetImageBytes(Ancho, Alto, SP.ImageFormat.Png);
        }

        /// <summary>Columnas verticales (por ejemplo, total por mes).</summary>
        public static byte[] Columnas(string titulo, string[] etiquetas, double[] valores, bool esIngreso)
        {
            var plt = new SP.Plot();
            plt.Title(titulo);

            var barras = valores.Select((v, i) => new SP.Bar
            {
                Position = i,
                Value = v,
                FillColor = esIngreso ? Verde : Rojo,
                Label = v > 0 ? v.ToString("N0") : string.Empty
            }).ToArray();

            var grafico = plt.Add.Bars(barras);
            grafico.ValueLabelStyle.FontSize = 13;

            var ticks = etiquetas.Select((texto, i) => new SP.Tick(i, texto)).ToArray();
            plt.Axes.Bottom.TickGenerator = new SP.TickGenerators.NumericManual(ticks);
            plt.Axes.Bottom.MajorTickStyle.Length = 0;
            plt.Axes.Margins(bottom: 0);

            return plt.GetImageBytes(Ancho, Alto, SP.ImageFormat.Png);
        }

        /// <summary>Ingresos y egresos por mes (barras agrupadas) con la línea de saldo.</summary>
        public static byte[] IngresosEgresos(string titulo, string[] meses, double[] ingresos, double[] egresos, double[] saldo)
        {
            var plt = new SP.Plot();
            plt.Title(titulo);

            var barras = new List<SP.Bar>();
            for (int i = 0; i < meses.Length; i++)
            {
                barras.Add(new SP.Bar { Position = i - 0.2, Value = ingresos[i], FillColor = Verde, Size = 0.38 });
                barras.Add(new SP.Bar { Position = i + 0.2, Value = egresos[i], FillColor = Rojo, Size = 0.38 });
            }
            plt.Add.Bars(barras.ToArray());

            double[] posiciones = Enumerable.Range(0, meses.Length).Select(i => (double)i).ToArray();
            var linea = plt.Add.Scatter(posiciones, saldo);
            linea.Color = Azul;
            linea.LineWidth = 3;
            linea.MarkerSize = 8;

            var ticks = meses.Select((texto, i) => new SP.Tick(i, texto)).ToArray();
            plt.Axes.Bottom.TickGenerator = new SP.TickGenerators.NumericManual(ticks);
            plt.Axes.Bottom.MajorTickStyle.Length = 0;

            plt.Legend.ManualItems.Add(new SP.LegendItem { LabelText = "Ingresos", FillColor = Verde });
            plt.Legend.ManualItems.Add(new SP.LegendItem { LabelText = "Egresos", FillColor = Rojo });
            plt.Legend.ManualItems.Add(new SP.LegendItem { LabelText = "Saldo", LineColor = Azul, LineWidth = 3 });
            plt.ShowLegend(SP.Alignment.UpperLeft);

            return plt.GetImageBytes(Ancho, Alto, SP.ImageFormat.Png);
        }
    }
}
