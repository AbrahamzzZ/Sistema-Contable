namespace SistemaContable.Presentacion.View.Reportes
{
    /// <summary>Columna de un reporte. Formato null = texto; con formato = número alineado a la derecha.</summary>
    internal sealed record ColumnaReporte(string Titulo, string? Formato = null);

    /// <summary>Tarjeta de indicador del reporte.</summary>
    internal sealed record IndicadorReporte(string Titulo, string Valor, string Detalle, Color Acento, Color? ColorValor = null);

    /// <summary>Reporte listo para mostrar en pantalla, exportar a Excel o a PDF.</summary>
    internal sealed class ReporteGenerado
    {
        public const string FormatoMoneda = "$ #,##0.00";
        public const string FormatoEntero = "#,##0";
        public const string FormatoPorcentaje = "0.0%";
        public required string Titulo { get; init; }
        public required string Subtitulo { get; init; }
        public required string NombreArchivo { get; init; }
        public bool Horizontal { get; init; }
        public List<IndicadorReporte> Indicadores { get; } = new();
        public List<ColumnaReporte> Columnas { get; } = new();
        public List<object?[]> Filas { get; } = new();
        public object?[]? FilaTotal { get; set; }
        public byte[]? Grafico { get; set; }
        public bool SinDatos => Filas.Count == 0;
    }
}
