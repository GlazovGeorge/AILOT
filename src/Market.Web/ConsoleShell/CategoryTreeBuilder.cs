using Market.Application;

namespace Market.Web.ConsoleShell;

/// <summary>
/// Строит дерево категорий из плоского списка <see cref="CategoryAdminItem"/> — список категорий
/// консоли, экран и выбор родителя в форме используют одно и то же дерево, не три разных обхода.
/// </summary>
public static class CategoryTreeBuilder
{
    /// <summary>Одна категория в дереве — глубина для отступа, положение среди братьев для кнопок «вверх»/«вниз».</summary>
    public sealed record Node(CategoryAdminItem Category, int Depth, bool IsFirstSibling, bool IsLastSibling);

    /// <summary>
    /// Обход в глубину, братья — по <see cref="Category.DisplayOrder"/>. Ограничение глубины —
    /// защита от испорченных данных (цикл в БД в обход серверной проверки), не ожидаемый случай.
    /// </summary>
    public static IReadOnlyList<Node> Build(IReadOnlyList<CategoryAdminItem> all)
    {
        // Dictionary<TKey, …> требует notnull — корневые категории (ParentId == null) сведены
        // к сигнальному ключу 0, которого не бывает у настоящего Id (identity начинается с 1).
        var byParent = all
            .GroupBy(c => c.ParentId ?? 0)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id).ToList());

        var result = new List<Node>();

        void Walk(int? parentId, int depth)
        {
            if (depth > 50 || !byParent.TryGetValue(parentId ?? 0, out var siblings))
            {
                return;
            }

            for (var i = 0; i < siblings.Count; i++)
            {
                result.Add(new Node(siblings[i], depth, i == 0, i == siblings.Count - 1));
                Walk(siblings[i].Id, depth + 1);
            }
        }

        Walk(null, 0);
        return result;
    }

    /// <summary>Все потомки категории (не включая её саму) — чтобы форма не предлагала их родителем.</summary>
    public static HashSet<int> DescendantsOf(int categoryId, IReadOnlyList<CategoryAdminItem> all)
    {
        var result = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(categoryId);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            foreach (var child in all.Where(c => c.ParentId == current))
            {
                if (result.Add(child.Id))
                {
                    stack.Push(child.Id);
                }
            }
        }

        return result;
    }
}
