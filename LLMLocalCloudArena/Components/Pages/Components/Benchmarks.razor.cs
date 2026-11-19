using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using LLMLocalCloudArena.Services.Helpers;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;
using CockpitService = LLMLocalCloudArena.Services.Implementations.Services.EvaluationCockpitService;

namespace LLMLocalCloudArena.Components.Pages.Components
{
    public partial class Benchmarks : IAsyncDisposable
    {
        [Inject] public required IBenchmarkRepository BenchmarkRepo { get; set; }
        [Inject] public ILogger<Benchmarks> _logger { get; set; } = default!;
        [Inject] public required EvaluationCockpitService EvaluationCockpitService { get; set; }
        [Inject] public IStringLocalizer<SharedResources> L { get; set; } = default!;
        [Inject] public required IJudgeNameService JudgeNameService { get; set; }

        private Orientation _splitterOrientation = Orientation.Horizontal;
        private string _panel1Size = "33.3%";
        private string _panel1MinSize = "250px";
        private string _panel2MinSize = "400px";
        private const int CompactBreakpoint = 768;

        private List<BenchmarkPrompt>? _promptsList;
        private BenchmarkPrompt? _selectedPrompt;
        private bool isLoading = false;
        private bool _promptOpen;
        private readonly HashSet<int> _respostasAbertas = new();
        private DotNetObjectReference<Benchmarks>? _viewportDotNetRef;
        private BenchmarkPrompt? _chartPrompt;
        private bool _chartDialogVisible = false;
        private bool isCreatingPrompt = false;
        private string _judgeName1 = "";
        private string _judgeName2 = "";

        protected override async Task OnInitializedAsync() => await Task.WhenAll(GetDataAsync(), CarregarNomesJuizes());

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                try
                {
                    var largura = await JS.InvokeAsync<int>("appViewport.getWidth");
                    AplicarLayoutCompacto(largura);
                    _viewportDotNetRef = DotNetObjectReference.Create(this);
                    await JS.InvokeVoidAsync("appViewport.subscribeResize", _viewportDotNetRef);
                    StateHasChanged();
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Não foi possível subscrever o tamanho do viewport no Benchmarks.");
                }
            }
        }

        [JSInvokable]
        public Task OnViewportResized(int largura)
        {
            AplicarLayoutCompacto(largura);
            StateHasChanged();
            return Task.CompletedTask;
        }

        private void AplicarLayoutCompacto(int largura)
        {
            if (largura <= CompactBreakpoint)
            {
                _splitterOrientation = Orientation.Vertical;
                _panel1Size = "40%";
                _panel1MinSize = "120px";
                _panel2MinSize = "200px";
            }
            else
            {
                _splitterOrientation = Orientation.Horizontal;
                _panel1Size = "33.3%";
                _panel1MinSize = "250px";
                _panel2MinSize = "400px";
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (_viewportDotNetRef != null)
                {
                    await JS.InvokeVoidAsync("appViewport.unsubscribeResize");
                    _viewportDotNetRef.Dispose();
                    _viewportDotNetRef = null;
                }
            }
            catch
            {
            }
        }

        protected void RefreshPage()
        {
            NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);
        }

        private async Task GetDataAsync()
        {
            isLoading = true;
            StateHasChanged();
            try
            {
                _promptsList = null;
                _promptsList = await BenchmarkRepo.GetAllBenchmarksAsync();

                if (_selectedPrompt != null && _promptsList != null)
                {
                    _selectedPrompt = _promptsList.FirstOrDefault(p => p.Id == _selectedPrompt.Id);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao obter os dados dos prompts de benchmark.");
            }
            finally
            {
                isLoading = false;
                StateHasChanged();
            }
        }

        private void SelectPrompt(BenchmarkPrompt prompt)
        {
            _selectedPrompt = prompt;
            _promptOpen = false;
            _respostasAbertas.Clear();
            StateHasChanged();
        }

        private static Icon GetPromptChevron(bool open)
            => open ? new Icons.Regular.Size12.ChevronUp() : new Icons.Regular.Size12.ChevronDown();

        private bool RespostaAberta(BenchmarkResponse resp)
            => resp.Id > 0 && _respostasAbertas.Contains(resp.Id);

        private void AlternarResposta(int id)
        {
            if (!_respostasAbertas.Remove(id))
            {
                _respostasAbertas.Add(id);
            }
        }

        private static void TogglePromptTecla(KeyboardEventArgs e, Action toggle)
        {
            if (e.Key == " " || e.Key == "Enter")
            {
                toggle();
            }
        }

        private async Task DeletePromptAsync(BenchmarkPrompt prompt)
        {
            if (prompt == null || DialogService == null) return;

            try
            {
                int totalRespostas = prompt.Answers?.Count ?? 0;
                var confirmacao = await DialogService.ShowConfirmationAsync(
                    L["Benchmarks.DeleteConfirmMessage", prompt.Id, totalRespostas],
                    L["Benchmarks.DeleteConfirmYes"],
                    L["Common.Cancel"],
                    L["Benchmarks.DeleteConfirmTitle"]);

                if (confirmacao == null) return;
                var resultado = await confirmacao.Result;

                if (resultado != null && !resultado.Cancelled)
                {
                    bool eliminado = await BenchmarkRepo.DeletePromptAndHistoryAsync(prompt.Id);
                    if (eliminado)
                    {
                        if (_selectedPrompt?.Id == prompt.Id) _selectedPrompt = null;
                        await GetDataAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao apagar o Prompt #{PromptId}", prompt.Id);
            }
        }

        private Task<string> BuildPromptDeAvaliacaoAsync(BenchmarkResponse resposta, string originalPrompt)
        {
            // Mantém o mesmo resolver de ano de treino do cockpit (inclui Gemini/modelo resolvido).
            return EvaluationCockpitService.BuildAuditPromptAsync(resposta, originalPrompt);
        }

        private async Task CopiarPromptAsync(BenchmarkResponse resposta, string originalPrompt)
        {
            if (_selectedPrompt == null) return;

            try
            {
                isCreatingPrompt = true;
                string formattedPrompt = await BuildPromptDeAvaliacaoAsync(resposta, originalPrompt);
                await JS.InvokeAsync<CopyResult>("copyToClipboard", formattedPrompt);
                isCreatingPrompt = false;
                StateHasChanged();
                await DialogService.ShowInfoAsync(L["Benchmarks.PromptCopied"], L["Common.Copied"]);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erro ao copiar para o Clipboard.");
            }
        }

        private BenchmarkResponse? _selectedEvaluationResponse;
        private bool _isEvaluationDialogVisible = false;

        private async Task OpenEvaluation(int id)
        {
            var response = await BenchmarkRepo.GetBenchmarkAnswersByIdAsync(id);
            if (response != null)
            {
                _selectedEvaluationResponse = response;
                _isEvaluationDialogVisible = true;
            }
        }

        private async Task SaveEvaluationAsync(BenchmarkResponse response)
        {
            try
            {
                await BenchmarkRepo.UpdateResponseEvaluationAsync(response);
                await DialogService.ShowSuccessAsync(L["Benchmarks.EvaluationSaved", response.NomeModelo], L["Common.Success"]);

                // Recarregar dados para atualizar as ratings no UI
                await GetDataAsync();

                _isEvaluationDialogVisible = false;
            }
            catch (Exception ex)
            {
                await DialogService.ShowErrorAsync(L["Benchmarks.SaveError", ex.Message], L["Common.Error"]);
            }
        }

        private void CloseEvaluationDialog()
        {
            _isEvaluationDialogVisible = false;
            _selectedEvaluationResponse = null;
        }

        private void OpenEvaluationCockpit(int promptId)
        {
            NavigationManager.NavigateTo($"/avaliacao?promptId={promptId}");
        }

        /// <summary>
        /// Células (resposta × juiz) por avaliar neste prompt. Decide se o atalho para o cockpit
        /// se chama "Avaliar" (há trabalho) ou "Ver avaliação" (já está concluído).
        /// </summary>
        private static int PendingCount(BenchmarkPrompt prompt)
            => prompt.Answers.Sum(a => (CockpitService.HasEvaluation(a, 1) ? 0 : 1)
                                     + (CockpitService.HasEvaluation(a, 2) ? 0 : 1));

        private void OpenChartDialog(BenchmarkPrompt prompt)
        {
            _chartPrompt = prompt;
            _chartDialogVisible = true;
        }

        private string FormatMessage(string content)
        {
            return MarkdownRenderer.Render(content);
        }

        private async Task CarregarNomesJuizes()
        {
            _judgeName1 = await JudgeNameService.GetName1Async();
            _judgeName2 = await JudgeNameService.GetName2Async();
        }

        private string RotuloSlot(bool slot1, string? origem, bool temNota)
            => JudgeLabelResolver.Rotulo(L, origem, temNota, slot1, _judgeName1, _judgeName2);

    }



    public class CopyResult
    {
        public bool Ok { get; set; }
        public string Method { get; set; } = string.Empty;
    }
}