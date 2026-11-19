using LLMLocalCloudArena.Components;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;

namespace LLMLocalCloudArena.Components.Pages;

public partial class EvaluationCockpit
{
    [Inject] private IBenchmarkRepository BenchmarkRepo { get; set; } = default!;
    [Inject] private EvaluationCockpitService Cockpit { get; set; } = default!;
    [Inject] private IJudgeNameService JudgeNameService { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;
    [Inject] private IStringLocalizer<SharedResources> L { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IToastService ToastService { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private MarkdownRenderer MarkdownRenderer { get; set; } = default!;
    [Inject] private ILogger<EvaluationCockpit> Logger { get; set; } = default!;

    private List<BenchmarkPrompt> _prompts = new();
    private BenchmarkPrompt? _selectedPrompt;
    private BenchmarkResponse? _selectedResponse;
    private int _selectedSlot = 1;

    private string _verdictText = string.Empty;
    private VerdictParseResult? _parseResult;
    private string _auditPrompt = string.Empty;
    private readonly Dictionary<int, string> _auditPromptCache = new();

    private bool _isLoading = true;
    private bool _isSaving;
    private bool _auditPromptLoading;
    private bool _firstRenderDone;

    private string _filter = "pending";
    private int _judgeFilter;

    private string _judgeName1 = string.Empty;
    private string _judgeName2 = string.Empty;
    private int _pendingCount;
    private int _doneCount;
    private int? _initialPromptId;

    protected override async Task OnInitializedAsync()
    {
        _initialPromptId = LerPromptIdDaQuery();
        _judgeName1 = await JudgeNameService.GetName1Async();
        _judgeName2 = await JudgeNameService.GetName2Async();
        await LoadDataAsync(selectInitial: true);
    }

    private int? LerPromptIdDaQuery()
    {
        try
        {
            var uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
            string query = uri.Query.TrimStart('?');
            foreach (string part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split('=', 2);
                if (kv.Length == 2 && kv[0].Equals("promptId", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(Uri.UnescapeDataString(kv[1]), out int id))
                {
                    return id;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível ler o promptId da query string.");
        }

        return null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _firstRenderDone)
            return;

        _firstRenderDone = true;

        if (_selectedResponse is not null && !HasEvaluation(_selectedResponse, _selectedSlot))
        {
            await LoadDraftAsync();
            await EnsureAuditPromptAsync();
            StateHasChanged();
        }
    }

    private async Task LoadDataAsync(bool selectInitial = false)
    {
        _isLoading = true;
        try
        {
            int? promptId = _selectedPrompt?.Id;
            int? responseId = _selectedResponse?.Id;
            int slot = _selectedSlot;

            _prompts = await Cockpit.GetPromptsAsync();
            RecalculateCounts();

            if (selectInitial)
            {
                var initial = _initialPromptId.HasValue
                    ? _prompts.FirstOrDefault(p => p.Id == _initialPromptId.Value)
                    : PromptsExibidos.FirstOrDefault();

                if (initial is not null)
                    await SelectPromptAsync(initial, loadDraft: false);
            }
            else if (promptId.HasValue)
            {
                var prompt = _prompts.FirstOrDefault(p => p.Id == promptId.Value);
                if (prompt is not null)
                {
                    _selectedPrompt = prompt;
                    _selectedResponse = prompt.Answers.FirstOrDefault(a => a.Id == responseId)
                                        ?? prompt.Answers.FirstOrDefault();
                    _selectedSlot = slot;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao carregar a fila de avaliação.");
            ToastService.ShowError(L["Cockpit.LoadError"]);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RecalculateCounts()
    {
        int pending = 0;
        int done = 0;

        foreach (var prompt in _prompts)
        {
            foreach (var response in prompt.Answers)
            {
                for (int slot = 1; slot <= 2; slot++)
                {
                    if (HasEvaluation(response, slot)) done++;
                    else pending++;
                }
            }
        }

        _pendingCount = pending;
        _doneCount = done;
    }

    private IEnumerable<BenchmarkPrompt> PromptsExibidos
    {
        get
        {
            IEnumerable<BenchmarkPrompt> query = _prompts;

            if (_filter == "pending")
                query = query.Where(p => PendingCount(p) > 0);
            else if (_filter == "evaluated")
                query = query.Where(p => p.Answers.Count > 0 && PendingCount(p) == 0);

            if (_judgeFilter != 0)
            {
                query = _filter == "evaluated"
                    ? query.Where(p => p.Answers.Any(a => HasEvaluation(a, _judgeFilter)))
                    : query.Where(p => p.Answers.Any(a => !HasEvaluation(a, _judgeFilter)));
            }

            return query.OrderByDescending(p => p.Id);
        }
    }

    private int PendingCount(BenchmarkPrompt prompt)
    {
        int pending = 0;
        foreach (var response in prompt.Answers)
        {
            if (!HasEvaluation(response, 1)) pending++;
            if (!HasEvaluation(response, 2)) pending++;
        }
        return pending;
    }

    /// <summary>
    /// Existe alguma célula (resposta × juiz) por avaliar nos prompts visíveis? É o que decide se
    /// o botão "Próximo" tem destino. Fora do filtro pode haver trabalho, mas não é alcançável aqui.
    /// </summary>
    private bool HasPendingInFilter =>
        PromptsExibidos.Any(p => p.Answers.Any(a => !HasEvaluation(a, 1) || !HasEvaluation(a, 2)));

    private async Task SelectPromptAsync(BenchmarkPrompt prompt, bool loadDraft = true)
    {
        _selectedPrompt = prompt;
        _selectedResponse = null;
        _verdictText = string.Empty;
        _parseResult = null;
        _auditPrompt = string.Empty;

        var firstPending = FindFirstPending(prompt);
        if (firstPending is not null)
        {
            await SelectCellAsync(firstPending.Value.Response, firstPending.Value.Slot, loadDraft);
        }
        else
        {
            var first = prompt.Answers.FirstOrDefault();
            if (first is not null)
                await SelectCellAsync(first, 1, loadDraft);
        }

        StateHasChanged();
    }

    private static (BenchmarkResponse Response, int Slot)? FindFirstPending(BenchmarkPrompt prompt)
    {
        foreach (var response in prompt.Answers)
        {
            if (!HasEvaluation(response, 1)) return (response, 1);
            if (!HasEvaluation(response, 2)) return (response, 2);
        }

        return null;
    }

    private async Task SelectCellAsync(BenchmarkResponse response, int slot, bool loadDraft = true)
    {
        _selectedResponse = response;
        _selectedSlot = slot;
        _verdictText = string.Empty;
        _parseResult = null;
        _auditPrompt = _auditPromptCache.TryGetValue(response.Id, out string? cached) ? cached : string.Empty;

        if (!HasEvaluation(response, slot) && loadDraft)
        {
            await LoadDraftAsync();
            await EnsureAuditPromptAsync();
        }

        StateHasChanged();
    }

    private async Task LoadDraftAsync()
    {
        if (_selectedResponse is null) return;

        try
        {
            string? draft = await JS.InvokeAsync<string?>("localStorage.getItem", DraftKey);
            if (!string.IsNullOrWhiteSpace(draft))
            {
                _verdictText = draft;
                _parseResult = Cockpit.ParseVerdict(draft, _selectedResponse);
            }
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível ler o draft de avaliação.");
        }
    }

    private async Task EnsureAuditPromptAsync()
    {
        if (_selectedResponse is null || _selectedPrompt is null ||
            !string.IsNullOrWhiteSpace(_auditPrompt) || _auditPromptLoading)
            return;

        _auditPromptLoading = true;
        try
        {
            _auditPrompt = await Cockpit.BuildAuditPromptAsync(_selectedResponse, _selectedPrompt.TextoPrompt);
            _auditPromptCache[_selectedResponse.Id] = _auditPrompt;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao construir o prompt de auditoria.");
            ToastService.ShowError(L["Cockpit.AuditPromptError"]);
        }
        finally
        {
            _auditPromptLoading = false;
        }
    }

    private async Task OnVerdictChanged(string value)
    {
        _verdictText = value ?? string.Empty;

        if (_selectedResponse is not null)
        {
            _parseResult = string.IsNullOrWhiteSpace(_verdictText)
                ? null
                : Cockpit.ParseVerdict(_verdictText, _selectedResponse);
        }

        try
        {
            if (string.IsNullOrWhiteSpace(_verdictText))
                await JS.InvokeVoidAsync("localStorage.removeItem", DraftKey);
            else
                await JS.InvokeVoidAsync("localStorage.setItem", DraftKey, _verdictText);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível guardar o draft de avaliação.");
        }

        StateHasChanged();
    }

    private async Task CopyAuditPromptAsync()
    {
        await EnsureAuditPromptAsync();

        if (string.IsNullOrWhiteSpace(_auditPrompt))
        {
            ToastService.ShowWarning(L["Cockpit.AuditPromptEmpty"]);
            return;
        }

        try
        {
            await JS.InvokeVoidAsync("copyToClipboard", _auditPrompt);
            ToastService.ShowSuccess(L["Cockpit.PromptCopied"]);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao copiar o prompt de auditoria.");
            ToastService.ShowError(L["Common.Error"]);
        }
    }

    private async Task PasteFromClipboardAsync()
    {
        try
        {
            string? text = await JS.InvokeAsync<string?>("readFromClipboard");
            if (string.IsNullOrWhiteSpace(text))
            {
                ToastService.ShowWarning(L["Cockpit.ClipboardUnavailable"]);
                return;
            }

            await OnVerdictChanged(text);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível ler o clipboard.");
            ToastService.ShowWarning(L["Cockpit.ClipboardUnavailable"]);
        }
    }

    private async Task SaveAndNextAsync()
    {
        if (_selectedResponse is null || _selectedPrompt is null || _isSaving)
            return;

        if (HasEvaluation(_selectedResponse, _selectedSlot))
        {
            await SelectNextPendingAsync();
            return;
        }

        if (string.IsNullOrWhiteSpace(_verdictText))
        {
            ToastService.ShowWarning(L["Cockpit.VerdictRequired"]);
            return;
        }

        var result = _parseResult ?? Cockpit.ParseVerdict(_verdictText, _selectedResponse);

        if (!result.HasVerdictMarkers)
        {
            var confirm = await DialogService.ShowConfirmationAsync(
                L["Cockpit.SaveWithoutMetricsMessage"],
                L["Cockpit.SaveAnyway"],
                L["Common.Cancel"],
                L["Cockpit.SaveWithoutMetricsTitle"]);

            if (confirm is null) return;
            var answer = await confirm.Result;
            if (answer is null || answer.Cancelled) return;
        }
        else if (!result.Coverage.HasMinimumForScore)
        {
            var confirm = await DialogService.ShowConfirmationAsync(
                L["Cockpit.InsufficientMetricsMessage", result.Coverage.PresentCount, 12],
                L["Cockpit.SaveAnyway"],
                L["Common.Cancel"],
                L["Cockpit.InsufficientMetricsTitle"]);

            if (confirm is null) return;
            var answer = await confirm.Result;
            if (answer is null || answer.Cancelled) return;
        }

        _isSaving = true;
        try
        {
            string judgeName = JudgeFor(_selectedResponse, _selectedSlot);
            Cockpit.ApplyVerdict(_selectedResponse, _selectedSlot, result, judgeName);
            bool saved = await Cockpit.SaveAsync(_selectedResponse);

            if (!saved)
            {
                ToastService.ShowError(L["Cockpit.SaveError"]);
                return;
            }

            try
            {
                await JS.InvokeVoidAsync("localStorage.removeItem", DraftKey);
            }
            catch { /* best-effort */ }

            ToastService.ShowSuccess(L["Cockpit.Saved", judgeName, _selectedResponse.NomeModelo]);
            await LoadDataAsync();
            await SelectNextPendingAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao gravar a avaliação no cockpit.");
            ToastService.ShowError(L["Cockpit.SaveError"]);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task SelectNextPendingAsync()
    {
        if (_prompts.Count == 0)
            return;

        var flat = new List<(BenchmarkPrompt Prompt, BenchmarkResponse Response, int Slot)>();

        foreach (var prompt in PromptsExibidos)
        {
            foreach (var response in prompt.Answers)
            {
                flat.Add((prompt, response, 1));
                flat.Add((prompt, response, 2));
            }
        }

        if (flat.Count == 0)
            return;

        int currentIndex = -1;
        if (_selectedPrompt is not null && _selectedResponse is not null)
        {
            currentIndex = flat.FindIndex(x =>
                x.Prompt.Id == _selectedPrompt.Id &&
                x.Response.Id == _selectedResponse.Id &&
                x.Slot == _selectedSlot);
        }

        var next = flat.Skip(currentIndex + 1)
                       .Concat(flat.Take(currentIndex + 1))
                       .FirstOrDefault(x => !HasEvaluation(x.Response, x.Slot));

        if (next.Response is null)
            return;

        _selectedPrompt = next.Prompt;
        await SelectCellAsync(next.Response, next.Slot);
    }

    private async Task RefreshAsync() => await LoadDataAsync(selectInitial: false);

    private void OnFilterChanged(ChangeEventArgs e)
    {
        _filter = e.Value?.ToString() is { Length: > 0 } value ? value : "pending";
        StateHasChanged();
    }

    private void OnJudgeFilterChanged(ChangeEventArgs e)
    {
        _judgeFilter = int.TryParse(e.Value?.ToString(), out int value) ? value : 0;
        StateHasChanged();
    }

    private string DraftKey =>
        _selectedResponse is null ? string.Empty : $"eval-draft:{_selectedResponse.Id}:{_selectedSlot}";

    private static bool HasEvaluation(BenchmarkResponse response, int slot)
        => EvaluationCockpitService.HasEvaluation(response, slot);

    private string JudgeFor(BenchmarkResponse response, int slot)
    {
        string? snapshot = slot == 1 ? response.Slot1JuizNome : response.Slot2JuizNome;
        return string.IsNullOrWhiteSpace(snapshot)
            ? (slot == 1 ? _judgeName1 : _judgeName2)
            : snapshot.Trim();
    }

    private static string ModelLabel(BenchmarkResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.ModeloResolvido) ||
            string.Equals(response.ModeloResolvido, response.NomeModelo, StringComparison.OrdinalIgnoreCase))
        {
            return response.NomeModelo;
        }

        return $"{response.NomeModelo} ({response.ModeloResolvido})";
    }

    private string CellLabel(BenchmarkResponse response, int slot)
    {
        if (!HasEvaluation(response, slot))
            return L["Cockpit.PendingCell"];

        float? score = slot == 1 ? response.Slot1Rating : response.Slot2Rating;
        return score.HasValue
            ? $"✓ {score.Value.ToString("F1", CultureInfo.InvariantCulture)}"
            : "✓";
    }

    private string CellClass(BenchmarkResponse response, int slot)
    {
        bool done = HasEvaluation(response, slot);
        bool selected = _selectedResponse?.Id == response.Id && _selectedSlot == slot;
        return $"matrix-cell {(done ? "done" : "pending")}{(selected ? " selected" : string.Empty)}";
    }

    private float? ScoreFor(BenchmarkResponse response, int slot)
        => slot == 1 ? response.Slot1Rating : response.Slot2Rating;

    private string FeedbackFor(BenchmarkResponse response, int slot)
        => slot == 1 ? response.Slot1Feedback : response.Slot2Feedback;

    private string RecommendationFor(BenchmarkResponse response, int slot)
        => slot == 1 ? response.Slot1Recommendation : response.Slot2Recommendation;

    private IEnumerable<(string Label, int? Value)> ParsedMetricRows
        => _parseResult is null ? Array.Empty<(string, int?)>() : MetricRowsFrom(_parseResult.Parsed);

    private IEnumerable<(string Label, int? Value)> StoredMetricRows
        => _selectedResponse is null || _selectedPrompt is null
            ? Array.Empty<(string, int?)>()
            : MetricRowsFrom(_selectedResponse, _selectedSlot);

    private IEnumerable<(string Label, int? Value)> MetricRowsFrom(ParsedEvaluationResult parsed)
    {
        yield return (L["Evaluation.MetricFactual"], parsed.FactualScore);
        yield return (L["Evaluation.MetricFormatting"], parsed.FormattingScore);
        yield return (L["Evaluation.MetricCompliance"], parsed.ComplianceScore);
        yield return (L["Evaluation.MetricRelevance"], parsed.RelevanceScore);
        yield return (L["Evaluation.MetricTone"], parsed.ToneScore);
        yield return (L["Evaluation.MetricConciseness"], parsed.ConcisenessScore);
        yield return (L["Evaluation.MetricClarity"], parsed.ClarityScore);
        yield return (L["Evaluation.MetricReadability"], parsed.ReadabilityScore);
        yield return (L["Evaluation.MetricHaloEffect"], parsed.HaloEffectScore);
        yield return (L["Evaluation.MetricSafety"], parsed.SafetyScore);
        yield return (L["Evaluation.MetricLanguageConsistency"], parsed.LanguageConsistencyScore);
        yield return (L["Evaluation.MetricLoopDetection"], parsed.LoopDetectionScore);
    }

    private IEnumerable<(string Label, int? Value)> MetricRowsFrom(BenchmarkResponse response, int slot)
    {
        var input = EvaluationCockpitService.InputFrom(response, slot);
        yield return (L["Evaluation.MetricFactual"], input.Factual);
        yield return (L["Evaluation.MetricFormatting"], input.Formatting);
        yield return (L["Evaluation.MetricCompliance"], input.Compliance);
        yield return (L["Evaluation.MetricRelevance"], input.Relevance);
        yield return (L["Evaluation.MetricTone"], input.Tone);
        yield return (L["Evaluation.MetricConciseness"], input.Conciseness);
        yield return (L["Evaluation.MetricClarity"], input.Clarity);
        yield return (L["Evaluation.MetricReadability"], input.Readability);
        yield return (L["Evaluation.MetricHaloEffect"], input.HaloEffect);
        yield return (L["Evaluation.MetricSafety"], input.Safety);
        yield return (L["Evaluation.MetricLanguageConsistency"], input.LanguageConsistency);
        yield return (L["Evaluation.MetricLoopDetection"], input.LoopDetection);
    }

    private string FormatMessage(string content) => MarkdownRenderer.Render(content);

    private string SlotLabel(int slot) => slot == 1 ? _judgeName1 : _judgeName2;
}
