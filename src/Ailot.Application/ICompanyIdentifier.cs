using Ailot.Domain;

namespace Ailot.Application;

/// <summary>Finds company candidates for the visitor's input: by website, by name or by taxpayer number.</summary>
public interface ICompanyIdentifier
{
    /// <summary>Identifies the company and returns candidates, or a reason shown to the visitor.</summary>
    /// <param name="input">Normalized visitor input.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IdentificationOutcome> IdentifyAsync(CompanyInput input, CancellationToken cancellationToken);
}
