namespace EduTrack.Services;

/// <summary>
/// Per-circuit UI/session state. Academic records remain in the shared EduTrackState.
/// Email lookup is only a demo identification flow, not secure authentication.
/// </summary>
public class EduTrackSession
{
    private readonly EduTrackState _state;
    private string _activeRole = "Student";

    public EduTrackSession(EduTrackState state)
    {
        _state = state;
    }

    public string ActiveRole
    {
        get => _activeRole;
        set
        {
            if (!string.Equals(_activeRole, value, StringComparison.Ordinal))
            {
                _activeRole = value;
                CurrentStudentId = null;
            }
        }
    }

    public int? CurrentStudentId { get; private set; }

    public bool TryIdentifyStudent(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var matches = _state.Students
            .Where(student =>
                student.Active &&
                string.Equals(student.Email.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();

        // Refuse ambiguous duplicate emails instead of opening the wrong student record.
        if (matches.Count != 1)
            return false;

        CurrentStudentId = matches[0].Id;
        return true;
    }

    public void ClearStudentSession()
    {
        CurrentStudentId = null;
    }
}
