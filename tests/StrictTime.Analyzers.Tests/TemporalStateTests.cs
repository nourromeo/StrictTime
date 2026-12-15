using StrictTime.Analyzers.Analysis;
namespace StrictTime.Analyzers.Tests;
public class TemporalStateTests
{
    [Fact]
    public void Lattice_laws_and_conservative_diagnostics()
    {
        for (int i = 0; i < 8; i++)
        {
            var a = (TemporalState)i;
            Assert.Equal(a, TemporalStateFacts.Join(a, a));
            Assert.Equal(a, TemporalStateFacts.Join(a, TemporalState.Bottom));
            Assert.Equal(TemporalState.Unknown, TemporalStateFacts.Join(a, TemporalState.Unknown));
            Assert.Equal(i == 1, TemporalStateFacts.IsProvenUnspecified(a));
            for (int j = 0; j < 8; j++)
            {
                var b = (TemporalState)j;
                Assert.Equal(TemporalStateFacts.Join(a,b), TemporalStateFacts.Join(b,a));
                Assert.Equal((i == 2 && j == 4) || (i == 4 && j == 2), TemporalStateFacts.IsProvenMixedComparison(a,b));
                for (int k = 0; k < 8; k++)
                {
                    var c = (TemporalState)k;
                    Assert.Equal(TemporalStateFacts.Join(TemporalStateFacts.Join(a,b),c), TemporalStateFacts.Join(a,TemporalStateFacts.Join(b,c)));
                }
            }
        }
        Assert.Equal(TemporalState.Unspecified, TemporalStateFacts.FromKind(0));
        Assert.Equal(TemporalState.Utc, TemporalStateFacts.FromKind(1));
        Assert.Equal(TemporalState.Local, TemporalStateFacts.FromKind(2));
        Assert.Equal(TemporalState.Unknown, TemporalStateFacts.FromKind(null));
        Assert.Equal(TemporalState.Unknown, TemporalStateFacts.FromKind(99));
    }
}
