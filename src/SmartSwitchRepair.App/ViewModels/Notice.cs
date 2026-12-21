namespace SmartSwitchRepair.App.ViewModels;

/// <summary>A result shown to the user.</summary>
public sealed record Notice(NoticeKind Kind, string Title, string Text)
{
    public bool IsGood => Kind == NoticeKind.Good;

    public bool IsProblem => Kind == NoticeKind.Problem;
}
