using SistemaContable.Entidad;
using SistemaContable.Negocio;
using SistemaContable.Presentacion.Ui;
using System.Globalization;

namespace SistemaContable.Presentacion.View.Reportes
{
    internal static class ConstructorReportes
    {
        private static readonly CultureInfo Es = new("es-EC");
        private static readonly string[] MesesCortos =
            { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };

        public static ReporteGenerado Mensual(ReporteService servicio, int anio, int mes, string tipo)
        {
            bool esIngreso = tipo == TipoMovimiento.Ingreso;
            string concepto = esIngreso ? "ingresos" : "gastos";
            Color color = esIngreso ? Tema.Ingreso : Tema.Egreso;

            List<ReporteMensualFila> datos = servicio.Mensual(anio, mes, tipo)
                                                     .OrderByDescending(f => f.Total).ToList();
            decimal total = datos.Sum(f => f.Total);
            int movimientos = datos.Sum(f => f.Cantidad);

            var r = new ReporteGenerado
            {
                Titulo = $"Reporte mensual de {concepto}",
                Subtitulo = $"{NombreMes(mes)} de {anio}",
                NombreArchivo = $"Reporte_{Capital(concepto)}_{anio}-{mes:00}"
            };

            r.Columnas.Add(new ColumnaReporte("Grupo"));
            r.Columnas.Add(new ColumnaReporte("Categoría"));
            r.Columnas.Add(new ColumnaReporte("Movimientos", ReporteGenerado.FormatoEntero));
            r.Columnas.Add(new ColumnaReporte("Total", ReporteGenerado.FormatoMoneda));
            r.Columnas.Add(new ColumnaReporte("% del total", ReporteGenerado.FormatoPorcentaje));

            foreach (ReporteMensualFila f in datos)
                r.Filas.Add(new object?[] { f.Grupo, f.Categoria, f.Cantidad, f.Total, Fraccion(f.Total, total) });

            r.FilaTotal = new object?[] { "TOTAL", string.Empty, movimientos, total, total == 0 ? 0m : 1m };

            ReporteMensualFila? mayor = datos.FirstOrDefault();
            r.Indicadores.Add(new IndicadorReporte($"Total de {concepto}", Tema.Moneda(total), $"{datos.Count} categoría(s)", color, color));
            r.Indicadores.Add(new IndicadorReporte("Movimientos", movimientos.ToString("N0"), "Registros del mes", Tema.Primario));
            r.Indicadores.Add(new IndicadorReporte("Categoría principal",
                mayor is null ? "—" : Tema.Moneda(mayor.Total),
                mayor is null ? "Sin movimientos" : $"{mayor.Categoria} ({Fraccion(mayor.Total, total):0.0%})",
                Tema.Primario));

            if (total > 0)
            {
                var top = datos.Take(12).ToList(); 
                r.Grafico = GeneradorGraficos.BarrasHorizontales(
                    $"{Capital(concepto)} por categoría - {NombreMes(mes)} {anio}",
                    top.Select(f => f.Categoria).ToArray(),
                    top.Select(f => (double)f.Total).ToArray(),
                    esIngreso);
            }

            return r;
        }

        // ---------------------------------------------------------------
        // 2. ANUAL POR CATEGORÍA (MES A MES)
        // ---------------------------------------------------------------
        public static ReporteGenerado Anual(ReporteService servicio, int anio, string tipo)
        {
            bool esIngreso = tipo == TipoMovimiento.Ingreso;
            string concepto = esIngreso ? "ingresos" : "gastos";
            Color color = esIngreso ? Tema.Ingreso : Tema.Egreso;

            List<ReporteAnualFila> datos = servicio.Anual(anio, tipo);

            var porMes = new decimal[12];
            foreach (ReporteAnualFila f in datos)
            {
                decimal[] valores = ValoresMes(f);
                for (int i = 0; i < 12; i++)
                    porMes[i] += valores[i];
            }

            decimal total = porMes.Sum();
            int mesesTranscurridos = anio == DateTime.Today.Year ? DateTime.Today.Month : 12;
            int indiceMayor = Array.IndexOf(porMes, porMes.Max());

            var r = new ReporteGenerado
            {
                Titulo = $"Reporte anual de {concepto} por categoría",
                Subtitulo = $"Año {anio}",
                NombreArchivo = $"Reporte_Anual_{Capital(concepto)}_{anio}",
                Horizontal = true
            };

            r.Columnas.Add(new ColumnaReporte("Grupo"));
            r.Columnas.Add(new ColumnaReporte("Categoría"));
            foreach (string mes in MesesCortos)
                r.Columnas.Add(new ColumnaReporte(mes, ReporteGenerado.FormatoMoneda));
            r.Columnas.Add(new ColumnaReporte("Total", ReporteGenerado.FormatoMoneda));

            foreach (ReporteAnualFila f in datos)
            {
                r.Filas.Add(new object?[] { f.Grupo, f.Categoria }
                    .Concat(ValoresMes(f).Select(v => (object?)v))
                    .Append(f.Total)
                    .ToArray());
            }

            r.FilaTotal = new object?[] { "TOTAL", string.Empty }
                .Concat(porMes.Select(v => (object?)v))
                .Append(total)
                .ToArray();

            r.Indicadores.Add(new IndicadorReporte($"Total de {concepto} {anio}", Tema.Moneda(total), $"{datos.Count} categoría(s)", color, color));
            r.Indicadores.Add(new IndicadorReporte("Promedio mensual", Tema.Moneda(total / mesesTranscurridos),
                $"Sobre {mesesTranscurridos} mes(es)", Tema.Primario));
            r.Indicadores.Add(new IndicadorReporte("Mes más alto",
                total == 0 ? "—" : Tema.Moneda(porMes[indiceMayor]),
                total == 0 ? "Sin movimientos" : NombreMes(indiceMayor + 1),
                Tema.Primario));

            if (total > 0)
            {
                r.Grafico = GeneradorGraficos.Columnas(
                    $"{Capital(concepto)} por mes - {anio}",
                    MesesCortos, porMes.Select(v => (double)v).ToArray(), esIngreso);
            }

            return r;
        }

        // ---------------------------------------------------------------
        // 3. RESUMEN ANUAL: INGRESOS VS. EGRESOS
        // ---------------------------------------------------------------
        public static ReporteGenerado ResumenAnual(ReporteService servicio, int anio)
        {
            List<ResumenMensualFila> datos = servicio.ResumenAnual(anio);

            decimal ingresos = datos.Sum(f => f.Ingresos);
            decimal egresos = datos.Sum(f => f.Egresos);
            decimal saldo = datos.Sum(f => f.Saldo);

            var r = new ReporteGenerado
            {
                Titulo = "Resumen anual: ingresos vs. egresos",
                Subtitulo = $"Año {anio}",
                NombreArchivo = $"Resumen_Anual_{anio}"
            };

            r.Columnas.Add(new ColumnaReporte("Mes"));
            r.Columnas.Add(new ColumnaReporte("Ingresos", ReporteGenerado.FormatoMoneda));
            r.Columnas.Add(new ColumnaReporte("Egresos", ReporteGenerado.FormatoMoneda));
            r.Columnas.Add(new ColumnaReporte("Saldo", ReporteGenerado.FormatoMoneda));

            foreach (ResumenMensualFila f in datos)
                r.Filas.Add(new object?[] { f.NombreMes, f.Ingresos, f.Egresos, f.Saldo });

            r.FilaTotal = new object?[] { "TOTAL", ingresos, egresos, saldo };

            ResumenMensualFila? mayorGasto = datos.Where(f => f.Egresos > 0).OrderByDescending(f => f.Egresos).FirstOrDefault();
            int mesesConDeficit = datos.Count(f => f.Saldo < 0);

            r.Indicadores.Add(new IndicadorReporte($"Ingresos {anio}", Tema.Moneda(ingresos), "Diezmos, ofrendas y otros", Tema.Ingreso, Tema.Ingreso));
            r.Indicadores.Add(new IndicadorReporte($"Egresos {anio}", Tema.Moneda(egresos),
                mayorGasto is null ? "Sin gastos" : $"Mayor gasto en {mayorGasto.NombreMes.ToLower()}", Tema.Egreso, Tema.Egreso));
            r.Indicadores.Add(new IndicadorReporte($"Saldo {anio}", Tema.Moneda(saldo),
                mesesConDeficit == 0 ? "Ningún mes en déficit" : $"{mesesConDeficit} mes(es) en déficit",
                Tema.Primario, saldo < 0 ? Tema.Egreso : Tema.Texto));

            if (ingresos > 0 || egresos > 0)
            {
                r.Grafico = GeneradorGraficos.IngresosEgresos(
                    $"Ingresos, egresos y saldo por mes - {anio}",
                    MesesCortos,
                    datos.Select(f => (double)f.Ingresos).ToArray(),
                    datos.Select(f => (double)f.Egresos).ToArray(),
                    datos.Select(f => (double)f.Saldo).ToArray());
            }

            return r;
        }

        public static string NombreMes(int mes) =>
            Es.TextInfo.ToTitleCase(Es.DateTimeFormat.GetMonthName(mes));

        private static decimal[] ValoresMes(ReporteAnualFila f) =>
            new[] { f.Ene, f.Feb, f.Mar, f.Abr, f.May, f.Jun, f.Jul, f.Ago, f.Sep, f.Oct, f.Nov, f.Dic };

        private static decimal Fraccion(decimal parte, decimal total) =>
            total == 0 ? 0m : parte / total;

        private static string Capital(string texto) =>
            string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0]) + texto[1..];
    }
}
