using ClosedXML.Excel;
using SistemaContable.Utilities;

namespace SistemaContable.Presentacion.View.Reportes
{
    internal static class ExportadorExcel
    {
        private static readonly XLColor ColorEncabezado = XLColor.FromHtml("#1E293B");
        private static readonly XLColor ColorTotal = XLColor.FromHtml("#F1F5F9");
        private static readonly XLColor ColorBorde = XLColor.FromHtml("#CBD5E1");
        private static readonly XLColor ColorGris = XLColor.FromHtml("#64748B");

        public static void Exportar(ReporteGenerado r, string ruta)
        {
            using var libro = new XLWorkbook();
            IXLWorksheet hoja = libro.Worksheets.Add("Reporte");
            int columnas = r.Columnas.Count;

            // Título
            hoja.Cell(1, 1).Value = r.Titulo;
            hoja.Cell(1, 1).Style.Font.Bold = true;
            hoja.Cell(1, 1).Style.Font.FontSize = 16;
            hoja.Cell(2, 1).Value = r.Subtitulo;
            hoja.Cell(2, 1).Style.Font.FontSize = 12;
            hoja.Cell(3, 1).Value = $"Generado el {DateTime.Now:dd/MM/yyyy HH:mm} por {Sesion.NombreCompleto}";
            hoja.Cell(3, 1).Style.Font.FontColor = ColorGris;
            hoja.Cell(3, 1).Style.Font.Italic = true;

            // Indicadores (título / valor / detalle), cada uno en su columna
            int fila = 5;
            for (int i = 0; i < r.Indicadores.Count; i++)
            {
                IndicadorReporte ind = r.Indicadores[i];
                int col = i * 2 + 1;
                hoja.Cell(fila, col).Value = ind.Titulo;
                hoja.Cell(fila, col).Style.Font.FontColor = ColorGris;
                hoja.Cell(fila + 1, col).Value = ind.Valor;
                hoja.Cell(fila + 1, col).Style.Font.Bold = true;
                hoja.Cell(fila + 1, col).Style.Font.FontSize = 13;
                hoja.Cell(fila + 2, col).Value = ind.Detalle;
                hoja.Cell(fila + 2, col).Style.Font.FontColor = ColorGris;
            }
            fila += 4;

            // Encabezado de la tabla
            int filaEncabezado = fila;
            for (int c = 0; c < columnas; c++)
                hoja.Cell(fila, c + 1).Value = r.Columnas[c].Titulo;

            IXLRange encabezado = hoja.Range(fila, 1, fila, columnas);
            encabezado.Style.Font.Bold = true;
            encabezado.Style.Font.FontColor = XLColor.White;
            encabezado.Style.Fill.BackgroundColor = ColorEncabezado;
            encabezado.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            fila++;

            // Datos
            foreach (object?[] valores in r.Filas)
                EscribirFila(hoja, fila++, valores, r.Columnas);

            // Total
            if (r.FilaTotal is not null)
            {
                EscribirFila(hoja, fila, r.FilaTotal, r.Columnas);
                IXLRange total = hoja.Range(fila, 1, fila, columnas);
                total.Style.Font.Bold = true;
                total.Style.Fill.BackgroundColor = ColorTotal;
                fila++;
            }

            // Bordes, ancho de columnas y encabezado fijo al desplazarse
            IXLRange tabla = hoja.Range(filaEncabezado, 1, fila - 1, columnas);
            tabla.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            tabla.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            tabla.Style.Border.OutsideBorderColor = ColorBorde;
            tabla.Style.Border.InsideBorderColor = ColorBorde;
            hoja.Columns(1, columnas).AdjustToContents(filaEncabezado, fila - 1);
            hoja.SheetView.FreezeRows(filaEncabezado);

            // Gráfico en una hoja aparte
            MemoryStream? imagen = null;
            try
            {
                if (r.Grafico is not null)
                {
                    IXLWorksheet hojaGrafico = libro.Worksheets.Add("Gráfico");
                    hojaGrafico.Cell(1, 1).Value = $"{r.Titulo} - {r.Subtitulo}";
                    hojaGrafico.Cell(1, 1).Style.Font.Bold = true;
                    hojaGrafico.Cell(1, 1).Style.Font.FontSize = 14;

                    imagen = new MemoryStream(r.Grafico);
                    hojaGrafico.AddPicture(imagen).MoveTo(hojaGrafico.Cell(3, 1)).WithSize(1050, 420);
                }

                libro.SaveAs(ruta);
            }
            finally
            {
                imagen?.Dispose();
            }
        }

        private static void EscribirFila(IXLWorksheet hoja, int fila, object?[] valores, List<ColumnaReporte> columnas)
        {
            for (int c = 0; c < columnas.Count; c++)
            {
                IXLCell celda = hoja.Cell(fila, c + 1);
                object? valor = c < valores.Length ? valores[c] : null;

                switch (valor)
                {
                    case decimal d: celda.Value = d; break;
                    case int i: celda.Value = i; break;
                    case double db: celda.Value = db; break;
                    case string s: celda.Value = s; break;
                    default: celda.Value = string.Empty; break;
                }

                if (columnas[c].Formato is string formato)
                {
                    celda.Style.NumberFormat.Format = formato;
                    celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }
            }
        }
    }
}
