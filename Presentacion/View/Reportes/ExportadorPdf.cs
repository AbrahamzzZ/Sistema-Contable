using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SistemaContable.Utilities;

namespace SistemaContable.Presentacion.View.Reportes
{
    internal static class ExportadorPdf
    {
        private const string Oscuro = "#0F172A";
        private const string Gris = "#64748B";
        private const string Borde = "#E2E8F0";
        private const string FondoSuave = "#F8FAFC";

        static ExportadorPdf()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void Exportar(ReporteGenerado r, string ruta)
        {
            byte[]? logo = CargarLogo();
            float tamanoTexto = r.Columnas.Count > 8 ? 7 : 9; 

            Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    pagina.Size(r.Horizontal ? PageSizes.A4.Landscape() : PageSizes.A4);
                    pagina.Margin(28);
                    pagina.DefaultTextStyle(t => t.FontSize(tamanoTexto).FontColor(Oscuro));

                    pagina.Header().Element(c => Encabezado(c, r, logo));

                    pagina.Content().PaddingVertical(12).Column(columna =>
                    {
                        columna.Spacing(14);

                        if (r.Indicadores.Count > 0)
                            columna.Item().Element(c => Indicadores(c, r));

                        if (r.Grafico is not null)
                            columna.Item().Image(r.Grafico).FitWidth();

                        if (r.SinDatos)
                            columna.Item().Text("No hay datos para el período seleccionado.").Italic().FontColor(Gris);
                        else
                            columna.Item().Element(c => Tabla(c, r));
                    });

                    pagina.Footer().Row(fila =>
                    {
                        fila.RelativeItem()
                            .Text($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm} por {Sesion.NombreCompleto}")
                            .FontSize(7).FontColor(Gris);

                        fila.RelativeItem().AlignRight().Text(t =>
                        {
                            t.DefaultTextStyle(s => s.FontSize(7).FontColor(Gris));
                            t.Span("Página ");
                            t.CurrentPageNumber();
                            t.Span(" de ");
                            t.TotalPages();
                        });
                    });
                });
            }).GeneratePdf(ruta);
        }

        private static void Encabezado(IContainer contenedor, ReporteGenerado r, byte[]? logo)
        {
            contenedor.BorderBottom(1).BorderColor(Borde).PaddingBottom(8).Row(fila =>
            {
                if (logo is not null)
                    fila.ConstantItem(46).Height(46).Image(logo).FitArea();

                fila.RelativeItem().PaddingLeft(logo is null ? 0 : 10).Column(columna =>
                {
                    columna.Item().Text("Sistema Contable").FontSize(9).FontColor(Gris);
                    columna.Item().Text(r.Titulo).FontSize(16).Bold();
                    columna.Item().Text(r.Subtitulo).FontSize(10).FontColor(Gris);
                });
            });
        }

        private static void Indicadores(IContainer contenedor, ReporteGenerado r)
        {
            contenedor.Row(fila =>
            {
                fila.Spacing(10);

                foreach (IndicadorReporte ind in r.Indicadores)
                {
                    fila.RelativeItem().Border(1).BorderColor(Borde).Background(FondoSuave).Padding(8).Column(columna =>
                    {
                        columna.Item().Text(ind.Titulo).FontSize(8).FontColor(Gris);
                        columna.Item().Text(ind.Valor).FontSize(13).Bold();
                        if (!string.IsNullOrEmpty(ind.Detalle))
                            columna.Item().Text(ind.Detalle).FontSize(7).FontColor(Gris);
                    });
                }
            });
        }

        private static void Tabla(IContainer contenedor, ReporteGenerado r)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    foreach (ColumnaReporte col in r.Columnas)
                    {
                        if (col.Formato is null)
                            columnas.RelativeColumn(2);
                        else
                            columnas.RelativeColumn();
                    }
                });

                tabla.Header(encabezado =>
                {
                    foreach (ColumnaReporte col in r.Columnas)
                    {
                        IContainer celda = encabezado.Cell().Background("#1E293B").Padding(4);
                        if (col.Formato is not null)
                            celda = celda.AlignRight();
                        celda.Text(col.Titulo).FontColor("#FFFFFF").Bold();
                    }
                });

                foreach (object?[] valores in r.Filas)
                    Fila(tabla, r, valores, esTotal: false);

                if (r.FilaTotal is not null)
                    Fila(tabla, r, r.FilaTotal, esTotal: true);
            });
        }

        private static void Fila(TableDescriptor tabla, ReporteGenerado r, object?[] valores, bool esTotal)
        {
            for (int i = 0; i < r.Columnas.Count; i++)
            {
                ColumnaReporte col = r.Columnas[i];
                object? valor = i < valores.Length ? valores[i] : null;

                IContainer celda = tabla.Cell()
                    .BorderBottom(0.5f).BorderColor(Borde)
                    .Background(esTotal ? "#F1F5F9" : "#FFFFFF")
                    .PaddingVertical(3).PaddingHorizontal(4);

                if (col.Formato is not null)
                    celda = celda.AlignRight();

                var texto = celda.Text(Formatear(valor, col.Formato));
                if (esTotal)
                    texto.Bold();
            }
        }

        private static string Formatear(object? valor, string? formato) => valor switch
        {
            decimal d => formato is null ? d.ToString() : d.ToString(formato),
            int i => formato is null ? i.ToString() : i.ToString(formato),
            double db => formato is null ? db.ToString() : db.ToString(formato),
            string s => s,
            _ => string.Empty
        };

        private static byte[]? CargarLogo()
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "Resource", "Logo-Iglesia.png");
            return File.Exists(ruta) ? File.ReadAllBytes(ruta) : null;
        }
    }
}
