using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Tests;

/// <summary>
/// Behörighetsreglerna (arbetsantagandena A2/A3, Q5/Q10) är kärnan i MVP:s säkerhetsmodell
/// och testas isolerat enligt Technology.md: "Roller, behörighetsregler … enhetstestbara".
/// </summary>
public class RoleRulesTests
{
    [Theory]
    [InlineData(ClassRole.Student)]
    [InlineData(ClassRole.StudentRep)]
    [InlineData(ClassRole.Teacher)]
    [InlineData(ClassRole.Admin)]
    public void CanCreateClass_ArbitraryRole_True(ClassRole role) => Assert.True(RoleRules.CanCreateClass(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanInvite_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanInvite(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanAssignRole_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanAssignRole(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanRemoveMember_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanRemoveMember(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanUpdateName_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanUpdateName(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanDeleteClass_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanDeleteClass(role));

    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanModerate_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanModerate(role));

    // UC-08, antagande A3 (Q10): bara lärare och administratör publicerar på anslagstavlan.
    [Theory]
    [InlineData(ClassRole.Teacher, true)]
    [InlineData(ClassRole.Admin, true)]
    [InlineData(ClassRole.Student, false)]
    [InlineData(ClassRole.StudentRep, false)]
    public void CanPublishPost_OnlyStaff(ClassRole role, bool expected) => Assert.Equal(expected, RoleRules.CanPublishPost(role));

    // UC-11, antagande A3 (Q10): alla klassmedlemmar kommenterar och reagerar.
    [Theory]
    [InlineData(ClassRole.Student)]
    [InlineData(ClassRole.StudentRep)]
    [InlineData(ClassRole.Teacher)]
    [InlineData(ClassRole.Admin)]
    public void CanComment_AnyRole_True(ClassRole role) => Assert.True(RoleRules.CanComment(role));
}