namespace ShutUpAndType.Core;

public enum HealthVerdict { Wait, Keep, RollBack }

/// <summary>
/// What the old process decides about the version it just installed. Only a crash (it exited with a non-zero code
/// and did not say it was quitting) or silence (still running past the window without reporting a healthy minute)
/// rolls back. A clean exit is not a failure: he quit, signed out, Windows shut down, or it found another copy.
/// </summary>
public static class UpdateHealth
{
    public static HealthVerdict Verdict(bool healthy, bool quitting, bool exited, int exitCode, bool pastWindow)
    {
        if (healthy || quitting) return HealthVerdict.Keep;
        if (exited) return exitCode == 0 ? HealthVerdict.Keep : HealthVerdict.RollBack;
        return pastWindow ? HealthVerdict.RollBack : HealthVerdict.Wait;
    }
}
