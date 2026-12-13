using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Products;

/// <summary>
/// The problems step of the solution card: the executor links the solution to catalog problems.
/// A free text goes through the classifier (WI-128), the proposal is corrected and confirmed, the
/// indicators survey is filled per problem, and the whole set replaces the saved links (WI-129).
/// </summary>
public class ProblemsModel(
    IProductAdminService productAdmin,
    IProblemCatalogQueries catalog,
    IProblemClassifier classifier,
    IProductProblemQueries queries,
    IProductProblemsService service) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public string ProductName { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public IReadOnlyList<ProblemTypeItem> Catalog { get; private set; } = [];

    public List<SolutionProblemDraft> Drafts { get; private set; } = [];

    [BindProperty]
    public string FreeText { get; set; } = string.Empty;

    [BindProperty]
    public string AddProblemKey { get; set; } = string.Empty;

    [BindProperty]
    public string AddDescription { get; set; } = string.Empty;

    [BindProperty]
    public string?[] Indicators { get; set; } = new string?[3];

    [BindProperty]
    public string?[] Baselines { get; set; } = new string?[3];

    [BindProperty]
    public string?[] Targets { get; set; } = new string?[3];

    [BindProperty]
    public string?[] Measurements { get; set; } = new string?[3];

    [BindProperty]
    public int RemoveIndex { get; set; }

    public bool ProposalShown { get; private set; }

    public string ProposedProblemKey { get; private set; } = string.Empty;

    public string ProposedDescription { get; private set; } = string.Empty;

    public string ProposedAreaName { get; private set; } = string.Empty;

    public bool ProposedIsMatch { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadAsync(product.Name, product.IsActive, cancellationToken);
        return Page();
    }

    /// <summary>Classifies the free text and shows the proposal for correction.</summary>
    public async Task<IActionResult> OnPostClassifyAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadAsync(product.Name, product.IsActive, cancellationToken);
        try
        {
            var result = await classifier.ClassifyAsync(FreeText, cancellationToken);
            ProposalShown = true;
            ProposedProblemKey = result.ProblemKey ?? string.Empty;
            ProposedAreaName = result.AreaName ?? string.Empty;
            ProposedDescription = result.SuggestedText;
            ProposedIsMatch = result.IsDictionaryMatch;
            if (result.IsDictionaryMatch)
            {
                var problem = Catalog.FirstOrDefault(item => item.Key == result.ProblemKey);
                for (var index = 0; index < Indicators.Length && problem is not null; index++)
                {
                    Indicators[index] = index < problem.DefaultIndicators.Count
                        ? problem.DefaultIndicators[index]
                        : null;
                }
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Словарь не нашёл подходящей проблемы — выберите проблему и область вручную и напишите формулировку сами.");
            }
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }

        return Page();
    }

    /// <summary>Adds one confirmed problem with its surveyed metrics to the draft set.</summary>
    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadAsync(product.Name, product.IsActive, cancellationToken);

        var problem = Catalog.FirstOrDefault(item =>
            item.Key.Equals(AddProblemKey, StringComparison.OrdinalIgnoreCase));
        if (problem is null)
        {
            ModelState.AddModelError(string.Empty, "Выберите проблему из словаря.");
            return Page();
        }

        if (string.IsNullOrWhiteSpace(AddDescription))
        {
            ModelState.AddModelError(string.Empty, "Опишите, как решение закрывает проблему.");
            return Page();
        }

        var metrics = ProblemDraftState.ParseMetrics(Indicators, Baselines, Targets, Measurements);
        if (metrics.Any(metric =>
            string.IsNullOrWhiteSpace(metric.Indicator) || string.IsNullOrWhiteSpace(metric.Target)))
        {
            ModelState.AddModelError(string.Empty, "У каждой метрики обязательны показатель и цель.");
            return Page();
        }

        Drafts.Add(new SolutionProblemDraft(problem.Key, AddDescription.Trim(), metrics));
        StoreDrafts();
        ClearInputs();
        return Page();
    }

    /// <summary>Removes one draft from the set.</summary>
    public async Task<IActionResult> OnPostRemoveAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadAsync(product.Name, product.IsActive, cancellationToken);
        if (RemoveIndex >= 0 && RemoveIndex < Drafts.Count)
        {
            Drafts.RemoveAt(RemoveIndex);
            StoreDrafts();
        }

        return Page();
    }

    /// <summary>Replaces the saved links with the draft set.</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var drafts = LoadDraftsFromTempData()
            ?? (await queries.GetForProductAsync(Id, cancellationToken))
                .Select(link => new SolutionProblemDraft(link.ProblemKey, link.Description, link.Metrics.ToList()))
                .ToList();

        if (drafts.Count == 0)
        {
            await LoadAsync(product.Name, product.IsActive, cancellationToken);
            ModelState.AddModelError(string.Empty, "Добавьте хотя бы одну проблему.");
            return Page();
        }

        try
        {
            await service.SetProblemsAsync(Id, drafts, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            await LoadAsync(product.Name, product.IsActive, cancellationToken);
            Drafts = drafts;
            ModelState.AddModelError(string.Empty, exception.Message);
            return Page();
        }

        TempData.Remove("ProblemDrafts");
        return RedirectToPage("Problems", new { id = Id });
    }

    private async Task LoadAsync(string productName, bool isActive, CancellationToken cancellationToken)
    {
        ProductName = productName;
        IsActive = isActive;
        Catalog = await catalog.GetProblemsAsync(onlyActive: true, cancellationToken);
        Drafts = LoadDraftsFromTempData()
            ?? (await queries.GetForProductAsync(Id, cancellationToken))
                .Select(link => new SolutionProblemDraft(link.ProblemKey, link.Description, link.Metrics.ToList()))
                .ToList();
    }

    private List<SolutionProblemDraft>? LoadDraftsFromTempData() =>
        TempData["ProblemDrafts"] is string json ? ProblemDraftState.Deserialize(json) : null;

    private void StoreDrafts() => TempData["ProblemDrafts"] = ProblemDraftState.Serialize(Drafts);

    private void ClearInputs()
    {
        FreeText = string.Empty;
        AddProblemKey = string.Empty;
        AddDescription = string.Empty;
        ProposalShown = false;
        ProposedProblemKey = string.Empty;
        ProposedDescription = string.Empty;
        ProposedAreaName = string.Empty;
        Indicators = new string?[3];
        Baselines = new string?[3];
        Targets = new string?[3];
        Measurements = new string?[3];
        ModelState.Clear();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
