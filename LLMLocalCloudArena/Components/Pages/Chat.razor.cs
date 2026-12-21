using LLMLocalCloudArena.Components.Pages.Components;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;

namespace LLMLocalCloudArena.Components.Pages;

public partial class Chat : IDisposable
{
    private readonly List<ChatMessage> _messages = new();

    private const string ModeloRouterFree = "openrouter/free";
    //private static readonly string[] GeminiFreeModels = { "gemini-flash-latest", "gemini-3.1-flash-lite", "gemini-2.5-flash-lite" };

    /// <summary>
    /// Lista de modelos Gemini usada apenas como fallback quando o catálogo da API não está
    /// disponível (ver <c>IGeminiCatalogService</c>, que é a fonte primária).
    /// </summary>
    private static readonly string[] GeminiFallbackModelsPadrao = {
    "gemini-3.8-flash",       // Modelo principal atual, extremamente rápido e inteligente
    "gemini-3.5-flash",       // Excelente fallback estável
    "gemini-3.5-flash-lite"   // O modelo mais rápido e económico para tarefas leves
};

    private List<string> _geminiFallbackModels = new(GeminiFallbackModelsPadrao);

    /// <summary>Ficou true quando algum modelo tentado nesta mensagem já não existe (404/indisponível).</summary>
    private bool _modeloIndisponivelDetetado;

    /// <summary>Garante uma única atualização automática do catálogo Gemini por sessão.</summary>
    private bool _catalogoGeminiAtualizadoNestaSessao;

    private string _slot1Provider = "OpenRouter";
    private string _slot1Model = "openrouter/free";
    private string _slot2Provider = "Gemini";
    private string _slot2Model = "gemini-flash-latest";
    private bool _geminiOnlyFlash;
    private string _judgeOpenRouterModel = "";

    private string _activeSlotProvider = "";
    private string _activeSlotModel = "";

    private string _currentMessage = "";
    private string _systemPrompt = "You are a helpful assistant. Respond concisely.";
    private bool _streaming;
    private bool _firstChunkReceived;
    private double _timeToFirstChunkMs;
    private double _elapsed;
    private CancellationTokenSource? _cts;

    private List<string> _slotDisplayNames = new();
    private string _selectedSlotDisplay = "";

    private ElementReference messagesDiv;
    private ElementReference chatInputRef;
    private bool userAtBottom = true;

    private HistoryPanel? historyPanel;

    private DotNetObjectReference<Chat>? _dotNetRef;

    private int _conversationId = 0;

    /// <summary>Último PromptId guardado, para abrir o cockpit já no prompt certo.</summary>
    private int _lastPromptId = 0;

    /// <summary>Último prompt enviado, para permitir repetir no outro slot.</summary>
    private string _lastUserPrompt = string.Empty;

    /// <summary>Último prompt foi cancelado pelo utilizador (não deve poder repetir-se no outro slot).</summary>
    private bool _lastPromptCancelled;

    /// <summary>Par de respostas (dois slots) mostrado na vista de comparação.</summary>
    private ComparisonPair? _comparison;

    /// <summary>Lado do slot atual capturado antes de enviar o mesmo prompt ao outro slot.</summary>
    private ComparisonSide? _pendingComparisonSide;
    private string _pendingComparisonPrompt = string.Empty;
    private bool _showComparison;

    /// <summary>Slot usado no último envio (0 = Slot 1, 1 = Slot 2).</summary>
    private int _lastSlotIndex = -1;

    private int _contextLength;
    private int _contextUsedTokens;
    private bool _showContextBar;
    private string _contextResolvedForModel = "";
    private Dictionary<string, int>? _contextLengthCatalog;

    [Inject] private ICloudChatService ChatService { get; set; } = default!;
    [Inject] private IOpenRouterCatalogService OpenRouterCatalog { get; set; } = default!;
    [Inject] private IGeminiCatalogService GeminiCatalog { get; set; } = default!;
    [Inject] private ISettingsRepository SettingsRepo { get; set; } = default!;
    [Inject] private ChatComposerService ChatComposer { get; set; } = default!;
    [Inject] private PromptFilesService PromptFiles { get; set; } = default!;
    [Inject] private MarkdownRenderer MarkdownRenderer { get; set; } = default!;
    [Inject] private IConversationRepository ConversationRepo { get; set; } = default!;
    [Inject] private IBenchmarkRepository BenchmarkRepo { get; set; } = default!;
    [Inject] private IToastService ToastService { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;
    [Inject] private ILogger<Chat> Logger { get; set; } = default!;
    [Inject] private IStringLocalizer<SharedResources> L { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        var settings = await SettingsRepo.GetValuesAsync(new[]
        {
            "Chat:Slot1.Provider", "Chat:Slot1.Model",
            "Chat:Slot2.Provider", "Chat:Slot2.Model",
            "Chat:GeminiOnlyFlash",
            "AutomatedJudge:OpenRouterModel"
        });

        _slot1Provider = settings.GetValueOrDefault("Chat:Slot1.Provider") ?? "OpenRouter";
        _slot1Model = settings.GetValueOrDefault("Chat:Slot1.Model") ?? "openrouter/free";
        _slot2Provider = settings.GetValueOrDefault("Chat:Slot2.Provider") ?? "Gemini";
        _slot2Model = settings.GetValueOrDefault("Chat:Slot2.Model") ?? "gemini-flash-latest";
        _geminiOnlyFlash = settings.TryGetValue("Chat:GeminiOnlyFlash", out var of)
            && bool.TryParse(of, out var ofOn)
            && ofOn;
        _judgeOpenRouterModel = settings.GetValueOrDefault("AutomatedJudge:OpenRouterModel") ?? "";

        string slot1Model = ResolveSlotModel(_slot1Provider, _slot1Model);
        string slot2Model = ResolveSlotModel(_slot2Provider, _slot2Model);

        _slotDisplayNames = new List<string>
        {
            $"{_slot1Provider} - {slot1Model}",
            $"{_slot2Provider} - {slot2Model}"
        };

        _selectedSlotDisplay = _slotDisplayNames[0];
        UpdateActiveSlot();

        try
        {
            var models = await OpenRouterCatalog.GetFreeModelsAsync();
            _contextLengthCatalog = models
                .Where(m => m.ContextLength is > 0)
                .GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().ContextLength!.Value, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Nao foi possivel obter o catalogo OpenRouter para o indicador de contexto.");
        }

        try
        {
            var geminiLengths = await GeminiCatalog.GetContextLengthsAsync();
            if (geminiLengths.Count > 0)
            {
                _contextLengthCatalog ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var (id, length) in geminiLengths)
                {
                    _contextLengthCatalog[id] = length;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Nao foi possivel obter o catalogo Gemini para o indicador de contexto.");
        }

        try
        {
            var fallback = await GeminiCatalog.GetChatFallbackModelsAsync();
            if (fallback.Count > 0)
            {
                _geminiFallbackModels = new List<string>(fallback);
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Nao foi possivel obter a lista Gemini de fallback; a usar lista padrao.");
        }

        RefreshContextLength();

        try
        {
            var systemPromptContent = await PromptFiles.GetPromptFileContentAsync("system-prompt.txt");
            if (!string.IsNullOrWhiteSpace(systemPromptContent))
            {
                _systemPrompt = TargetLanguageResolver.Apply(systemPromptContent);
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Nao foi possivel carregar o system prompt do ficheiro. Usando prompt padrao.");
        }

        _messages.Add(new ChatMessage
        {
            User = L["Chat.AssistantName"],
            Text = L["Chat.WelcomeMessage"]
        });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("chatInput.attachHandlers", chatInputRef, _dotNetRef);
        }
    }

    private void OnProviderRadioChanged(int index)
    {
        if (index >= 0 && index < _slotDisplayNames.Count)
        {
            _selectedSlotDisplay = _slotDisplayNames[index];
        }
        UpdateActiveSlot();

        _contextUsedTokens = 0;
        _showContextBar = false;
        RefreshContextLength();
        StateHasChanged();
    }

    private void UpdateActiveSlot()
    {
        int idx = _slotDisplayNames.IndexOf(_selectedSlotDisplay);
        if (idx == 1)
        {
            _activeSlotProvider = _slot2Provider;
            _activeSlotModel = ResolveSlotModel(_slot2Provider, _slot2Model);
        }
        else
        {
            _activeSlotProvider = _slot1Provider;
            _activeSlotModel = ResolveSlotModel(_slot1Provider, _slot1Model);
        }
    }

    private string ResolveSlotModel(string provider, string storedModel)
    {
        if (string.Equals(provider, "OpenRouter", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(_judgeOpenRouterModel) ? ModeloRouterFree : _judgeOpenRouterModel;
        }
        return storedModel;
    }

    private void RefreshContextLength()
    {
        _contextLength = ContextWindowResolver.GetContextLength(_activeSlotProvider, _activeSlotModel, _contextLengthCatalog);
        _contextResolvedForModel = _activeSlotModel;
    }

    private int ContextProgressValue => Math.Min(_contextUsedTokens, _contextLength);

    private int ContextRemaining => Math.Max(0, _contextLength - _contextUsedTokens);

    private double ContextUsedPercent => _contextLength > 0 ? Math.Round(_contextUsedTokens * 100.0 / _contextLength, 1) : 0;

    private bool ContextNearLimit => _contextLength > 0 && (double)_contextUsedTokens / _contextLength >= 0.9;

    private void ApplyRealUsage(CloudChatChunk chunk)
    {
        if (chunk.TotalTokens is > 0)
        {
            _contextUsedTokens = chunk.TotalTokens.Value;
        }
        else if (chunk.PromptTokens is > 0 || chunk.CompletionTokens is > 0)
        {
            _contextUsedTokens = (chunk.PromptTokens ?? 0) + (chunk.CompletionTokens ?? 0);
        }
    }

    private void ResolveRealModelContext(CloudChatChunk chunk)
    {
        if (string.Equals(_activeSlotProvider, "Gemini", StringComparison.OrdinalIgnoreCase))
            return;

        if (string.IsNullOrWhiteSpace(chunk.Model) ||
            string.Equals(chunk.Model, _contextResolvedForModel, StringComparison.OrdinalIgnoreCase))
            return;

        if (!ContextWindowResolver.TryGetKnownContextLength(_activeSlotProvider, chunk.Model, _contextLengthCatalog, out var realLength))
            return;

        _contextLength = realLength;
        _contextResolvedForModel = chunk.Model;
    }

    private async Task OnScroll()
    {
        try
        {
            if (messagesDiv.Context != null)
            {
                var state = await JS.InvokeAsync<ScrollState>("chatScroll.getScrollState", messagesDiv);
                if (state != null)
                {
                    userAtBottom = (state.ScrollHeight - state.ScrollTop - state.ClientHeight) < 80;
                }
            }
        }
        catch { }
    }

    private async Task SendMessage()
    {
        if (string.IsNullOrWhiteSpace(_currentMessage) || _streaming) return;

        UpdateActiveSlot();

        var userText = _currentMessage.Trim();
        _currentMessage = "";
        _lastUserPrompt = userText;
        _lastPromptCancelled = false;
        _showComparison = false;
        _lastSlotIndex = Math.Max(0, _slotDisplayNames.IndexOf(_selectedSlotDisplay));

        var userMessage = new ChatMessage { User = L["Chat.UserDisplayName"], Text = userText, IsCurrentUser = true };
        _messages.Add(userMessage);

        _streaming = true;
        _firstChunkReceived = false;
        _modeloIndisponivelDetetado = false;
        _timeToFirstChunkMs = 0;
        _elapsed = 0;
        var cts = new CancellationTokenSource();
        _cts = cts;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        PreparedCloudRequest? prepared = null;
        bool wasCancelled = false;
        string usedModel = _activeSlotModel;
        string? realServedModel = null;
        var modelsToTry = new List<string>();

        StateHasChanged();
        await JS.InvokeVoidAsync("chatInput.resetHeight", chatInputRef);
        await ForceScrollToBottomAsync();

        var aiMessage = new ChatMessage
        {
            User = L["Chat.AssistantName"],
            Text = "...",
            IsCurrentUser = false,
            ElapsedTime = "0.00s"
        };
        bool aiMessageAdded = false;

        using var timer = new System.Threading.Timer(_ =>
        {
            if (Volatile.Read(ref _firstChunkReceived) || !_streaming) return;
            var elapsed = sw.Elapsed;
            string tempo = elapsed.TotalSeconds < 10
                ? $"{elapsed.TotalSeconds:F2}s"
                : $"{elapsed.TotalSeconds:F1}s";
            aiMessage.ElapsedTime = tempo;
            _ = InvokeAsync(StateHasChanged);
        }, null, 0, 150);

        try
        {
            prepared = ChatComposer.Prepare(
                _messages, userText,
                _systemPrompt,
                L["Chat.WelcomeMessage"],
                _activeSlotModel,
                _activeSlotProvider,
                _contextLength,
                await ReadEnableReasoningAsync());

            if (prepared is null)
            {
                ToastService.ShowWarning(L["Common.Error"]);
                return;
            }

            userMessage.Temperature = Math.Round(prepared.Temperature, 2);

            if (_contextLength <= 0)
                RefreshContextLength();

            _contextUsedTokens += ChatComposerService.EstimateTokens(userText);
            _showContextBar = true;

            _messages.Add(aiMessage);
            aiMessageAdded = true;
            StateHasChanged();
            await ForceScrollToBottomAsync();

            bool isGemini = string.Equals(_activeSlotProvider, "Gemini", StringComparison.OrdinalIgnoreCase);
            modelsToTry = ConstruirListaModelos(isGemini, _activeSlotModel);

            for (int i = 0; i < modelsToTry.Count; i++)
            {
                var model = modelsToTry[i];
                bool success = false;

                while (!success)
                {
                    aiMessage.AttemptingModel = model;
                    usedModel = model;
                    if (!string.Equals(prepared.Payload.Model, model, StringComparison.OrdinalIgnoreCase))
                    {
                        prepared.Payload.Model = model;
                    }

                    aiMessage.Reasoning = null;
                    aiMessage.Text = "...";
                    Volatile.Write(ref _firstChunkReceived, false);
                    long lastStreamScrollMs = 0;

                    try
                    {
                        await foreach (var chunk in ChatService.StreamChatAsync(prepared.Payload, cts.Token))
                        {
                            bool hasDisplayUpdate = false;

                            if (!string.IsNullOrEmpty(chunk.Text))
                            {
                                if (!Volatile.Read(ref _firstChunkReceived))
                                {
                                    aiMessage.Text = chunk.Text;
                                    _timeToFirstChunkMs = sw.Elapsed.TotalMilliseconds;
                                    aiMessage.TimeToFirstChunkMs = _timeToFirstChunkMs;
                                    Volatile.Write(ref _firstChunkReceived, true);
                                }
                                else
                                {
                                    aiMessage.Text += chunk.Text;
                                }
                                _contextUsedTokens += ChatComposerService.EstimateTokens(chunk.Text);
                                hasDisplayUpdate = true;
                            }

                            if (prepared.Payload.EnableReasoning && !string.IsNullOrWhiteSpace(chunk.Reasoning))
                            {
                                aiMessage.Reasoning ??= string.Empty;
                                aiMessage.Reasoning += chunk.Reasoning;
                                hasDisplayUpdate = true;
                            }

                            ApplyRealUsage(chunk);
                            ResolveRealModelContext(chunk);

                            if (!string.IsNullOrWhiteSpace(chunk.Model))
                            {
                                realServedModel = chunk.Model;
                                if (!string.Equals(realServedModel, model, StringComparison.OrdinalIgnoreCase))
                                {
                                    aiMessage.RealModelName = realServedModel;
                                }
                            }

                            usedModel = model;

                            if (hasDisplayUpdate)
                            {
                                StateHasChanged();

                                long nowMs = sw.ElapsedMilliseconds;
                                if (nowMs - lastStreamScrollMs >= 50)
                                {
                                    lastStreamScrollMs = nowMs;
                                    await StreamScrollAsync();
                                }
                            }
                        }

                        realServedModel ??= model;
                        usedModel = model;
                        aiMessage.AttemptingModel = null;
                        success = true;
                    }
                    catch (CloudProviderTransientException) when (!Volatile.Read(ref _firstChunkReceived) && i < modelsToTry.Count - 1)
                    {
                        break;
                    }
                    catch (CloudProviderTransientException) when (!Volatile.Read(ref _firstChunkReceived))
                    {
                        throw;
                    }
                    catch (CloudModelReasoningUnsupportedException) when (prepared.Payload.EnableReasoning)
                    {
                        prepared.Payload.EnableReasoning = false;
                        Logger.LogWarning("Modelo {Model} não suporta reasoning; a tentar sem reasoning.", model);
                        ToastService.ShowWarning(string.Format(L["Chat.ReasoningUnsupported"], model));
                    }
                    catch (InvalidOperationException ex) when (i < modelsToTry.Count - 1 && IsModelUnavailableError(ex))
                    {
                        _modeloIndisponivelDetetado = true;
                        Logger.LogWarning(ex, "Modelo {Model} indisponível (restrição de acesso). A tentar o seguinte.", model);
                        ToastService.ShowWarning($"{model} indisponível para chat — a tentar outro modelo...");
                        break;
                    }
                }

                if (success)
                    break;
            }

        }
        catch (OperationCanceledException ex)
        {
            bool userCancelled = cts.IsCancellationRequested;
            wasCancelled = userCancelled;
            Logger.LogWarning(ex, "Streaming excecao de cancelamento ({Provider}/{Model}). userCancelled={UserCancelled}", _activeSlotProvider, usedModel, userCancelled);
            aiMessage.Text = aiMessage.Text == "..."
                ? L["Chat.ResponseTimeout"]
                : aiMessage.Text + (userCancelled ? L["Chat.ResponseCancelled"] : "");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro durante o streaming [{Provider}/{Model}]", _activeSlotProvider, usedModel);

            if (IsModelUnavailableError(ex))
                _modeloIndisponivelDetetado = true;

            aiMessage.AttemptingModel = null;
            aiMessage.AllAttemptsFailed = true;
            aiMessage.AttemptedModelsCount = modelsToTry.Count;

            var lastMsg = _messages.LastOrDefault(m => !m.IsSystem);
            if (lastMsg is { IsCurrentUser: false } && lastMsg.Text == "...")
            {
                lastMsg.Text = $"{L["Common.Error"]}: {ex.Message}";
                lastMsg.IsError = true;
                lastMsg.ModelName = usedModel;
                lastMsg.Provider = _activeSlotProvider;
            }
            else
            {
                aiMessage = new ChatMessage
                {
                    User = L["Chat.AssistantName"],
                    Text = $"{L["Common.Error"]}: {ex.Message}",
                    IsCurrentUser = false,
                    ModelName = usedModel,
                    Provider = _activeSlotProvider,
                    IsError = true
                };
                _messages.Add(aiMessage);
                aiMessageAdded = true;
            }

            ToastService.ShowError(ex.Message);
        }
        finally
        {
            sw.Stop();
            _elapsed = sw.Elapsed.TotalSeconds;

            var aiMsg = aiMessageAdded && _messages.Contains(aiMessage) ? aiMessage : null;
            if (aiMsg is not null)
            {
                if (aiMsg.Text == "..." && !wasCancelled)
                {
                    Logger.LogWarning("Streaming terminou sem resposta ({Provider}/{Model}) apos {Seconds:F1}s; utilizador aguardou sem texto.",
                        _activeSlotProvider, usedModel, _elapsed);

                    _messages.Remove(aiMsg);
                    _messages.Add(new ChatMessage
                    {
                        User = L["Chat.AssistantName"],
                        Text = L["Chat.ResponseTimeout"],
                        IsCurrentUser = false,
                        ModelName = usedModel,
                        Provider = _activeSlotProvider,
                        IsError = true
                    });
                }
                else if (!aiMsg.IsError && aiMsg.Text != "..." && aiMsg.Text != L["Chat.ResponseTimeout"])
                {
                    aiMsg.ElapsedTime = _elapsed < 10 ? $"{_elapsed:F2}s" : $"{_elapsed:F1}s";
                    aiMsg.ModelName = usedModel;
                    aiMsg.RealModelName = realServedModel;
                    aiMsg.Provider = _activeSlotProvider;

                    if (!wasCancelled)
                    {
                        var (summary, cleanText) = ChatComposerService.ExtractSummaryFromResponse(aiMsg.Text);
                        aiMsg.Text = cleanText;
                        aiMsg.Summary = summary;
                        aiMsg.LanguageWarning = LanguageWarningFor(cleanText);
                        await PersistPostStreamAsync(userText, aiMsg, prepared?.Temperature ?? 0, sw.Elapsed.TotalMilliseconds);
                    }
                }
            }

            CompletePendingComparison(aiMsg, wasCancelled);

            if (ReferenceEquals(_cts, cts))
            {
                _streaming = false;
                _cts = null;
            }
            try { cts.Dispose(); } catch { }

            StateHasChanged();
            await ForceScrollToBottomAsync();

            // Já com a resposta mostrada, atualiza a lista Gemini se algum modelo deixou de existir
            // (evita esperar pela validade da cache, sem atrasar a resposta).
            if (_modeloIndisponivelDetetado)
                await AtualizarCatalogoGeminiAsync();
        }
    }

    /// <summary>
    /// Quando um modelo usado deixa de existir na Google, a lista em cache pode estar desatualizada.
    /// Volta a consultar/verificar a lista (uma vez por sessão) para que a próxima mensagem já use
    /// os modelos atuais. Corre depois da resposta e nunca interrompe o fluxo por falhar.
    /// </summary>
    private async Task AtualizarCatalogoGeminiAsync()
    {
        if (_catalogoGeminiAtualizadoNestaSessao || _geminiOnlyFlash)
            return;

        _catalogoGeminiAtualizadoNestaSessao = true;
        try
        {
            var fallback = await GeminiCatalog.RefreshChatFallbackModelsAsync();
            if (fallback.Count > 0)
                _geminiFallbackModels = new List<string>(fallback);

            var contextos = await GeminiCatalog.GetContextLengthsAsync();
            if (contextos.Count > 0)
            {
                _contextLengthCatalog ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var (id, length) in contextos)
                {
                    _contextLengthCatalog[id] = length;
                }
                RefreshContextLength();
            }

            ToastService.ShowInfo(L["Chat.GeminiCatalogRefreshed"]);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Não foi possível atualizar a lista de modelos Gemini depois de um modelo indisponível.");
        }
    }

    private List<string> ConstruirListaModelos(bool isGemini, string activeModel)
    {
        var lista = new List<string>();
        if (!isGemini)
        {
            if (!string.IsNullOrWhiteSpace(activeModel))
                lista.Add(activeModel);
            return lista;
        }

        if (_geminiOnlyFlash)
        {
            lista.Add("gemini-flash-latest");
            return lista;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(activeModel) && seen.Add(activeModel))
            lista.Add(activeModel);
        foreach (var m in _geminiFallbackModels)
        {
            if (seen.Add(m))
                lista.Add(m);
        }
        return lista;
    }

    private void InformarNoChat(string texto)
    {
        _messages.Add(new ChatMessage
        {
            User = "...",
            Text = texto,
            IsCurrentUser = false,
            IsSystem = true,
            Timestamp = DateTime.Now
        });
        StateHasChanged();
    }

    private async Task PersistPostStreamAsync(string userPrompt, ChatMessage aiMessage, double temperature, double totalMs)
    {
        if (aiMessage.IsError) return;

        try
        {
            string descricao = !string.IsNullOrWhiteSpace(aiMessage.Summary)
                ? aiMessage.Summary
                : ChatComposerService.SmartFallbackDescription(userPrompt);

            if (_conversationId == 0)
            {
                string titulo = userPrompt.Length > 60 ? userPrompt[..60] : userPrompt;
                _conversationId = await ConversationRepo.CreateConversationAsync(titulo, aiMessage.ModelName ?? _activeSlotModel, descricao);
            }

            if (_conversationId != 0)
            {
                await ConversationRepo.AddMessageAsync(new ChatConversationMessage
                {
                    ConversationId = _conversationId,
                    Role = "user",
                    Content = userPrompt,
                    Temperature = temperature,
                    Timestamp = DateTime.UtcNow
                });

                await ConversationRepo.AddMessageAsync(new ChatConversationMessage
                {
                    ConversationId = _conversationId,
                    Role = "assistant",
                    Content = aiMessage.Text,
                    Reasoning = string.IsNullOrWhiteSpace(aiMessage.Reasoning) ? null : aiMessage.Reasoning,
                    Temperature = temperature,
                    ElapsedTime = aiMessage.ElapsedTime,
                    Timestamp = DateTime.UtcNow
                });

                await ConversationRepo.TouchConversationAsync(_conversationId);
            }

            var (promptId, _) = await BenchmarkRepo.GetOrCreatePromptIdAsync(userPrompt, descricao, temperature);
            if (promptId > 0) _lastPromptId = promptId;

            int estimatedTokens = ChatComposerService.EstimateTokens(aiMessage.Text);
            double tokensPerSecond = totalMs > 0 ? estimatedTokens / (totalMs / 1000.0) : 0;

            var nomeModelo = _activeSlotModel;
            string? modeloResolvido = ModeloResolvidoResolver.Resolver(nomeModelo, aiMessage.RealModelName);

            var benchmarkResponse = new BenchmarkResponse
            {
                PromptId = promptId,
                NomeModelo = nomeModelo,
                ModeloResolvido = modeloResolvido,
                TextoResposta = aiMessage.Text,
                TempoProcessamento = totalMs,
                TokensPorSegundo = tokensPerSecond,
                TempoPuroMs = totalMs,
                TempoCargaMs = _timeToFirstChunkMs,
                TamanhoTokens = estimatedTokens,
                IdiomaSessao = TargetLanguageResolver.GetTargetLanguage()
            };

            await BenchmarkRepo.CreateResponseAsync(benchmarkResponse);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao gravar conversa/benchmark após streaming.");
        }
    }

    /// <summary>
    /// Determina o modelo efetivamente usado quando há ambiguidade (router / fallback).
    /// Devolve NULL quando o modelo gravado em NomeModelo já identifica o modelo real sem
    /// ambiguidade (modelo específico usado diretamente ou Gemini sem fallback).
    /// </summary>
    private async Task CancelRequest()
    {
        try
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                _lastPromptCancelled = true;
                await _cts.CancelAsync();
            }
        }
        catch { }
    }

    private void OpenEvaluationCockpit()
    {
        if (_lastPromptId <= 0) return;
        NavigationManager.NavigateTo($"/avaliacao?promptId={_lastPromptId}");
    }

    /// <summary>
    /// Envia o último prompt ao outro slot, num contexto novo, e apresenta as duas respostas
    /// lado a lado (modelo, tempo, tokens, temperatura) com acesso ao cockpit de avaliação.
    /// As duas respostas ficam associadas ao mesmo PromptId.
    /// </summary>
    private async Task CompareInOtherSlotAsync()
    {
        if (_streaming || string.IsNullOrWhiteSpace(_lastUserPrompt) || _slotDisplayNames.Count < 2)
            return;

        var previous = _messages.LastOrDefault(m => !m.IsCurrentUser && !m.IsSystem);
        if (previous is null || previous.IsError || string.IsNullOrWhiteSpace(previous.Text)
            || previous.Text == "...")
            return;

        _pendingComparisonPrompt = _lastUserPrompt;
        _pendingComparisonSide = new ComparisonSide
        {
            Provider = _activeSlotProvider,
            Model = previous.ModelName ?? _activeSlotModel,
            ConfiguredModel = _activeSlotModel,
            RealModel = previous.RealModelName,
            Text = previous.Text,
            ElapsedMs = _elapsed * 1000,
            TimeToFirstChunkMs = previous.TimeToFirstChunkMs,
            Temperature = _messages.LastOrDefault(m => m.IsCurrentUser)?.Temperature ?? 0,
            Tokens = ChatComposerService.EstimateTokens(previous.Text)
        };

        int otherSlot = _lastSlotIndex == 0 ? 1 : 0;
        _selectedSlotDisplay = _slotDisplayNames[otherSlot];
        UpdateActiveSlot();

        _messages.Clear();
        _currentMessage = _lastUserPrompt;
        _conversationId = 0;
        _lastPromptId = 0;
        _contextUsedTokens = 0;
        _showContextBar = false;
        RefreshContextLength();

        StateHasChanged();
        await SendMessage();
    }

    /// <summary>Conclui o par de comparação com a resposta do segundo slot, se a primeira foi capturada.</summary>
    private void CompletePendingComparison(ChatMessage? aiMsg, bool wasCancelled)
    {
        var first = _pendingComparisonSide;
        var prompt = _pendingComparisonPrompt;
        _pendingComparisonSide = null;
        _pendingComparisonPrompt = string.Empty;

        if (first is null || wasCancelled || aiMsg is null || aiMsg.IsCurrentUser || aiMsg.IsSystem
            || aiMsg.IsError || string.IsNullOrWhiteSpace(aiMsg.Text)
            || aiMsg.Text == "..." || aiMsg.Text == L["Chat.ResponseTimeout"])
            return;

        _comparison = new ComparisonPair
        {
            Prompt = prompt,
            PromptId = _lastPromptId,
            First = first,
            Second = new ComparisonSide
            {
                Provider = _activeSlotProvider,
                Model = aiMsg.ModelName ?? _activeSlotModel,
                ConfiguredModel = _activeSlotModel,
                RealModel = aiMsg.RealModelName,
                Text = aiMsg.Text,
                ElapsedMs = _elapsed * 1000,
                TimeToFirstChunkMs = aiMsg.TimeToFirstChunkMs,
                Temperature = _messages.LastOrDefault(m => m.IsCurrentUser)?.Temperature ?? 0,
                Tokens = ChatComposerService.EstimateTokens(aiMsg.Text)
            }
        };
        _showComparison = true;
    }

    private void CloseComparison()
    {
        _showComparison = false;
        _comparison = null;
    }

    private void OpenComparisonCockpit()
    {
        if (_comparison is null || _comparison.PromptId <= 0) return;
        NavigationManager.NavigateTo($"/avaliacao?promptId={_comparison.PromptId}");
    }

    private static string FormatComparisonTime(double ms)
        => ms <= 0 ? "—" : TimeSpan.FromMilliseconds(ms).ToString(@"m\:ss");

    private static string FormatComparisonTtft(double ms)
        => ms > 0 ? $"{ms:F0} ms" : "—";

    private async Task NewChat()
    {
        try { _cts?.Cancel(); } catch { }

        _messages.Clear();
        _currentMessage = string.Empty;
        _streaming = false;
        _elapsed = 0;
        _conversationId = 0;
        _lastPromptId = 0;
        _lastUserPrompt = string.Empty;
        _lastPromptCancelled = false;
        _lastSlotIndex = -1;
        _contextUsedTokens = 0;
        _showContextBar = false;
        _comparison = null;
        _pendingComparisonSide = null;
        _pendingComparisonPrompt = string.Empty;
        _showComparison = false;

        _messages.Add(new ChatMessage
        {
            User = L["Chat.AssistantName"],
            Text = L["Chat.WelcomeMessage"]
        });

        StateHasChanged();
        await JS.InvokeVoidAsync("chatInput.resetHeight", chatInputRef);
    }

    protected void OpenHistory()
    {
        historyPanel?.Open();
    }

    private async Task LoadConversationAsync(int conversationId)
    {
        try
        {
            if (_cts != null)
            {
                try { _cts.Cancel(); } catch { }
            }
            _streaming = false;
            _messages.Clear();

            var messages = await ConversationRepo.GetMessagesAsync(conversationId);
            _conversationId = conversationId;
            _lastPromptId = 0;
            _lastUserPrompt = string.Empty;
            _lastPromptCancelled = false;
            _lastSlotIndex = -1;
            _contextUsedTokens = 0;
            _showContextBar = false;
            _comparison = null;
            _pendingComparisonSide = null;
            _pendingComparisonPrompt = string.Empty;
            _showComparison = false;

            if (messages.Count == 0)
            {
                _messages.Add(new ChatMessage
                {
                    User = L["Chat.AssistantName"],
                    Text = L["Chat.WelcomeMessage"]
                });
            }
            else
            {
                foreach (var msg in messages)
                {
                    bool isUser = msg.Role == "user";
                    _messages.Add(new ChatMessage
                    {
                        User = isUser ? L["Chat.UserDisplayName"] : L["Chat.AssistantName"],
                        Text = msg.Content,
                        IsCurrentUser = isUser,
                        Reasoning = msg.Reasoning,
                        ElapsedTime = msg.ElapsedTime,
                        Temperature = msg.Temperature,
                        LanguageWarning = isUser ? null : LanguageWarningFor(msg.Content)
                    });
                }
            }

            StateHasChanged();
            await ForceScrollToBottomAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Falha ao carregar conversa {ConversationId}", conversationId);
        }
    }

    private string? LanguageWarningFor(string? text)
    {
        var detected = ResponseLanguageChecker.Detect(text);

        if (!ResponseLanguageChecker.IsMismatch(detected, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName))
            return null;

        return L["Common.LanguageMismatch", TargetLanguageResolver.GetTargetLanguage()];
    }

    private async Task<bool> ReadEnableReasoningAsync()
    {
        var value = await SettingsRepo.GetValueAsync("Chat:EnableReasoning");
        return value != null && value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private string FormatMessage(string content)
    {
        return MarkdownRenderer.Render(content);
    }

    [JSInvokable]
    public async Task OnEnterPressedFromJs()
    {
        if (!_streaming)
            await SendMessage();
    }

    private async Task StreamScrollAsync()
    {
        try
        {
            if (messagesDiv.Context != null)
            {
                await JS.InvokeVoidAsync("chatScroll.scrollDuringStream", messagesDiv);
            }
        }
        catch { }
    }

    private async Task ForceScrollToBottomAsync()
    {
        try
        {
            await Task.Delay(30);
            if (messagesDiv.Context != null)
            {
                await JS.InvokeVoidAsync("chatScroll.scrollToBottom", messagesDiv);
            }
        }
        catch { }
    }

    internal static bool IsModelUnavailableError(Exception ex)
    {
        var msg = ex.Message;
        return msg.Contains("agentic harnesses", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("only available on", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("coding agent", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("not found", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Resposta de um slot na vista de comparação.</summary>
    private sealed class ComparisonSide
    {
        public string Provider { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public string ConfiguredModel { get; init; } = string.Empty;
        public string? RealModel { get; init; }
        public string Text { get; init; } = string.Empty;
        public double ElapsedMs { get; init; }
        public double TimeToFirstChunkMs { get; init; }
        public double Temperature { get; init; }
        public int Tokens { get; init; }

        public double TokensPerSecond => ElapsedMs > 0 ? Tokens / (ElapsedMs / 1000.0) : 0;

        public string DisplayModel =>
            !string.IsNullOrWhiteSpace(RealModel) &&
            !string.Equals(RealModel, Model, StringComparison.OrdinalIgnoreCase)
                ? RealModel!
                : Model;
    }

    /// <summary>Par de respostas para o mesmo prompt (dois slots).</summary>
    private sealed class ComparisonPair
    {
        public string Prompt { get; init; } = string.Empty;
        public int PromptId { get; init; }
        public ComparisonSide First { get; init; } = new();
        public ComparisonSide Second { get; init; } = new();
    }

    public void Dispose()
    {
        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _dotNetRef?.Dispose();
        }
        catch { }
    }
}
