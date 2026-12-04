using System.Text;
using System.Text.RegularExpressions;
using AutoTJ.Entities;

namespace AutoTJ.Repositories;

// Свободный текстовый поиск по каталогу должен работать одинаково на русском,
// английском и таджикском (оба используют кириллицу) — но марки/модели в базе
// хранятся латиницей (например "Toyota", "BMW"), а механическая транслитерация
// не восстанавливает исходное написание для большинства из них (BMW — аббревиатура,
// а не фонетическое слово; "Camry" на кириллице заканчивается на "и", хотя латиницей
// пишется через "y"). Поэтому здесь используется словарь реальных вариантов написания
// для самых распространённых марок/моделей плюс пословная транслитерация как
// дополнительный запасной вариант для марок, которых нет в словаре.
internal static class CarSearchMatcher
{
    private static readonly Dictionary<char, string> CyrillicToLatin = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['ё'] = "e",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "i",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "h",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "shch",
        ['ъ'] = "",
        ['ы'] = "y",
        ['ь'] = "",
        ['э'] = "e",
        ['ю'] = "yu",
        ['я'] = "ya",
        // Буквы, специфичные для таджикской кириллицы.
        ['ғ'] = "gh",
        ['қ'] = "q",
        ['ӯ'] = "u",
        ['ҳ'] = "h",
        ['ҷ'] = "j"
    };

    // Ключ — написание латиницей, как оно хранится в Brand/Model. Значения — реально
    // встречающиеся варианты написания на кириллице (русский и таджикский совпадают
    // для большинства марок — это международные имена собственные).
    private static readonly Dictionary<string, string[]> KnownAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["toyota"] = ["тойота"],
        ["camry"] = ["камри"],
        ["corolla"] = ["королла", "королла"],
        ["prius"] = ["приус"],
        ["land cruiser"] = ["ленд крузер", "ленд крузёр"],
        ["bmw"] = ["бмв", "бээмвэ"],
        ["mercedes"] = ["мерседес", "мерс"],
        ["mercedes-benz"] = ["мерседес бенц", "мерседес-бенц", "мерседес"],
        ["e-class"] = ["е-класс", "е класс"],
        ["honda"] = ["хонда"],
        ["accord"] = ["аккорд"],
        ["civic"] = ["цивик", "сивик"],
        ["kia"] = ["киа", "кия"],
        ["mazda"] = ["мазда"],
        ["hyundai"] = ["хендай", "хёндай", "хундай"],
        ["chevrolet"] = ["шевроле", "шеви"],
        ["nissan"] = ["ниссан", "нисан"],
        ["lexus"] = ["лексус"],
        ["volkswagen"] = ["фольксваген", "вольксваген"],
        ["audi"] = ["ауди"],
        ["ford"] = ["форд"],
        ["renault"] = ["рено"],
        ["skoda"] = ["шкода"],
        ["mitsubishi"] = ["митсубиси", "мицубиси"],
        ["subaru"] = ["субару"],
        ["lada"] = ["лада", "ваз"],
        ["chery"] = ["чери"],
        ["geely"] = ["джили"],
        ["haval"] = ["хавал"],
        ["daewoo"] = ["дэу", "деу"],
        ["nexia"] = ["нексия"]
    };

    public static IReadOnlyCollection<Car> Filter(IReadOnlyCollection<Car> cars, string rawQuery)
    {
        var tokens = Tokenize(rawQuery);
        if (tokens.Count == 0)
        {
            return cars;
        }

        return cars.Where(car => MatchesAllTokens(car, tokens)).ToArray();
    }

    private static bool MatchesAllTokens(Car car, IReadOnlyList<string> tokens)
    {
        var haystack = Normalize(string.Join(
            ' ',
            car.Brand, car.Model, car.BodyType, car.Color, car.City, car.Condition));

        foreach (var token in tokens)
        {
            var matched = false;
            foreach (var variant in ExpandVariants(token))
            {
                if (haystack.Contains(variant, StringComparison.OrdinalIgnoreCase))
                {
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<string> Tokenize(string text)
    {
        var normalized = Normalize(text);
        return normalized.Length == 0
            ? []
            : normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    // Приводит регистр и схлопывает лишние пробелы — запрос "  Toyota   Camry " и
    // "toyota camry" должны находить одно и то же.
    private static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return Regex.Replace(text.Trim(), @"\s+", " ").ToLowerInvariant();
    }

    private static string TransliterateToLatin(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            builder.Append(CyrillicToLatin.TryGetValue(ch, out var latin) ? latin : ch.ToString());
        }

        return builder.ToString();
    }

    // Возвращает все формы, с которыми стоит сравнивать один словарный токен запроса:
    // как он есть, его транслитерацию латиницей (для марок без явного алиаса) и все
    // известные кириллические/латинские варианты написания в обе стороны.
    private static IEnumerable<string> ExpandVariants(string token)
    {
        var variants = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { token };

        var transliterated = TransliterateToLatin(token);
        if (!string.IsNullOrEmpty(transliterated))
        {
            variants.Add(transliterated);
        }

        foreach (var (latin, aliases) in KnownAliases)
        {
            var queryMatchesLatinForm =
                string.Equals(latin, token, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(latin, transliterated, StringComparison.OrdinalIgnoreCase);
            var queryMatchesKnownAlias = aliases.Contains(token, StringComparer.OrdinalIgnoreCase);

            if (!queryMatchesLatinForm && !queryMatchesKnownAlias)
            {
                continue;
            }

            variants.Add(latin);
            foreach (var alias in aliases)
            {
                variants.Add(alias);
            }
        }

        return variants;
    }
}
