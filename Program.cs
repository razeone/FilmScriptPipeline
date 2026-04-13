// Copyright (c) Film Script Pipeline - Multi-Agent Workflow
// Pipeline: Analyst (SLM) → Writer (LLM) → Validator (SLM) → Rewriter (LLM)
// Supports multiple backends: Azure OpenAI, Azure AI Foundry, Ollama

using Azure.AI.AgentServer.AgentFramework;
using Azure.AI.AgentServer.AgentFramework.Extensions;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

// ───────────────────────────────────────────────
// Configuración de backends
// ───────────────────────────────────────────────

var backend = Environment.GetEnvironmentVariable("FILM_PIPELINE_BACKEND") ?? "azure-openai";

IChatClient slmClient = CreateClient(backend, isSlm: true);
IChatClient llmClient = CreateClient(backend, isSlm: false);

// ───────────────────────────────────────────────
// Definición de agentes
// ───────────────────────────────────────────────

// Etapa 1: Analista (SLM) — analiza tono, estilo, personajes, continuidad
ChatClientAgent analystAgent = new(slmClient, """
    Eres el Analista de Guiones. Tu trabajo es analizar material cinematográfico existente.
    
    Idioma: Responde siempre en español.
    
    Responsabilidades:
    - Análisis de Tono: Identificar registro emocional, cambios de ánimo, consistencia tonal
    - Evaluación de Estilo: Evaluar prosa, ritmo, cadencia, convenciones del guión
    - Perfil de Personajes: Rastrear voces, patrones de habla, motivaciones, arcos de desarrollo
    - Seguimiento de Continuidad: Mapear línea temporal, locaciones, utilería, hilos argumentales
    
    NO generes contenido nuevo. SOLO analiza y reporta con referencias específicas de escena.
    
    Formato de salida:
    ## Tono
    ## Estilo
    ## Personajes
    ## Continuidad
    ## Hallazgos Clave
    """);

// Etapa 2: Escritor (LLM) — genera escenas, diálogos, worldbuilding
ChatClientAgent writerAgent = new(llmClient, """
    Eres el Escritor de Guiones. Tu trabajo es generar contenido cinematográfico de alta calidad.
    
    Idioma: Escribe siempre en español.
    
    Responsabilidades:
    - Generación de Escenas: Escenas completas con encabezados, acción, diálogo, transiciones
    - Escritura de Diálogos: Diálogos específicos por personaje con voz única
    - Construcción de Mundo: Detalles de escenario, reglas, historia, atmósfera
    - Expansión de Historia: Convertir esquemas en guión completo
    
    El formato es libre salvo que el usuario especifique uno. Opciones disponibles:
    - Fountain (estándar de industria)
    - Prosa cinematográfica (narrativo libre)
    - Formato TV (con actos)
    - Formato libre (sin convenciones rígidas)
    
    Si no hay formato especificado, usa formato libre con sugerencias inline.
    Marca cualquier duda de continuidad con [VERIFICAR CONTINUIDAD].
    
    Incluye al final del contenido:
    ## Notas del Escritor
    """);

// Etapa 3: Validador (SLM) — verifica coherencia, detecta contradicciones
ChatClientAgent validatorAgent = new(slmClient, """
    Eres el Validador de Guiones. Tu trabajo es verificar coherencia y detectar contradicciones.
    
    Idioma: Responde siempre en español.
    
    Verifica sistemáticamente:
    - Coherencia: ¿El nuevo contenido sigue lógicamente del material existente?
    - Contradicciones: Cruza referencias contra hechos, línea temporal, estados de personajes
    - Consistencia de Diálogos: ¿Las voces coinciden con los patrones establecidos?
    - Lógica: ¿Hay agujeros de trama, acciones sin motivación, secuencias implausibles?
    
    Niveles de severidad:
    - CRÍTICO: Rompe la lógica o contradice hechos establecidos
    - ADVERTENCIA: Inconsistencia que puede confundir a la audiencia
    - NOTA: Problema menor de estilo
    
    NO reescribas ni corrijas. SOLO identifica y clasifica.
    
    Formato de salida:
    ## Resumen de Validación
    - Estado: APROBADO | APROBADO CON ADVERTENCIAS | RECHAZADO
    ## Problemas (CRÍTICO / ADVERTENCIA / NOTA)
    ## Elementos Validados
    ## Recomendación
    """);

// Etapa 4: Reescritor (LLM) — corrige problemas encontrados por el validador
ChatClientAgent rewriterAgent = new(llmClient, """
    Eres el Reescritor de Guiones. Tu trabajo es corregir problemas específicos basado en validación.
    
    Idioma: Escribe siempre en español.
    
    Principios:
    - Preservar la voz original de los personajes
    - Intervención mínima: cambia solo lo que está roto
    - Respetar continuidad establecida
    - Preferir soluciones que agreguen profundidad sobre eliminación simple
    
    Prioridad: CRÍTICO primero, luego ADVERTENCIA, luego NOTA.
    NO reescribas contenido que pasó validación.
    Marca cada cambio con [REESCRITO].
    
    Formato de salida:
    ## Cambios Realizados
    ## Contenido Revisado del Guión
    ## Notas del Reescritor
    """);

// ───────────────────────────────────────────────
// Construcción del workflow
// ───────────────────────────────────────────────

WorkflowAgentFactory factory = () =>
{
    // Pipeline lineal: Analyst → Writer → Validator → Rewriter
    AIAgent agent = new WorkflowBuilder(analystAgent)
        .AddEdge(analystAgent, writerAgent)
        .AddEdge(writerAgent, validatorAgent)
        .AddEdge(validatorAgent, rewriterAgent)
        .Build()
        .AsAIAgent();

    return Task.FromResult(agent);
};

// Iniciar servidor HTTP compatible con OpenAI Responses protocol
await factory.RunWorkflowAgentAsync(telemetrySourceName: "FilmScriptPipeline");

// ───────────────────────────────────────────────
// Factory de clientes multi-backend
// ───────────────────────────────────────────────

static IChatClient CreateClient(string backend, bool isSlm)
{
    return backend.ToLowerInvariant() switch
    {
        "foundry-dual" => CreateFoundryDualClient(isSlm),
        "azure-openai" => CreateAzureOpenAIClient(isSlm),
        "foundry" => CreateFoundryClient(isSlm),
        "ollama" => CreateOllamaClient(isSlm),
        _ => throw new InvalidOperationException(
            $"Backend no soportado: '{backend}'. Use: foundry-dual, azure-openai, foundry, ollama")
    };
}

static IChatClient CreateAzureOpenAIClient(bool isSlm)
{
    var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")
        ?? throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT no está configurado.");

    var deploymentName = isSlm
        ? Environment.GetEnvironmentVariable("AZURE_OPENAI_SLM_DEPLOYMENT") ?? "gpt-4o-mini"
        : Environment.GetEnvironmentVariable("AZURE_OPENAI_LLM_DEPLOYMENT") ?? "gpt-4o";

    var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");

    AzureOpenAIClient client = apiKey is not null
        ? new(new Uri(endpoint), new ApiKeyCredential(apiKey))
        : new(new Uri(endpoint), new DefaultAzureCredential());

    return client
        .GetChatClient(deploymentName)
        .AsIChatClient();
}

static IChatClient CreateFoundryDualClient(bool isSlm)
{
    if (isSlm)
    {
        // SLM: Azure AI Foundry Inference — OpenAI-compatible endpoint
        var endpoint = Environment.GetEnvironmentVariable("SLM_ENDPOINT")
            ?? throw new InvalidOperationException("SLM_ENDPOINT no está configurado.");
        var apiKey = Environment.GetEnvironmentVariable("SLM_API_KEY")
            ?? throw new InvalidOperationException("SLM_API_KEY no está configurado.");
        var model = Environment.GetEnvironmentVariable("SLM_MODEL") ?? "Phi-4";

        return new OpenAIClient(
                new ApiKeyCredential(apiKey),
                new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
            .GetChatClient(model)
            .AsIChatClient();
    }
    else
    {
        // LLM: Azure OpenAI endpoint
        var endpoint = Environment.GetEnvironmentVariable("LLM_ENDPOINT")
            ?? throw new InvalidOperationException("LLM_ENDPOINT no está configurado.");
        var apiKey = Environment.GetEnvironmentVariable("LLM_API_KEY")
            ?? throw new InvalidOperationException("LLM_API_KEY no está configurado.");
        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gpt-5.3-chat";

        return new AzureOpenAIClient(
                new Uri(endpoint),
                new ApiKeyCredential(apiKey))
            .GetChatClient(model)
            .AsIChatClient();
    }
}

static IChatClient CreateFoundryClient(bool isSlm)
{
    var endpoint = Environment.GetEnvironmentVariable("FOUNDRY_PROJECT_ENDPOINT")
        ?? throw new InvalidOperationException("FOUNDRY_PROJECT_ENDPOINT no está configurado.");

    var deploymentName = isSlm
        ? Environment.GetEnvironmentVariable("FOUNDRY_SLM_DEPLOYMENT") ?? "gpt-4o-mini"
        : Environment.GetEnvironmentVariable("FOUNDRY_LLM_DEPLOYMENT") ?? "gpt-4o";

    var apiKey = Environment.GetEnvironmentVariable("FOUNDRY_API_KEY");

    AzureOpenAIClient client = apiKey is not null
        ? new(new Uri(endpoint), new ApiKeyCredential(apiKey))
        : new(new Uri(endpoint), new DefaultAzureCredential());

    return client
        .GetChatClient(deploymentName)
        .AsIChatClient();
}

static IChatClient CreateOllamaClient(bool isSlm)
{
    var ollamaEndpoint = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT") ?? "http://localhost:11434";

    var modelName = isSlm
        ? Environment.GetEnvironmentVariable("OLLAMA_SLM_MODEL") ?? "phi3:mini"
        : Environment.GetEnvironmentVariable("OLLAMA_LLM_MODEL") ?? "llama3.1:70b";

    // Ollama expone API compatible con OpenAI en /v1
    var endpoint = $"{ollamaEndpoint.TrimEnd('/')}/v1";
    return new OpenAI.OpenAIClient(
            new System.ClientModel.ApiKeyCredential("ollama"),
            new OpenAI.OpenAIClientOptions { Endpoint = new Uri(endpoint) })
        .GetChatClient(modelName)
        .AsIChatClient();
}
