# AEI — Catálogo de Fontes

> Cada fonte tem `Source` + `SourceAccessPolicy` + `SourceUpdateHistory` no modelo de dados. **Nada aqui presume API ou autorização não confirmada** — "método de coleta" descreve o que é permitido/publicamente acessível, a confirmar antes de implementar conectores.
> Última validação de acessos: **pendente** — a coluna "Estado" reflete verificação documental, não teste técnico.

## 1. Fontes oficiais prioritárias

| Fonte | Instituição | Categoria | Conteúdo | Cobertura | Método de coleta | Estado |
|---|---|---|---|---|---|---|
| CNE — cne.ao | Comissão Nacional Eleitoral | Eleitoral oficial | Resultados, calendário, registo, material, comunicados | Nacional, temporal | Website público; eventual API — **a confirmar** | 🟡 prioritária |
| Diário da República | Imprensa Nacional | Legal oficial | Leis, decretos, resultados proclamados, nomeações | Nacional | Publicação digital | 🟡 |
| Portal do Governo / ministérios | Governo de Angola | Institucional | Dados administrativos, estatísticas | Nacional | Sites públicos | 🟡 |
| Assembleia Nacional / registos parlamentares | Assembleia | Institucional | Mandatos, deputados, atividades | Nacional | Portal público | 🟡 |
| INE (Instituto Nacional de Estatísticas) | INE | Estatística | Dados demográficos, território | Nacional | Publicações | 🟡 |

## 2. Instituições e partidos

| Fonte | Categoria | Conteúdo | Estado |
|---|---|---|---|
| Sites oficiais dos partidos | Institucional | Programas, comunicados, estrutura, lideranças | A catalogar por partido |
| Arquivos de programas eleitorais | Documental | Manifestos por eleição | A recolher |
| Biografias oficiais / perfis institucionais | Institucional | Dados de figuras públicas | A validar por fonte |

## 3. Imprensa e media

| Fonte | Categoria | Conteúdo | Método | Limitações | Estado |
|---|---|---|---|---|---|
| Jornais/portais angolanos (Jornal de Angola, Expansão, Novo Jornal, etc.) | Jornalística | Notícias, declarações, cronologia | Site público; RSS se existir | Paywall possível; termos de uso | A verificar por fonte |
| Agências (Angop) | Jornalística oficial | Comunicados, cobertura institucional | Público | Linha editorial oficial — usar com contexto | 🟡 |
| Media internacional (AFP, Reuters, BBC, DW, RFI) | Jornalística | Cobertura externa | APIs pagas/scraping — avaliar termos | Custo; termos | A avaliar |

## 4. Académica e investigação

| Fonte | Categoria | Conteúdo | Estado |
|---|---|---|---|
| Universidades angolanas (UAN, UCAN, etc.) | Académica | Estudos, teses | A catalogar |
| IFES, EISA, Carter Center, EU EOM | Internacional/académica | Relatórios eleitorais | Públicos |
| Centro de Estudos e Investigação Científica (CEIC) | Académica | Investigação política | A verificar |

## 5. Audiovisual e redes públicas

| Fonte | Categoria | Conteúdo | Acesso | Estado |
|---|---|---|---|---|
| YouTube (canais oficiais: CNE, partidos, debates) | Audiovisual | Debates, discursos, entrevistas | Data API — quotas/termos | Pós-MVP |
| Websites de arquivos históricos | Documental | Fotos, documentos | Público | A catalogar |
| Redes sociais (Facebook, X, TikTok) | Social | Menções, atenção pública | APIs limitadas/pagas; termos restritivos | **Pós-MVP** — ver ADR 0003 |

## 6. Regras do catálogo

1. Toda fonte tem `validation_status` e `last_validated_at` — atualizar periodicamente.
2. `SourceClaim` liga cada afirmação à fonte que a sustenta.
3. Fontes com acesso restrido/pago ficam marcadas — nunca se presume scraping autorizado.
4. Cobertura temporal/territorial declarada — lacunas são informação, não omissão.
5. Novas fontes entram por fluxo admin: registo → validação → ativação.
