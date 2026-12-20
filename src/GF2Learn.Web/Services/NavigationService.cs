using GF2Learn.Web.Models;

namespace GF2Learn.Web.Services;

public sealed class NavigationService(ContentService content)
{
    // Pensum bruger danske kapiteloverskrifter og engelske søgetitler i metadata.
    public static string DisplayTitle(ContentItem item)
    {
        if (item.Section == ContentSectionType.Exercises)
            return item.Title switch
            {
                "Control flow" => "Betingelser og programflow",
                "Loops" => "Løkker",
                "Strings" => "Tekststrenge",
                "Mini projects" => "Miniprojekter",
                _ => item.Title
            };

        if (item.Section != ContentSectionType.Curriculum || !item.Body.StartsWith("# ", StringComparison.Ordinal))
            return item.Title;

        var heading = item.Body.AsSpan(2);
        var end = heading.IndexOfAny('\r', '\n');
        return (end < 0 ? heading : heading[..end]).Trim().ToString();
    }

    // Sorteringsrækkefølgen i metadata kan have huller. Vis kapitlets faktiske nummer.
    public static int ChapterNumber(ContentItem item)
    {
        var separator = item.Slug.IndexOf('-');
        return separator > 0 && int.TryParse(item.Slug.AsSpan(0, separator), out var number)
            ? number : item.Order;
    }

    public SectionNav GetSectionNav(ContentSectionType section)
    {
        var items = content.GetAll().Where(i => i.Section == section).ToList();
        return section switch
        {
            ContentSectionType.Curriculum => BuildCurriculumNav(items),
            ContentSectionType.Exercises => BuildExercisesNav(items),
            ContentSectionType.Projects => BuildProjectsNav(items),
            _ => new SectionNav { Section = section }
        };
    }

    private static SectionNav BuildCurriculumNav(List<ContentItem> items)
    {
        var groups = CurriculumCategoryCatalog.All
            .Select(c => new NavGroup
            {
                Title = c.Title,
                Items = items
                    .Where(i => string.Equals(
                        CurriculumCategoryCatalog.ResolveCategory(i),
                        c.Key,
                        StringComparison.OrdinalIgnoreCase))
                    .OrderBy(i => i.Order)
                    .ToList()
            })
            .Where(g => g.Items.Count > 0)
            .ToList();

        if (groups.Count == 0)
            groups.Add(new NavGroup { Title = "Pensum", Items = items.OrderBy(i => i.Order).ToList() });

        return new SectionNav { Section = ContentSectionType.Curriculum, Groups = groups };
    }

    private static SectionNav BuildExercisesNav(List<ContentItem> items)
    {
        var categorized = items.Where(i => !string.IsNullOrWhiteSpace(i.Category)).ToList();
        if (categorized.Count > 0)
        {
            var groups = ExerciseCategoryCatalog.All
                .Select(c => new NavGroup
                {
                    Title = c.Title,
                    Items = categorized
                        .Where(i => string.Equals(i.Category, c.Key, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(i => i.Order)
                        .ToList()
                })
                .Where(g => g.Items.Count > 0)
                .ToList();

            var uncategorized = items
                .Where(i => string.IsNullOrWhiteSpace(i.Category))
                .OrderBy(i => i.Order)
                .ToList();
            if (uncategorized.Count > 0)
                groups.Add(new NavGroup { Title = "Øvrige", Items = uncategorized });

            return new SectionNav { Section = ContentSectionType.Exercises, Groups = groups };
        }

        var levels = new[] { ("begynder", "Begynder"), ("mellem", "Mellem"), ("avanceret", "Avanceret") };
        var levelGroups = levels
            .Select(l => new NavGroup
            {
                Title = l.Item2,
                Items = items.Where(i => string.Equals(i.Difficulty, l.Item1, StringComparison.OrdinalIgnoreCase)).OrderBy(i => i.Order).ToList()
            })
            .Where(g => g.Items.Count > 0)
            .ToList();
        if (levelGroups.Count == 0)
            levelGroups.Add(new NavGroup { Title = "Opgaver", Items = items.OrderBy(i => i.Order).ToList() });
        return new SectionNav { Section = ContentSectionType.Exercises, Groups = levelGroups };
    }

    private static SectionNav BuildProjectsNav(List<ContentItem> items)
    {
        var overviews = items.Where(i => i.IsOverview).OrderBy(i => i.Order).ToList();
        var hasDayPages = items.Any(i => !i.IsOverview);

        if (!hasDayPages)
            return BuildProjectsNavByDifficulty(overviews);

        var groups = overviews.Select(o =>
        {
            var days = items.Where(i => i.ProjectSlug == o.Slug && !i.IsOverview).OrderBy(i => i.Order).ToList();
            return new NavGroup { Title = o.Title, Items = [o, ..days] };
        }).ToList();
        return new SectionNav { Section = ContentSectionType.Projects, Groups = groups };
    }

    private static SectionNav BuildProjectsNavByDifficulty(List<ContentItem> overviews)
    {
        var levels = new[] { ("begynder", "Begynder"), ("mellem", "Mellem"), ("avanceret", "Avanceret") };
        var groups = levels
            .Select(l => new NavGroup
            {
                Title = l.Item2,
                Items = overviews
                    .Where(i => string.Equals(i.Difficulty, l.Item1, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(i => i.Order)
                    .ToList()
            })
            .Where(g => g.Items.Count > 0)
            .ToList();

        if (groups.Count == 0)
            groups.Add(new NavGroup { Title = "", Items = overviews });

        return new SectionNav { Section = ContentSectionType.Projects, Groups = groups };
    }
}
