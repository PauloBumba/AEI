-- AEI — simulação de ingestão de sinais sociais (dados sintéticos realistas)
-- Uso: docker exec -i aei-postgres psql -U aei -d aei < scripts/seed_social_demo.sql
-- Cria: SocialPublications + PublicationEntityLinks + ContentAnalyses + AttentionMetrics
-- Tudo com SourceReference "simulação" — NUNCA dados reais sem proveniência.

BEGIN;

-- 24 publicações sintéticas (6 por plataforma), menções a candidatos/temas/províncias
WITH pubs AS (
  SELECT * FROM (VALUES
    -- (platform_code, external_id, tipo, texto, url, likes, shares, views, comments, province_guess)
    ('facebook','fb-001','post','Discurso de João Lourenço hoje em Luanda: "Angola precisa de continuidade e desenvolvimento" #Angola2027 #MPLA','https://facebook.com/p/fb-001',1200,340,45000,89,'LUA'),
    ('facebook','fb-002','post','Adalberto Costa Júnior promete "mudança real" em comício naambia. UNITA apresenta programa de governo #UNITA #Angola2027','https://facebook.com/p/fb-002',980,210,38000,76,'LUA'),
    ('facebook','fb-003','video','Florbela Malaquias do PHA defende descentralização em Huambo. Reações divididas nos comentários.','https://facebook.com/p/fb-003',430,95,21000,54,'HUA'),
    ('facebook','fb-004','post','Resultados 2022 contestados pela UNITA — Tribunal Constitucional rejeitou recurso. Debate esquenta #Resultados2022','https://facebook.com/p/fb-004',2100,780,92000,312,'CAB'),
    ('facebook','fb-005','post','Benedito Daniel (PRS) fala sobre juventude e emprego em Malanje #PRS #Emprego','https://facebook.com/p/fb-005',310,60,14000,41,'MAL'),
    ('facebook','fb-006','post','Quintino Moreira (APN) lança "Nova Angola" — o mais jovem candidato. Análise da campanha #APN','https://facebook.com/p/fb-006',540,180,26000,67,'LUA'),

    ('tiktok','tt-001','video','POV: campanha de 2027 começa — João Lourenço vs Adalberto Costa Júnior #angola2027 #politica','https://tiktok.com/@u/video/tt-001',8900,1200,450000,234,'LUA'),
    ('tiktok','tt-002','video','Street interview Benguela: "em quem vota em 2027?" UNITA lidera respostas #Benguela','https://tiktok.com/@u/video/tt-002',6700,890,380000,198,'BGU'),
    ('tiktok','tt-003','video','Meme: MPLA vs UNITA em 2027 — humor angolano #memesangola','https://tiktok.com/@u/video/tt-003',15400,3200,890000,567,'HUI'),
    ('tiktok','tt-004','video','Nimi Ya Simbi (FNLA) em Cabinda: história do partido #FNLA #Cabinda','https://tiktok.com/@u/video/tt-004',2300,340,98000,45,'CAB'),
    ('tiktok','tt-005','video','Eduardo Chingunji "Dinho" (P-NJANGO) explica o partido — maioria não conhece #PNJANGO','https://tiktok.com/@u/video/tt-005',4100,720,190000,156,'LNO'),
    ('tiktok','tt-006','video','Manuel Fernandes (CASA-CE) em Sumbe: coligação quer repetir 2022? #CASACE','https://tiktok.com/@u/video/tt-006',1800,290,76000,38,'CUS'),

    ('youtube','yt-001','video','Debate presidencial simulado: análise de programas MPLA/UNITA 2027','https://youtube.com/watch?v=yt-001',5600,890,210000,143,'LUA'),
    ('youtube','yt-002','video','Documentário: 30 anos de MPLA no poder — prós e contras','https://youtube.com/watch?v=yt-002',12400,2100,540000,402,'LUA'),
    ('youtube','yt-003','video','UNITA apresenta "Angola Primeiro" — análise do programa económico','https://youtube.com/watch?v=yt-003',7800,1400,340000,287,'LUA'),
    ('youtube','yt-004','video','Abstenção 2022: o que aconteceu nas províncias do sul? #Cunene #Cuando','https://youtube.com/watch?v=yt-004',3200,610,150000,98,'CNN'),
    ('youtube','yt-005','video','Entrevista exclusiva: porta-voz PHA sobre saúde e educação','https://youtube.com/watch?v=yt-005',1900,320,88000,54,'HUA'),
    ('youtube','yt-006','video','Como funciona a CNE? Guia para eleitores 2027','https://youtube.com/watch?v=yt-006',4500,980,175000,121,'LUA'),

    ('x','x-001','post','BREAKING: CNE marca data das eleições 2027 — 24 de Agosto. Campanha arranca em Fevereiro. #Angola2027','https://x.com/u/status/x-001',2300,890,0,145,'LUA'),
    ('x','x-002','post','Adalberto Costa Júnior: "A juventude vai decidir 2027" — comício cheio em Luanda','https://x.com/u/status/x-002',1700,430,0,98,'LUA'),
    ('x','x-003','post','MPLA lança slogan de campanha "Angola de Amanhã" — primeiras reacções','https://x.com/u/status/x-003',980,210,0,67,'LUA'),
    ('x','x-004','post','Analista: probabilidade de 2º turno aumenta — UNITA cresceu no norte #PoliticaAO','https://x.com/u/status/x-004',3400,1200,0,234,'LNO'),
    ('x','x-005','post','FNLA celebra 60 anos — "a terceira via continua" diz Nimi Ya Simbi #FNLA','https://x.com/u/status/x-005',890,180,0,43,'CAB'),
    ('x','x-006','post','Pergunta aos leitores: que tema decide o teu voto em 2027? Saúde? Emprego? Estradas?','https://x.com/u/status/x-006',2100,340,0,289,'BGU')
  ) AS t(code, ext_id, ctype, txt, url, likes, shares, views, comments, prov)
), ins AS (
  INSERT INTO "SocialPublications"
    ("PlatformId","ExternalContentId","ExternalAuthorId","ContentType","TextContent","OriginalUrl",
     "PublishedAt","CollectedAt","Likes","Shares","Views","Comments","Language",
     "SourceReference","ContentHash","ProvinceGuess","TerritoryConfidence","IsDuplicate")
  SELECT p."Id", v.ext_id, 'sim-user-'||v.ext_id, v.ctype, v.txt, v.url,
         now() - (random()*interval '72 hours'), now(),
         v.likes, v.shares, v.views, v.comments, 'pt',
         'simulação-dev (não é dado real)', md5(v.ext_id||v.txt), v.prov, 0.6, false
  FROM pubs v JOIN "SocialPlatforms" p ON p."Code" = v.code
  RETURNING "Id", "TextContent"
)
SELECT count(*) AS publicacoes_inseridas FROM ins;

-- Ligações entidade↔publicação (o que a IA faria: entity linking)
INSERT INTO "PublicationEntityLinks" ("PublicationId","EntityType","EntityReference","Confidence","Method")
SELECT sp."Id", 'candidate', c."BallotName", 0.7 + random()*0.3, 'sim-entity-link'
FROM "SocialPublications" sp
JOIN "Candidates" c ON sp."TextContent" ILIKE '%' || c."BallotName" || '%'
WHERE sp."SourceReference" = 'simulação-dev (não é dado real)';

-- Análises de conteúdo simuladas (sentimento)
INSERT INTO "ContentAnalyses" ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
SELECT sp."Id", 'sentiment',
       json_build_object('label', CASE WHEN random() < 0.5 THEN 'positive' WHEN random() < 0.75 THEN 'neutral' ELSE 'negative' END,
                         'score', round((random()*2-1)::numeric, 3))::text,
       0.6 + random()*0.35, 'sim-v0.1', now()
FROM "SocialPublications" sp
WHERE sp."SourceReference" = 'simulação-dev (não é dado real)';

-- Métricas de atenção agregadas (o que o frontend vai ler — nunca as publicações brutas)
INSERT INTO "AttentionMetrics" ("Scope","ProvinceCode","EntityType","EntityReference","WindowStart","WindowEnd","PublicationsCount","TotalEngagement","SentimentScore")
SELECT 'candidate', NULL, 'candidate', c."BallotName",
       date_trunc('day', now()) - interval '3 days', date_trunc('day', now()) + interval '1 day',
       count(sp."Id"),
       COALESCE(sum(sp."Likes"+sp."Shares"+sp."Views"+sp."Comments"),0),
       round(avg((ca."ResultJson"::json->>'score')::float)::numeric, 3)
FROM "PublicationEntityLinks" l
JOIN "SocialPublications" sp ON sp."Id" = l."PublicationId"
JOIN "Candidates" c ON l."EntityReference" = c."BallotName"
LEFT JOIN "ContentAnalyses" ca ON ca."PublicationId" = sp."Id" AND ca."AnalysisType"='sentiment'
WHERE l."EntityType" = 'candidate'
GROUP BY c."BallotName";

COMMIT;

-- Verificação
SELECT 'publications' k, count(*) FROM "SocialPublications"
UNION ALL SELECT 'entity_links', count(*) FROM "PublicationEntityLinks"
UNION ALL SELECT 'analyses', count(*) FROM "ContentAnalyses"
UNION ALL SELECT 'attention_metrics', count(*) FROM "AttentionMetrics";

SELECT "EntityReference" candidato, "PublicationsCount" publicacoes, "TotalEngagement" engagement, "SentimentScore" sentimento
FROM "AttentionMetrics" ORDER BY "PublicationsCount" DESC;
