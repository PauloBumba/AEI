using Microsoft.EntityFrameworkCore;

namespace AEI.Api.Domain;

public static class SeedData
{
    // 21 províncias — Lei n.º 14/24, de 5 de Setembro de 2024 (vigência 01/01/2025).
    // Cuando-Cubango foi dividida em Cubango e Cuando; Luanda cedeu Icolo e Bengo;
    // Moxico cedeu Moxico-Leste.
    private static readonly (string Code, string Name, string Capital)[] Provinces =
    {
        ("BGO", "Bengo", "Caxito"),
        ("BGU", "Benguela", "Benguela"),
        ("BIE", "Bié", "Kuito"),
        ("CAB", "Cabinda", "Cabinda"),
        ("CNN", "Cunene", "Ondjiva"),
        ("CNO", "Cuanza-Norte", "N'dalatando"),
        ("CUS", "Cuanza-Sul", "Sumbe"),
        ("HUA", "Huambo", "Huambo"),
        ("HUI", "Huíla", "Lubango"),
        ("LUA", "Luanda", "Luanda"),
        ("LNO", "Lunda-Norte", "Dundo"),
        ("LSU", "Lunda-Sul", "Saurimo"),
        ("MAL", "Malanje", "Malanje"),
        ("MOX", "Moxico", "Luena"),
        ("NAM", "Namibe", "Moçâmedes"),
        ("UIG", "Uíge", "Uíge"),
        ("ZAI", "Zaire", "Mbanza-Kongo"),
        ("ICB", "Icolo e Bengo", "Catete"),
        ("MXL", "Moxico-Leste", "Cazombo"),
        ("CUB", "Cubango", "—"),   // sede municipal pendente de confirmação oficial
        ("CUA", "Cuando", "Mavinga"),
    };

    // População estimada por província (INE ~2024, arredondada) — base de ponderação territorial.
    private static readonly Dictionary<string, long> ProvincePopulations = new()
    {
        ["BGO"] = 450_000, ["BGU"] = 2_700_000, ["BIE"] = 1_900_000, ["CAB"] = 800_000,
        ["CNN"] = 1_000_000, ["CNO"] = 1_200_000, ["CUS"] = 2_050_000, ["HUA"] = 2_150_000,
        ["HUI"] = 3_200_000, ["LUA"] = 8_700_000, ["LNO"] = 900_000, ["LSU"] = 1_100_000,
        ["MAL"] = 1_750_000, ["MOX"] = 1_100_000, ["NAM"] = 500_000, ["UIG"] = 1_600_000,
        ["ZAI"] = 1_100_000, ["ICB"] = 400_000, ["MXL"] = 400_000, ["CUB"] = 700_000, ["CUA"] = 600_000,
    };

    // Partidos com assento na AN 2022 + principais concorrentes (fonte: CNE / apuramento nacional).
    private static readonly (string Acronym, string Name, int FoundedYear)[] Parties =
    {
        ("MPLA", "Movimento Popular de Libertação de Angola", 1956),
        ("UNITA", "União Nacional para a Independência Total de Angola", 1966),
        ("FNLA", "Frente Nacional de Libertação de Angola", 1962),
        ("PRS", "Partido da Renovação Social", 1991),
        ("PHA", "Partido Humanista de Angola", 1991),
        ("APN", "Aliança Patriótica Nacional", 1991),
        ("P-NJANGO", "Partido Nacionalista para a Justiça em Angola", 2005),
    };

    // Candidatos presidenciais 2022 — nomes conforme boletim de voto CNE.
    private static readonly (string FullName, string BallotName, string? PartyAcronym, string? CoalitionName)[] Candidates2022 =
    {
        ("João Manuel Gonçalves Lourenço", "João Lourenço", "MPLA", null),
        ("Adalberto Costa Júnior", "Adalberto Costa Júnior", "UNITA", null),
        ("Benedito Daniel", "Benedito Daniel", "PRS", null),
        ("Nimi Ya Simbi", "Nimi Ya Simbi", "FNLA", null),
        ("Florbela Malaquias", "Florbela Malaquias", "PHA", null),
        ("Manuel Fernandes", "Manuel Fernandes", null, "CASA-CE"),
        ("Quintino António Moreira", "Quintino Moreira", "APN", null),
        ("Eduardo Jonatão Chingunji", "Dinho", "P-NJANGO", null),
    };

    // Resultados nacionais presidenciais 2022 — apuramento nacional CNE
    // (via election.org/cne.ao). ProvinceId = null → âmbito nacional.
    private static readonly (string BallotName, long Votes, decimal Percentage)[] Results2022 =
    {
        ("João Lourenço", 3_209_429, 51.17m),
        ("Adalberto Costa Júnior", 2_756_786, 43.95m),
        ("Benedito Daniel", 71_351, 1.14m),
        ("Nimi Ya Simbi", 66_337, 1.06m),
        ("Florbela Malaquias", 63_749, 1.02m),
        ("Manuel Fernandes", 47_446, 0.76m),
        ("Quintino Moreira", 30_139, 0.48m),
        ("Dinho", 26_867, 0.42m),
    };

    public static async Task SeedAsync(AeiDbContext db)
    {
        if (!await db.Provinces.AnyAsync())
        {
            foreach (var (code, name, capital) in Provinces)
                db.Provinces.Add(new Province
                {
                    Code = code, Name = name, Capital = capital,
                    Population = ProvincePopulations.GetValueOrDefault(code),
                });
        }

        if (!await db.Elections.AnyAsync())
        {
            db.Elections.AddRange(
                new Election { Year = 1992, Type = "presidencial" },
                new Election { Year = 2008, Type = "legislativas" },
                new Election { Year = 2012, Type = "presidencial" },
                new Election { Year = 2017, Type = "presidencial" },
                new Election { Year = 2022, Type = "gerais" },
                new Election { Year = 2027, Type = "gerais" });
        }

        if (!await db.SocialPlatforms.AnyAsync())
        {
            db.SocialPlatforms.AddRange(
                new SocialPlatform { Code = "facebook", Name = "Facebook", ApiStatus = "requires_credentials" },
                new SocialPlatform { Code = "tiktok", Name = "TikTok", ApiStatus = "restricted" },
                new SocialPlatform { Code = "youtube", Name = "YouTube", ApiStatus = "requires_credentials" },
                new SocialPlatform { Code = "x", Name = "X (Twitter)", ApiStatus = "requires_credentials" });
        }

        // Persiste a base antes das queries — FirstOrDefaultAsync lê da BD,
        // não do change tracker (elections/provinces/platforms acabados de adicionar).
        await db.SaveChangesAsync();

        // ===== Partidos, coligação, candidatos e resultados 2022 =====
        if (!await db.Parties.AnyAsync())
        {
            foreach (var (acronym, name, founded) in Parties)
                db.Parties.Add(new Party { Acronym = acronym, Name = name, FoundedAt = new DateTime(founded, 1, 1, 0, 0, 0, DateTimeKind.Utc) });

            await db.SaveChangesAsync();   // candidatos precisam da coligação já persistida
        }

        if (!await db.Coalitions.AnyAsync())
        {
            var election2022 = await db.Elections.FirstOrDefaultAsync(e => e.Year == 2022);
            if (election2022 is not null)
            {
                db.Coalitions.Add(new Coalition { Name = "CASA-CE", ElectionId = election2022.Id });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.Candidates.AnyAsync())
        {
            var election2022 = await db.Elections.FirstOrDefaultAsync(e => e.Year == 2022);
            if (election2022 is not null)
            {
                var partyByAcronym = await db.Parties.ToDictionaryAsync(p => p.Acronym);
                var casaCe = await db.Coalitions.FirstOrDefaultAsync(c => c.Name == "CASA-CE");

                var candidates = new List<Candidate>();
                foreach (var (fullName, ballotName, partyAcronym, coalitionName) in Candidates2022)
                {
                    candidates.Add(new Candidate
                    {
                        FullName = fullName,
                        BallotName = ballotName,
                        Party = partyAcronym is not null && partyByAcronym.TryGetValue(partyAcronym, out var p) ? p : null,
                        Coalition = coalitionName == "CASA-CE" ? casaCe : null,
                        ElectionId = election2022.Id,
                    });
                }
                db.Candidates.AddRange(candidates);
                await db.SaveChangesAsync();

                var byBallot = candidates.ToDictionary(c => c.BallotName!, c => c);
                foreach (var (ballotName, votes, pct) in Results2022)
                {
                    if (!byBallot.TryGetValue(ballotName, out var candidate)) continue;
                    db.OfficialResults.Add(new OfficialResult
                    {
                        ElectionId = election2022.Id,
                        CandidateId = candidate.Id,
                        ProvinceId = null,               // âmbito nacional
                        Round = 1,
                        Votes = votes,
                        Percentage = pct,
                        SourceReference = "CNE — apuramento nacional 2022 (cne.ao / election.org canvass)",
                        PublishedAt = new DateTime(2022, 8, 29, 0, 0, 0, DateTimeKind.Utc),
                    });
                }
            }
        }

        await db.SaveChangesAsync();
    }
}
