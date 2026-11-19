using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Tópico (assunto) de um prompt de benchmark. Complementa o <see cref="PromptTheme"/>
/// (tipo de pedido) com o domínio do conteúdo, para enriquecer a recomendação da
/// Análise IA Local (ex.: "Factual / informativo — História").
/// </summary>
public enum PromptTopic
{
    Geral,
    Historia,
    Geografia,
    Ciencia,
    Saude,
    Tecnologia,
    Economia,
    Direito,
    Arte,
    Desporto,
    Lingua,
    Filosofia
}

/// <summary>
/// Classificador lexical (PT/EN) do tópico de um prompt. Heurística leve, no mesmo
/// estilo do <see cref="PromptThemeClassifier"/>; a ordem de prioridade resolve
/// empates (ex.: "história da medicina" → História). Palavras simples são comparadas
/// por token (evita falsos positivos de substring) e frases por substring.
/// </summary>
public static class PromptTopicClassifier
{
    private static readonly string[] PalavrasHistoria =
    [
        // PT – história / política
        "rei", "rainha", "monarca", "monarquia", "nobreza", "dinastia", "imperador",
        "imperatriz", "imperio", "republica", "presidente", "governo", "parlamento",
        "assembleia", "eleicao", "eleicoes", "votacao", "voto", "sufragio",
        "constituicao", "tratado", "guerra", "revolucao", "independencia",
        "colonizacao", "colonial", "colonialismo", "descolonizacao", "historia",
        "historico", "cronologia", "medieval", "antiguidade", "romano", "romana",
        "feudal", "feudalismo", "renascimento", "iluminismo", "civilizacao",
        "escravatura", "ditadura", "democracia", "nazismo", "fascismo", "comunismo",
        "socialismo", "liberalismo", "conservadorismo", "anarquismo", "totalitarismo",
        "descobrimentos", "descobrimento", "imperialismo", "absolutismo", "politica",
        "politico", "cruzadas", "inquisicao", "holocausto", "genocidio", "apartheid",
        "farao", "cesar", "napoleao", "hitler", "nacao", "nacionalismo", "soberania",
        "cidadania",
        // EN
        "king", "queen", "monarchy", "dynasty", "emperor", "empress", "empire",
        "republic", "president", "government", "parliament", "assembly", "election",
        "elections", "vote", "suffrage", "constitution", "treaty", "war",
        "revolution", "independence", "colonization", "colonial", "colonialism",
        "decolonization", "history", "historical", "chronology", "medieval",
        "ancient", "roman", "feudal", "feudalism", "renaissance", "enlightenment",
        "civilization", "slavery", "dictatorship", "democracy", "nazism", "fascism",
        "communism", "socialism", "liberalism", "conservatism", "anarchism",
        "totalitarianism", "imperialism", "absolutism", "politics", "political",
        "crusades", "inquisition", "holocaust", "genocide", "apartheid", "pharaoh",
        "caesar", "napoleon", "hitler", "nation", "nationalism", "sovereignty",
        "citizenship",
        // frases
        "idade media", "middle ages", "roma antiga", "ancient rome", "grecia antiga",
        "ancient greece", "antigo egito", "ancient egypt", "imperio romano",
        "roman empire", "imperio bizantino", "byzantine empire", "primeira guerra",
        "segunda guerra", "guerra mundial", "guerra fria", "world war", "cold war",
        "revolucao francesa", "revolucao russa", "revolucao industrial",
        "revolucao americana", "french revolution", "russian revolution",
        "industrial revolution", "american revolution", "golpe de estado",
        "partido politico", "political party"
    ];

    private static readonly string[] PalavrasGeografia =
    [
        // PT – geografia
        "capital", "pais", "continente", "oceano", "mar", "rio", "lago", "lagoa",
        "ilha", "arquipelago", "atol", "montanha", "serra", "cordilheira", "colina",
        "planalto", "fronteira", "regiao", "provincia", "distrito", "concelho",
        "freguesia", "cidade", "vila", "aldeia", "bairro", "municipio", "territorio",
        "mapa", "atlas", "localizacao", "coordenadas", "clima", "precipitacao",
        "seca", "inundacao", "populacao", "censo", "migracao", "emigracao",
        "imigracao", "urbanizacao", "geografia", "geopolitica", "demografia",
        "deserto", "floresta", "selva", "savana", "tundra", "vulcao", "terremoto",
        "sismo", "glaciar", "geleira", "hemisferio", "latitude", "longitude",
        "paisagem", "costa", "litoral", "praia", "golfo", "baia", "estreito",
        "peninsula", "istmo", "afluente", "nascente", "foz", "delta", "equador",
        "meridiano", "relevo", "hidrografia",
        // EN
        "country", "continent", "ocean", "sea", "river", "lake", "lagoon", "island",
        "archipelago", "atoll", "mountain", "hill", "plateau", "border", "region",
        "province", "district", "county", "city", "town", "village", "neighborhood",
        "municipality", "territory", "map", "atlas", "location", "coordinates",
        "climate", "precipitation", "drought", "flood", "population", "census",
        "migration", "emigration", "immigration", "urbanization", "geography",
        "geopolitics", "demography", "desert", "forest", "jungle", "savanna",
        "tundra", "volcano", "earthquake", "glacier", "hemisphere", "latitude",
        "longitude", "landscape", "coast", "coastline", "beach", "gulf", "bay",
        "strait", "peninsula", "isthmus", "tributary", "delta", "equator", "meridian",
        "hydrography",
        // frases
        "capital city", "mountain range", "river source", "river mouth",
        "destino turistico", "tourist destination", "densidade populacional",
        "population density"
    ];

    private static readonly string[] PalavrasCiencia =
    [
        // PT – ciência / matemática
        "ciencia", "fisica", "quimica", "biologia", "geologia", "astronomia",
        "astrofisica", "cosmologia", "matematica", "geometria", "algebra",
        "trigonometria", "derivada", "teorema", "pitagoras", "logaritmo",
        "probabilidade", "estatistica", "polinomio", "fracao", "vetor", "matriz",
        "planeta", "estrela", "galaxia", "universo", "cosmos", "atomo", "molecula",
        "eletron", "proton", "neutron", "foton", "quark", "energia", "gravidade",
        "entropia", "termodinamica", "optica", "magnetismo", "eletricidade",
        "eletromagnetismo", "acustica", "mecanica", "dinamica", "cinetica",
        "quantica", "evolucao", "especie", "especies", "adaptacao", "extincao", "biodiversidade",
        "ecossistema", "bioma", "genetica", "genoma", "gene", "dna", "celula",
        "proteina", "enzima", "metabolismo", "fotossintese", "respiracao", "mitose",
        "meiose", "organismo", "fungos", "protozoarios", "formula", "equacao",
        "experimento", "hipotese", "teoria", "quimico", "fisico", "biologo",
        "oxigenio", "hidrogenio", "carbono", "nitrogenio", "acido", "orbita",
        "satelite", "eclipse", "cometa", "asteroide", "meteoro", "newton", "einstein",
        // EN
        "science", "physics", "chemistry", "biology", "geology", "astronomy",
        "astrophysics", "cosmology", "mathematics", "math", "geometry", "algebra",
        "trigonometry", "derivative", "theorem", "pythagoras", "logarithm",
        "probability", "statistics", "polynomial", "fraction", "vector", "matrix",
        "planet", "star", "galaxy", "universe", "cosmos", "atom", "molecule",
        "electron", "proton", "neutron", "photon", "quark", "energy", "gravity",
        "entropy", "thermodynamics", "optics", "magnetism", "electricity",
        "electromagnetism", "acoustics", "mechanics", "dynamics", "kinetics",
        "evolution", "species", "adaptation", "extinction", "biodiversity",
        "ecosystem", "biome", "genetics", "genome", "gene", "dna", "protein",
        "enzyme", "metabolism", "photosynthesis", "respiration", "mitosis",
        "meiosis", "organism", "fungi", "formula", "equation", "experiment",
        "hypothesis", "theory", "oxygen", "hydrogen", "carbon", "nitrogen", "acid",
        "orbit", "satellite", "eclipse", "comet", "asteroid", "meteor", "einstein",
        "quantum", "relativity",
        // frases
        "selecao natural", "natural selection", "tabela periodica", "periodic table",
        "elemento quimico", "chemical element", "reacao quimica", "chemical reaction",
        "velocidade da luz", "speed of light", "via lactea", "milky way",
        "sistema solar", "solar system", "buraco negro", "black hole", "big bang",
        "reflexao da luz", "light reflection", "reflection of light"
    ];

    private static readonly string[] PalavrasSaude =
    [
        // PT – saúde / medicina
        "saude", "medicina", "doenca", "virus", "bacteria", "tratamento", "vacina",
        "diagnostico", "sintoma", "terapia", "hospital", "clinica", "medico",
        "paciente", "farmaco", "medicamento", "infeccao", "cirurgia", "cirurgiao",
        "nutricao", "dieta", "ansiedade", "depressao", "diabetes", "cancer",
        "alzheimer", "imunidade", "antibiotico", "enxaqueca", "hipertensao",
        "hipotensao", "avc", "enfarte", "infarte", "asma", "bronquite", "pneumonia",
        "gripe", "covid", "sida", "hiv", "hepatite", "tuberculose", "malaria",
        "dengue", "zika", "ebola", "obesidade", "anemia", "alergia", "autismo",
        "esquizofrenia", "bipolar", "burnout", "estresse", "stress", "insonia",
        "gravidez", "parto", "amamentacao", "contracepcao", "menopausa", "puberdade",
        "pediatria", "cardiologia", "oncologia", "neurologia", "psiquiatria",
        "psicologia", "fisioterapia", "reabilitacao", "enfermeiro", "enfermagem",
        "anestesia", "biopsia", "transplante", "sangue", "arteria", "veia", "pulmao",
        "figado", "rim", "cerebro", "estomago", "intestino", "musculo", "osso",
        "pele", "hormonio", "insulina", "colesterol", "epidemia", "pandemia", "surto",
        // EN
        "health", "medicine", "disease", "treatment", "vaccine", "diagnosis",
        "symptom", "therapy", "hospital", "clinic", "doctor", "patient", "drug",
        "medication", "infection", "surgery", "surgeon", "nutrition", "diet",
        "anxiety", "depression", "diabetes", "cancer", "alzheimer", "immunity",
        "antibiotic", "headache", "migraine", "hypertension", "hypotension", "stroke",
        "asthma", "bronchitis", "pneumonia", "flu", "covid", "aids", "hiv",
        "hepatitis", "tuberculosis", "malaria", "dengue", "zika", "ebola", "obesity",
        "anemia", "allergy", "autism", "schizophrenia", "bipolar", "burnout",
        "insomnia", "pregnancy", "childbirth", "breastfeeding", "contraception",
        "menopause", "puberty", "pediatrics", "cardiology", "oncology", "neurology",
        "psychiatry", "psychology", "physiotherapy", "rehabilitation", "nurse",
        "nursing", "anesthesia", "biopsy", "transplant", "blood", "artery", "vein",
        "lung", "liver", "kidney", "brain", "stomach", "intestine", "muscle", "bone",
        "skin", "hormone", "insulin", "cholesterol", "epidemic", "pandemic", "outbreak",
        // frases
        "dor de cabeca", "pressao arterial", "blood pressure", "analise clinica",
        "blood test", "raio x", "x-ray", "ressonancia magnetica", "mri scan",
        "ct scan", "ecografia", "ultrasound", "consulta medica", "medical appointment",
        "perda de consciencia", "loss of consciousness", "morte cerebral", "brain death",
        "saude publica", "public health", "cuidados paliativos", "palliative care",
        "heart attack", "mental health", "saude mental"
    ];

    private static readonly string[] PalavrasTecnologia =
    [
        // PT – tecnologia / informática
        "tecnologia", "informatica", "computacao", "computador", "software",
        "hardware", "programacao", "aplicacao", "app", "internet", "rede", "servidor", "nuvem",
        "blockchain", "ciber", "wifi", "bluetooth", "router", "website", "site",
        "browser", "navegador", "email", "cpu", "gpu", "processador", "teclado",
        "monitor", "smartphone", "telemovel", "tablet", "impressora", "scanner",
        "usb", "hdmi", "ssd", "periferico", "gadget", "wearable", "iot",
        "criptografia", "encriptacao", "autenticacao", "login", "password", "senha",
        "interface", "api", "sdk", "framework", "repositorio", "github", "gitlab",
        "streaming", "podcast", "robotica", "robot", "drone", "automacao",
        "metaverso", "http", "tcp", "dns", "vpn", "firewall", "antivirus",
        // EN
        "technology", "informatics", "computing", "computer", "software", "hardware",
        "programming", "application", "app", "internet", "network", "server", "cloud",
        "blockchain", "cyber", "wifi", "bluetooth", "router", "website", "browser",
        "email", "cpu", "gpu", "processor", "keyboard", "monitor", "smartphone",
        "tablet", "printer", "scanner", "usb", "hdmi", "ssd", "peripheral", "gadget",
        "wearable", "iot", "cryptography", "encryption", "authentication", "login",
        "password", "interface", "api", "sdk", "framework", "repository", "github",
        "gitlab", "streaming", "podcast", "robotics", "robot", "drone", "automation",
        "metaverse", "http", "tcp", "dns", "vpn", "firewall", "antivirus",
        "database",
        // frases
        "inteligencia artificial", "artificial intelligence", "machine learning",
        "aprendizagem automatica", "aprendizagem profunda", "deep learning",
        "base de dados", "banco de dados", "sistema operativo", "operating system",
        "seguranca informatica", "cyber security", "computacao em nuvem",
        "cloud computing", "ciencia da computacao", "computer science",
        "engenharia de software", "software engineering", "codigo fonte",
        "source code", "servico web", "web service", "aplicacao web",
        "web application", "loja online", "online store", "redes sociais",
        "social media", "modelo de linguagem", "language model", "rede neural",
        "neural network", "grandes dados", "big data", "analise de dados",
        "data analysis", "data science", "impressao 3d", "3d printing",
        "realidade virtual", "virtual reality", "realidade aumentada",
        "augmented reality", "internet das coisas", "internet of things",
        "fibra optica", "fiber optic", "banda larga", "broadband",
        "base de conhecimento", "knowledge base", "media player", "open source"
    ];

    private static readonly string[] PalavrasEconomia =
    [
        // PT – economia / finanças
        "economia", "macroeconomia", "microeconomia", "capitalismo", "inflacao",
        "deflacao", "estagflacao", "recessao", "pib", "rendimento", "renda",
        "salario", "consumo", "poupanca", "credito", "emprestimo", "hipoteca",
        "juros", "imposto", "impostos", "iva", "irs", "orcamento", "divida",
        "deficit", "superavit", "desemprego", "comercio", "exportacao", "importacao",
        "moeda", "euro", "dolar", "criptomoeda", "bitcoin", "ethereum", "nft",
        "fintech", "financas", "financeiro", "contabilidade", "auditoria", "empresa",
        "negocio", "investimento", "investir", "investidor", "acionista", "bolsa",
        "acoes", "obrigacoes", "dividendos", "banco", "bancario", "monopolio",
        "oligopolio", "desigualdade", "pobreza", "riqueza",
        // EN
        "economy", "macroeconomics", "microeconomics", "capitalism", "inflation",
        "deflation", "stagflation", "recession", "gdp", "income", "salary",
        "consumption", "savings", "credit", "loan", "mortgage", "tax", "taxes",
        "budget", "debt", "deficit", "surplus", "unemployment", "trade", "export",
        "import", "currency", "dollar", "cryptocurrency", "bitcoin", "ethereum",
        "nft", "fintech", "finance", "financial", "accounting", "audit", "business",
        "investment", "invest", "investor", "shareholder", "stocks", "bonds",
        "dividends", "bank", "banking", "monopoly", "oligopoly", "inequality",
        "poverty", "wealth",
        // frases
        "produto interno bruto", "gross domestic product", "taxa de juro",
        "interest rate", "taxa de cambio", "exchange rate", "mercado financeiro",
        "financial market", "mercado de acoes", "stock market", "bolsa de valores",
        "stock exchange", "fundo de investimento", "investment fund",
        "poder de compra", "purchasing power", "crescimento economico",
        "economic growth", "mercado de trabalho", "labor market", "job market",
        "oferta e procura", "supply and demand", "distribuicao de rendimento",
        "income distribution", "financas pessoais", "personal finance",
        "banco central", "central bank"
    ];

    private static readonly string[] PalavrasDireito =
    [
        // PT – direito / leis
        "direito", "lei", "leis", "legal", "juridico", "jurisprudencia",
        "jurisdicao", "contrato", "tribunal", "juiz", "advogado", "advocacia",
        "promotor", "procurador", "reu", "crime", "criminal", "ilicito",
        "legislacao", "regulamento", "licenca", "patente", "rgpd", "sentenca",
        "mandado", "prisao", "detencao", "penitenciaria", "furto", "roubo",
        "homicidio", "assassinato", "fraude", "corrupcao", "trafico", "divorcio",
        "custodia", "heranca", "testamento", "usucapiao", "estatuto", "decreto",
        "acordao", "testemunha", "apelacao",
        // EN
        "law", "legal", "jurisprudence", "jurisdiction", "contract", "judge",
        "lawyer", "advocacy", "prosecutor", "defendant", "plaintiff", "witness",
        "crime", "criminal", "illegal", "legislation", "regulation", "license",
        "patent", "copyright", "gdpr", "verdict", "warrant", "prison", "detention",
        "penitentiary", "theft", "robbery", "homicide", "murder", "fraud",
        "corruption", "trafficking", "divorce", "custody", "inheritance", "estate",
        "statute", "decree", "trademark",
        // frases
        "pena de morte", "death penalty", "prisao perpetua", "life sentence",
        "lavagem de dinheiro", "money laundering", "violencia domestica",
        "domestic violence", "assedio moral", "assedio sexual", "sexual harassment",
        "workplace harassment", "pensao alimenticia", "propriedade intelectual",
        "intellectual property", "marca registada", "contrato de trabalho",
        "employment contract", "responsabilidade civil", "civil liability",
        "danos morais", "moral damages", "codigo civil", "civil code",
        "codigo penal", "criminal code", "tribunal constitucional",
        "constitutional court", "supremo tribunal", "supreme court",
        "ministerio publico", "codigo de trabalho", "diario da republica",
        "court of law", "legal system"
    ];

    private static readonly string[] PalavrasArte =
    [
        // PT – arte / cultura
        "arte", "pintura", "pintor", "aguarela", "desenho", "ilustracao", "gravura",
        "fotografia", "fotografo", "escultura", "ceramica", "ourivesaria",
        "arquitetura", "urbanismo", "design", "moda", "joalharia", "mobiliario",
        "decoracao", "museu", "galeria", "exposicao", "curador", "colecionador",
        "monumento", "patrimonio", "palacio", "castelo", "catedral", "literatura",
        "poesia", "poeta", "escritor", "romancista", "dramaturgo", "biografia",
        "autobiografia", "bestseller", "livro", "musica", "musico", "compositor",
        "cancao", "orquestra", "sinfonia", "ballet", "danca", "dancarino", "coreografia",
        "teatro", "dramaturgia", "cinema", "filme", "documentario", "animacao",
        "ator", "atriz", "quadro", "videojogo", "impressionismo", "expressionismo",
        "surrealismo", "cubismo", "romantismo", "modernismo", "vanguarda", "barroco",
        "artista",
        // EN
        "art", "painting", "painter", "watercolor", "illustration", "engraving",
        "photography", "photographer", "sculpture", "ceramics", "jewelry",
        "architecture", "urbanism", "design", "fashion", "furniture", "decoration",
        "museum", "gallery", "exhibition", "curator", "collector", "monument",
        "heritage", "palace", "castle", "cathedral", "literature", "poetry", "poet",
        "writer", "novelist", "playwright", "biography", "autobiography",
        "bestseller", "music", "musician", "composer", "song", "orchestra", "symphony",
        "ballet", "dance", "dancer", "choreography", "theater", "dramaturgy",
        "cinema", "movie", "film", "documentary", "animation", "actor", "actress",
        "comic", "comics", "anime", "impressionism", "expressionism", "surrealism",
        "cubism", "romanticism", "modernism", "baroque", "artist", "artwork",
        // frases
        "belas artes", "fine arts", "artes plasticas", "visual arts",
        "design grafico", "graphic design", "alta costura", "haute couture",
        "banda desenhada", "jogo eletronico", "video game", "obra de arte",
        "obra literaria", "literary work", "avant-garde", "mona lisa", "van gogh",
        "beethoven", "mozart", "shakespeare", "picasso"
    ];

    private static readonly string[] PalavrasDesporto =
    [
        // PT – desporto
        "desporto", "esporte", "futebol", "futsal", "basquetebol", "basquete",
        "tenis", "natacao", "atletismo", "olimpiadas", "campeonato", "torneio",
        "liga", "jogador", "treinador", "golo", "gol", "penalti", "ciclismo",
        "boxe", "golfe", "voleibol", "andebol", "rugby", "cricket", "hoquei",
        "patinagem", "ginasio", "ginastica", "esgrima", "halterofilismo",
        "musculacao", "corrida", "maratona", "triatlo", "surf", "surfe", "skate",
        "esqui", "snowboard", "canoagem", "remo", "mergulho", "paraquedismo",
        "escalada", "alpinismo", "montanhismo", "automobilismo", "motociclismo",
        "rali", "karting", "arbitro", "campeao", "medalha", "podio", "trofeu",
        "estadio", "piloto", "remate", "drible",
        // EN
        "sport", "sports", "football", "soccer", "futsal", "basketball", "tennis",
        "swimming", "athletics", "olympics", "paralympics", "championship",
        "tournament", "league", "player", "coach", "goal", "penalty", "cycling",
        "boxing", "golf", "volleyball", "handball", "rugby", "cricket", "hockey",
        "skating", "gymnastics", "fencing", "archery", "weightlifting",
        "bodybuilding", "running", "marathon", "triathlon", "surfing",
        "skateboarding", "skiing", "snowboarding", "canoeing", "rowing", "diving",
        "skydiving", "climbing", "mountaineering", "motorsport", "motorcycling",
        "rally", "karting", "referee", "champion", "medal", "podium", "trophy",
        "stadium", "pilot", "dribble",
        // frases
        "jogos olimpicos", "olympic games", "fora de jogo", "offside",
        "formula 1", "liga dos campeoes", "champions league", "copa do mundo",
        "world cup", "cartao amarelo", "yellow card", "cartao vermelho",
        "red card", "recorde mundial", "world record", "e-sports"
    ];

    private static readonly string[] PalavrasLingua =
    [
        // PT – língua / gramática
        "lingua", "linguistica", "fonetica", "fonologia", "semantica", "pragmatica",
        "dialeto", "sotaque", "giria", "calao", "proverbio", "ditado", "pontuacao",
        "virgula", "acento", "tilde", "cedilha", "alfabeto", "abecedario", "silaba",
        "vogal", "consoante", "plural", "singular", "preposicao", "conjuncao",
        "interjeicao", "numeral", "adverbio", "concordancia", "flexao", "derivacao",
        "prefixo", "sufixo", "etimologia", "lexico", "dicionario", "glossario",
        "tradutor", "pronuncia", "fluencia", "gramatica", "traducao", "traduzir",
        "sinonimo", "antonimo", "ortografia", "sintaxe", "morfologia", "conjugacao",
        "verbo", "substantivo", "adjetivo", "pronome", "frase", "idioma",
        "portugues", "ingles", "espanhol", "frances", "alemao", "italiano",
        "mandarim", "japones", "vocabulario", "bilinguismo", "multilinguismo",
        "libras", "braille", "transliteracao",
        // EN
        "language", "linguistics", "phonetics", "phonology", "semantics",
        "pragmatics", "dialect", "accent", "slang", "proverb", "punctuation",
        "comma", "tilde", "cedilla", "alphabet", "syllable", "vowel", "consonant",
        "plural", "singular", "preposition", "conjunction", "interjection",
        "numeral", "adverb", "inflection", "derivation", "prefix", "suffix",
        "etymology", "lexicon", "dictionary", "glossary", "translator",
        "pronunciation", "fluency", "grammar", "translation", "translate", "synonym",
        "antonym", "spelling", "syntax", "morphology", "conjugation", "verb", "noun",
        "adjective", "pronoun", "sentence", "idiom", "english", "portuguese",
        "spanish", "french", "german", "italian", "mandarin", "japanese",
        "vocabulary", "bilingualism", "multilingualism", "braille",
        "transliteration",
        // frases
        "expressao idiomatica", "idiomatic expression"
    ];

    private static readonly string[] PalavrasFilosofia =
    [
        // PT – filosofia / religião
        "filosofia", "filosofo", "etica", "moral", "moralidade", "estoicismo",
        "epicurismo", "cinismo", "ceticismo", "dogmatismo", "hedonismo",
        "utilitarismo", "deontologia", "existencialismo", "essencialismo",
        "niilismo", "materialismo", "idealismo", "dualismo", "monismo",
        "racionalismo", "empirismo", "kantismo", "hegelianismo", "marxismo",
        "metafisica", "epistemologia", "ontologia", "axiologia", "fenomenologia",
        "dialetica", "logica", "religiao", "deus", "divindade", "biblia", "corao",
        "budismo", "cristianismo", "islamismo", "judaismo", "hinduismo", "ateismo",
        "agnosticismo", "teismo", "deismo", "panteismo", "monoteismo", "politeismo",
        "teologia", "espiritualidade", "transcendencia", "imanencia", "sagrado",
        "profano", "karma", "reencarnacao", "nirvana", "zen", "taoismo",
        "xintoismo", "confucionismo", "existencia", "consciencia", "alma",
        "justica", "virtude", "sabedoria", "destino", "morte", "sofrimento",
        "felicidade", "liberdade", "proposito", "verdade", "conhecimento",
        "ignorancia", "duvida", "certeza", "percepcao", "subjetividade",
        "objetividade", "autenticidade", "alienacao", "alteridade", "utopia",
        "absurdo", "refletir", "reflexao", "meditar", "meditacao", "socrates",
        "platao", "aristoteles", "kant", "nietzsche", "descartes", "hume", "locke",
        "rousseau", "voltaire", "espinosa", "leibniz", "hegel", "marx",
        "schopenhauer", "heidegger", "sartre", "camus", "wittgenstein", "foucault",
        "derrida", "habermas", "rawls", "maquiavel", "agostinho", "aquino",
        // EN
        "philosophy", "philosopher", "ethics", "morality", "stoicism",
        "epicureanism", "cynicism", "skepticism", "dogmatism", "hedonism",
        "utilitarianism", "deontology", "existentialism", "essentialism",
        "nihilism", "materialism", "idealism", "dualism", "monism", "rationalism",
        "empiricism", "kantianism", "hegelianism", "marxism", "metaphysics",
        "epistemology", "ontology", "axiology", "phenomenology", "dialectic",
        "logic", "religion", "god", "divinity", "bible", "quran", "buddhism",
        "christianity", "islam", "judaism", "hinduism", "atheism", "agnosticism",
        "theism", "deism", "pantheism", "monotheism", "polytheism", "theology",
        "spirituality", "transcendence", "immanence", "sacred", "profane", "karma",
        "reincarnation", "nirvana", "zen", "taoism", "shinto", "confucianism",
        "existence", "consciousness", "soul", "justice", "virtue", "wisdom",
        "destiny", "death", "suffering", "happiness", "freedom", "liberty",
        "purpose", "truth", "knowledge", "ignorance", "doubt", "certainty",
        "perception", "subjectivity", "objectivity", "authenticity", "alienation",
        "otherness", "utopia", "absurd", "reflect", "reflection", "meditate",
        "meditation", "socrates", "plato", "aristotle", "kant", "nietzsche",
        "descartes", "hume", "locke", "rousseau", "voltaire", "spinoza", "leibniz",
        "hegel", "marx", "schopenhauer", "heidegger", "sartre", "camus",
        "wittgenstein", "foucault", "derrida", "habermas", "rawls", "machiavelli",
        "augustine", "aquinas",
        // frases
        "sentido da vida", "meaning of life", "sentido da existencia",
        "meaning of existence", "livre arbitrio", "free will", "bem e mal",
        "good and evil", "certo e errado", "right and wrong", "refletir sobre",
        "reflect on", "vida e morte", "life and death", "razao de ser",
        "reason for being", "proposito de vida", "purpose of life"
    ];

    private static readonly Regex Separador = new(@"[^\p{L}\p{N}\s]", RegexOptions.Compiled);

    /// <summary>
    /// Classifica o tópico do prompt por heurística lexical PT/EN. Prompt vazio ou
    /// sem correspondências devolve <see cref="PromptTopic.Geral"/>.
    /// </summary>
    public static PromptTopic Classificar(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return PromptTopic.Geral;

        var normalizado = Normalizar(prompt);
        var tokens = Tokenizar(normalizado);

        if (Corresponde(normalizado, tokens, PalavrasHistoria)) return PromptTopic.Historia;
        if (Corresponde(normalizado, tokens, PalavrasGeografia)) return PromptTopic.Geografia;
        if (Corresponde(normalizado, tokens, PalavrasCiencia)) return PromptTopic.Ciencia;
        if (Corresponde(normalizado, tokens, PalavrasSaude)) return PromptTopic.Saude;
        if (Corresponde(normalizado, tokens, PalavrasTecnologia)) return PromptTopic.Tecnologia;
        if (Corresponde(normalizado, tokens, PalavrasEconomia)) return PromptTopic.Economia;
        if (Corresponde(normalizado, tokens, PalavrasDireito)) return PromptTopic.Direito;
        if (Corresponde(normalizado, tokens, PalavrasArte)) return PromptTopic.Arte;
        if (Corresponde(normalizado, tokens, PalavrasDesporto)) return PromptTopic.Desporto;
        if (Corresponde(normalizado, tokens, PalavrasLingua)) return PromptTopic.Lingua;
        if (Corresponde(normalizado, tokens, PalavrasFilosofia)) return PromptTopic.Filosofia;

        return PromptTopic.Geral;
    }

    /// <summary>
    /// Verifica se o prompt contém alguma keyword. Palavras simples são comparadas
    /// por token (evita falsos positivos como "mar" em "marca"); frases por substring.
    /// </summary>
    private static bool Corresponde(string normalizado, HashSet<string> tokens, string[] keywords)
        => keywords.Any(k => k.Contains(' ')
            ? normalizado.Contains(k, StringComparison.Ordinal)
            : tokens.Contains(k));

    private static HashSet<string> Tokenizar(string texto)
        => Separador.Replace(texto, " ")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>Minúsculas sem diacríticos, para matching PT/EN tolerante.</summary>
    private static string Normalizar(string texto)
    {
        var formaD = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formaD.Length);
        foreach (var c in formaD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
