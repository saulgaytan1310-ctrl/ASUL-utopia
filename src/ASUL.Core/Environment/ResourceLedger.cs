namespace ASUL.Core.Environment;

/// <summary>Tracks one resource stock. Extraction requires documented community consent.</summary>
public sealed class ResourceLedger
{
    public string ResourceName { get; }
    public decimal InitialQuantity { get; }
    public decimal RemainingQuantity { get; private set; }
    public decimal TotalExtracted { get; private set; }
    public decimal TotalRestored { get; private set; }

    public ResourceLedger(string resourceName, decimal initialQuantity)
    {
        if (string.IsNullOrWhiteSpace(resourceName))
            throw new ArgumentException("El recurso necesita un nombre.", nameof(resourceName));
        if (initialQuantity < 0m)
            throw new ArgumentOutOfRangeException(nameof(initialQuantity));
        ResourceName = resourceName.Trim();
        InitialQuantity = initialQuantity;
        RemainingQuantity = initialQuantity;
    }

    [Obsolete("Use EnvironmentalManager.ExecuteExtraction para exigir consentimiento comunitario informado y registrado.")]
    public bool TryExtract(decimal amount, bool communityConsent)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (!communityConsent || RemainingQuantity < amount)
            return false;
        RemainingQuantity -= amount;
        TotalExtracted += amount;
        return true;
    }

    public bool TryExtract(decimal amount, ExtractionConsentCertificate certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        if (amount <= 0m) throw new ArgumentOutOfRangeException(nameof(amount));
        if (!certificate.IsValid || !string.Equals(certificate.ResourceName, ResourceName, StringComparison.OrdinalIgnoreCase) ||
            certificate.Amount != amount || certificate.ProposalId == Guid.Empty || certificate.AffectedNeighborhoodIds.Count == 0 || RemainingQuantity < amount)
            return false;
        RemainingQuantity -= amount;
        TotalExtracted = checked(TotalExtracted + amount);
        return true;
    }

    public void RestoreState(decimal remainingQuantity, decimal totalExtracted, decimal totalRestored)
    {
        if (remainingQuantity < 0m || totalExtracted < 0m || totalRestored < 0m || totalRestored > totalExtracted ||
            remainingQuantity != InitialQuantity - totalExtracted + totalRestored)
            throw new InvalidOperationException("El estado guardado del recurso no conserva su balance material.");
        RemainingQuantity = remainingQuantity; TotalExtracted = totalExtracted; TotalRestored = totalRestored;
    }

    public void Restore(decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        decimal recoverable = TotalExtracted - TotalRestored;
        if (amount > recoverable)
            throw new InvalidOperationException("No se puede restaurar más material del que se ha extraído.");
        RemainingQuantity += amount;
        TotalRestored += amount;
    }
}
