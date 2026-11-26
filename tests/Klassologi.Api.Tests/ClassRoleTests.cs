using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Tests;

public class ClassRoleTests
{
    [Theory]
    [InlineData(ClassRole.Student, "student")]
    [InlineData(ClassRole.StudentRep, "student_rep")]
    [InlineData(ClassRole.Teacher, "teacher")]
    [InlineData(ClassRole.Admin, "admin")]
    public void ToDbValue_MatchesSchemaValues(ClassRole role, string expected) => Assert.Equal(expected, role.ToDbValue());

    [Theory]
    [InlineData("student", ClassRole.Student)]
    [InlineData("student_rep", ClassRole.StudentRep)]
    [InlineData("teacher", ClassRole.Teacher)]
    [InlineData("admin", ClassRole.Admin)]
    public void TryParse_KnownValues(string value, ClassRole expected)
        => Assert.True(ClassRoleExtensions.TryParse(value, out var role) && role == expected);

    [Theory]
    [InlineData("STUDENT")]
    [InlineData("student ")]
    [InlineData("moderator")]
    [InlineData("")]
    public void TryParse_UnknownValues_False(string value)
        => Assert.False(ClassRoleExtensions.TryParse(value, out _));

    [Theory]
    [InlineData(ClassRole.Student)]
    [InlineData(ClassRole.StudentRep)]
    [InlineData(ClassRole.Teacher)]
    [InlineData(ClassRole.Admin)]
    public void RoundTrip(ClassRole role)
        => Assert.True(ClassRoleExtensions.TryParse(role.ToDbValue(), out var parsed) && parsed == role);
}