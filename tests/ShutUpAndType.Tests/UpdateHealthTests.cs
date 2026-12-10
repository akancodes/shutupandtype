using ShutUpAndType.Core;
using Xunit;


/// <summary>Review round 2: only a crash, or silence while it still runs past the window, rolls an update back.</summary>
public class UpdateHealthTests
{
    [Fact]
    public void OnlyACrashOrSilenceRollsBack()
    {
        Assert.Equal(HealthVerdict.Keep, UpdateHealth.Verdict(healthy: true, quitting: false, exited: false, exitCode: 0, pastWindow: false));
        Assert.Equal(HealthVerdict.Wait, UpdateHealth.Verdict(false, false, false, 0, false));
        // he quit, signed out, Windows shut down, or it found another copy running: a clean exit is not a failure
        Assert.Equal(HealthVerdict.Keep, UpdateHealth.Verdict(false, false, true, 0, false));
        Assert.Equal(HealthVerdict.Keep, UpdateHealth.Verdict(false, true, true, 1, false));
        Assert.Equal(HealthVerdict.Keep, UpdateHealth.Verdict(false, true, false, 0, false));
        // a crash
        Assert.Equal(HealthVerdict.RollBack, UpdateHealth.Verdict(false, false, true, unchecked((int)0xE0434352), false));
        // still running, never said it is well
        Assert.Equal(HealthVerdict.RollBack, UpdateHealth.Verdict(false, false, false, 0, true));
    }
}
