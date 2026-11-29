using SistemaContable.Entidad;
using SistemaContable.Negocio;
using SistemaContable.Presentacion.Ui;
using SistemaContable.Presentacion.Ui.Controles;
using SistemaContable.Utilities;
using System.Diagnostics;

namespace SistemaContable.Presentacion.View.Reportes
{
    public class VistaReportes : UserControl, IVistaConAccion
    {
        private const int RepMensual = 0;
        private const int RepAnual = 1;
        private const int RepResumen = 2;

        private static readonly Font FuenteTotal = new(Tema.Fuente, FontStyle.Bold);

        private readonly ReporteService _service = new();

        private readonly ComboBox _reporte = Tema.Combo();
        private readonly ComboBox _anio = Tema.Combo();
        private readonly ComboBox _mes = Tema.Combo();
        private readonly ComboBox _tipo = Tema.Combo();
        private readonly Boton _btnGenerar = new() { Text = "Generar reporte", Estilo = EstiloBoton.Primario };
        private readonly Boton _btnExcel = new() { Text = "Exportar a Excel", Estilo = EstiloBoton.Exito, Enabled = false };
        private readonly Boton _btnPdf = new() { Text = "Exportar a PDF", Estilo = EstiloBoton.Peligro, Enabled = false };
        private readonly Aviso _aviso = new();
        private readonly Label _lblTitulo = Tema.Seccion(string.Empty);
        private readonly Label _lblSubtitulo = Tema.Nota(string.Empty);
        private readonly TarjetaResumen _ind1 = new(string.Empty, Tema.Primario);
        private readonly TarjetaResumen _ind2 = new(string.Empty, Tema.Primario);
        private readonly TarjetaResumen _ind3 = new(string.Empty, Tema.Primario);
        private readonly PictureBox _grafico = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        private readonly Label _lblSinGrafico = new()
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.White,
            ForeColor = Tema.TextoSecundario,
            Visible = false,
            Text = "No hay datos para graficar en el período seleccionado."
        };
        private readonly DataGridView _grilla = new();

        private ReporteGenerado? _actual;

        public IButtonControl BotonPrincipal => _btnGenerar;

        public VistaReportes()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScroll = true;

            _reporte.Items.Add(new Opcion<int>(RepMensual, "Mensual por categoría"));
            _reporte.Items.Add(new Opcion<int>(RepAnual, "Anual por categoría (mes a mes)"));
            _reporte.Items.Add(new Opcion<int>(RepResumen, "Resumen anual: ingresos vs. egresos"));
            _reporte.SelectedIndex = 0;
            _reporte.DropDownWidth = 300;

            foreach (int anio in ReporteService.AniosDisponibles())
                _anio.Items.Add(new Opcion<int>(anio, anio.ToString()));
            _anio.SelectedIndex = 0;

            for (int m = 1; m <= 12; m++)
                _mes.Items.Add(new Opcion<int>(m, ConstructorReportes.NombreMes(m)));
            _mes.SelectedIndex = DateTime.Today.Month - 1;

            _tipo.Items.Add(new Opcion<string>(TipoMovimiento.Egreso, "Gastos (egresos)"));
            _tipo.Items.Add(new Opcion<string>(TipoMovimiento.Ingreso, "Ingresos"));
            _tipo.SelectedIndex = 0;

            // Diseño
            var columna = Tema.Columna();
            columna.Controls.Add(CrearParametros());
            columna.Controls.Add(_aviso);
            columna.Controls.Add(_lblTitulo);
            columna.Controls.Add(_lblSubtitulo);
            columna.Controls.Add(Tema.FilaTarjetas(_ind1, _ind2, _ind3));
            columna.Controls.Add(CrearTarjetaGrafico());
            columna.Controls.Add(CrearTarjetaTabla());
            Controls.Add(columna);

            _reporte.SelectedIndexChanged += (_, _) => ActualizarParametros();
            _btnGenerar.Click += (_, _) => Generar();
            _btnExcel.Click += (_, _) => Exportar(pdf: false);
            _btnPdf.Click += (_, _) => Exportar(pdf: true);

            ResumeLayout(false);
            PerformLayout();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ActualizarParametros();
            Generar();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _grafico.Image?.Dispose();
            base.Dispose(disposing);
        }

        private Control CrearParametros()
        {
            var tarjeta = new PanelTarjeta
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Padding = new Padding(24, 20, 24, 16),
                Margin = new Padding(0, 0, 0, 20)
            };

            var rejilla = Tema.Rejilla(4);
            Tema.Agregar(rejilla, new CampoControl("Reporte", _reporte), 0, 0);
            Tema.Agregar(rejilla, new CampoControl("Año", _anio), 1, 0);
            Tema.Agregar(rejilla, new CampoControl("Mes", _mes), 2, 0);
            Tema.Agregar(rejilla, new CampoControl("Tipo", _tipo), 3, 0);

            var botones = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0)
            };
            foreach (Boton b in new[] { _btnGenerar, _btnPdf, _btnExcel })
            {
                b.Margin = new Padding(10, 0, 0, 0);
                botones.Controls.Add(b);
            }

            rejilla.Controls.Add(botones, 0, 1);
            rejilla.SetColumnSpan(botones, 4);

            var contenido = Tema.Columna();
            contenido.Controls.Add(rejilla);
            tarjeta.Controls.Add(contenido);
            tarjeta.AjustarAlContenido(contenido);
            return tarjeta;
        }

        private Control CrearTarjetaGrafico()
        {
            var tarjeta = new PanelTarjeta
            {
                Height = 420,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Padding = new Padding(16),
                Margin = new Padding(0, 20, 0, 20)
            };
            tarjeta.Controls.Add(_lblSinGrafico);
            tarjeta.Controls.Add(_grafico);
            return tarjeta;
        }

        private Control CrearTarjetaTabla()
        {
            var tarjeta = new PanelTarjeta
            {
                Height = 400,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Padding = new Padding(16, 12, 16, 12),
                Margin = new Padding(0)
            };

            Tema.EstilizarGrilla(_grilla);
            _grilla.Dock = DockStyle.Fill;
            _grilla.ScrollBars = ScrollBars.Both;
            tarjeta.Controls.Add(_grilla);
            return tarjeta;
        }

        private void ActualizarParametros()
        {
            int reporte = (_reporte.SelectedItem as Opcion<int>)?.Valor ?? RepMensual;
            _mes.Enabled = reporte == RepMensual;
            _tipo.Enabled = reporte != RepResumen;
        }

        private void Generar()
        {
            _aviso.Ocultar();

            int reporte = (_reporte.SelectedItem as Opcion<int>)?.Valor ?? RepMensual;
            int anio = (_anio.SelectedItem as Opcion<int>)?.Valor ?? DateTime.Today.Year;
            int mes = (_mes.SelectedItem as Opcion<int>)?.Valor ?? DateTime.Today.Month;
            string tipo = (_tipo.SelectedItem as Opcion<string>)?.Valor ?? TipoMovimiento.Egreso;

            Cursor = Cursors.WaitCursor;
            try
            {
                _actual = reporte switch
                {
                    RepMensual => ConstructorReportes.Mensual(_service, anio, mes, tipo),
                    RepAnual => ConstructorReportes.Anual(_service, anio, tipo),
                    _ => ConstructorReportes.ResumenAnual(_service, anio)
                };

                Mostrar(_actual);
            }
            catch (NegocioException ex)
            {
                _aviso.MostrarError(ex.Message);
            }
            catch (Exception ex)
            {
                Mensajes.MostrarExcepcion(ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void Mostrar(ReporteGenerado r)
        {
            _lblTitulo.Text = r.Titulo;
            _lblSubtitulo.Text = r.Subtitulo;

            // Indicadores
            TarjetaResumen[] tarjetas = { _ind1, _ind2, _ind3 };
            for (int i = 0; i < tarjetas.Length; i++)
            {
                if (i >= r.Indicadores.Count)
                    continue;

                IndicadorReporte ind = r.Indicadores[i];
                tarjetas[i].CambiarTitulo(ind.Titulo);
                tarjetas[i].MostrarTexto(ind.Valor, ind.ColorValor);
                tarjetas[i].MostrarDetalle(ind.Detalle);
                tarjetas[i].CambiarAcento(ind.Acento);
            }

            _grafico.Image?.Dispose();
            _grafico.Image = null;

            if (r.Grafico is not null)
            {
                using var flujo = new MemoryStream(r.Grafico);
                using Image temporal = Image.FromStream(flujo);
                _grafico.Image = new Bitmap(temporal);
                _grafico.Visible = true;
                _lblSinGrafico.Visible = false;
            }
            else
            {
                _grafico.Visible = false;
                _lblSinGrafico.Visible = true;
            }

            LlenarTabla(r);

            _btnExcel.Enabled = true;
            _btnPdf.Enabled = true;
        }

        private void LlenarTabla(ReporteGenerado r)
        {
            _grilla.SuspendLayout();
            _grilla.Rows.Clear();
            _grilla.Columns.Clear();

            int columnaFlexible = r.Columnas.FindLastIndex(c => c.Formato is null);

            for (int i = 0; i < r.Columnas.Count; i++)
            {
                ColumnaReporte c = r.Columnas[i];
                var columna = new DataGridViewTextBoxColumn
                {
                    HeaderText = c.Titulo,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    AutoSizeMode = i == columnaFlexible
                        ? DataGridViewAutoSizeColumnMode.Fill
                        : DataGridViewAutoSizeColumnMode.AllCells,
                    MinimumWidth = i == columnaFlexible ? 140 : 60
                };

                if (c.Formato is not null)
                {
                    columna.DefaultCellStyle.Format = c.Formato;
                    columna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    columna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                _grilla.Columns.Add(columna);
            }

            foreach (object?[] fila in r.Filas)
                _grilla.Rows.Add(fila);

            if (r.FilaTotal is not null)
            {
                int indice = _grilla.Rows.Add(r.FilaTotal);
                DataGridViewCellStyle estilo = _grilla.Rows[indice].DefaultCellStyle;
                estilo.Font = FuenteTotal;
                estilo.BackColor = Tema.Fondo;
                estilo.SelectionBackColor = Tema.Fondo;
                estilo.SelectionForeColor = Tema.Texto;
            }

            _grilla.ResumeLayout();
        }

        private void Exportar(bool pdf)
        {
            if (_actual is null)
                return;

            using var dialogo = new SaveFileDialog
            {
                Title = pdf ? "Guardar reporte en PDF" : "Guardar reporte en Excel",
                Filter = pdf ? "Documento PDF (*.pdf)|*.pdf" : "Libro de Excel (*.xlsx)|*.xlsx",
                FileName = _actual.NombreArchivo + (pdf ? ".pdf" : ".xlsx"),
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                OverwritePrompt = true
            };

            if (dialogo.ShowDialog(FindForm()) != DialogResult.OK)
                return;

            Cursor = Cursors.WaitCursor;
            try
            {
                if (pdf)
                    ExportadorPdf.Exportar(_actual, dialogo.FileName);
                else
                    ExportadorExcel.Exportar(_actual, dialogo.FileName);

                _aviso.MostrarExito($"Reporte guardado en: {dialogo.FileName}");

                if (Mensajes.Confirmar("El reporte se guardó correctamente.\n\n¿Desea abrirlo ahora?"))
                    Process.Start(new ProcessStartInfo(dialogo.FileName) { UseShellExecute = true });
            }
            catch (IOException)
            {
                _aviso.MostrarError("No se pudo guardar el archivo. Si está abierto en Excel o en el visor de PDF, " +
                                    "ciérrelo e intente de nuevo.");
            }
            catch (Exception ex)
            {
                Mensajes.MostrarExcepcion(ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
