namespace Klassologi.Api.Features.Classes;

/// <summary>
/// Klassroller. Arbetsantagande A2 (Q5), ej beslutat: fyra roller där lärare och
/// administratör har samma klassnivåbehörigheter. Vilka extra behörigheter en
/// elevrepresentant har är inte beslutat.
/// </summary>
public enum ClassRole
{
    Student,
    StudentRep,
    Teacher,
    Admin
}

public static class ClassRoleExtensions
{
    /// <summary>Konverterar till det värde som lagras i databasen.</summary>
    public static string ToDbValue(this ClassRole role) => role switch
    {
        ClassRole.Student => "student",
        ClassRole.StudentRep => "student_rep",
        ClassRole.Teacher => "teacher",
        ClassRole.Admin => "admin",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Okänd roll.")
    };

    /// <summary>Läser in ett lagrat rollvärde.</summary>
    public static bool TryParse(string value, out ClassRole role)
    {
        switch (value)
        {
            case "student": role = ClassRole.Student; return true;
            case "student_rep": role = ClassRole.StudentRep; return true;
            case "teacher": role = ClassRole.Teacher; return true;
            case "admin": role = ClassRole.Admin; return true;
            default: role = default; return false;
        }
    }
}

/// <summary>
/// Affärsregler för klassroller, samlade på ett ställe och enhetstestbara (Technology.md).
/// Bygger på arbetsantagandena A2 (Q5) och A3 (Q10), ej beslutade krav.
/// </summary>
public static class RoleRules
{
    // UC-01: Skapa klass. Antagande (A1): all inloggad användare får skapa klass
    // och blir dess administratör.
    public static bool CanCreateClass(ClassRole _) => true;

    // UC-02: Hantera inbjudningar.
    public static bool CanInvite(ClassRole role) => IsStaff(role);

    // UC-03: Tilldela och ändra roller, ta bort medlemmar.
    public static bool CanAssignRole(ClassRole role) => IsStaff(role);
    public static bool CanRemoveMember(ClassRole role) => IsStaff(role);

    // UC-04: Ändra klassens grunddata.
    public static bool CanUpdateName(ClassRole role) => IsStaff(role);

    // UC-05: Ta bort klass.
    public static bool CanDeleteClass(ClassRole role) => IsStaff(role);

    // UC-12: Moderera inlägg och kommentarer.
    public static bool CanModerate(ClassRole role) => IsStaff(role);

    // UC-08: Publicera inlägg på anslagstavlan. Antagande A3 (Q10): bara lärare och administratör.
    public static bool CanPublishPost(ClassRole role) => IsStaff(role);

    // UC-11: Kommentera och reagera. Antagande A3 (Q10): alla klassmedlemmar.
    public static bool CanComment(ClassRole role) => true;

    private static bool IsStaff(ClassRole role) => role is ClassRole.Teacher or ClassRole.Admin;
}