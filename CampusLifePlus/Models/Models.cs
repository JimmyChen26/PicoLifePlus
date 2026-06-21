namespace CampusLifePlus.Models;

public sealed class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AppSession
{
    public User CurrentUser { get; set; } = new();
    public string CurrentMode { get; set; } = "";
    public int SelectedTargetUserId { get; set; }
    public int? SelectedFamilyId { get; set; }
    public string DataScope { get; set; } = "全部可見資料";
}

public sealed class Family { public int FamilyId { get; set; } public string FamilyName { get; set; } = ""; }
public sealed class FamilyMember { public int FamilyMemberId { get; set; } public int FamilyId { get; set; } public int UserId { get; set; } public string MemberRole { get; set; } = ""; }
public sealed class Expense { public int ExpenseId { get; set; } public int UserId { get; set; } public int? FamilyId { get; set; } public string Scope { get; set; } = ""; public DateTime Date { get; set; } public string Type { get; set; } = ""; public string Category { get; set; } = ""; public int Amount { get; set; } public string Note { get; set; } = ""; }
public sealed class Budget { public int BudgetId { get; set; } public int? UserId { get; set; } public int? FamilyId { get; set; } public string Scope { get; set; } = ""; public string Month { get; set; } = ""; public int TotalBudget { get; set; } }
public sealed class TodoItem { public int TodoId { get; set; } public int UserId { get; set; } public int? FamilyId { get; set; } public string Scope { get; set; } = ""; public string Title { get; set; } = ""; public DateTime StartDate { get; set; } public DateTime DueDate { get; set; } public string Priority { get; set; } = ""; public string Status { get; set; } = ""; public int EstimatedCost { get; set; } public string Note { get; set; } = ""; }
public sealed class Course { public int CourseId { get; set; } public int UserId { get; set; } public string CourseName { get; set; } = ""; public string Teacher { get; set; } = ""; public string Classroom { get; set; } = ""; public string Weekday { get; set; } = ""; public string StartTime { get; set; } = ""; public string EndTime { get; set; } = ""; }
public sealed class CalendarEvent { public int EventId { get; set; } public int? UserId { get; set; } public int? FamilyId { get; set; } public string Scope { get; set; } = ""; public string Title { get; set; } = ""; public string EventType { get; set; } = ""; public DateTime StartDateTime { get; set; } public DateTime EndDateTime { get; set; } }
public sealed class Achievement { public int AchievementId { get; set; } public int UserId { get; set; } public string Name { get; set; } = ""; public bool IsUnlocked { get; set; } }
public sealed class RewardLog { public int RewardId { get; set; } public int UserId { get; set; } public string ActionType { get; set; } = ""; public int Points { get; set; } public string Message { get; set; } = ""; }
public sealed class ParentMessage { public int MessageId { get; set; } public int ParentUserId { get; set; } public int StudentUserId { get; set; } public string Title { get; set; } = ""; public string Content { get; set; } = ""; }
public sealed class Announcement { public int AnnouncementId { get; set; } public int AdminUserId { get; set; } public string Title { get; set; } = ""; public string Content { get; set; } = ""; }
public sealed class AuditLog { public int LogId { get; set; } public int UserId { get; set; } public string ActionType { get; set; } = ""; public string Description { get; set; } = ""; }
public sealed class ParentRule { public int RuleId { get; set; } public int ParentUserId { get; set; } public int StudentUserId { get; set; } public string RuleType { get; set; } = ""; }
