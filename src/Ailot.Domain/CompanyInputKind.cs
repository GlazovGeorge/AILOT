namespace Ailot.Domain;

/// <summary>How the visitor pointed at a company in the analysis scenario.</summary>
public enum CompanyInputKind
{
    /// <summary>A website address or a bare domain.</summary>
    Site,

    /// <summary>A company name or a part of it.</summary>
    Name,

    /// <summary>A taxpayer identification number: 10 or 12 digits.</summary>
    Inn,
}
