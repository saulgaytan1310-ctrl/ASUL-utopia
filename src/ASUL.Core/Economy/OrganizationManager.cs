namespace ASUL.Core.Economy;

public sealed class OrganizationManager
{
    private readonly List<EconomicOrganization> _organizations = [];

    public IReadOnlyList<EconomicOrganization> Organizations => _organizations.AsReadOnly();
    public int TotalOrganizations => _organizations.Count;
    public int PrivateCompanyCount => _organizations.Count(o => o.Type == OrganizationType.PrivateCompany);
    public int WorkerCooperativeCount => _organizations.Count(o => o.Type == OrganizationType.WorkerCooperative);
    public int PublicEnterpriseCount => _organizations.Count(o => o.Type == OrganizationType.PublicEnterprise);

    public void AddOrganization(EconomicOrganization organization)
    {
        ArgumentNullException.ThrowIfNull(organization);
        if (_organizations.Any(o => o.Id == organization.Id))
            throw new InvalidOperationException("La organización ya está registrada.");
        if (_organizations.Any(o => string.Equals(o.Name, organization.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Ya existe una organización con ese nombre.");
        _organizations.Add(organization);
    }

    public EconomicOrganization? FindById(Guid id) => _organizations.FirstOrDefault(o => o.Id == id);

    // Organizations are not physically deleted: contracts and market history may
    // refer to them. A future closure workflow should archive them while preserving
    // their accounting and audit trail.
}
