using ASUL.Core.Accountability;
using ASUL.Core.CivicWork;
using ASUL.Core.Competition;
using ASUL.Core.Constitution;
using ASUL.Core.Democracy;
using ASUL.Core.Institutions;
using ASUL.Core.Population;
using ASUL.Core.Technology;
using ASUL.Core.Environment;
using ASUL.Core.Households;
using ASUL.Core.Justice;
using ASUL.Core.Simulation;
using ASUL.Core.Society;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class V5InstitutionalTests
{
    [Fact]
    public void HouseholdAndHousing_ShouldShareDwellingWithoutInventingKinship()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] residents = simulation.Population.Citizens.ToArray();
        Dwelling dwelling = simulation.Housing.Dwellings.First();
        Household household = simulation.CreateHousehold("Hogar comunitario", residents.Select(c => c.Id), dwelling.Id);
        Assert.Equal(2, household.MemberCount);
        Assert.Equal(2, dwelling.Occupancy);
        Assert.Null(simulation.Households.FindHouseholdForResident(Guid.NewGuid()));
    }

    [Fact]
    public void RemovingResident_ShouldUpdateHouseholdAndHousingOccupancy()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] residents = simulation.Population.Citizens.ToArray();
        Dwelling dwelling = simulation.Housing.Dwellings.First();
        simulation.CreateHousehold("Hogar", residents.Select(c => c.Id), dwelling.Id);
        Assert.True(simulation.RemoveCitizen(residents[0].Id));
        Assert.Equal(1, dwelling.Occupancy);
        Assert.Equal(1, simulation.Households.TotalHouseholds);
    }

    [Fact]
    public void Demographics_ShouldAgeOnlyAfterTwelveSimulatedMonths()
    {
        var simulation = new SimulationEngine(initialPopulation: 1);
        int initialAge = simulation.Population.Citizens[0].Age;
        simulation.Start();
        for (int day = 0; day < 359; day++) simulation.AdvanceDay();
        Assert.Equal(initialAge, simulation.Population.Citizens[0].Age);
        simulation.AdvanceDay();
        Assert.Equal(Math.Min(120, initialAge + 1), simulation.Population.Citizens[0].Age);
    }

    [Fact]
    public void Extraction_ShouldRequireInformedApprovalFromEveryAffectedNeighborhood()
    {
        var environment = new EnvironmentalManager();
        ResourceLedger resource = environment.RegisterResource("Cobre", 100m);
        Guid north = Guid.NewGuid(); Guid south = Guid.NewGuid();
        ExtractionProposal proposal = environment.SubmitExtractionProposal("Cobre", 30m, "Cableado comunitario", [north, south], 1);
        environment.RecordCommunityVote(proposal.Id, new CommunityConsentVote(north, 8, 1, 0, "impacto-v1", true, 1));
        Assert.Equal(ExtractionProposalStatus.PendingCommunityDecision, environment.Proposals.Single().Status);
        environment.RecordCommunityVote(proposal.Id, new CommunityConsentVote(south, 3, 1, 0, "impacto-v1", true, 1));
        Assert.Equal(ExtractionProposalStatus.Approved, environment.Proposals.Single().Status);
        environment.ExecuteExtraction(proposal.Id, 2);
        Assert.Equal(70m, resource.RemainingQuantity);
    }

    [Fact]
    public void PublicOfficialSalary_ShouldNotExceedFiveTimesLowestPublicWage()
    {
        var manager = new PublicAccountabilityManager();
        Assert.Throws<InvalidOperationException>(() => manager.RegisterOfficial(Guid.NewGuid(), "Ministro", 50_001m, 10_000m, 0, 24));
        Assert.Equal(1, manager.RegisterOfficial(Guid.NewGuid(), "Consejera", 50_000m, 10_000m, 0, 24).EndMonth / 24);
    }

    [Fact]
    public void PublicAssetDeclarations_ShouldKeepImmutableRevisions()
    {
        var manager = new PublicAccountabilityManager();
        Guid official = Guid.NewGuid();
        manager.PublishAssetDeclaration(official, 1, 100_000m, "Declaración inicial", 12);
        manager.PublishAssetDeclaration(official, 1, 110_000m, "Actualización explicada", 13);
        Assert.Equal(new[] { 1, 2 }, manager.AssetDeclarations.Select(d => d.Revision));
    }

    [Fact]
    public void CompetitionFine_ShouldNeverExceedSeventeenPercentOfAffectedSales()
    {
        var manager = new CompetitionManager();
        CompetitionCase item = manager.OpenCase("Empresa", "Alimentos", 10m, 20m, 1_000_000m,
            false, false, false, 0, 1, "Facturas y lista de precios comparables");
        CompetitionCase result = manager.Resolve(item.Id, true, 1m);
        Assert.Equal(170_000m, result.Fine);
    }

    [Fact]
    public void FormalJustice_ShouldUseCitizenJuryAndNeverIssueDeathPenalty()
    {
        var justice = new JusticeSystem();
        Guid defendant = Guid.NewGuid(); Guid prosecutor = Guid.NewGuid(); Guid defender = Guid.NewGuid();
        justice.ConfigurePenaltyRange(OffenseType.IntentionalHomicide, 120, 480, "Ley penal aprobada 1/2026");
        FormalProceeding proceeding = justice.OpenProceeding("Homicidio intencional", OffenseType.IntentionalHomicide,
            CaseSeverity.Serious, defendant, [Guid.NewGuid()], prosecutor, defender, 1);
        Guid[] judges = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray();
        Guid[] jurors = Enumerable.Range(0, 7).Select(_ => Guid.NewGuid()).ToArray();
        justice.AssignTrialBySortition(proceeding.Id, judges, jurors, new Random(42));
        justice.RecordJuryVerdict(proceeding.Id, 6, 1);
        FormalProceeding sentenced = justice.SetSentence(proceeding.Id, 240, "Sentencia fundada dentro de la escala legal", true);
        Assert.False(sentenced.DeathPenalty);
        Assert.Equal(FormalProceedingStatus.Sentenced, sentenced.Status);
    }

    [Fact]
    public void VersionFiveSnapshot_ShouldPreserveHouseholdsAndInstitutionalState()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] residents = simulation.Population.Citizens.ToArray();
        simulation.CreateHousehold("Hogar 1", residents.Select(c => c.Id), simulation.Housing.Dwellings.First().Id);
        simulation.Environment.RegisterResource("Madera", 500m);
        SimulationSnapshot snapshot = simulation.CreateSnapshot();
        SimulationEngine restored = SimulationEngine.FromSnapshot(snapshot);
        Assert.Equal(5, restored.CreateSnapshot().SchemaVersion);
        Assert.Equal(1, restored.Households.TotalHouseholds);
        Assert.Equal(2, restored.Housing.OccupiedPlaces);
        Assert.Equal(500m, Assert.Single(restored.Environment.Resources).RemainingQuantity);
    }

    [Fact]
    public void V4Migration_ShouldNotRetroactivelyAgeResidents()
    {
        var simulation = new SimulationEngine(initialPopulation: 1);
        SimulationSnapshot legacy = simulation.CreateSnapshot() with { SchemaVersion = 4, CurrentDay = 360 };
        int ageBefore = legacy.Citizens[0].Age;
        SimulationEngine migrated = SimulationEngine.FromSnapshot(legacy);
        Assert.Equal(ageBefore, migrated.Population.Citizens[0].Age);
        migrated.Start();
        for (int day = 0; day < 360; day++) migrated.AdvanceDay();
        Assert.Equal(Math.Min(120, ageBefore + 1), migrated.Population.Citizens[0].Age);
    }

    [Fact]
    public void CompetitionLeniency_ShouldRequireFirstSelfReportAndCooperationForImmunity()
    {
        var manager = new CompetitionManager();
        CompetitionCase noCooperation = manager.OpenCase("Empresa A", "Medicinas", 10m, 20m, 1000m,
            false, true, false, 0, 1, "Facturas revisadas");
        Assert.True(manager.Resolve(noCooperation.Id, true, 1m).Fine > 0m);

        CompetitionCase firstCooperating = manager.OpenCase("Empresa B", "Medicinas", 10m, 20m, 1000m,
            false, true, true, 0, 1, "Autodenuncia y entrega de registros");
        Assert.Equal(0m, manager.Resolve(firstCooperating.Id, true, 1m).Fine);
    }

    [Fact]
    public void CommunityService_ShouldExemptStudentsAndKeepRightsIndependent()
    {
        var simulation = new SimulationEngine(initialPopulation: 1);
        Citizen citizen = simulation.Population.Citizens[0];
        citizen.SetCivicProfile(isStudent: true, hasCareResponsibilities: false, hasDisability: false, isIll: false);
        Assert.Throws<InvalidOperationException>(() => simulation.CommunityWork.Register(citizen, "Huerto", CommunityTaskType.UrbanGardens, 10));
        simulation.Economy.AddFunds(500m);
        Assert.True(simulation.DistributeBasicIncome());
    }

    [Fact]
    public void PublicSpacePermit_ShouldBeGrantedBySilenceAfterTenBusinessDaysWhenSafe()
    {
        var manager = new ASUL.Core.Institutions.PublicSpacePermitManager();
        Guid neighborhood = Guid.NewGuid();
        PublicSpacePermit permit = manager.Submit(neighborhood, "Asamblea", "Festival cultural", "Plaza", 0, 30, 3m, true, false);
        manager.ProcessExpiredRequests(14);
        Assert.Equal(PublicSpacePermitStatus.ApprovedBySilence, manager.Permits.Single(p => p.Id == permit.Id).Status);
    }

    [Fact]
    public void PublicSpacePermit_ShouldRejectContentBasedDenialAndRequireAlternative()
    {
        var manager = new ASUL.Core.Institutions.PublicSpacePermitManager();
        PublicSpacePermit permit = manager.Submit(Guid.NewGuid(), "Asamblea", "Ceremonia", "Plaza", 0, 20, 3m, true, false);
        Assert.Throws<InvalidOperationException>(() => manager.Resolve(permit.Id, false, "No gusta la ceremonia", 1,
            true, true, "Otro horario", decisionBasedOnActivityContent: true));
        Assert.Throws<InvalidOperationException>(() => manager.Resolve(permit.Id, false, "Riesgo", 1,
            true, false, null));
    }

    [Fact]
    public void ConstitutionalCourt_ShouldNotUpholdProtectedRightsRestrictionWithoutEvidenceAndAlternatives()
    {
        var manager = new ASUL.Core.Institutions.ConstitutionalCourtManager();
        ConstitutionalChallenge challenge = manager.SubmitChallenge("Ley 1", "Restricción de un derecho protegido",
            [FundamentalRight.FreedomOfBelief], true, false, false, 1);
        Guid[] judges = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        manager.AssignPanel(challenge.Id, judges, new Random(7));
        var panel = manager.Challenges.Single(c => c.Id == challenge.Id).JudgeIds.ToDictionary(id => id, _ => true);
        Assert.Equal(ConstitutionalCaseStatus.Unconstitutional, manager.Rule(challenge.Id, panel, "No se acreditó el daño ni la alternativa menos restrictiva.", 2).Status);
    }

    [Fact]
    public void Bioethics_ShouldRequireConsentAndIndependentHumanSafeguards()
    {
        var manager = new ASUL.Core.Institutions.BioethicsManager();
        Assert.Throws<ArgumentException>(() => manager.Submit("Tratamiento", BioethicsInterventionType.MedicalTreatment,
            "Tratamiento clínico", "", "revisión-clínica", false, Guid.NewGuid(), 1));
        Assert.Throws<InvalidOperationException>(() => manager.Submit("Intervención", BioethicsInterventionType.GeneticIntervention,
            "Finalidad discriminatoria", "consentimiento-v1", "revisión-v1", true, Guid.NewGuid(), 1));
    }

    [Fact]
    public void GenderParity_ShouldNotPassWhenListHasOnlyNonBinaryOrUndisclosedCandidates()
    {
        var manager = new ASUL.Core.Institutions.GenderEqualityManager();
        CandidateListParityReview review = manager.ReviewCandidateList(0, 0, 3, 1, 1, "lista-1");
        Assert.False(review.MeetsParity);
    }

    [Fact]
    public void AuditWorkflow_ShouldRequireBothAuditorsToAccessAndSignBeforeClosing()
    {
        var manager = new AuditWorkflowManager();

        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();

        AuditAssignment assignment = manager.AssignTwoAuditors(
            Guid.NewGuid(),
            "Contrato",
            "expediente-sellado-1",
            [first, second],
            1,
            new Random(9));

        Guid a = assignment.AuditorIds[0];
        Guid b = assignment.AuditorIds[1];

        // No se puede cerrar una auditoría sin las dos firmas.
        Assert.Throws<InvalidOperationException>(
            () => manager.CloseAudit(assignment.Id, 2));

        // Ambos auditores deben acceder al expediente.
        manager.RecordAccess(assignment.Id, a, 1, "Lectura");
        manager.RecordAccess(assignment.Id, b, 1, "Lectura");

        // Ambos deben firmar exactamente la misma versión del informe.
        const string reportHash = "sha-a";

        manager.SignReport(assignment.Id, a, 2, reportHash);

        // Todavía no se puede cerrar con una sola firma.
        Assert.Throws<InvalidOperationException>(
            () => manager.CloseAudit(assignment.Id, 2));

        // Segunda firma con la misma huella.
        manager.SignReport(assignment.Id, b, 2, reportHash);

        // Ahora sí se puede cerrar la auditoría.
        AuditAssignment closed = manager.CloseAudit(assignment.Id, 2);

        Assert.Equal(AuditAssignmentStatus.Closed, closed.Status);
        Assert.Equal(2, closed.Signatures.Count);
        Assert.All(
            closed.Signatures,
            signature => Assert.Equal(reportHash, signature.ReportHash));
    }

    [Fact]
    public void AIHighImpactRegistration_ShouldRequireNamedHumanAuditorAndImpactAssessment()
    {
        var simulation = new SimulationEngine(initialPopulation: 1);
        var system = new AISystemRecord("Sistema de salud", true, true, true, false)
        {
            ResponsiblePersonId = simulation.Population.Citizens[0].Id,
            PublicAuditReference = "auditoria-publica-1",
            DataUseDescription = "Datos agregados de atención",
            EstimatedMonthlyEnergyKwh = 20m,
            ImpactAssessmentCompleted = false
        };
        Assert.False(simulation.RegisterAISystem(system, out _));
    }

    [Fact]
    public void RemovingResident_ShouldPreserveHistoricalAuditsAndAssetDeclarations()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen official = simulation.Population.Citizens[0];
        simulation.Accountability.RegisterOfficial(official.Id, "Auditor", 100m, 100m, 0, 1);
        simulation.Accountability.PublishAssetDeclaration(official.Id, 1, 10m, "Declaración", 0);
        simulation.Start();
        for (int day = 0; day < 30; day++) simulation.AdvanceDay();
        Assert.True(simulation.RemoveCitizen(official.Id));
        SimulationEngine restored = SimulationEngine.FromSnapshot(simulation.CreateSnapshot());
        Assert.Contains(restored.Accountability.AssetDeclarations, d => d.CitizenId == official.Id);
    }

    [Fact]
    public void FormCongress_ShouldNotTerminateCurrentCongressWhenElectionIsInvalid()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        var manager = simulation.Democracy;
        Neighborhood[] neighborhoods = simulation.Neighborhoods.Neighborhoods.Take(2).ToArray();
        Citizen citizenA = neighborhoods[0].Citizens.Single();
        Citizen citizenB = neighborhoods[1].Citizens.Single();
        NeighborhoodElectionSession sessionA = manager.OpenNeighborhoodElection(neighborhoods[0], [citizenA.Id], 0);
        manager.CastNeighborhoodBallot(sessionA.Id, citizenA.Id, citizenA.Id);
        manager.CloseNeighborhoodElection(sessionA.Id);
        NeighborhoodElectionSession sessionB = manager.OpenNeighborhoodElection(neighborhoods[1], [citizenB.Id], 0);
        manager.CastNeighborhoodBallot(sessionB.Id, citizenB.Id, citizenB.Id);
        manager.CloseNeighborhoodElection(sessionB.Id);
        manager.FormCongress(1, new Dictionary<Guid, Guid?> { [citizenA.Id] = citizenA.Id, [citizenB.Id] = citizenB.Id });
        Assert.Throws<InvalidOperationException>(() => manager.FormCongress(2, new Dictionary<Guid, Guid?> { [citizenA.Id] = null, [citizenB.Id] = null }));
        Assert.Equal(2, manager.ActiveCongressMembers(1).Count);
    }

    [Fact]
    public void InitialComptrollership_ShouldDrawSevenVolunteersWithStaggeredTerms()
    {
        var simulation = new SimulationEngine(initialPopulation: 9);
        Guid[] volunteers = simulation.Population.Citizens.Take(7).Select(c => c.Id).ToArray();
        IReadOnlyList<ComptrollerMember> selected = simulation.DrawInitialComptrollership(volunteers, 100m, 100m);
        Assert.Equal(7, selected.Count);
        Assert.Equal(3, selected.Count(m => m.EndMonth == 12));
        Assert.Equal(2, selected.Count(m => m.EndMonth == 24));
        Assert.Equal(2, selected.Count(m => m.EndMonth == 36));
    }

    [Fact]
    public void InstitutionalModules_ShouldRoundTripThroughVersionFiveSnapshot()
    {
        var simulation = new SimulationEngine(initialPopulation: 4);
        Citizen[] citizens = simulation.Population.Citizens.ToArray();
        simulation.RegisterScienceAdvisor(citizens[0].Id, "Salud pública");
        simulation.ScienceCouncil.SubmitRecommendation("Evaluación sanitaria", ScientificAdviceArea.Health,
            "Análisis con datos agregados", "Muestra pequeña y margen de incertidumbre", [citizens[0].Id], 0);
        simulation.Bioethics.Submit("Tratamiento clínico", BioethicsInterventionType.MedicalTreatment,
            "Atención curativa", "consentimiento-v1", "comité-clínico-v1", false, citizens[1].Id, 0);
        simulation.GenderEquality.ReviewCandidateList(2, 2, 0, 0, 0, "lista-candidaturas-v1");
        simulation.PublicSpacePermits.Submit(simulation.Neighborhoods.Neighborhoods[0].Id,
            "Asamblea", "Feria comunitaria", "Plaza", 0, 20, 3m, true, false);
        var ai = new AISystemRecord("Apoyo clínico", true, true, true, false)
        {
            ResponsiblePersonId = citizens[2].Id,
            PublicAuditReference = "auditoria-ia-v1",
            DataUseDescription = "Indicadores anónimos agregados",
            EstimatedMonthlyEnergyKwh = 10m,
            ImpactAssessmentCompleted = true
        };
        Assert.True(simulation.RegisterAISystem(ai, out _));
        simulation.Accountability.RegisterOfficial(citizens[2].Id, "Auditor técnico", 100m, 100m, 0, 12);
        simulation.Accountability.RegisterOfficial(citizens[3].Id, "Auditor técnico", 100m, 100m, 0, 12);
        simulation.AuditWorkflow.AssignTwoAuditors(citizens[0].Id, "Declaración", "sobre-sellado-1",
            [citizens[2].Id, citizens[3].Id], 0, new Random(11));
        simulation.ConstitutionalCourt.SubmitChallenge("Ley 2", "Medida de prueba", [FundamentalRight.Privacy],
            false, true, true, 0);

        SimulationEngine restored = SimulationEngine.FromSnapshot(simulation.CreateSnapshot());
        Assert.Single(restored.ScienceCouncil.Recommendations);
        Assert.Single(restored.Bioethics.Reviews);
        Assert.Single(restored.GenderEquality.CandidateLists);
        Assert.Single(restored.PublicSpacePermits.Permits);
        Assert.Single(restored.AI.Systems);
        Assert.Single(restored.AuditWorkflow.Assignments);
        Assert.Single(restored.ConstitutionalCourt.Challenges);
    }

    [Fact]
    public void RestorativeJustice_ShouldRequireEveryPartyConsentAndPersistIt()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] parties = simulation.Population.Citizens.ToArray();
        JusticeCase item = simulation.RestorativeJustice.OpenCase("Conflicto vecinal", CaseSeverity.Minor,
            parties.Select(c => c.Id));
        item.SetPartyConsent(parties[0].Id, true);
        Assert.False(simulation.RestorativeJustice.TryStartRestorativeProcess(item.Id));
        item.SetPartyConsent(parties[1].Id, true);
        Assert.True(simulation.RestorativeJustice.TryStartRestorativeProcess(item.Id));

        SimulationEngine restored = SimulationEngine.FromSnapshot(simulation.CreateSnapshot());
        JusticeCase restoredCase = Assert.Single(restored.RestorativeJustice.Cases);
        Assert.Equal(JusticeCaseStatus.RestorativeProcess, restoredCase.Status);
        Assert.True(restoredCase.AllRequiredPartiesConsent);
    }

    [Fact]
    public void SeriousRestorativeCase_ShouldNeverStartEvenWithUnanimousConsent()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] parties = simulation.Population.Citizens.ToArray();
        JusticeCase item = simulation.RestorativeJustice.OpenCase("Hecho grave", CaseSeverity.Serious,
            parties.Select(c => c.Id));
        foreach (Citizen party in parties) item.SetPartyConsent(party.Id, true);
        Assert.False(simulation.RestorativeJustice.TryStartRestorativeProcess(item.Id));
    }

    [Fact]
    public void CitizenWithOpenRestorativeCase_ShouldNotBeRemovedUntilCaseIsClosedOrReferred()
    {
        var simulation = new SimulationEngine(initialPopulation: 2);
        Citizen[] parties = simulation.Population.Citizens.ToArray();
        JusticeCase item = simulation.RestorativeJustice.OpenCase("Mediación pendiente", CaseSeverity.Minor,
            parties.Select(c => c.Id));
        Assert.Throws<InvalidOperationException>(() => simulation.RemoveCitizen(parties[0].Id));
        simulation.RestorativeJustice.ReferToFormalJustice(item.Id);
        Assert.True(simulation.RemoveCitizen(parties[0].Id));
    }


    [Fact]
    public void ExternalAuditSelection_ShouldNotSelectTheSameClosedAuditTwice()
    {
        var manager = new AuditWorkflowManager();
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), entity = Guid.NewGuid(), external = Guid.NewGuid();
        AuditAssignment assignment = manager.AssignTwoAuditors(entity, "Contrato", "sellado", [a, b], 0, new Random(4));
        manager.RecordAccess(assignment.Id, assignment.AuditorIds[0], 1, "Consulta");
        manager.SignReport(assignment.Id, assignment.AuditorIds[0], 1, "hash");
        manager.RecordAccess(assignment.Id, assignment.AuditorIds[1], 1, "Consulta");
        manager.SignReport(assignment.Id, assignment.AuditorIds[1], 1, "hash");
        manager.CloseAudit(assignment.Id, 1);
        Assert.Single(manager.SelectRandomTenPercentForExternalReview([assignment.Id], [external], 2, new Random(4)));
        Assert.Empty(manager.SelectRandomTenPercentForExternalReview([assignment.Id], [external], 3, new Random(4)));
    }


    [Fact]
    public void ExecutiveCouncil_ShouldElectFiveResidentsEvenWhenCongressHasFewerThanFiveMembers()
    {
        var simulation = new SimulationEngine(initialPopulation: 10);
        Neighborhood[] neighborhoods = simulation.Neighborhoods.Neighborhoods.Take(2).ToArray();
        var congressBallots = new Dictionary<Guid, Guid?>();
        foreach (Neighborhood neighborhood in neighborhoods)
        {
            Citizen candidate = neighborhood.Citizens.First();
            NeighborhoodElectionSession election = simulation.Democracy.OpenNeighborhoodElection(neighborhood, [candidate.Id], 0);
            simulation.Democracy.CastNeighborhoodBallot(election.Id, candidate.Id, candidate.Id);
            simulation.Democracy.CloseNeighborhoodElection(election.Id);
            congressBallots[candidate.Id] = candidate.Id;
        }
        simulation.Democracy.FormCongress(0, congressBallots);
        Guid[] executiveCandidates = simulation.Population.Citizens
            .Where(c => !congressBallots.ContainsKey(c.Id)).Take(5).Select(c => c.Id).ToArray();
        Guid[] congressMembers = simulation.Democracy.ActiveCongressMembers(0).Select(m => m.CitizenId).ToArray();
        var executiveBallots = congressMembers.ToDictionary(voter => voter,
            _ => (IReadOnlyList<Guid>)executiveCandidates);

        IReadOnlyList<ExecutiveCouncilMember> elected = simulation.ElectExecutiveCouncil(executiveBallots, 100m, 100m);
        Assert.Equal(5, elected.Count);
        Assert.Equal(5, elected.Select(m => m.CitizenId).Distinct().Count());
        Assert.All(elected, member => Assert.NotNull(simulation.Population.FindCitizen(member.CitizenId)));
    }

    [Fact]
    public void RestorativeJustice_ShouldPauseWhenAnyPartyWithdrawsConsentDuringMediation()
    {
        var manager = new JusticeManager();
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        JusticeCase caseItem = manager.OpenCase("Conflicto vecinal", CaseSeverity.Minor, [first, second]);
        caseItem.SetPartyConsent(first, true);
        caseItem.SetPartyConsent(second, true);
        Assert.True(manager.TryStartRestorativeProcess(caseItem.Id));

        caseItem.SetPartyConsent(first, false);

        Assert.Equal(JusticeCaseStatus.Open, caseItem.Status);
        Assert.False(caseItem.AllRequiredPartiesConsent);
        Assert.False(manager.TryStartRestorativeProcess(caseItem.Id));
    }

}
