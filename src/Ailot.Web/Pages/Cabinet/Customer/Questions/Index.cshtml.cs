using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Questions;

/// <summary>Свои вопросы покупателя и ответы на них — по клиентской записи учётной записи.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(
    IBuyerAccountService buyerAccounts,
    AilotDbContext db) : CustomerCabinetPageModel
{
    public BuyerProfile? Profile { get; private set; }

    public IReadOnlyList<CustomerCabinetQueries.QuestionRow> Questions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (Profile is null)
        {
            return;
        }

        Questions = await CustomerCabinetQueries.QuestionsAsync(db, Profile.Id, cancellationToken);
    }
}
