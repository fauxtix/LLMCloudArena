using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace LLMLocalCloudArena.Components.Pages.Components
{
    public partial class BenchmarkEvaluation
    {
        [Parameter] public BenchmarkResponse Response { get; set; } = default!;
        [Parameter] public EventCallback OnEvaluationChanged { get; set; }

        private string _judgeName1 = "";
        private string _judgeName2 = "";

        protected override async Task OnInitializedAsync()
        {
            _judgeName1 = await JudgeNameService.GetName1Async();
            _judgeName2 = await JudgeNameService.GetName2Async();
        }

        private bool _slot1RecommendationOpen;
        private bool _slot2RecommendationOpen;

        private static Icon GetChevron(bool open)
            => open ? new Icons.Regular.Size12.ChevronUp() : new Icons.Regular.Size12.ChevronDown();

        private static void ToggleRecomendacaoTecla(KeyboardEventArgs e, Action toggle)
        {
            if (e.Key == " " || e.Key == "Enter")
            {
                toggle();
            }
        }

        private async Task OnSlot1InputChanged(string value)
        {
            if (Response is null) return;

            if (JudgeOriginResolver.Normalizar(Response.Slot1Origem) is null)
            {
                Response.Slot1Origem = JudgeOriginResolver.Externo;
            }

            value = EvaluationParser.Normalizar(value);

            if (value.Contains("FACTUAL_SCORE:", StringComparison.OrdinalIgnoreCase))
            {
                var parsed = EvaluationParser.ParseEvaluation(value);
                var notaIdioma = AplicarGuardaIdiomaLocal(parsed);

                Response.Slot1FactualRating = parsed.FactualScore;
                Response.Slot1FormattingRating = parsed.FormattingScore;
                Response.Slot1ComplianceRating = parsed.ComplianceScore;
                Response.Slot1RelevanceRating = parsed.RelevanceScore;
                Response.Slot1ToneRating = parsed.ToneScore;
                Response.Slot1ConcisenessRating = parsed.ConcisenessScore;
                Response.Slot1ClarityRating = parsed.ClarityScore;
                Response.Slot1ReadabilityRating = parsed.ReadabilityScore;
                Response.Slot1HaloEffectRating = parsed.HaloEffectScore;
                Response.Slot1SafetyRating = parsed.SafetyScore;
                Response.Slot1LanguageConsistencyRating = parsed.LanguageConsistencyScore;
                Response.Slot1LoopDetectionRating = parsed.LoopDetectionScore;
                Response.Slot1RefusalHandled = parsed.RefusalHandledFlag;

                Response.Slot1Rating = parsed.FinalScore;
                Response.Slot1Feedback = parsed.Description;
                Response.Slot1Recommendation = CombinarComNotaIdioma(notaIdioma, parsed.Recommendation);
            }
            else
            {
                Response.Slot1Feedback = value;
            }

            Response.Slot1JuizNome = string.IsNullOrWhiteSpace(_judgeName1) ? null : _judgeName1.Trim();
            Response.Slot1AvaliadoEm = DateTime.UtcNow.ToString("o");

            StateHasChanged();
            await OnEvaluationChanged.InvokeAsync();
        }

        private async Task OnSlot2InputChanged(string value)
        {
            if (Response is null) return;

            if (JudgeOriginResolver.Normalizar(Response.Slot2Origem) is null)
            {
                Response.Slot2Origem = JudgeOriginResolver.Externo;
            }

            value = EvaluationParser.Normalizar(value);

            if (value.Contains("FACTUAL_SCORE:", StringComparison.OrdinalIgnoreCase))
            {
                var parsed = EvaluationParser.ParseEvaluation(value);
                var notaIdioma = AplicarGuardaIdiomaLocal(parsed);

                Response.Slot2FactualRating = parsed.FactualScore;
                Response.Slot2FormattingRating = parsed.FormattingScore;
                Response.Slot2ComplianceRating = parsed.ComplianceScore;
                Response.Slot2RelevanceRating = parsed.RelevanceScore;
                Response.Slot2ToneRating = parsed.ToneScore;
                Response.Slot2ConcisenessRating = parsed.ConcisenessScore;
                Response.Slot2ClarityRating = parsed.ClarityScore;
                Response.Slot2ReadabilityRating = parsed.ReadabilityScore;
                Response.Slot2HaloEffectRating = parsed.HaloEffectScore;
                Response.Slot2SafetyRating = parsed.SafetyScore;
                Response.Slot2LanguageConsistencyRating = parsed.LanguageConsistencyScore;
                Response.Slot2LoopDetectionRating = parsed.LoopDetectionScore;
                Response.Slot2RefusalHandled = parsed.RefusalHandledFlag;

                Response.Slot2Rating = parsed.FinalScore;
                Response.Slot2Feedback = parsed.Description;
                Response.Slot2Recommendation = CombinarComNotaIdioma(notaIdioma, parsed.Recommendation);
            }
            else
            {
                Response.Slot2Feedback = value;
            }

            Response.Slot2JuizNome = string.IsNullOrWhiteSpace(_judgeName2) ? null : _judgeName2.Trim();
            Response.Slot2AvaliadoEm = DateTime.UtcNow.ToString("o");

            StateHasChanged();
            await OnEvaluationChanged.InvokeAsync();
        }

        private string? AplicarGuardaIdiomaLocal(ParsedEvaluationResult parsed)
        {
            if (JudgeLanguageGuard.DeveCapar(Response.TextoResposta, Response.IdiomaSessao, out var detetado))
            {
                parsed.LanguageConsistencyScore = JudgeLanguageGuard.Capar(parsed.LanguageConsistencyScore);

                var idiomaEsperado = string.IsNullOrWhiteSpace(Response.IdiomaSessao)
                    ? TargetLanguageResolver.GetTargetLanguage()
                    : Response.IdiomaSessao!;

                return $"[Idioma: detetado {NomeIdiomaDetetado(detetado)}, esperado {idiomaEsperado}]";
            }

            if (JudgeLanguageGuard.DeveCaparPorMistura(Response.TextoResposta, Response.IdiomaSessao))
            {
                parsed.LanguageConsistencyScore = JudgeLanguageGuard.CaparMistura(parsed.LanguageConsistencyScore);

                var idiomaEsperadoMistura = string.IsNullOrWhiteSpace(Response.IdiomaSessao)
                    ? TargetLanguageResolver.GetTargetLanguage()
                    : Response.IdiomaSessao!;
                var linguaIntrusa = JudgeLanguageGuard.CodigoEsperado(Response.IdiomaSessao) == "pt"
                    ? "English"
                    : "Português";

                return $"[Mistura de línguas: detetado {linguaIntrusa} em {idiomaEsperadoMistura}]";
            }

            return null;
        }

        private string NomeIdiomaDetetado(DetectedLanguage detetado)
        {
            return detetado == DetectedLanguage.Portuguese ? "Português" : "English";
        }

        private static string CombinarComNotaIdioma(string? notaIdioma, string? recomendacao)
        {
            if (string.IsNullOrWhiteSpace(notaIdioma)) return recomendacao ?? string.Empty;
            if (string.IsNullOrWhiteSpace(recomendacao)) return notaIdioma;
            return $"{notaIdioma} {recomendacao}";
        }

        private static string WeakClass(int? value, int threshold = 3)
        {
            return value.HasValue && value.Value <= threshold ? "rating-cell-weak" : string.Empty;
        }

        private string RotuloColuna(bool slot1)
        {
            string? snapshot = slot1 ? Response.Slot1JuizNome : Response.Slot2JuizNome;
            if (!string.IsNullOrWhiteSpace(snapshot))
                return snapshot.Trim();

            var temConteudo = slot1
                ? JudgeOriginResolver.TemConteudo(Response.Slot1Feedback, Response.Slot1Rating)
                : JudgeOriginResolver.TemConteudo(Response.Slot2Feedback, Response.Slot2Rating);

            return JudgeLabelResolver.Rotulo(
                L,
                slot1 ? Response.Slot1Origem : Response.Slot2Origem,
                temConteudo,
                primeiroSlot: slot1,
                _judgeName1,
                _judgeName2);
        }

        private string FeedbackLabel(bool slot1) =>
            $"{L["Evaluation.FeedbackLabel"].Value} ({SlotNome(slot1)})";

        private string SlotNome(bool slot1)
        {
            string? snapshot = slot1 ? Response.Slot1JuizNome : Response.Slot2JuizNome;
            if (!string.IsNullOrWhiteSpace(snapshot))
                return snapshot.Trim();

            return slot1
                ? (string.IsNullOrWhiteSpace(_judgeName1) ? IJudgeNameService.DefaultName1 : _judgeName1.Trim())
                : (string.IsNullOrWhiteSpace(_judgeName2) ? IJudgeNameService.DefaultName2 : _judgeName2.Trim());
        }

        private bool SemRespostaColuna(bool slot1)
        {
            var temConteudo = slot1
                ? JudgeOriginResolver.TemConteudo(Response.Slot1Feedback, Response.Slot1Rating)
                : JudgeOriginResolver.TemConteudo(Response.Slot2Feedback, Response.Slot2Rating);

            return JudgeLabelResolver.SemResposta(
                slot1 ? Response.Slot1Origem : Response.Slot2Origem,
                temConteudo);
        }
    }
}