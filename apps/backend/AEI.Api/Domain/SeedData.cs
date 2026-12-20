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

    public static async Task SeedAsync(AeiDbContext db)
    {
        if (await db.Provinces.AnyAsync()) return;

        foreach (var (code, name, capital) in Provinces)
            db.Provinces.Add(new Province { Code = code, Name = name, Capital = capital });

        db.Elections.AddRange(
            new Election { Year = 1992, Type = "presidencial" },
            new Election { Year = 2008, Type = "legislativas" },
            new Election { Year = 2012, Type = "presidencial" },
            new Election { Year = 2017, Type = "presidencial" },
            new Election { Year = 2022, Type = "gerais" },
            new Election { Year = 2027, Type = "gerais" });

        db.SocialPlatforms.AddRange(
            new SocialPlatform { Code = "facebook", Name = "Facebook", ApiStatus = "requires_credentials" },
            new SocialPlatform { Code = "tiktok", Name = "TikTok", ApiStatus = "restricted" },
            new SocialPlatform { Code = "youtube", Name = "YouTube", ApiStatus = "requires_credentials" },
            new SocialPlatform { Code = "x", Name = "X (Twitter)", ApiStatus = "requires_credentials" });

        await db.SaveChangesAsync();
    }
}
