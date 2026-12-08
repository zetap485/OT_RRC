using RRC.Abstractions;

namespace RRC.Student;

public sealed class AdaptiveRequestPolicy : IRequestPolicy
{
    private double average = 100;
    private double deviation = 25;
    private double safety = 1;

    public TimeSpan GetTimeout(RequestContext context, Random random)
    {
        double timeout = (average + 4 * deviation) * safety;
        // Повторной попытке даём больше времени.
        timeout *= Math.Pow(1.5, context.Attempt - 1);
        return TimeSpan.FromMilliseconds(Math.Clamp(timeout, 150, 3000));
    }

    public RetryDecision OnResult(RequestObservation observation, Random random)
    {
        if (observation.Outcome == RequestOutcome.Success)
        {
            double elapsed = observation.Elapsed.TotalMilliseconds;
            double error = Math.Abs(elapsed - average);
            average = 0.9 * average + 0.1 * elapsed;
            deviation = 0.9 * deviation + 0.1 * error;
            safety = Math.Max(1, safety * 0.99);
            return RetryDecision.NoRetry();
        }

        // Тайм-аут может означать перегрузку, а не потерю запроса.
        safety = Math.Min(4, safety * 1.08);
        if (observation.Attempt >= 3)
            return RetryDecision.NoRetry();

        int delay = 80 * observation.Attempt + random.Next(0, 81);
        return RetryDecision.RetryAfter(TimeSpan.FromMilliseconds(delay));
    }
}
