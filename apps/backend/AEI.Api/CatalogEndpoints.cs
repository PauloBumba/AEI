namespace AEI.Api;

// Catálogo público do portal (leitura) — infra a servir o frontend:
// indicadores com fonte/período/estado (§6.1) e contentores de
// documentos/acontecimentos ainda por ingestir (lista vazia = honesto, ≠ 0).
public static class CatalogEndpoints
{
    private sealed record Indicator(string Id, string Name, string Note, string Status, string StatusLabel, string? Route, string Source, string Period);

    public static void MapCatalog(this WebApplication app)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");

        app.MapGet("/api/catalog/indicators", () => Results.Ok(new
        {
            updatedAt = today,
            items = new[]
            {
                new Indicator("resultados-cne", "Resultados oficiais CNE", "Listas nacionais e provinciais por ciclo", "ok", "disponível", "/resultados", "CNE — Comissão Nacional Eleitoral", "1992–2022"),
                new Indicator("atencao-redes", "Atenção nas redes sociais", "Publicações, engajamento e sentimento · janela 7 dias", "ok", "disponível", "/2027/sinais", "Coletores AEI · plataformas públicas", "janela de 7 dias"),
                new Indicator("previsoes", "Previsões com incerteza", "Estimativas por candidato com intervalo e cenários", "ok", "disponível", "/previsoes", "Modelos AEI", "versão do modelo na página"),
                new Indicator("sondagens", "Sondagens com metodologia", "Campo, amostra, margem de erro e fonte", "ok", "disponível", "/pesquisas", "Pesquisas publicadas", "por pesquisa"),
                new Indicator("populacao", "População por província", "INE — base de ponderação territorial", "ok", "disponível", "/geografia", "INE", "valor da página de origem"),
                new Indicator("pipeline", "Cobertura do pipeline", "Volume de publicações, análises e ligações", "ok", "disponível", "/2027/sinais", "API AEI · /api/pipeline/status", "corrente"),
                new Indicator("series-historicas", "Séries históricas 1992–2017", "Só em 2022 há resultados detalhados ingestados", "partial", "parcial · 1 de 5 ciclos", "/historia", "CNE", "1992–2017 · cobertura 1 de 5"),
                new Indicator("cobertura-territorial", "Cobertura territorial", "Resultado 2022 cobre 18 de 21 províncias (divisão do período)", "partial", "parcial · 18 de 21", "/geografia", "CNE · geoBoundaries (referência)", "2022 · 18 de 21 províncias"),
                new Indicator("noticias", "Notícias e comunicados", "Indexação em preparação", "planned", "em ingestão", null, "—", "—"),
            },
        }));

        // Catálogo de documentos — vazio até à ingestão (empty ≠ 0, §6.1)
        app.MapGet("/api/catalog/documents", () => Results.Ok(new
        {
            updatedAt = today,
            items = Array.Empty<object>(),
        }));

        // Linha do tempo de acontecimentos — vazia até à ingestão
        app.MapGet("/api/catalog/events", () => Results.Ok(new
        {
            updatedAt = today,
            items = Array.Empty<object>(),
        }));
    }
}
