-- Resultados 2022 por província — Assembleia Nacional (CNE).
-- Fonte: resultados2022eleicoesgerais.cne.ao / Wikipedia "By constituency" (CNE).
-- NOTA: são resultados da assembleia nacional por província — usados como
-- proxy dos resultados presidenciais por província (mesmos partidos,
-- candidatos à presidência = líderes partidários). Sede provisória:
-- "Cuando Cubango" (2022) → mapeada para "Cuando" (geografia actual).
-- Províncias criadas depois de 2022 (ICB, MXL, CUB) ficam sem dados.

INSERT INTO "OfficialResults" ("ElectionId","ProvinceId","CandidateId","Round","Votes","Percentage","SourceReference","PublishedAt")
SELECT (SELECT "Id" FROM "Elections" WHERE "Year"=2022),
       p."Id", c."Id", 1, NULL, v.pct,
       'cne2022:assembleia-nacional-provincia', now()
FROM (VALUES
 -- code, partido, %
 ('BGO','MPLA',55.4),('BGO','UNITA',39.2),('BGO','PRS',0.8),('BGO','FNLA',1.7),('BGO','PHA',1.0),
 ('BGU','MPLA',54.4),('BGU','UNITA',42.3),('BGU','PRS',0.6),('BGU','FNLA',0.6),('BGU','PHA',1.0),
 ('BIE','MPLA',60.5),('BIE','UNITA',35.3),('BIE','PRS',0.9),('BIE','FNLA',0.8),('BIE','PHA',1.2),
 ('CAB','MPLA',26.4),('CAB','UNITA',68.6),('CAB','PRS',1.1),('CAB','FNLA',1.0),('CAB','PHA',0.9),
 ('CUA','MPLA',69.1),('CUA','UNITA',26.7),('CUA','PRS',0.9),('CUA','FNLA',0.7),('CUA','PHA',0.9),
 ('CNO','MPLA',60.7),('CNO','UNITA',32.5),('CNO','PRS',1.2),('CNO','FNLA',1.7),('CNO','PHA',1.3),
 ('CUS','MPLA',68.0),('CUS','UNITA',27.2),('CUS','PRS',0.9),('CUS','FNLA',1.0),('CUS','PHA',1.4),
 ('CNN','MPLA',82.9),('CNN','UNITA',14.4),('CNN','PRS',0.6),('CNN','FNLA',0.5),('CNN','PHA',0.7),
 ('HUA','MPLA',56.9),('HUA','UNITA',39.0),('HUA','PRS',0.9),('HUA','FNLA',0.7),('HUA','PHA',0.9),
 ('HUI','MPLA',69.2),('HUI','UNITA',27.2),('HUI','PRS',0.8),('HUI','FNLA',0.6),('HUI','PHA',0.9),
 ('LUA','MPLA',33.3),('LUA','UNITA',62.6),('LUA','PRS',0.5),('LUA','FNLA',0.9),('LUA','PHA',1.0),
 ('LNO','MPLA',56.3),('LNO','UNITA',33.6),('LNO','PRS',5.5),('LNO','FNLA',1.3),('LNO','PHA',0.9),
 ('LSU','MPLA',52.5),('LSU','UNITA',34.4),('LSU','PRS',10.6),('LSU','FNLA',0.6),('LSU','PHA',0.6),
 ('MAL','MPLA',61.2),('MAL','UNITA',32.9),('MAL','PRS',1.4),('MAL','FNLA',1.0),('MAL','PHA',1.3),
 ('MOX','MPLA',68.0),('MOX','UNITA',26.6),('MOX','PRS',2.0),('MOX','FNLA',1.0),('MOX','PHA',0.8),
 ('NAM','MPLA',65.6),('NAM','UNITA',30.7),('NAM','PRS',0.7),('NAM','FNLA',0.6),('NAM','PHA',0.7),
 ('UIG','MPLA',57.6),('UIG','UNITA',35.3),('UIG','PRS',1.4),('UIG','FNLA',1.9),('UIG','PHA',1.3),
 ('ZAI','MPLA',36.3),('ZAI','UNITA',52.1),('ZAI','PRS',0.8),('ZAI','FNLA',7.3),('ZAI','PHA',1.0)
) AS v(code, party, pct)
JOIN "Provinces" p ON p."Code" = v.code
JOIN "Parties" pa ON pa."Acronym" = v.party
JOIN "Candidates" c ON c."PartyId" = pa."Id";
