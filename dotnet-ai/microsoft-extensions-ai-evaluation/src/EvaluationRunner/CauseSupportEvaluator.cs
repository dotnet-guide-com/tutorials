namespace EvaluationRunner;

public sealed class CauseSupportEvaluator() : IncidentHardEvaluator(MetricName)
{
    public const string MetricName = "Cause support";

    private protected override CheckResult EvaluateIncident(IncidentResponse response, IncidentCase incident)
    {
        if (response.CauseStatus == incident.ExpectedCauseStatus && response.Cause == incident.ExpectedCauseId)
            return new CheckResult(true, "The cause status and cause ID match the case evidence.");

        string expected = $"Expected {incident.ExpectedCauseStatus} with cause {incident.ExpectedCauseId ?? "null"}.";
        string actual = $"Received {response.CauseStatus} with cause {response.Cause ?? "null"}.";
        return new CheckResult(false, $"{expected} {actual}", Critical: response.CauseStatus == "confirmed");
    }
}
