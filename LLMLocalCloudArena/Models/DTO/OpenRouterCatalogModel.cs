using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LLMLocalCloudArena.Models.DTO;

public class OpenRouterCatalogModel
{
    public string Id { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public int? ContextLength { get; set; }
    public bool EhRouter { get; set; }

    // Armazena o texto bruto vindo da API
    public string Descricao { get; set; } = string.Empty;

    public DateTime? ReleaseDate { get; set; }

    public double? IntelligenceIndex { get; set; }
    public double? CodingIndex { get; set; }
    public double? AgenticIndex { get; set; }

    // 💡 TABELA DE CONSULTA ESTÁTICA (Falta adicionar isto dentro da classe)
    private static readonly Dictionary<string, string> ConhecimentoModelos = new(StringComparer.OrdinalIgnoreCase)
    {
        // Modelos free chat do OpenRouter (Set 2026)
        { "nvidia/nemotron-3.5-lightning", "2025" },
        { "nvidia/nemotron-3-ultra", "2025" },
        { "nvidia/nemotron-3-nano-omni", "2025" },
        { "nvidia/nemotron-3-super", "2025" },
        { "google/gemma-4", "2025" },
        { "google/gemini-2.5-flash", "2024" },
        { "google/gemini-1.5-flash", "2024" },
        { "z-ai/glm", "2025" },
        { "minimax/minimax-m3", "2025" },
        { "minimax/minimax-m2", "2025" },
        { "cohere/north-mini-code", "2025" },
        { "thinkingmachines/inkling", "2025" },
        { "poolside/laguna", "2025" },
        { "liquid/lfm", "2025" },
        { "inclusionai/ling", "2025" },
        { "dots-studio/dots", "2025" },
        // Modelos conhecidos anteriores
        { "meta-llama/llama-3", "2024" },
        { "meta-llama/llama-3.1", "2024" },
        { "meta-llama/llama-3.3", "2024" },
        { "mistralai/mistral-7b", "2023" },
        { "qwen/qwen-2.5", "2024" },
        { "deepseek/deepseek-chat", "2024" }
    };

    // 💡 Propriedade calculada automática que extrai o ano
    public string TrainingYear
    {
        get
        {
            // 💡 1. Caso especial para o Router Automático Grátis do OpenRouter
            if (Id.Equals("openrouter/free", StringComparison.OrdinalIgnoreCase))
            {
                return "2024";
            }

            // 2. Agora o compilador já encontra o ConhecimentoModelos aqui
            foreach (var kvp in ConhecimentoModelos)
            {
                if (Id.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return kvp.Value;
                }
            }

            // 3. Tenta ler via Regex a descrição original da API do OpenRouter
            if (!string.IsNullOrWhiteSpace(Descricao))
            {
                var match = Regex.Match(Descricao, @"\b20[2-3]\d\b");
                if (match.Success) return match.Value;
            }

            // 4. Último recurso se for um modelo totalmente novo ou não mapeado
            return "2024";
        }
    }
}
