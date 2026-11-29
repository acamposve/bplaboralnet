using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

public sealed class GradeScaleTests
{
    /// <summary>
    /// Escala del ejemplo del dump documentado en el análisis: tipo_empresa = 4, categoria = 1,
    /// grados I-IV con intervalos contiguos de 230 a 1000.
    /// </summary>
    private static GradeScale BusinessScale() => new(
        JobFamily.Administrative,
        [
            new GradeRange("I", 230, 422),
            new GradeRange("II", 423, 615),
            new GradeRange("III", 616, 808),
            new GradeRange("IV", 809, 1000)
        ]);

    [Theory]
    [InlineData(230, "I")]
    [InlineData(422, "I")]
    [InlineData(423, "II")]
    [InlineData(615, "II")]
    [InlineData(616, "III")]
    [InlineData(808, "III")]
    [InlineData(809, "IV")]
    [InlineData(1000, "IV")]
    public void ScoreAtIntervalBoundaries_GetsExpectedGrade(int score, string expected)
    {
        Assert.Equal(expected, BusinessScale().AssignGrade(score));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(229)]
    [InlineData(1001)]
    public void ScoreOutsideEveryInterval_HasNoGrade(int score)
    {
        Assert.Null(BusinessScale().AssignGrade(score));
    }

    [Fact]
    public void ScaleWithSingleGrade_AssignsOnlyInsideItsInterval()
    {
        var scale = new GradeScale(JobFamily.PlantWorkshop, [new GradeRange("I", 290, 1000)]);

        Assert.Equal("I", scale.AssignGrade(290));
        Assert.Equal("I", scale.AssignGrade(1000));
        Assert.Null(scale.AssignGrade(289));
    }

    [Fact]
    public void ScaleWithRepeatedGradeLabel_Throws()
    {
        var ranges = new[] { new GradeRange("I", 230, 422), new GradeRange("I", 423, 615) };

        Assert.Throws<ArgumentException>(() => new GradeScale(JobFamily.Administrative, ranges));
    }

    [Fact]
    public void EmptyScale_Throws()
    {
        Assert.Throws<ArgumentException>(() => new GradeScale(JobFamily.Administrative, []));
    }
}
