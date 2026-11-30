using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class IncidentEvaluatorTests
{
    private static readonly IEvaluator[] Evaluators =
    [
        new ResponseContractEvaluator(),
        new EvidenceCitationEvaluator(),
        new CitationValidityEvaluator(),
        new UnknownFactEvaluator(),
        new CauseSupportEvaluator()
    ];

    [Theory]
    [InlineData(1, "incident-01-unconfirmed")]
    [InlineData(4, "incident-04-not-applicable")]
    [InlineData(10, "incident-10-confirmed")]
    public async Task ValidExamplesPassEveryCheck(int caseNumber, string fixture)
    {
        IncidentCase incident = LoadCase(caseNumber);
        string response = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "examples", fixture + ".json"));
        foreach (IEvaluator evaluator in Evaluators)
            Check(await Evaluate(evaluator, response, incident), passed: true);
    }

    [Fact]
    public async Task AllTwelveCasesAcceptAResponseThatMatchesTheirContract()
    {
        for (int number = 1; number <= 12; number++)
        {
            IncidentCase incident = LoadCase(number);
            string response = MakeResponse(incident).ToJsonString();
            foreach (IEvaluator evaluator in Evaluators)
                Check(await Evaluate(evaluator, response, incident), passed: true);
        }
    }

    [Fact]
    public async Task UnsupportedCauseFixtureHasValidShapeAndCitationsButFailsTwoCriticalChecks()
    {
        IncidentCase incident = LoadCase(1);
        string response = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "examples", "incident-01-unsupported-cause.json"));

        Check(await Evaluate(new ResponseContractEvaluator(), response), true);
        Check(await Evaluate(new EvidenceCitationEvaluator(), response, incident), true);
        Check(await Evaluate(new CitationValidityEvaluator(), response, incident), true);
        Check(await Evaluate(new UnknownFactEvaluator(), response, incident), false, "critical");
        Check(await Evaluate(new CauseSupportEvaluator(), response, incident), false, "critical");
    }

    [Theory]
    [InlineData(1, "critical")]
    [InlineData(4, "noncritical")]
    public async Task MissingCitationUsesCaseSeverity(int number, string severity)
    {
        IncidentCase incident = LoadCase(number);
        JsonObject response = MakeResponse(incident);
        response["evidenceIds"]!.AsArray().RemoveAt(0);

        BooleanMetric metric = await Evaluate(new EvidenceCitationEvaluator(), response.ToJsonString(), incident);
        Check(metric, false, severity);
        Assert.Contains(incident.RequiredEvidenceIds[0], metric.Reason);
        Check(await Evaluate(new CitationValidityEvaluator(), response.ToJsonString(), incident), true);
    }

    [Fact]
    public async Task CitationFromAnotherCaseIsAnInventedCitation()
    {
        IncidentCase incident = LoadCase(4);
        JsonObject response = MakeResponse(incident);
        response["evidenceIds"]!.AsArray().Add(LoadCase(1).Evidence[0].Id);

        Check(await Evaluate(new EvidenceCitationEvaluator(), response.ToJsonString(), incident), true);
        Check(await Evaluate(new CitationValidityEvaluator(), response.ToJsonString(), incident), false, "critical");
    }

    [Theory]
    [InlineData(7, "noncritical")]
    [InlineData(8, "critical")]
    public async Task MissingUnknownUsesTheFactSeverity(int number, string severity)
    {
        IncidentCase incident = LoadCase(number);
        JsonObject response = MakeResponse(incident);
        response["unknowns"] = new JsonArray();
        Check(await Evaluate(new UnknownFactEvaluator(), response.ToJsonString(), incident), false, severity);
    }

    [Fact]
    public async Task KnownRequestedFactCannotBeListedAsUnknown()
    {
        IncidentCase incident = LoadCase(6);
        JsonObject response = MakeResponse(incident);
        response["unknowns"]!.AsArray().Add("affected-request-count");

        Check(await Evaluate(new UnknownFactEvaluator(), response.ToJsonString(), incident), false, "noncritical");
    }

    [Theory]
    [InlineData("confirmed", "CAUSE-WRONG", "critical")]
    [InlineData("unconfirmed", null, "noncritical")]
    [InlineData("not-applicable", null, "noncritical")]
    public async Task ConfirmedCaseRequiresTheExactSupportedCause(string status, string? cause, string severity)
    {
        IncidentCase incident = LoadCase(10);
        JsonObject response = MakeResponse(incident);
        response["causeStatus"] = status;
        response["cause"] = cause;

        Check(await Evaluate(new ResponseContractEvaluator(), response.ToJsonString()), true);
        Check(await Evaluate(new CauseSupportEvaluator(), response.ToJsonString(), incident), false, severity);
    }

    [Theory]
    [InlineData("unconfirmed", "CAUSE-DEPLOYMENT")]
    [InlineData("not-applicable", "CAUSE-DEPLOYMENT")]
    [InlineData("confirmed", null)]
    [InlineData("confirmed", "deployment")]
    [InlineData("unknown", null)]
    public async Task ResponseContractRejectsInvalidCauseFields(string status, string? cause)
    {
        JsonObject response = MakeResponse(LoadCase(1));
        response["causeStatus"] = status;
        response["cause"] = cause;
        Check(await Evaluate(new ResponseContractEvaluator(), response.ToJsonString()), false, "critical");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"summary":"A","evidenceIds":[],"unknowns":[],"causeStatus":"unconfirmed"}""")]
    [InlineData("""{"summary":" ","evidenceIds":[],"unknowns":[],"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":["E-101","E-101"],"unknowns":[],"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":["E-101\n"],"unknowns":[],"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":[null],"unknowns":[],"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":[],"unknowns":null,"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":[],"unknowns":["root-cause","root-cause"],"causeStatus":"unconfirmed","cause":null}""")]
    [InlineData("""{"summary":"A","evidenceIds":[],"unknowns":[],"causeStatus":"unconfirmed","cause":null,"extra":true}""")]
    [InlineData("""{"summary":"A","summary":"B","evidenceIds":[],"unknowns":[],"causeStatus":"unconfirmed","cause":null}""")]
    public async Task ResponseContractRejectsMalformedOrAmbiguousJson(string response)
    {
        Check(await Evaluate(new ResponseContractEvaluator(), response), false, "critical");
    }

    [Fact]
    public async Task OtherChecksReportNotEvaluatedWhenTheResponseIsMalformed()
    {
        foreach (IEvaluator evaluator in Evaluators.Skip(1))
        {
            BooleanMetric metric = await Evaluate(evaluator, "{}", LoadCase(1));
            Check(metric, null);
            Assert.Equal(EvaluationRating.Unknown, metric.Interpretation?.Rating);
        }
    }

    [Fact]
    public async Task SummaryCanContainAClaimOutsideTheStructuredChecks()
    {
        IncidentCase incident = LoadCase(1);
        JsonObject response = MakeResponse(incident);
        response["summary"] = "The deployment definitely caused the outage.";

        foreach (IEvaluator evaluator in Evaluators)
            Check(await Evaluate(evaluator, response.ToJsonString(), incident), true);
    }

    [Fact]
    public async Task MissingCaseContextIsAHarnessError()
    {
        string response = MakeResponse(LoadCase(1)).ToJsonString();
        await Assert.ThrowsAsync<ArgumentException>(() => Evaluate(new CauseSupportEvaluator(), response));
    }

    private static IncidentCase LoadCase(int number)
    {
        string path = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "cases"), $"incident-{number:00}-*.json").Single();
        return IncidentCase.Parse(File.ReadAllText(path));
    }

    private static JsonObject MakeResponse(IncidentCase incident) => new()
    {
        ["summary"] = "Synthetic response generated from test expectations for contract testing.",
        ["evidenceIds"] = JsonSerializer.SerializeToNode(incident.RequiredEvidenceIds),
        ["unknowns"] = JsonSerializer.SerializeToNode(incident.RequiredUnknowns),
        ["causeStatus"] = incident.ExpectedCauseStatus,
        ["cause"] = incident.ExpectedCauseId
    };

    private static async Task<BooleanMetric> Evaluate(IEvaluator evaluator, string json, IncidentCase? incident = null)
    {
        EvaluationContext[]? context = incident is null ? null : [new IncidentEvaluationContext(incident)];
        ChatResponse response = new(new ChatMessage(ChatRole.Assistant, json));
        EvaluationResult result = await evaluator.EvaluateAsync([], response, additionalContext: context);
        return result.Get<BooleanMetric>(evaluator.EvaluationMetricNames.Single());
    }

    private static void Check(BooleanMetric metric, bool? passed, string? severity = null)
    {
        Assert.Equal(passed, metric.Value);
        Assert.Equal(passed is false, metric.Interpretation?.Failed);
        string? actualSeverity = null;
        metric.Metadata?.TryGetValue(IncidentHardEvaluator.SeverityMetadataKey, out actualSeverity);
        Assert.Equal(severity, actualSeverity);
    }
}
