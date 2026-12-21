using ClosedXML.Excel;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Services;
using System.Globalization;

namespace LLMLocalCloudArena.Components.Pages
{
    public partial class BenchmarkEvaluations
    {
        private string _judgeName1 = "";
        private string _judgeName2 = "";

        private IQueryable<BenchmarkEvaluationModel> _benchmarks = Enumerable.Empty<BenchmarkEvaluationModel>().AsQueryable();
        private PaginationState _pagination = new() { ItemsPerPage = 10 };
        private string? _search;

        private BenchmarkEvaluationModel? _selectedDetailResponse;
        private bool _isDetailDialogVisible = false;

        private bool _isAnalyzing = false;
        private bool _mostrarPainelAnalise = false;
        private BenchmarkAnalysisResult? _resultadoLocal;

        private List<TopicInsight> _topicInsights = new();
        private string _activeTabId = "avaliacoes";

        private int _quantidadePorAvaliar =>
            _benchmarks.Count(b => !EstaAvaliada(b));

        private int _quantidadeAvaliados =>
            _benchmarks.Count(b => EstaAvaliada(b));

        private int _quantidadeFiltrados =>
            FilteredBenchmarks.Count();

        private static bool EstaAvaliada(BenchmarkEvaluationModel b) =>
            b.Slot1Rating.HasValue && b.Slot2Rating.HasValue;

        private bool _podeExportarPdf =>
            _benchmarks.Any() && _quantidadePorAvaliar == 0;

        protected override async Task OnInitializedAsync()
        {
            await Task.WhenAll(GetAllBenchmarks(), CarregarNomesJuizes());
        }

        private string RotuloColuna1 =>
            string.IsNullOrWhiteSpace(_judgeName1) ? IJudgeNameService.DefaultName1 : _judgeName1.Trim();

        private string RotuloColuna2 =>
            string.IsNullOrWhiteSpace(_judgeName2) ? IJudgeNameService.DefaultName2 : _judgeName2.Trim();

        private async Task CarregarNomesJuizes()
        {
            _judgeName1 = await JudgeNameService.GetName1Async();
            _judgeName2 = await JudgeNameService.GetName2Async();
        }

        private async Task GetAllBenchmarks()
        {
            var result = await BenchmarkRepo.BenchmarkResponseEvaluationAsync();
            var lista = result?.ToList() ?? new List<BenchmarkEvaluationModel>();
            _benchmarks = lista.AsQueryable();
            AtualizarTopicInsights();
        }

        private void AtualizarTopicInsights()
        {
            _topicInsights = TopicInsightService.Build(_benchmarks);
        }

        private string NomeTopico(PromptTopic topico) => topico switch
        {
            PromptTopic.Historia => L["Analysis.TopicHistoria"],
            PromptTopic.Geografia => L["Analysis.TopicGeografia"],
            PromptTopic.Ciencia => L["Analysis.TopicCiencia"],
            PromptTopic.Saude => L["Analysis.TopicSaude"],
            PromptTopic.Tecnologia => L["Analysis.TopicTecnologia"],
            PromptTopic.Economia => L["Analysis.TopicEconomia"],
            PromptTopic.Direito => L["Analysis.TopicDireito"],
            PromptTopic.Arte => L["Analysis.TopicArte"],
            PromptTopic.Desporto => L["Analysis.TopicDesporto"],
            PromptTopic.Lingua => L["Analysis.TopicLingua"],
            PromptTopic.Filosofia => L["Analysis.TopicFilosofia"],
            _ => string.Empty
        };

        private void AplicarFiltros()
        {
            StateHasChanged();
        }

        private IQueryable<BenchmarkEvaluationModel> FilteredBenchmarks
        {
            get
            {
                IQueryable<BenchmarkEvaluationModel> query = _benchmarks;

                if (_filtroAtual == BenchmarkFilter.PorAvaliar)
                {
                    query = query.Where(b => !EstaAvaliada(b));
                }
                else if (_filtroAtual == BenchmarkFilter.Avaliados)
                {
                    query = query.Where(b => EstaAvaliada(b));
                }

                if (!string.IsNullOrWhiteSpace(_search))
                {
                    var termo = _search.Trim();
                    query = query.Where(b =>
                        (b.NomeModelo != null && b.NomeModelo.Contains(termo, StringComparison.OrdinalIgnoreCase)) ||
                        (b.Descricao != null && b.Descricao.Contains(termo, StringComparison.OrdinalIgnoreCase)) ||
                        (b.TextoPrompt != null && b.TextoPrompt.Contains(termo, StringComparison.OrdinalIgnoreCase)));
                }

                return query;
            }
        }

        private enum BenchmarkFilter { Todos, PorAvaliar, Avaliados }
        private BenchmarkFilter _filtroAtual = BenchmarkFilter.Todos;

        private const string _deleteMenuAnchorId = "delete-benchmarks-menu-anchor";

        private enum DeleteScope { Filtrados, PorAvaliar, Avaliados, Todos }

        private Appearance GetAppearance(BenchmarkFilter filtro)
        {
            return _filtroAtual == filtro ? Appearance.Accent : Appearance.Stealth;
        }

        private async Task DeleteByScopeAsync(DeleteScope scope)
        {
            if (DialogService == null) return;

            try
            {
                List<BenchmarkEvaluationModel> alvos;
                string mensagemChave;

                switch (scope)
                {
                    case DeleteScope.Filtrados:
                        alvos = FilteredBenchmarks.ToList();
                        mensagemChave = "Benchmarks.DeleteFilteredConfirmMessage";
                        break;
                    case DeleteScope.PorAvaliar:
                        alvos = _benchmarks.Where(b => !EstaAvaliada(b)).ToList();
                        mensagemChave = "Benchmarks.DeleteUnevaluatedConfirmMessage";
                        break;
                    case DeleteScope.Avaliados:
                        alvos = _benchmarks.Where(b => EstaAvaliada(b)).ToList();
                        mensagemChave = "Benchmarks.DeleteEvaluatedConfirmMessage";
                        break;
                    default:
                        alvos = _benchmarks.ToList();
                        mensagemChave = "Benchmarks.DeleteAllConfirmMessage";
                        break;
                }

                if (alvos.Count == 0) return;

                string mensagemHtml = $@"
                        <div style='padding: 4px; border-left: 4px solid #e73618;'>
                            <strong style='color: #e73618; font-size: 16px; display: block; margin-bottom: 8px;'>{L["Benchmarks.DeleteAllConfirmTitle"]}</strong>
                            <span style='color: var(--neutral-foreground-rest);'>{L[mensagemChave, alvos.Count]}</span>
                        </div>";

                var confirmacao = await DialogService.ShowConfirmationAsync(
                    message: mensagemHtml,
                    L["Benchmarks.DeleteAllYes"],
                    L["Common.Cancel"],
                    L["Benchmarks.DeleteAllTitle"]);

                if (confirmacao == null) return;
                var resultado = await confirmacao.Result;

                if (resultado != null && !resultado.Cancelled)
                {
                    if (scope == DeleteScope.Todos)
                    {
                        await BenchmarkRepo.DeleteAllPromptsAndHistoryAsync();
                    }
                    else
                    {
                        await BenchmarkRepo.DeleteResponsesAsync(alvos.Select(a => a.ResponseId));
                    }

                    var idsApagar = alvos.Select(a => a.ResponseId).ToHashSet();
                    await InvokeAsync(() =>
                    {
                        _benchmarks = _benchmarks.Where(b => !idsApagar.Contains(b.ResponseId)).AsQueryable();
                        AtualizarTopicInsights();
                        StateHasChanged();
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro ao apagar os Prompts");
            }
        }

        private async Task DeleteBenchmark(int responseId)
        {
            if (DialogService == null) return;

            try
            {
                string mensagemHtml = $@"
                        <div style='padding: 4px; border-left: 4px solid #e73618;'>
                            <strong style='color: #e73618; font-size: 16px; display: block; margin-bottom: 8px;'>{L["Benchmarks.DeleteAllConfirmTitle"]}</strong>
                            <span style='color: var(--neutral-foreground-rest);'>{L["Benchmarks.DeleteOneConfirmMessage"]}</span>
                        </div>";

                var confirmacao = await DialogService.ShowConfirmationAsync(
                    message: mensagemHtml,
                    L["Benchmarks.DeleteAllYes"],
                    L["Common.Cancel"],
                    L["Benchmarks.DeleteOneTitle"]);

                await InvokeAsync(StateHasChanged);

                if (confirmacao == null) return;
                var resultado = await confirmacao.Result;

                if (resultado != null && !resultado.Cancelled)
                {
                    bool eliminado = await BenchmarkRepo.DeleteSpecificResponseAsync(responseId);
                    if (eliminado)
                    {
                        _benchmarks = _benchmarks.Where(b => b.ResponseId != responseId).AsQueryable();
                        AtualizarTopicInsights();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro ao apagar o Prompt");
            }
        }

        private async Task ExportarParaExcel()
        {
            using var workbook = new XLWorkbook();

            var metricas = MetricasAvaliacao();

            var dadosAgrupados = FilteredBenchmarks
                .ToList()
                .GroupBy(b => b.PromptId)
                .OrderBy(g => g.Key)
                .ToList();

            if (dadosAgrupados.Count == 0) return;

            var primeiroGlobal = dadosAgrupados.First().First();
            var rotuloSlot1 = JudgeLabelResolver.Rotulo(L, primeiroGlobal.Slot1Origem, primeiroGlobal.Slot1Rating.HasValue, primeiroSlot: true, _judgeName1, _judgeName2);
            var rotuloSlot2 = JudgeLabelResolver.Rotulo(L, primeiroGlobal.Slot2Origem, primeiroGlobal.Slot2Rating.HasValue, primeiroSlot: false, _judgeName1, _judgeName2);

            string Valor(int? v) =>
                v.HasValue ? v.Value.ToString(CultureInfo.InvariantCulture) : "—";

            string ValorFloat(float? v) =>
                v.HasValue ? v.Value.ToString("F1", CultureInfo.InvariantCulture) : "—";

            string FormatarMinutosSegundos(double ms)
            {
                var ts = TimeSpan.FromMilliseconds(ms);
                return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
            }

            EscreverSheetJuiz(workbook, rotuloSlot1, dadosAgrupados, juizSlot1: true, metricas, Valor, ValorFloat, FormatarMinutosSegundos);
            EscreverSheetJuiz(workbook, rotuloSlot2, dadosAgrupados, juizSlot1: false, metricas, Valor, ValorFloat, FormatarMinutosSegundos);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            var base64 = Convert.ToBase64String(content);
            var fileName = $"Benchmarks_Agrupados_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            await JS.InvokeVoidAsync("downloadFileFromBase64", fileName, base64);
        }

        private void EscreverSheetJuiz(
            XLWorkbook workbook,
            string rotuloJuiz,
            List<IGrouping<int, BenchmarkEvaluationModel>> dadosAgrupados,
            bool juizSlot1,
            IReadOnlyList<(string Rotulo, Func<BenchmarkEvaluationModel, int?> Slot1, Func<BenchmarkEvaluationModel, int?> Slot2)> metricas,
            Func<int?, string> valor,
            Func<float?, string> valorFloat,
            Func<double, string> formatarMinutosSegundos)
        {
            var worksheet = workbook.Worksheets.Add(rotuloJuiz);

            var xlRotuloColunaModelo = L["Benchmarks.ColModel"].Value;
            var xlRotuloColunaMetrica = L["Benchmarks.ExportPdfMetric"].Value;
            var xlRotuloColunaValor = L["Benchmarks.ExportExcelValue"].Value;
            var xlRotuloDesempenho = L["Benchmarks.ExportPdfPerformance"].Value;
            var xlRotuloOverall = L["Evaluation.MetricOverall"].Value;

            const int colId = 1;
            const int colPrompt = 2;
            const int colModelo = 3;
            const int colMetrica = 4;
            const int colValor = 5;
            const int ultimaColuna = colValor;

            int currentRow = 1;

            foreach (var grupo in dadosAgrupados)
            {
                var primeiroItem = grupo.First();

                worksheet.Cell(currentRow, colId).Value = string.Format(
                    L["Benchmarks.ExcelIdGroup"].Value,
                    $"#{primeiroItem.PromptId}",
                    primeiroItem.DataCriacaoFormatada);

                worksheet.Cell(currentRow, colPrompt).Value = primeiroItem.TextoPrompt;
                worksheet.Range(currentRow, colPrompt, currentRow, ultimaColuna).Merge();

                var linhaPrompt = worksheet.Row(currentRow);
                linhaPrompt.Style.Font.Bold = true;
                linhaPrompt.Style.Fill.BackgroundColor = XLColor.FromHtml("#0078d4");
                linhaPrompt.Style.Font.FontColor = XLColor.White;
                linhaPrompt.Style.Alignment.WrapText = true;
                linhaPrompt.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                worksheet.Cell(currentRow, colId).Style.Border.TopBorder = XLBorderStyleValues.None;
                worksheet.Cell(currentRow, colId).Style.Border.BottomBorder = XLBorderStyleValues.None;

                const int caracteresPorLinha = 100;
                string? textoPrompt = primeiroItem.TextoPrompt;

                if (!string.IsNullOrWhiteSpace(textoPrompt))
                {
                    var partes = textoPrompt.Split('\n');
                    int inicio = partes.Length > 0 && partes[0].TrimEnd().Length == 0 ? 1 : 0;
                    int fim = partes.Length > 1 && partes[^1].TrimEnd().Length == 0 ? 1 : 0;

                    int linhasNecessarias = 0;

                    for (int i = inicio; i < partes.Length - fim; i++)
                    {
                        var textoLinha = partes[i].TrimEnd();
                        linhasNecessarias += Math.Max(1, (int)Math.Ceiling(textoLinha.Length / (double)caracteresPorLinha));
                    }

                    linhaPrompt.Height = (linhasNecessarias * 15) + 10;
                }
                else
                {
                    linhaPrompt.Height = 40;
                }

                currentRow++;

                var linhaCabecalho = worksheet.Row(currentRow);
                worksheet.Cell(currentRow, colModelo).Value = xlRotuloColunaModelo;
                worksheet.Cell(currentRow, colMetrica).Value = xlRotuloColunaMetrica;
                worksheet.Cell(currentRow, colValor).Value = xlRotuloColunaValor;
                linhaCabecalho.Style.Font.Bold = true;
                linhaCabecalho.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                linhaCabecalho.Style.Font.FontColor = XLColor.Black;

                currentRow++;
                int linhaInicialModelos = currentRow;

                foreach (var item in grupo)
                {
                    int linhaInicialItem = currentRow;

                    worksheet.Cell(currentRow, colModelo).Value = item.NomeModelo;
                    worksheet.Cell(currentRow, colModelo).Style.Font.Bold = true;
                    worksheet.Cell(currentRow, colMetrica).Value = xlRotuloOverall;
                    worksheet.Cell(currentRow, colValor).Value = valorFloat(juizSlot1 ? item.Slot1Rating : item.Slot2Rating);
                    currentRow++;

                    for (int i = 0; i < metricas.Count; i++)
                    {
                        worksheet.Cell(currentRow, colMetrica).Value = metricas[i].Rotulo;
                        worksheet.Cell(currentRow, colValor).Value = valor(juizSlot1 ? metricas[i].Slot1(item) : metricas[i].Slot2(item));
                        currentRow++;
                    }

                    worksheet.Cell(currentRow, colMetrica).Value = xlRotuloDesempenho;
                    worksheet.Cell(currentRow, colMetrica).Style.Font.Bold = true;
                    worksheet.Cell(currentRow, colMetrica).Style.Fill.BackgroundColor = XLColor.FromHtml("#EBF3FB");
                    currentRow++;

                    (string Rotulo, string Valor)[] desempenho = new (string, string)[]
                    {
                        (L["Benchmarks.ColTokensPerSecond"].Value, item.TokensPorSegundo.ToString("F1", CultureInfo.InvariantCulture)),
                        (L["Benchmarks.ColTime"].Value, formatarMinutosSegundos(item.TempoPuroMs)),
                        (L["Benchmarks.ColLoad"].Value, item.TempoCargaMs > 0 ? formatarMinutosSegundos(item.TempoCargaMs) : "n/d"),
                        (L["Benchmarks.ColTokens"].Value, item.TamanhoTokens.ToString(CultureInfo.InvariantCulture)),
                        (L["Benchmarks.ColTemperature"].Value, item.Temperatura.ToString("F2", CultureInfo.InvariantCulture))
                    };

                    foreach (var (rotulo, valorItem) in desempenho)
                    {
                        worksheet.Cell(currentRow, colMetrica).Value = rotulo;
                        worksheet.Cell(currentRow, colValor).Value = valorItem;
                        currentRow++;
                    }

                    if (currentRow - 1 >= linhaInicialItem)
                    {
                        worksheet.Range(linhaInicialItem, colModelo, currentRow - 1, colModelo).Merge();
                        worksheet.Cell(linhaInicialItem, colModelo).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                    }

                    currentRow++;
                }

                if (currentRow - 1 >= linhaInicialModelos)
                {
                    worksheet.Rows(linhaInicialModelos, currentRow - 1).Group();
                }

                currentRow++;
            }

            worksheet.Columns(1, ultimaColuna).AdjustToContents();
            worksheet.Column(colId).Width = 22;
            worksheet.Column(colPrompt).Width = 45;
            worksheet.Column(colModelo).Width = 35;
            worksheet.Column(colMetrica).Width = 22;
            worksheet.Column(colValor).Width = 12;
        }

        private (string Rotulo, Func<BenchmarkEvaluationModel, int?> Slot1, Func<BenchmarkEvaluationModel, int?> Slot2)[] MetricasAvaliacao() => new (string Rotulo, Func<BenchmarkEvaluationModel, int?> Slot1, Func<BenchmarkEvaluationModel, int?> Slot2)[]
        {
            (L["Evaluation.MetricFactual"],               b => b.Slot1FactualRating,               b => b.Slot2FactualRating),
            (L["Evaluation.MetricFormatting"],            b => b.Slot1FormattingRating,            b => b.Slot2FormattingRating),
            (L["Evaluation.MetricCompliance"],            b => b.Slot1ComplianceRating,            b => b.Slot2ComplianceRating),
            (L["Evaluation.MetricRelevance"],             b => b.Slot1RelevanceRating,             b => b.Slot2RelevanceRating),
            (L["Evaluation.MetricTone"],                  b => b.Slot1ToneRating,                  b => b.Slot2ToneRating),
            (L["Evaluation.MetricConciseness"],           b => b.Slot1ConcisenessRating,           b => b.Slot2ConcisenessRating),
            (L["Evaluation.MetricClarity"],               b => b.Slot1ClarityRating,               b => b.Slot2ClarityRating),
            (L["Evaluation.MetricReadability"],           b => b.Slot1ReadabilityRating,           b => b.Slot2ReadabilityRating),
            (L["Evaluation.MetricHaloEffect"],            b => b.Slot1HaloEffectRating,            b => b.Slot2HaloEffectRating),
            (L["Evaluation.MetricSafety"],                b => b.Slot1SafetyRating,                b => b.Slot2SafetyRating),
            (L["Evaluation.MetricLanguageConsistency"],   b => b.Slot1LanguageConsistencyRating,   b => b.Slot2LanguageConsistencyRating),
            (L["Evaluation.MetricLoopDetection"],         b => b.Slot1LoopDetectionRating,         b => b.Slot2LoopDetectionRating)
        };

        private async Task ExportarParaPdfAsync()
        {
            try
            {
                var dados = FilteredBenchmarks.ToList();
                if (dados.Count == 0) return;

                var metricas = MetricasAvaliacao();

                string ValorGlobal(float? v) =>
                    v.HasValue ? v.Value.ToString("F1", CultureInfo.InvariantCulture) : "—";

                string Valor(int? v) =>
                    v.HasValue ? v.Value.ToString(CultureInfo.InvariantCulture) : "—";

                var relatorio = new
                {
                    titulo = L["Benchmarks.ExportPdfTitle"].Value,
                    geradoEm = L["Benchmarks.ExportPdfGeneratedAt"].Value,
                    data = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                    rotuloPrompt = L["Benchmarks.ExportPdfPrompt"].Value,
                    rotuloModelo = L["Benchmarks.ExportPdfModel"].Value,
                    rotuloMetrica = L["Benchmarks.ExportPdfMetric"].Value,
                    rotuloPerformance = L["Benchmarks.ExportPdfPerformance"].Value,
                    rotuloFeedback = L["Benchmarks.ExportPdfFeedback"].Value,
                    rotuloRecomendacao = L["Benchmarks.ExportPdfRecommendation"].Value,
                    rotuloData = L["Benchmarks.ExportPdfDate"].Value,
                    rotulosDesempenho = new[]
                    {
                        L["Benchmarks.ColTokensPerSecond"].Value,
                        L["Benchmarks.ColTime"].Value,
                        L["Benchmarks.ColLoad"].Value,
                        L["Benchmarks.ColTokens"].Value,
                        L["Benchmarks.ColTemperature"].Value
                    },
                    grupos = dados
                        .GroupBy(b => b.PromptId)
                        .OrderBy(g => g.Key)
                        .Select(g => new
                        {
                            id = g.Key,
                            prompt = g.First().TextoPrompt,
                            data = g.First().DataCriacaoFormatada,
                            respostas = g.Select(b =>
                            {
                                var rotuloSlot1 = JudgeLabelResolver.Rotulo(L, b.Slot1Origem, b.Slot1Rating.HasValue, primeiroSlot: true, _judgeName1, _judgeName2);
                                var rotuloSlot2 = JudgeLabelResolver.Rotulo(L, b.Slot2Origem, b.Slot2Rating.HasValue, primeiroSlot: false, _judgeName1, _judgeName2);

                                var linhas = new List<object>
                                {
                                    new { metrica = L["Evaluation.MetricOverall"].Value, gemini = ValorGlobal(b.Slot1Rating), openrouter = ValorGlobal(b.Slot2Rating) }
                                };
                                linhas.AddRange(metricas.Select(m => new
                                {
                                    metrica = m.Rotulo,
                                    gemini = Valor(m.Slot1(b)),
                                    openrouter = Valor(m.Slot2(b))
                                }));
                                return new
                                {
                                    modelo = b.NomeModelo,
                                    rotuloSlot1,
                                    rotuloSlot2,
                                    desempenho = new[]
                                    {
                                        b.TokensPorSegundo.ToString("F1", CultureInfo.InvariantCulture),
                                        b.TempoPuroMs.ToString("F1", CultureInfo.InvariantCulture),
                                        b.TempoCargaMs > 0 ? b.TempoCargaMs.ToString("F1", CultureInfo.InvariantCulture) : "n/d",
                                        b.TamanhoTokens.ToString(CultureInfo.InvariantCulture),
                                        b.Temperatura.ToString("F2", CultureInfo.InvariantCulture)
                                    },
                                    linhas,
                                    feedbackGemini = b.Slot1Feedback,
                                    feedbackOpenRouter = b.Slot2Feedback,
                                    recomendacaoGemini = b.Slot1Recommendation,
                                    recomendacaoOpenRouter = b.Slot2Recommendation
                                };
                            }).ToList()
                        }).ToList()
                };

                await JS.InvokeVoidAsync("gerarRelatorioPDF", relatorio);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro ao gerar o relatório PDF.");
                await DialogService.ShowErrorAsync($"{L["Benchmarks.ExportPdfError"]} {ex.Message}");
            }
        }

        private void OpenDetailDialog(BenchmarkEvaluationModel? response)
        {
            if (response == null) return;
            _selectedDetailResponse = response;
            _isDetailDialogVisible = true;
        }

        private void CloseDetailDialog()
        {
            _isDetailDialogVisible = false;
            _selectedDetailResponse = null;
        }

        private async Task AnalisarResultadosComModeloLocal()
        {
            var dadosFiltrados = FilteredBenchmarks.ToList();

            var gruposDePrompts = dadosFiltrados
                .GroupBy(b => b.PromptId)
                .ToList();

            if (gruposDePrompts.Count > 1)
            {
                string mensagemHtml = $@"
            <div style='padding: 8px; border-left: 5px solid #e73618;'>
                <strong style='color: #e73618; font-size: 16px;'>{L["Benchmarks.MultipleGroupsWarning"]}</strong><br><br>
                <span style='color: var(--neutral-foreground-rest);'>
                    {L["Benchmarks.MultipleGroupsMessage", gruposDePrompts.Count]}
                </span>
            </div>";

                var confirmacao = await DialogService.ShowConfirmationAsync(
                    message: mensagemHtml,
                    L["Common.Confirm"],
                    L["Common.Cancel"],
                    L["Benchmarks.MultipleGroupsTitle"]);

                if (confirmacao == null) return;

                var resultado = await confirmacao.Result;
                if (resultado?.Cancelled == true)
                {
                    return;
                }
            }

            bool todosAvaliados = dadosFiltrados.All(b =>
                b.Slot1Rating > 0 && b.Slot2Rating > 0);

            if (!todosAvaliados)
            {
                var naoAvaliados = dadosFiltrados.Count(b => !(b.Slot1Rating > 0 && b.Slot2Rating > 0));
                string mensagemHtml = $@"
        <div style='padding: 8px; border-left: 5px solid #e73618;'>
            <strong style='color: #e73618; font-size: 16px;'>{L["Benchmarks.AttentionWarning"]}</strong><br><br>
            <span style='color: var(--neutral-foreground-rest);'>
                {L["Benchmarks.NotEvaluatedMessage", naoAvaliados]}
            </span>
        </div>";

                var confirmacao = await DialogService.ShowConfirmationAsync(
                    message: mensagemHtml,
                    L["Common.Confirm"],
                    L["Common.Cancel"],
                    L["Benchmarks.NotEvaluatedTitle"]);

                if (confirmacao == null) return;
                var resultado = await confirmacao.Result;
                if (resultado?.Cancelled == true)
                {
                    return;
                }
            }

            _mostrarPainelAnalise = true;
            _isAnalyzing = true;
            _resultadoLocal = null;
            StateHasChanged();

            try
            {
                if (dadosFiltrados.Count == 0)
                {
                    _resultadoLocal = new BenchmarkAnalysisResult
                    {
                        Sumario = L["Benchmarks.NoDataForAnalysis"]
                    };
                    return;
                }

                _resultadoLocal = await AnalysisService.AnalisarBenchmarksAsync(dadosFiltrados);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro ao tentar efetuar a análise dos benchmarks.");
                _resultadoLocal = new BenchmarkAnalysisResult
                {
                    Sumario = L["Benchmarks.AnalysisError"],
                    LinhasAnaliseDetalhada = new List<string>
                    {
                        L["Benchmarks.AnalysisErrorDetail"]
                    }
                };
            }
            finally
            {
                _isAnalyzing = false;
                StateHasChanged();
            }
        }

        private void OnDoubleClick(FluentDataGridRow<BenchmarkEvaluationModel> row)
        {
            if (row?.Item == null) return;
            OpenDetailDialog(row.Item);
        }
    }
}