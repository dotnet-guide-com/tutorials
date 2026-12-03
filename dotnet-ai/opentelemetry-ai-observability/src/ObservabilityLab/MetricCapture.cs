using System.Text.Json;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

internal sealed class MetricCapture(string path) : BaseExporter<Metric>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private bool captured;

    public override ExportResult Export(in Batch<Metric> batch)
    {
        // Keep the explicit snapshot taken while the shared client still owns its instruments.
        if (captured)
        {
            return ExportResult.Success;
        }

        var metrics = new List<object>();
        foreach (Metric metric in batch)
        {
            if (metric.MetricType != MetricType.Histogram)
            {
                return ExportResult.Failure;
            }

            var points = new List<object>();
            foreach (ref readonly MetricPoint point in metric.GetMetricPoints())
            {
                var attributes = new Dictionary<string, object?>();
                foreach (var tag in point.Tags)
                {
                    attributes.Add(tag.Key, tag.Value);
                }

                var buckets = new List<object>();
                foreach (var bucket in point.GetHistogramBuckets())
                {
                    buckets.Add(new
                    {
                        UpperBound = double.IsPositiveInfinity(bucket.ExplicitBound) ? null : (double?)bucket.ExplicitBound,
                        Count = bucket.BucketCount,
                    });
                }

                points.Add(new
                {
                    Attributes = attributes,
                    Count = point.GetHistogramCount(),
                    Sum = point.GetHistogramSum(),
                    Buckets = buckets,
                });
            }

            metrics.Add(new
            {
                metric.Name,
                Type = metric.MetricType.ToString(),
                Temporality = metric.Temporality.ToString(),
                metric.Unit,
                metric.Description,
                metric.MeterName,
                metric.MeterVersion,
                MeterTags = metric.MeterTags?.ToDictionary(),
                Points = points,
            });
        }

        var snapshot = new
        {
            ProcessId = Environment.ProcessId,
            Resource = ParentProvider.GetResource().Attributes.ToDictionary(),
            Metrics = metrics,
        };
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(snapshot, JsonOptions) + Environment.NewLine);
        File.Move(path + ".tmp", path, overwrite: true);
        captured = true;
        return ExportResult.Success;
    }
}
