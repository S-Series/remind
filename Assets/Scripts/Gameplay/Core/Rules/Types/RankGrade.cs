public enum RankGrade
{
    D = 0,
    C = 1,
    B = 2,
    A = 3,
    S = 4,
    // Existing save IDs are stable, not sorted by grade.
    APlus = 5,
    AA = 6,
    AAPlus = 7,
    SPlus = 8,
    SS = 9,
    SSPlus = 10,
    SSS = 11,
    SSSPlus = 12,
}

public static class RankGradeExtensions
{
    public static string ToLabel(this RankGrade grade) => grade.ToString().Replace("Plus", "+");
}
