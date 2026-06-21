using System.Data;
using CampusLifePlus.Data;
using CampusLifePlus.Models;

namespace CampusLifePlus.Services;

public static class AuthService
{
    public static User? Login(string username, string password, string role, out string error)
    {
        error = "";
        var table = DatabaseHelper.ExecuteQuery("SELECT * FROM Users WHERE Username=@u AND PasswordHash=@p AND Role=@r", DatabaseHelper.P("@u", username.Trim(), "@p", DatabaseHelper.Sha256(password), "@r", role));
        if (table.Rows.Count == 0) { AuditLogService.Log(0, "LoginFailed", $"登入失敗：{username}/{role}"); error = "帳號、密碼或角色不正確。"; return null; }
        var row = table.Rows[0];
        if (Convert.ToInt32(row["IsActive"]) == 0) { error = "此帳號已停用。"; return null; }
        var user = RowToUser(row);
        RewardService.UpdateLoginStreak(user.UserId);
        AuditLogService.Log(user.UserId, "Login", "登入成功");
        return user;
    }

    public static bool Register(string username, string password, string role, out string message)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) { message = "帳號與密碼不可空白。"; return false; }
        if (role == "Admin") { message = "Admin 不可由一般註冊建立。"; return false; }
        if (Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Username=@u", DatabaseHelper.P("@u", username))) > 0) { message = "帳號已存在。"; return false; }
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        DatabaseHelper.ExecuteNonQuery("INSERT INTO Users(Username,PasswordHash,Role,IsActive,CreatedAt) VALUES(@u,@p,@r,1,@n)", DatabaseHelper.P("@u", username, "@p", DatabaseHelper.Sha256(password), "@r", role, "@n", now));
        var id = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT UserId FROM Users WHERE Username=@u", DatabaseHelper.P("@u", username)));
        DatabaseHelper.ExecuteNonQuery("INSERT INTO UserStats(UserId) VALUES(@u)", DatabaseHelper.P("@u", id));
        AchievementService.CreateDefaults(id);
        message = "註冊成功，請回登入畫面登入。";
        return true;
    }

    private static User RowToUser(DataRow row) => new() { UserId = Convert.ToInt32(row["UserId"]), Username = row["Username"].ToString()!, Role = row["Role"].ToString()!, IsActive = Convert.ToInt32(row["IsActive"]) == 1 };
}

public static class AuditLogService
{
    public static void Log(int userId, string action, string description) => DatabaseHelper.ExecuteNonQuery("INSERT INTO AuditLogs(UserId,ActionType,Description,CreatedAt) VALUES(@u,@a,@d,@n)", DatabaseHelper.P("@u", userId, "@a", action, "@d", description, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
}

public static class FamilyService
{
    public static int? GetFamilyId(int userId)
    {
        var value = DatabaseHelper.ExecuteScalar(
            "SELECT FamilyId FROM FamilyMembers WHERE UserId=@u ORDER BY FamilyId DESC LIMIT 1",
            DatabaseHelper.P("@u", userId));

        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    public static DataTable GetLinkedStudents(int parentUserId)
    {
        return DatabaseHelper.ExecuteQuery(
            "SELECT u.UserId, u.Username " +
            "FROM ParentStudentLinks l " +
            "JOIN Users u ON u.UserId=l.StudentUserId " +
            "WHERE l.ParentUserId=@p AND l.Status='Approved' AND u.Role='Student' AND u.IsActive=1 " +
            "ORDER BY u.Username",
            DatabaseHelper.P("@p", parentUserId));
    }

    public static bool HasApprovedFamilyLink(int studentUserId)
    {
        return Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM ParentStudentLinks WHERE StudentUserId=@s AND Status='Approved'",
            DatabaseHelper.P("@s", studentUserId))) > 0;
    }

    public static int EnsureFamilyForUser(int userId, string familyNamePrefix = "")
    {
        var familyId = GetFamilyId(userId);
        if (familyId != null) return familyId.Value;

        var username = Convert.ToString(DatabaseHelper.ExecuteScalar(
            "SELECT Username FROM Users WHERE UserId=@u",
            DatabaseHelper.P("@u", userId))) ?? "使用者";

        var familyName = string.IsNullOrWhiteSpace(familyNamePrefix)
            ? $"{username} 的家庭"
            : familyNamePrefix.Trim();

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Families(FamilyName, CreatedAt) VALUES(@name, @n)",
            DatabaseHelper.P("@name", familyName, "@n", now));

        var newFamilyId = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT FamilyId FROM Families WHERE FamilyName=@name ORDER BY FamilyId DESC LIMIT 1",
            DatabaseHelper.P("@name", familyName)));

        EnsureFamilyMember(newFamilyId, userId, "Parent");
        return newFamilyId;
    }

    public static void EnsureFamilyMember(int familyId, int userId, string memberRole)
    {
        var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM FamilyMembers WHERE FamilyId=@f AND UserId=@u",
            DatabaseHelper.P("@f", familyId, "@u", userId)));

        if (exists > 0)
        {
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE FamilyMembers SET MemberRole=@r WHERE FamilyId=@f AND UserId=@u",
                DatabaseHelper.P("@f", familyId, "@u", userId, "@r", memberRole));
            return;
        }

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO FamilyMembers(FamilyId, UserId, MemberRole, CreatedAt) VALUES(@f, @u, @r, @n)",
            DatabaseHelper.P(
                "@f", familyId,
                "@u", userId,
                "@r", memberRole,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    public static DataTable GetFamilyMembers(int userId)
    {
        var familyId = GetFamilyId(userId);
        if (familyId == null)
        {
            return EmptyRelationshipTable();
        }

        return DatabaseHelper.ExecuteQuery(
            "SELECT fm.UserId, u.Username, u.Role, fm.MemberRole, fm.FamilyId " +
            "FROM FamilyMembers fm " +
            "JOIN Users u ON u.UserId=fm.UserId " +
            "WHERE fm.FamilyId=@f AND u.IsActive=1 " +
            "ORDER BY CASE fm.MemberRole WHEN 'Parent' THEN 1 WHEN 'Spouse' THEN 2 WHEN 'Student' THEN 3 WHEN 'Child' THEN 3 WHEN 'AdultChild' THEN 4 ELSE 9 END, u.Username",
            DatabaseHelper.P("@f", familyId));
    }

    public static string AddChildToFamily(int parentUserId, string studentUsername)
    {
        EnsureRelationshipTables();

        if (string.IsNullOrWhiteSpace(studentUsername))
        {
            return "請輸入學生帳號。";
        }

        var student = FindActiveUser(studentUsername, "Student");
        if (student == null)
        {
            return $"找不到學生帳號「{studentUsername.Trim()}」。請確認對方已註冊，且角色是 Student。";
        }

        if (student.Value == parentUserId)
        {
            return "不能把自己新增為孩子。";
        }

        var familyId = EnsureFamilyForUser(parentUserId);
        EnsureFamilyMember(familyId, parentUserId, "Parent");
        EnsureFamilyMember(familyId, student.Value, "Student");
        UpsertFamilyRelation(parentUserId, student.Value, "ParentChild");
        SyncParentStudentLinks(familyId);

        return $"已新增孩子「{studentUsername.Trim()}」到家庭，家庭中的家長都可以查看這位學生。";
    }

    public static string AddSpouseToFamily(int userId, string spouseUsername)
    {
        EnsureRelationshipTables();

        if (string.IsNullOrWhiteSpace(spouseUsername))
        {
            return "請輸入配偶或共同家長帳號。";
        }

        var spouse = FindActiveUser(spouseUsername, "Parent");
        if (spouse == null)
        {
            return $"找不到家長帳號「{spouseUsername.Trim()}」。請確認對方已註冊，且角色是 Parent。";
        }

        if (spouse.Value == userId)
        {
            return "不能把自己新增為配偶或共同家長。";
        }

        var familyId = EnsureFamilyForUser(userId);
        EnsureFamilyMember(familyId, userId, "Parent");
        EnsureFamilyMember(familyId, spouse.Value, "Parent");
        UpsertFamilyRelation(userId, spouse.Value, "Spouse");
        SyncParentStudentLinks(familyId);

        return $"已新增「{spouseUsername.Trim()}」為配偶 / 共同家長。";
    }

    public static string RemoveMember(int currentUserId, int targetUserId)
    {
        EnsureRelationshipTables();

        if (currentUserId == targetUserId)
        {
            return "不能在這裡解除自己。";
        }

        var familyId = GetFamilyId(currentUserId);
        if (familyId == null)
        {
            return "目前沒有家庭可以解除關係。";
        }

        DatabaseHelper.ExecuteNonQuery(
            "DELETE FROM FamilyMembers WHERE FamilyId=@f AND UserId=@u",
            DatabaseHelper.P("@f", familyId, "@u", targetUserId));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE FamilyRelations SET Status='Removed' " +
            "WHERE Status='Active' AND ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a))",
            DatabaseHelper.P("@a", currentUserId, "@b", targetUserId));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE ParentStudentLinks SET Status='Removed' " +
            "WHERE (ParentUserId=@a AND StudentUserId=@b) OR (ParentUserId=@b AND StudentUserId=@a)",
            DatabaseHelper.P("@a", currentUserId, "@b", targetUserId));

        SyncParentStudentLinks(familyId.Value);
        return "已解除選取的家庭關係。";
    }

    public static void SyncParentStudentLinks(int familyId)
    {
        var parents = DatabaseHelper.ExecuteQuery(
            "SELECT fm.UserId FROM FamilyMembers fm JOIN Users u ON u.UserId=fm.UserId " +
            "WHERE fm.FamilyId=@f AND u.Role='Parent' AND fm.MemberRole IN ('Parent','Spouse')",
            DatabaseHelper.P("@f", familyId));

        var students = DatabaseHelper.ExecuteQuery(
            "SELECT fm.UserId FROM FamilyMembers fm JOIN Users u ON u.UserId=fm.UserId " +
            "WHERE fm.FamilyId=@f AND u.Role='Student' AND fm.MemberRole IN ('Student','Child')",
            DatabaseHelper.P("@f", familyId));

        foreach (DataRow pRow in parents.Rows)
        {
            var parentId = Convert.ToInt32(pRow["UserId"]);

            foreach (DataRow sRow in students.Rows)
            {
                var studentId = Convert.ToInt32(sRow["UserId"]);

                var existing = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM ParentStudentLinks WHERE ParentUserId=@p AND StudentUserId=@s",
                    DatabaseHelper.P("@p", parentId, "@s", studentId)));

                if (existing > 0)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "UPDATE ParentStudentLinks SET Status='Approved' WHERE ParentUserId=@p AND StudentUserId=@s",
                        DatabaseHelper.P("@p", parentId, "@s", studentId));
                }
                else
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "INSERT INTO ParentStudentLinks(ParentUserId, StudentUserId, Status, CreatedAt) VALUES(@p, @s, 'Approved', @n)",
                        DatabaseHelper.P("@p", parentId, "@s", studentId, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
                }
            }
        }
    }

    public static void EnsureRelationshipTables()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS FamilyRelations (" +
            "RelationId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "UserId1 INTEGER NOT NULL, " +
            "UserId2 INTEGER NOT NULL, " +
            "RelationType TEXT NOT NULL, " +
            "Status TEXT NOT NULL DEFAULT 'Active', " +
            "CreatedAt TEXT NOT NULL, " +
            "UpdatedAt TEXT NULL)");
    }

    private static void UpsertFamilyRelation(int userId1, int userId2, string relationType)
    {
        var existing = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM FamilyRelations " +
            "WHERE ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a)) AND RelationType=@type",
            DatabaseHelper.P("@a", userId1, "@b", userId2, "@type", relationType)));

        if (existing > 0)
        {
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE FamilyRelations SET Status='Active', UpdatedAt=@n " +
                "WHERE ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a)) AND RelationType=@type",
                DatabaseHelper.P("@a", userId1, "@b", userId2, "@type", relationType, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            return;
        }

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO FamilyRelations(UserId1, UserId2, RelationType, Status, CreatedAt) VALUES(@a, @b, @type, 'Active', @n)",
            DatabaseHelper.P("@a", userId1, "@b", userId2, "@type", relationType, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static int? FindActiveUser(string username, string role)
    {
        var value = DatabaseHelper.ExecuteScalar(
            "SELECT UserId FROM Users WHERE Username=@u AND Role=@r AND IsActive=1 LIMIT 1",
            DatabaseHelper.P("@u", username.Trim(), "@r", role));

        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    private static DataTable EmptyRelationshipTable()
    {
        var table = new DataTable();
        table.Columns.Add("UserId", typeof(int));
        table.Columns.Add("Username", typeof(string));
        table.Columns.Add("Role", typeof(string));
        table.Columns.Add("MemberRole", typeof(string));
        table.Columns.Add("FamilyId", typeof(int));
        return table;
    }
}

public static class PartnerService
{
    public static void EnsurePartnerTables()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS PartnerLinks (" +
            "PartnerLinkId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "UserId1 INTEGER NOT NULL, " +
            "UserId2 INTEGER NOT NULL, " +
            "CoupleFamilyId INTEGER NOT NULL, " +
            "Status TEXT NOT NULL DEFAULT 'Active', " +
            "CreatedAt TEXT NOT NULL, " +
            "UpdatedAt TEXT NULL)");
    }

    public static bool HasActivePartner(int userId) => GetPartnerSpaceId(userId) != null;

    public static int? GetPartnerSpaceId(int userId)
    {
        EnsurePartnerTables();

        var value = DatabaseHelper.ExecuteScalar(
            "SELECT CoupleFamilyId FROM PartnerLinks " +
            "WHERE Status='Active' AND (UserId1=@u OR UserId2=@u) " +
            "ORDER BY PartnerLinkId DESC LIMIT 1",
            DatabaseHelper.P("@u", userId));

        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    public static int? GetPartnerUserId(int userId)
    {
        EnsurePartnerTables();

        var value = DatabaseHelper.ExecuteScalar(
            "SELECT CASE WHEN UserId1=@u THEN UserId2 ELSE UserId1 END AS PartnerUserId " +
            "FROM PartnerLinks WHERE Status='Active' AND (UserId1=@u OR UserId2=@u) " +
            "ORDER BY PartnerLinkId DESC LIMIT 1",
            DatabaseHelper.P("@u", userId));

        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    public static DataTable GetPartners(int userId)
    {
        EnsurePartnerTables();

        return DatabaseHelper.ExecuteQuery(
            "SELECT u.UserId, u.Username, u.Role, l.CoupleFamilyId, l.CreatedAt " +
            "FROM PartnerLinks l " +
            "JOIN Users u ON u.UserId = CASE WHEN l.UserId1=@u THEN l.UserId2 ELSE l.UserId1 END " +
            "WHERE l.Status='Active' AND (l.UserId1=@u OR l.UserId2=@u) AND u.IsActive=1 " +
            "ORDER BY l.PartnerLinkId DESC",
            DatabaseHelper.P("@u", userId));
    }

    public static string AddPartner(int userId, string partnerUsername)
    {
        EnsurePartnerTables();

        if (string.IsNullOrWhiteSpace(partnerUsername))
        {
            return "請輸入伴侶帳號。";
        }

        var partner = DatabaseHelper.ExecuteQuery(
            "SELECT UserId, Username FROM Users WHERE Username=@u AND IsActive=1 AND Role IN ('Student','Parent') LIMIT 1",
            DatabaseHelper.P("@u", partnerUsername.Trim()));

        if (partner.Rows.Count == 0)
        {
            return $"找不到帳號「{partnerUsername.Trim()}」。伴侶必須是已啟用的 Student 或 Parent。";
        }

        var partnerId = Convert.ToInt32(partner.Rows[0]["UserId"]);
        if (partnerId == userId)
        {
            return "不能把自己新增為伴侶。";
        }

        var existing = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM PartnerLinks " +
            "WHERE Status='Active' AND ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a))",
            DatabaseHelper.P("@a", userId, "@b", partnerId)));

        if (existing > 0)
        {
            return $"你已經和「{partnerUsername.Trim()}」建立伴侶關係。";
        }

        var username = Convert.ToString(DatabaseHelper.ExecuteScalar(
            "SELECT Username FROM Users WHERE UserId=@u",
            DatabaseHelper.P("@u", userId))) ?? "使用者";

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var coupleName = $"{username} 與 {partnerUsername.Trim()} 的伴侶空間";

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Families(FamilyName, CreatedAt) VALUES(@name, @n)",
            DatabaseHelper.P("@name", coupleName, "@n", now));

        var coupleFamilyId = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT FamilyId FROM Families WHERE FamilyName=@name ORDER BY FamilyId DESC LIMIT 1",
            DatabaseHelper.P("@name", coupleName)));

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO PartnerLinks(UserId1, UserId2, CoupleFamilyId, Status, CreatedAt) VALUES(@a, @b, @f, 'Active', @n)",
            DatabaseHelper.P("@a", userId, "@b", partnerId, "@f", coupleFamilyId, "@n", now));

        return $"已新增「{partnerUsername.Trim()}」為伴侶。雙方都可以使用伴侶模式。";
    }

    public static string RemovePartner(int userId, int partnerUserId)
    {
        EnsurePartnerTables();

        var affected = DatabaseHelper.ExecuteNonQuery(
            "UPDATE PartnerLinks SET Status='Removed', UpdatedAt=@n " +
            "WHERE Status='Active' AND ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a))",
            DatabaseHelper.P("@a", userId, "@b", partnerUserId, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        return affected > 0 ? "已解除伴侶關係。" : "找不到可解除的伴侶關係。";
    }
}

public static class RelationshipService
{
    public static string AddRelation(int currentUserId, string relationType, string username)
    {
        return relationType switch
        {
            "Child" or "Student" or "ParentChild" => FamilyService.AddChildToFamily(currentUserId, username),
            "Spouse" or "Parent" => FamilyService.AddSpouseToFamily(currentUserId, username),
            "Partner" or "Couple" => PartnerService.AddPartner(currentUserId, username),
            _ => "未知的關係類型。"
        };
    }

    public static DataTable GetRelationshipOverview(int userId)
    {
        var table = new DataTable();
        table.Columns.Add("UserId", typeof(int));
        table.Columns.Add("Username", typeof(string));
        table.Columns.Add("Role", typeof(string));
        table.Columns.Add("Relation", typeof(string));
        table.Columns.Add("ScopeId", typeof(int));

        foreach (DataRow row in FamilyService.GetFamilyMembers(userId).Rows)
        {
            var otherUserId = Convert.ToInt32(row["UserId"]);
            if (otherUserId == userId) continue;

            var newRow = table.NewRow();
            newRow["UserId"] = otherUserId;
            newRow["Username"] = Convert.ToString(row["Username"]) ?? "";
            newRow["Role"] = Convert.ToString(row["Role"]) ?? "";
            newRow["Relation"] = Convert.ToString(row["MemberRole"]) ?? "Family";
            newRow["ScopeId"] = row["FamilyId"];
            table.Rows.Add(newRow);
        }

        foreach (DataRow row in PartnerService.GetPartners(userId).Rows)
        {
            var newRow = table.NewRow();
            newRow["UserId"] = Convert.ToInt32(row["UserId"]);
            newRow["Username"] = Convert.ToString(row["Username"]) ?? "";
            newRow["Role"] = Convert.ToString(row["Role"]) ?? "";
            newRow["Relation"] = "Partner";
            newRow["ScopeId"] = row["CoupleFamilyId"];
            table.Rows.Add(newRow);
        }

        return table;
    }

    public static string RemoveRelation(int currentUserId, int targetUserId, string relation)
    {
        if (string.Equals(relation, "Partner", StringComparison.OrdinalIgnoreCase))
        {
            return PartnerService.RemovePartner(currentUserId, targetUserId);
        }

        return FamilyService.RemoveMember(currentUserId, targetUserId);
    }

    public static string ConvertStudentToParent(int userId)
    {
        var role = Convert.ToString(DatabaseHelper.ExecuteScalar(
            "SELECT Role FROM Users WHERE UserId=@u",
            DatabaseHelper.P("@u", userId))) ?? "";

        if (!string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase))
        {
            return "目前帳號不是 Student，不需要轉換。";
        }

        FamilyService.EnsureRelationshipTables();

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Users SET Role='Parent' WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE FamilyMembers SET MemberRole='AdultChild' WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE ParentStudentLinks SET Status='AdultChild' WHERE StudentUserId=@u",
            DatabaseHelper.P("@u", userId));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE FamilyRelations SET RelationType='ParentAdultChild', UpdatedAt=@n " +
            "WHERE RelationType='ParentChild' AND (UserId1=@u OR UserId2=@u)",
            DatabaseHelper.P("@u", userId, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        AuditLogService.Log(userId, "ConvertStudentToParent", "學生帳號轉成家長帳號");
        return "已將帳號角色由 Student 轉成 Parent。原本的親子關係會保留為成年子女關係，父母不能再用查看學生模式查看你的私人資料。";
    }
}

public static class QueryService
{
    public static (int userId, int? familyId, string scope, bool readOnly) Resolve(AppSession session)
    {
        var mode = session.CurrentMode ?? "";
        var dataScope = session.DataScope ?? "";

        if (mode == "ParentViewStudentMode" || dataScope == "只看學生")
        {
            return (session.SelectedTargetUserId, session.SelectedFamilyId, "Personal", true);
        }

        if (mode == "FamilyIntegratedMode" || dataScope == "家庭整合" || dataScope == "只看家庭")
        {
            var familyId = session.SelectedFamilyId ?? FamilyService.GetFamilyId(session.CurrentUser.UserId);
            session.SelectedFamilyId = familyId;
            return (session.CurrentUser.UserId, familyId, "Family", false);
        }

        if (mode == "PartnerMode" || dataScope == "伴侶共享")
        {
            var coupleId = PartnerService.GetPartnerSpaceId(session.CurrentUser.UserId);
            return (session.CurrentUser.UserId, coupleId, "Couple", false);
        }

        return (session.CurrentUser.UserId, null, "Personal", false);
    }

    public static bool CanEdit(AppSession session) => !Resolve(session).readOnly;

    public static string ReadOnlyMessage => "目前模式是唯讀，不能修改個人私人資料。";

    public static string BuildScopeWhere((int userId, int? familyId, string scope, bool readOnly) resolved)
    {
        return resolved.scope is "Family" or "Couple"
            ? "FamilyId=@f AND Scope=@scope"
            : "UserId=@u AND Scope='Personal'";
    }

    public static Dictionary<string, object?> BuildScopeParameters((int userId, int? familyId, string scope, bool readOnly) resolved)
    {
        return DatabaseHelper.P("@u", resolved.userId, "@f", resolved.familyId, "@scope", resolved.scope);
    }

    public static void EnsureSharedScopeAvailable((int userId, int? familyId, string scope, bool readOnly) resolved)
    {
        if ((resolved.scope == "Family" || resolved.scope == "Couple") && resolved.familyId == null)
        {
            var name = resolved.scope == "Family" ? "家庭" : "伴侶";
            throw new InvalidOperationException($"目前沒有{name}綁定，不能使用{name}共享資料。");
        }
    }
}

public static class ExpenseService
{
    public static readonly string[] Categories = ["餐飲", "交通", "娛樂", "學習", "住宿", "生活用品", "醫療", "家庭", "孩子教育", "其他", "生活費", "打工", "獎學金", "薪水", "零用錢"];

    public static DataTable GetExpenses(AppSession s, string month = "", string category = "", string keyword = "")
    {
        var r = QueryService.Resolve(s);
        var where = QueryService.BuildScopeWhere(r);
        var p = QueryService.BuildScopeParameters(r);

        if (!string.IsNullOrWhiteSpace(month))
        {
            where += " AND substr(Date,1,7)=@m";
            p["@m"] = month;
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "全部")
        {
            where += " AND Category=@c";
            p["@c"] = category;
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            where += " AND IFNULL(Note,'') LIKE @k";
            p["@k"] = "%" + keyword + "%";
        }

        return DatabaseHelper.ExecuteQuery(
            $"SELECT ExpenseId AS 編號, Date AS 日期, Type AS 類型, Category AS 分類, Amount AS 金額, Scope AS 範圍, Note AS 備註 " +
            $"FROM Expenses WHERE {where} ORDER BY Date DESC, ExpenseId DESC",
            p);
    }

    public static DataTable GetMonthlyCategorySummary(AppSession s, string month)
    {
        var r = QueryService.Resolve(s);
        var where = QueryService.BuildScopeWhere(r);
        var p = QueryService.BuildScopeParameters(r);
        p["@m"] = month;

        return DatabaseHelper.ExecuteQuery(
            $"SELECT Category, SUM(Amount) Total FROM Expenses " +
            $"WHERE {where} AND Type='Expense' AND substr(Date,1,7)=@m " +
            $"GROUP BY Category ORDER BY Total DESC",
            p);
    }

    public static void Add(AppSession s, DateTime date, string type, string category, int amount, string note)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        var r = QueryService.Resolve(s);
        QueryService.EnsureSharedScopeAvailable(r);

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Expenses(UserId,FamilyId,Scope,Date,Type,Category,Amount,Note,CreatedAt) " +
            "VALUES(@u,@f,@s,@d,@t,@c,@a,@note,@n)",
            DatabaseHelper.P(
                "@u", r.userId,
                "@f", r.familyId,
                "@s", r.scope,
                "@d", date.ToString("yyyy-MM-dd"),
                "@t", type,
                "@c", category,
                "@a", amount,
                "@note", note,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        RewardService.AddPoints(s.CurrentUser.UserId, type == "Expense" ? "新增記帳" : "新增收入", r.scope == "Personal" ? 5 : 8, RewardService.GetRandomEncouragement(r.scope));
        RewardService.UpdateAccountingStreak(s.CurrentUser.UserId);
        AchievementService.CheckAchievements(s.CurrentUser.UserId);
        AuditLogService.Log(s.CurrentUser.UserId, "ExpenseAdd", $"{r.scope} {category} {amount}");
    }

    public static void Update(int id, DateTime date, string type, string category, int amount, string note)
    {
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Expenses SET Date=@d,Type=@t,Category=@c,Amount=@a,Note=@n WHERE ExpenseId=@id",
            DatabaseHelper.P("@d", date.ToString("yyyy-MM-dd"), "@t", type, "@c", category, "@a", amount, "@n", note, "@id", id));
    }

    public static void Delete(int id)
    {
        DatabaseHelper.ExecuteNonQuery("DELETE FROM Expenses WHERE ExpenseId=@id", DatabaseHelper.P("@id", id));
    }
}

public static class TodoService
{
    public static DataTable GetTodos(AppSession s)
    {
        var where = BuildTodoWhere(s, out var parameters);

        return DatabaseHelper.ExecuteQuery(
            $"SELECT TodoId AS 編號, Title AS 標題, StartDate AS 開始日, DueDate AS 到期日, Priority AS 優先, Status AS 狀態, EstimatedCost AS 預估費用, Note AS 備註 " +
            $"FROM Todos WHERE {where} ORDER BY DueDate",
            parameters);
    }

    // 待辦和甘特圖共用這個查詢條件。
    // Personal：只看自己的個人待辦，讓新帳號一開始保持空白。
    // Family：只看加入家庭後建立的家庭待辦。
    // Couple：只看建立伴侶關係後建立的伴侶待辦。
    private static string BuildTodoWhere(AppSession s, out Dictionary<string, object?> p)
    {
        var mode = s.CurrentMode ?? "";
        var dataScope = s.DataScope ?? "";

        if (mode == "PartnerMode" || dataScope == "伴侶共享")
        {
            var partnerSpaceId = PartnerService.GetPartnerSpaceId(s.CurrentUser.UserId);
            p = DatabaseHelper.P("@u", s.CurrentUser.UserId, "@f", partnerSpaceId, "@scope", "Couple");

            return "FamilyId=@f AND Scope=@scope " +
                   "AND CreatedAt >= IFNULL((" +
                   "SELECT CreatedAt FROM PartnerLinks " +
                   "WHERE CoupleFamilyId=@f AND Status='Active' AND (UserId1=@u OR UserId2=@u) " +
                   "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59')";
        }

        if (mode == "FamilyIntegratedMode" || dataScope == "家庭整合" || dataScope == "只看家庭")
        {
            var familyId = s.SelectedFamilyId ?? FamilyService.GetFamilyId(s.CurrentUser.UserId);
            p = DatabaseHelper.P("@u", s.CurrentUser.UserId, "@f", familyId, "@scope", "Family");

            return "FamilyId=@f AND Scope=@scope " +
                   "AND CreatedAt >= IFNULL((" +
                   "SELECT CreatedAt FROM FamilyMembers " +
                   "WHERE FamilyId=@f AND UserId=@u " +
                   "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59')";
        }

        if (mode == "ParentViewStudentMode" || dataScope == "只看學生")
        {
            p = DatabaseHelper.P("@u", s.SelectedTargetUserId);
            return "UserId=@u AND Scope='Personal'";
        }

        p = DatabaseHelper.P("@u", s.CurrentUser.UserId);
        return "UserId=@u AND Scope='Personal'";
    }

    public static void Add(AppSession s, string title, DateTime start, DateTime due, string priority, string status, int cost, string note, bool addCalendar)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        var r = QueryService.Resolve(s);
        QueryService.EnsureSharedScopeAvailable(r);

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Todos(UserId,FamilyId,Scope,Title,StartDate,DueDate,Priority,Status,EstimatedCost,Note,CreatedAt) " +
            "VALUES(@u,@f,@scope,@title,@st,@due,@p,@status,@cost,@note,@n)",
            DatabaseHelper.P(
                "@u", r.userId,
                "@f", r.familyId,
                "@scope", r.scope,
                "@title", title,
                "@st", start.ToString("yyyy-MM-dd"),
                "@due", due.ToString("yyyy-MM-dd"),
                "@p", priority,
                "@status", status,
                "@cost", cost,
                "@note", note,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        if (addCalendar)
        {
            CalendarService.Add(s, title, "Todo", start.Date.AddHours(9), due.Date.AddHours(18), r.scope, "由待辦建立");
        }

        RewardService.AddPoints(s.CurrentUser.UserId, "新增待辦", r.scope == "Personal" ? 3 : 8, RewardService.GetRandomEncouragement(r.scope == "Couple" ? "Couple" : r.scope == "Family" ? "Family" : "Todo"));
    }

    public static void Update(int id, string title, DateTime start, DateTime due, string priority, string status, int cost, string note)
    {
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Todos SET Title=@title,StartDate=@st,DueDate=@due,Priority=@p,Status=@status,EstimatedCost=@cost,Note=@note WHERE TodoId=@id",
            DatabaseHelper.P("@title", title, "@st", start.ToString("yyyy-MM-dd"), "@due", due.ToString("yyyy-MM-dd"), "@p", priority, "@status", status, "@cost", cost, "@note", note, "@id", id));
    }

    public static void Complete(AppSession s, int id, DateTime dueDate)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Todos SET Status='已完成',CompletedAt=@n WHERE TodoId=@id",
            DatabaseHelper.P("@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), "@id", id));

        RewardService.AddPoints(s.CurrentUser.UserId, "完成待辦", DateTime.Today <= dueDate.Date ? 15 : 10, RewardService.GetRandomEncouragement("Todo"));
        RewardService.UpdateTodoStreak(s.CurrentUser.UserId);
    }

    public static void Delete(int id)
    {
        DatabaseHelper.ExecuteNonQuery("DELETE FROM Todos WHERE TodoId=@id", DatabaseHelper.P("@id", id));
    }
}

public static class CalendarService
{
    public static DataTable GetEvents(AppSession s)
    {
        var where = BuildCalendarWhere(s, out var p);

        return DatabaseHelper.ExecuteQuery(
            "SELECT EventId AS 編號, substr(StartDateTime,1,10) AS 日期, substr(StartDateTime,12,5) AS 開始, substr(EndDateTime,12,5) AS 結束, " +
            "Title AS 標題, EventType AS 類型, Scope AS 範圍, Description AS 備註 " +
            $"FROM CalendarEvents WHERE {where} ORDER BY 日期, 開始, 編號 DESC",
            p);
    }

    public static void Add(AppSession s, string title, string eventType, DateTime start, DateTime end, string scope, string description)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        var normalizedScope = NormalizeScope(scope);
        var userId = s.CurrentUser.UserId;
        int? familyId = null;

        if (normalizedScope == "Personal")
        {
            userId = QueryService.Resolve(s).userId;
        }
        else if (normalizedScope == "Family")
        {
            familyId = s.SelectedFamilyId ?? FamilyService.GetFamilyId(s.CurrentUser.UserId);
            if (familyId == null) throw new InvalidOperationException("目前沒有家庭綁定，不能新增家庭事件。");
        }
        else if (normalizedScope == "Couple")
        {
            familyId = PartnerService.GetPartnerSpaceId(s.CurrentUser.UserId);
            if (familyId == null) throw new InvalidOperationException("目前沒有伴侶關係，不能新增伴侶事件。");
        }

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO CalendarEvents(UserId,FamilyId,Scope,Title,Description,EventType,StartDateTime,EndDateTime,Color,CreatedAt) " +
            "VALUES(@u,@f,@scope,@title,@d,@type,@st,@en,'#2563eb',@n)",
            DatabaseHelper.P(
                "@u", userId,
                "@f", familyId,
                "@scope", normalizedScope,
                "@title", title,
                "@d", description,
                "@type", normalizedScope == "Family" ? "FamilyEvent" : normalizedScope == "Couple" ? "CoupleEvent" : eventType,
                "@st", start.ToString("yyyy-MM-dd HH:mm:ss"),
                "@en", end.ToString("yyyy-MM-dd HH:mm:ss"),
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        RewardService.AddPoints(s.CurrentUser.UserId, "新增行事曆事件", normalizedScope == "Personal" ? 3 : 8, RewardService.GetRandomEncouragement(normalizedScope));
    }

    public static void Delete(int id)
    {
        DatabaseHelper.ExecuteNonQuery("DELETE FROM CalendarEvents WHERE EventId=@id", DatabaseHelper.P("@id", id));
    }

    private static string BuildCalendarWhere(AppSession s, out Dictionary<string, object?> p)
    {
        var mode = s.CurrentMode ?? "";
        var dataScope = s.DataScope ?? "";

        // 重要設計：
        // 1. 新建立的帳號，個人行事曆 / 課表 / 待辦 / 記帳一開始都應該是空的。
        // 2. 但家庭 / 伴侶共同行事曆仍然要能在加入關係後共同看到。
        // 3. 所以共享事件只顯示「使用者加入家庭 / 建立伴侶關係之後」建立的事件。
        //    這可以避免新帳號一加入家庭就看到舊的 Demo 家庭行程，看起來像新帳號被自動塞資料。

        if (mode == "PartnerMode" || dataScope == "伴侶共享")
        {
            var partnerSpaceId = PartnerService.GetPartnerSpaceId(s.CurrentUser.UserId);
            p = DatabaseHelper.P("@u", s.CurrentUser.UserId, "@f", partnerSpaceId, "@scope", "Couple");

            return "FamilyId=@f AND Scope=@scope " +
                   "AND CreatedAt >= IFNULL((" +
                   "SELECT CreatedAt FROM PartnerLinks " +
                   "WHERE CoupleFamilyId=@f AND Status='Active' AND (UserId1=@u OR UserId2=@u) " +
                   "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59')";
        }

        if (mode == "FamilyIntegratedMode" || dataScope == "家庭整合" || dataScope == "只看家庭")
        {
            var familyId = s.SelectedFamilyId ?? FamilyService.GetFamilyId(s.CurrentUser.UserId);
            p = DatabaseHelper.P("@u", s.CurrentUser.UserId, "@f", familyId, "@scope", "Family");

            return "FamilyId=@f AND Scope=@scope " +
                   "AND CreatedAt >= IFNULL((" +
                   "SELECT CreatedAt FROM FamilyMembers " +
                   "WHERE FamilyId=@f AND UserId=@u " +
                   "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59')";
        }

        if (mode == "ParentViewStudentMode" || dataScope == "只看學生")
        {
            var targetStudentId = s.SelectedTargetUserId;
            var targetFamilyId = s.SelectedFamilyId ?? FamilyService.GetFamilyId(targetStudentId);

            p = DatabaseHelper.P(
                "@u", targetStudentId,
                "@f", targetFamilyId,
                "@familyScope", "Family");

            return "(UserId=@u AND Scope='Personal') OR " +
                   "(FamilyId=@f AND Scope=@familyScope " +
                   "AND CreatedAt >= IFNULL((" +
                   "SELECT CreatedAt FROM FamilyMembers " +
                   "WHERE FamilyId=@f AND UserId=@u " +
                   "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59'))";
        }

        var ownFamilyId = s.SelectedFamilyId ?? FamilyService.GetFamilyId(s.CurrentUser.UserId);
        var ownCoupleId = PartnerService.GetPartnerSpaceId(s.CurrentUser.UserId);

        p = DatabaseHelper.P(
            "@u", s.CurrentUser.UserId,
            "@f", ownFamilyId,
            "@familyScope", "Family",
            "@cf", ownCoupleId,
            "@coupleScope", "Couple");

        return "(UserId=@u AND Scope='Personal') OR " +
               "(FamilyId=@f AND Scope=@familyScope " +
               "AND CreatedAt >= IFNULL((" +
               "SELECT CreatedAt FROM FamilyMembers " +
               "WHERE FamilyId=@f AND UserId=@u " +
               "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59')) OR " +
               "(FamilyId=@cf AND Scope=@coupleScope " +
               "AND CreatedAt >= IFNULL((" +
               "SELECT CreatedAt FROM PartnerLinks " +
               "WHERE CoupleFamilyId=@cf AND Status='Active' AND (UserId1=@u OR UserId2=@u) " +
               "ORDER BY CreatedAt DESC LIMIT 1), '9999-12-31 23:59:59'))";
    }

    private static string NormalizeScope(string scope)
    {
        return scope switch
        {
            "Family" or "家庭整合" or "只看家庭" => "Family",
            "Couple" or "Partner" or "伴侶共享" => "Couple",
            _ => "Personal"
        };
    }
}

public static class CourseService
{
    public static DataTable GetCourses(AppSession s)
    {
        var userId = s.CurrentMode == "ParentViewStudentMode" || s.DataScope == "只看學生"
            ? s.SelectedTargetUserId
            : s.CurrentUser.UserId;

        return DatabaseHelper.ExecuteQuery(
            "SELECT CourseId AS 編號, CourseName AS 課程, Teacher AS 老師, Classroom AS 教室, Weekday AS 星期, StartTime AS 開始, EndTime AS 結束, Note AS 備註 " +
            "FROM Courses WHERE UserId=@u ORDER BY Weekday, StartTime",
            DatabaseHelper.P("@u", userId));
    }

    public static void Add(AppSession s, string name, string teacher, string room, string weekday, string start, string end, string note)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        var userId = QueryService.Resolve(s).userId;

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Courses(UserId,CourseName,Teacher,Classroom,Weekday,StartTime,EndTime,Color,Note,CreatedAt) " +
            "VALUES(@u,@n,@t,@r,@w,@s,@e,'#2563eb',@note,@now)",
            DatabaseHelper.P("@u", userId, "@n", name, "@t", teacher, "@r", room, "@w", weekday, "@s", start, "@e", end, "@note", note, "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        RewardService.AddPoints(s.CurrentUser.UserId, "新增課程", 5, "課表規劃更清楚了！");
        AchievementService.CheckAchievements(s.CurrentUser.UserId);
    }

    public static void Delete(int id)
    {
        DatabaseHelper.ExecuteNonQuery("DELETE FROM Courses WHERE CourseId=@id", DatabaseHelper.P("@id", id));
    }
}

public static class BudgetService
{
    public static DataTable GetBudgetSummary(AppSession s)
    {
        var r = QueryService.Resolve(s);
        var month = DateTime.Today.ToString("yyyy-MM");
        var p = QueryService.BuildScopeParameters(r);
        p["@m"] = month;

        var scopeWhere = QueryService.BuildScopeWhere(r);

        return DatabaseHelper.ExecuteQuery(
            $"SELECT IFNULL((SELECT TotalBudget FROM Budgets WHERE {scopeWhere} AND Month=@m LIMIT 1),0) AS 總預算, " +
            $"IFNULL(SUM(CASE WHEN Type='Income' THEN Amount ELSE 0 END),0) AS 收入, " +
            $"IFNULL(SUM(CASE WHEN Type='Expense' THEN Amount ELSE 0 END),0) AS 支出 " +
            $"FROM Expenses WHERE {scopeWhere} AND substr(Date,1,7)=@m",
            p);
    }

    public static void Save(AppSession s, int total)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);

        var r = QueryService.Resolve(s);
        QueryService.EnsureSharedScopeAvailable(r);

        var month = DateTime.Today.ToString("yyyy-MM");

        DatabaseHelper.ExecuteNonQuery(
            "DELETE FROM Budgets WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@s AND Month=@m",
            DatabaseHelper.P(
                "@u", r.scope == "Personal" ? r.userId : null,
                "@f", r.familyId,
                "@s", r.scope,
                "@m", month));

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,CreatedAt) VALUES(@u,@f,@s,@m,@b,@n)",
            DatabaseHelper.P(
                "@u", r.scope == "Personal" ? r.userId : null,
                "@f", r.familyId,
                "@s", r.scope,
                "@m", month,
                "@b", total,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        RewardService.AddPoints(s.CurrentUser.UserId, "設定預算", 10, "預算設定完成！");
    }
}

public static class RewardService
{
    public static void AddPoints(int userId, string action, int points, string message)
    {
        DatabaseHelper.ExecuteNonQuery("INSERT INTO RewardLogs(UserId,Date,ActionType,Points,Message) VALUES(@u,@d,@a,@p,@m)", DatabaseHelper.P("@u", userId, "@d", DateTime.Today.ToString("yyyy-MM-dd"), "@a", action, "@p", points, "@m", message));
        DatabaseHelper.ExecuteNonQuery("UPDATE UserStats SET TotalPoints=TotalPoints+@p WHERE UserId=@u", DatabaseHelper.P("@p", points, "@u", userId));
        UpdateLevel(userId);
    }
    public static void UpdateLevel(int userId)
    {
        var points = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT TotalPoints FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", userId)));
        var level = points >= 1800 ? 7 : points >= 1200 ? 6 : points >= 800 ? 5 : points >= 500 ? 4 : points >= 250 ? 3 : points >= 100 ? 2 : 1;
        DatabaseHelper.ExecuteNonQuery("UPDATE UserStats SET Level=@l WHERE UserId=@u", DatabaseHelper.P("@l", level, "@u", userId));
    }
    public static void UpdateLoginStreak(int userId)
    {
        DatabaseHelper.ExecuteNonQuery("INSERT OR IGNORE INTO UserStats(UserId) VALUES(@u)", DatabaseHelper.P("@u", userId));
        var row = DatabaseHelper.ExecuteQuery(
            "SELECT IFNULL(LoginStreak,0) AS LoginStreak, IFNULL(LastLoginDate,'') AS LastLoginDate FROM UserStats WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));
        var today = DateTime.Today;
        var oldStreak = row.Rows.Count == 0 ? 0 : Convert.ToInt32(row.Rows[0]["LoginStreak"]);
        var lastText = row.Rows.Count == 0 ? "" : Convert.ToString(row.Rows[0]["LastLoginDate"]) ?? "";
        DateTime.TryParse(lastText, out var lastDate);

        if (lastDate.Date == today) return;

        var newStreak = lastDate.Date == today.AddDays(-1) ? oldStreak + 1 : 1;
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE UserStats SET LoginStreak=@s, LastLoginDate=@d WHERE UserId=@u",
            DatabaseHelper.P("@s", newStreak, "@d", today.ToString("yyyy-MM-dd"), "@u", userId));
        AddPoints(userId, "每日登入", 3, "登入成功，今天也開始整理生活！");
    }
    public static void UpdateAccountingStreak(int userId) => DatabaseHelper.ExecuteNonQuery("UPDATE UserStats SET AccountingStreak=AccountingStreak+1, LastAccountingDate=@d WHERE UserId=@u", DatabaseHelper.P("@d", DateTime.Today.ToString("yyyy-MM-dd"), "@u", userId));
    public static void UpdateTodoStreak(int userId) => DatabaseHelper.ExecuteNonQuery("UPDATE UserStats SET TodoStreak=TodoStreak+1, LastTodoCompleteDate=@d WHERE UserId=@u", DatabaseHelper.P("@d", DateTime.Today.ToString("yyyy-MM-dd"), "@u", userId));
    public static string GetRandomEncouragement(string type)
    {
        var map = new Dictionary<string, string[]> { ["Accounting"] = ["記帳成功！你又更了解自己的花費了！", "掌握金錢流向，就是掌握生活。", "很棒！今天也有好好管理財務。"], ["Todo"] = ["太棒了！你離目標又更近一步！", "完成一件事，就是前進一步。", "今天的你很有效率！"], ["Calendar"] = ["安排好時間，就是掌握生活節奏。", "有規劃就不容易慌張，做得很好！"], ["Family"] = ["家庭一起規劃，生活會更有方向。", "很棒，這是一個共同完成目標的開始！"], ["Couple"] = ["兩個人一起規劃，生活更有默契。", "伴侶共同紀錄完成，這是很棒的協作！"], ["Personal"] = ["操作完成，個人紀錄更完整了。"] };
        var arr = map.ContainsKey(type) ? map[type] : ["操作完成。"];
        return arr[Random.Shared.Next(arr.Length)];
    }


    public static void EnsurePetTables()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS PetDefinitions (" +
            "PetCode TEXT PRIMARY KEY, " +
            "PetName TEXT NOT NULL, " +
            "Species TEXT NOT NULL, " +
            "Rarity TEXT NOT NULL, " +
            "RequiredPoints INTEGER NOT NULL, " +
            "SortOrder INTEGER NOT NULL)");

        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS UserPets (" +
            "UserPetId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "UserId INTEGER NOT NULL, " +
            "PetCode TEXT NOT NULL, " +
            "Hunger INTEGER DEFAULT 70, " +
            "Thirst INTEGER DEFAULT 70, " +
            "Mood INTEGER DEFAULT 70, " +
            "UnlockedAt TEXT NOT NULL, " +
            "LastCareAt TEXT NULL, " +
            "LastStatusAt TEXT NULL, " +
            "UNIQUE(UserId, PetCode))");

        EnsureUserPetsStatusColumn();

        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS PetCareLogs (" +
            "CareId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "UserId INTEGER NOT NULL, " +
            "PetCode TEXT NOT NULL, " +
            "CareType TEXT NOT NULL, " +
            "CreatedAt TEXT NOT NULL)");

        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS PetPreferences (" +
            "UserId INTEGER PRIMARY KEY, " +
            "ActivePetCode TEXT NULL, " +
            "UpdatedAt TEXT NOT NULL)");

        SeedPetDefinition("starter_rabbit", "記帳兔", "Rabbit", "Common", 0, 1);
        SeedPetDefinition("task_penguin", "任務企鵝", "Penguin", "Rare", 250, 2);
        SeedPetDefinition("budget_fox", "預算狐", "Fox", "Rare", 500, 3);
        SeedPetDefinition("project_dragon", "專題小龍", "Dragon", "Epic", 800, 4);
        SeedPetDefinition("legendary_whale", "星河鯨魚", "Whale", "Legendary", 1200, 5);
        SeedPetDefinition("golden_cat", "金幣貓", "Cat", "Legendary", 1800, 6);
    }

    private static void EnsureUserPetsStatusColumn()
    {
        try
        {
            DatabaseHelper.ExecuteNonQuery("ALTER TABLE UserPets ADD COLUMN LastStatusAt TEXT NULL");
        }
        catch
        {
            // 欄位已存在時 SQLite 會丟錯，忽略即可，保留舊資料庫相容性。
        }

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE UserPets SET LastStatusAt=IFNULL(LastStatusAt, IFNULL(LastCareAt, UnlockedAt)) WHERE LastStatusAt IS NULL");
    }

    private static void SeedPetDefinition(string code, string name, string species, string rarity, int requiredPoints, int sortOrder)
    {
        DatabaseHelper.ExecuteNonQuery(
            "INSERT OR IGNORE INTO PetDefinitions(PetCode,PetName,Species,Rarity,RequiredPoints,SortOrder) " +
            "VALUES(@code,@name,@species,@rarity,@points,@sort)",
            DatabaseHelper.P(
                "@code", code,
                "@name", name,
                "@species", species,
                "@rarity", rarity,
                "@points", requiredPoints,
                "@sort", sortOrder));
    }

    public static void EnsureStarterPet(int userId)
    {
        EnsurePetTables();
        UnlockPetIfMissing(userId, "starter_rabbit");
    }

    public static void MaybeUnlockPetsForPoints(int userId)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);

        var pointsObj = DatabaseHelper.ExecuteScalar(
            "SELECT IFNULL(TotalPoints,0) FROM UserStats WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));
        var points = pointsObj == null || pointsObj == DBNull.Value ? 0 : Convert.ToInt32(pointsObj);

        var unlockable = DatabaseHelper.ExecuteQuery(
            "SELECT PetCode FROM PetDefinitions WHERE RequiredPoints<=@p ORDER BY SortOrder",
            DatabaseHelper.P("@p", points));
        foreach (DataRow row in unlockable.Rows)
        {
            UnlockPetIfMissing(userId, Convert.ToString(row["PetCode"]) ?? "");
        }
    }

    private static bool UnlockPetIfMissing(int userId, string petCode)
    {
        if (string.IsNullOrWhiteSpace(petCode)) return false;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var changed = DatabaseHelper.ExecuteNonQuery(
            "INSERT OR IGNORE INTO UserPets(UserId,PetCode,Hunger,Thirst,Mood,UnlockedAt,LastCareAt,LastStatusAt) " +
            "VALUES(@u,@code,70,70,70,@now,NULL,@now)",
            DatabaseHelper.P(
                "@u", userId,
                "@code", petCode,
                "@now", now));

        if (changed > 0 && petCode != "starter_rabbit")
        {
            var petName = Convert.ToString(DatabaseHelper.ExecuteScalar(
                "SELECT PetName FROM PetDefinitions WHERE PetCode=@code",
                DatabaseHelper.P("@code", petCode))) ?? "新寵物";
            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO RewardLogs(UserId,Date,ActionType,Points,Message) VALUES(@u,@d,@a,@p,@m)",
                DatabaseHelper.P(
                    "@u", userId,
                    "@d", DateTime.Today.ToString("yyyy-MM-dd"),
                    "@a", "解鎖寵物",
                    "@p", 0,
                    "@m", $"恭喜解鎖「{petName}」！"));
        }
        return changed > 0;
    }

    public static DataTable GetPetDashboard(int userId)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);
        MaybeUnlockPetsForPoints(userId);
        ApplyPetDecay(userId);

        var activePetCode = GetActivePetCode(userId);
        return DatabaseHelper.ExecuteQuery(
            "SELECT d.PetCode, d.PetName, d.Species, d.Rarity, p.Hunger, p.Thirst, p.Mood, " +
            "(SELECT COUNT(*) FROM UserPets WHERE UserId=@u) AS UnlockedCount, " +
            "(SELECT COUNT(*) FROM UserPets up JOIN PetDefinitions pd ON pd.PetCode=up.PetCode WHERE up.UserId=@u AND pd.Rarity='Legendary') AS LegendaryCount, " +
            "(SELECT COUNT(*) FROM PetCareLogs WHERE UserId=@u) AS CareCount " +
            "FROM UserPets p JOIN PetDefinitions d ON d.PetCode=p.PetCode " +
            "WHERE p.UserId=@u AND p.PetCode=@code LIMIT 1",
            DatabaseHelper.P("@u", userId, "@code", activePetCode));
    }

    public static DataTable GetPetCollection(int userId)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);
        MaybeUnlockPetsForPoints(userId);
        ApplyPetDecay(userId);

        var activePetCode = GetActivePetCode(userId);
        return DatabaseHelper.ExecuteQuery(
            "SELECT d.PetCode, d.PetName AS 名稱, d.Rarity AS 稀有度, d.Species AS 種類, d.RequiredPoints AS 解鎖點數, " +
            "CASE WHEN d.PetCode=@active THEN 1 ELSE 0 END AS IsActive " +
            "FROM UserPets p JOIN PetDefinitions d ON d.PetCode=p.PetCode " +
            "WHERE p.UserId=@u ORDER BY d.SortOrder",
            DatabaseHelper.P("@u", userId, "@active", activePetCode));
    }


    public static DataTable GetNextPetGoal(int userId)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);
        MaybeUnlockPetsForPoints(userId);

        var pointsObj = DatabaseHelper.ExecuteScalar(
            "SELECT IFNULL(TotalPoints,0) FROM UserStats WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));
        var points = pointsObj == null || pointsObj == DBNull.Value ? 0 : Convert.ToInt32(pointsObj);

        var table = DatabaseHelper.ExecuteQuery(
            "SELECT PetCode, PetName, Species, Rarity, RequiredPoints, SortOrder " +
            "FROM PetDefinitions WHERE RequiredPoints>@p ORDER BY RequiredPoints, SortOrder LIMIT 1",
            DatabaseHelper.P("@p", points));

        if (table.Rows.Count == 0)
        {
            table = DatabaseHelper.ExecuteQuery(
                "SELECT PetCode, PetName, Species, Rarity, RequiredPoints, SortOrder " +
                "FROM PetDefinitions ORDER BY RequiredPoints DESC, SortOrder DESC LIMIT 1");
        }

        if (!table.Columns.Contains("CurrentPoints")) table.Columns.Add("CurrentPoints", typeof(int));
        if (!table.Columns.Contains("RemainingPoints")) table.Columns.Add("RemainingPoints", typeof(int));
        if (!table.Columns.Contains("GoalText")) table.Columns.Add("GoalText");
        if (!table.Columns.Contains("EstimateText")) table.Columns.Add("EstimateText");

        foreach (DataRow row in table.Rows)
        {
            var required = Convert.ToInt32(row["RequiredPoints"]);
            var petName = Convert.ToString(row["PetName"]) ?? "下一隻寵物";
            var remaining = Math.Max(0, required - points);
            row["CurrentPoints"] = points;
            row["RemainingPoints"] = remaining;
            row["GoalText"] = remaining <= 0
                ? "所有寵物都已經解鎖完成，可以專心照顧收藏。"
                : $"下一隻：{petName}｜還差 {remaining:N0} 點";
            row["EstimateText"] = EstimatePetUnlockText(remaining);
        }
        return table;
    }

    public static string GetPetCareRuleText()
    {
        return "寵物照顧規則：12 小時沒照顧，飽食與水分會降到 0%；餵食 / 補水最多補到 100%，不會超過上限。";
    }

    private static string EstimatePetUnlockText(int remainingPoints)
    {
        if (remainingPoints <= 0) return "目前已達成所有寵物解鎖條件。";
        var accounting = Math.Max(1, (int)Math.Ceiling(remainingPoints / 5.0));
        var todo = Math.Max(1, (int)Math.Ceiling(remainingPoints / 10.0));
        var petCare = Math.Max(1, remainingPoints);
        return $"記帳+5 約 {accounting} 筆｜待辦+10 約 {todo} 個｜照顧+1 約 {petCare} 次";
    }

    public static void SetActivePet(int userId, string petCode)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);
        MaybeUnlockPetsForPoints(userId);
        if (string.IsNullOrWhiteSpace(petCode)) throw new ArgumentException("寵物代碼不可空白。", nameof(petCode));

        var owned = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM UserPets WHERE UserId=@u AND PetCode=@code",
            DatabaseHelper.P("@u", userId, "@code", petCode)));
        if (owned == 0) throw new InvalidOperationException("這隻寵物尚未解鎖，不能切換。請先累積點數解鎖牠。 ");

        DatabaseHelper.ExecuteNonQuery(
            "INSERT OR REPLACE INTO PetPreferences(UserId,ActivePetCode,UpdatedAt) VALUES(@u,@code,@now)",
            DatabaseHelper.P("@u", userId, "@code", petCode, "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static string GetActivePetCode(int userId)
    {
        var preferred = Convert.ToString(DatabaseHelper.ExecuteScalar(
            "SELECT ActivePetCode FROM PetPreferences WHERE UserId=@u",
            DatabaseHelper.P("@u", userId))) ?? "";
        if (!string.IsNullOrWhiteSpace(preferred))
        {
            var ownedPreferred = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM UserPets WHERE UserId=@u AND PetCode=@code",
                DatabaseHelper.P("@u", userId, "@code", preferred)));
            if (ownedPreferred > 0) return preferred;
        }

        var fallback = Convert.ToString(DatabaseHelper.ExecuteScalar(
            "SELECT p.PetCode FROM UserPets p JOIN PetDefinitions d ON d.PetCode=p.PetCode " +
            "WHERE p.UserId=@u ORDER BY d.RequiredPoints DESC, d.SortOrder DESC LIMIT 1",
            DatabaseHelper.P("@u", userId))) ?? "starter_rabbit";

        DatabaseHelper.ExecuteNonQuery(
            "INSERT OR REPLACE INTO PetPreferences(UserId,ActivePetCode,UpdatedAt) VALUES(@u,@code,@now)",
            DatabaseHelper.P("@u", userId, "@code", fallback, "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        return fallback;
    }

    private static void ApplyPetDecay(int userId)
    {
        EnsurePetTables();
        var now = DateTime.Now;
        var pets = DatabaseHelper.ExecuteQuery(
            "SELECT UserPetId, IFNULL(LastStatusAt, IFNULL(LastCareAt, UnlockedAt)) AS BaseTime FROM UserPets WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));

        foreach (DataRow row in pets.Rows)
        {
            if (!DateTime.TryParse(Convert.ToString(row["BaseTime"]), out var baseTime)) baseTime = now;
            var elapsedMinutes = Math.Max(0, (now - baseTime).TotalMinutes);

            // Demo 規則：如果 12 小時完全沒有照顧，飽食與水分會從 100% 降到 0%。
            // 用時間比例計算，避免每秒亂跳，也讓「久沒打開 App」時狀態會自然下降。
            var hungerDrop = (int)Math.Floor(elapsedMinutes * 100.0 / (12 * 60));
            var thirstDrop = (int)Math.Floor(elapsedMinutes * 100.0 / (12 * 60));
            var moodDrop = (int)Math.Floor(elapsedMinutes * 35.0 / (12 * 60));
            if (hungerDrop <= 0 && thirstDrop <= 0 && moodDrop <= 0) continue;

            DatabaseHelper.ExecuteNonQuery(
                "UPDATE UserPets SET " +
                "Hunger=MAX(0,Hunger-@h), " +
                "Thirst=MAX(0,Thirst-@t), " +
                "Mood=MAX(0,Mood-@m), " +
                "LastStatusAt=@now " +
                "WHERE UserPetId=@id",
                DatabaseHelper.P(
                    "@h", hungerDrop,
                    "@t", thirstDrop,
                    "@m", moodDrop,
                    "@now", now.ToString("yyyy-MM-dd HH:mm:ss"),
                    "@id", Convert.ToInt32(row["UserPetId"])));
        }
    }

    public static void FeedPet(int userId) => CarePet(userId, "Feed", 18, 0, 4, "餵食寵物", "寵物吃飽了，今天也一起努力！");

    public static void GiveWaterToPet(int userId) => CarePet(userId, "Water", 0, 18, 4, "寵物補水", "寵物補充水分，狀態更好了！");

    public static void PlayWithPet(int userId) => CarePet(userId, "Play", -4, -4, 20, "陪寵物玩", "陪寵物玩了一下，心情提升了！");

    private static void CarePet(int userId, string careType, int hungerDelta, int thirstDelta, int moodDelta, string action, string message)
    {
        EnsurePetTables();
        EnsureStarterPet(userId);
        MaybeUnlockPetsForPoints(userId);
        ApplyPetDecay(userId);

        var petCode = GetActivePetCode(userId);
        var petExists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM UserPets WHERE UserId=@u AND PetCode=@code",
            DatabaseHelper.P("@u", userId, "@code", petCode)));
        if (petExists == 0) return;

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE UserPets SET " +
            "Hunger=MAX(0,MIN(100,Hunger+@h)), " +
            "Thirst=MAX(0,MIN(100,Thirst+@t)), " +
            "Mood=MAX(0,MIN(100,Mood+@m)), " +
            "LastCareAt=@now, " +
            "LastStatusAt=@now " +
            "WHERE UserId=@u AND PetCode=@code",
            DatabaseHelper.P(
                "@h", hungerDelta,
                "@t", thirstDelta,
                "@m", moodDelta,
                "@now", now,
                "@u", userId,
                "@code", petCode));

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO PetCareLogs(UserId,PetCode,CareType,CreatedAt) VALUES(@u,@code,@type,@now)",
            DatabaseHelper.P("@u", userId, "@code", petCode, "@type", careType, "@now", now));

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO RewardLogs(UserId,Date,ActionType,Points,Message) VALUES(@u,@d,@a,@p,@m)",
            DatabaseHelper.P(
                "@u", userId,
                "@d", DateTime.Today.ToString("yyyy-MM-dd"),
                "@a", action,
                "@p", 1,
                "@m", message));

        DatabaseHelper.ExecuteNonQuery(
            "UPDATE UserStats SET TotalPoints=TotalPoints+1 WHERE UserId=@u",
            DatabaseHelper.P("@u", userId));
        UpdateLevel(userId);
    }
}

public static class AchievementService
{
    private sealed record AchievementSeed(string Name, string Description, int Target, string Category, string Metric);

    private static readonly AchievementSeed[] Seeds = BuildSeeds();

    private static AchievementSeed[] BuildSeeds()
    {
        var list = new List<AchievementSeed>();
        void Add(string name, string description, int target, string category, string metric) =>
            list.Add(new AchievementSeed(name, description, target, category, metric));

        Add("記帳起步", "完成第一筆記帳，開始掌握自己的金錢流向。", 1, "Finance", "FinanceTotal");
        Add("記帳小管家", "累積 5 筆記帳紀錄。", 5, "Finance", "FinanceTotal");
        Add("記帳習慣者", "累積 10 筆記帳紀錄。", 10, "Finance", "FinanceTotal");
        Add("月度記帳達人", "累積 20 筆記帳紀錄。", 20, "Finance", "FinanceTotal");
        Add("財務穩定者", "累積 50 筆記帳紀錄。", 50, "Finance", "FinanceTotal");
        Add("百筆記帳師", "累積 100 筆記帳紀錄。", 100, "Finance", "FinanceTotal");
        Add("記帳長跑者", "累積 150 筆記帳紀錄。", 150, "Finance", "FinanceTotal");
        Add("年度記帳家", "累積 300 筆記帳紀錄。", 300, "Finance", "FinanceTotal");
        Add("收入紀錄員", "累積 3 筆收入紀錄。", 3, "Finance", "IncomeCount");
        Add("收入整理師", "累積 10 筆收入紀錄。", 10, "Finance", "IncomeCount");
        Add("收入觀察家", "累積 30 筆收入紀錄。", 30, "Finance", "IncomeCount");
        Add("支出觀察家", "累積 15 筆支出紀錄。", 15, "Finance", "ExpenseCount");
        Add("支出整理師", "累積 30 筆支出紀錄。", 30, "Finance", "ExpenseCount");
        Add("支出分析師", "累積 80 筆支出紀錄。", 80, "Finance", "ExpenseCount");
        Add("支出控管者", "累積 150 筆支出紀錄。", 150, "Finance", "ExpenseCount");
        Add("分類入門", "使用 3 種以上不同記帳分類。", 3, "Finance", "DistinctCategories");
        Add("分類整理師", "使用 5 種以上不同記帳分類。", 5, "Finance", "DistinctCategories");
        Add("分類達人", "使用 8 種以上不同記帳分類。", 8, "Finance", "DistinctCategories");
        Add("本月記帳啟動", "本月累積 5 筆記帳紀錄。", 5, "Finance", "MonthExpenses");
        Add("本月記帳穩定", "本月累積 20 筆記帳紀錄。", 20, "Finance", "MonthExpenses");
        Add("本月記帳密集", "本月累積 30 筆記帳紀錄。", 30, "Finance", "MonthExpenses");
        Add("本月記帳專注", "本月累積 45 筆記帳紀錄。", 45, "Finance", "MonthExpenses");
        Add("小額也記得", "累積 30 筆金額小於 200 元的記帳。", 30, "Finance", "SmallExpenseCount");
        Add("零碎花費偵探", "累積 80 筆金額小於 200 元的記帳。", 80, "Finance", "SmallExpenseCount");
        Add("小錢大管理", "累積 150 筆金額小於 200 元的記帳。", 150, "Finance", "SmallExpenseCount");
        Add("第一個待辦", "完成 1 個待辦事項。", 1, "Todo", "TodoDone");
        Add("作業終結者", "完成 10 個待辦事項。", 10, "Todo", "TodoDone");
        Add("任務耐力王", "完成 30 個待辦事項。", 30, "Todo", "TodoDone");
        Add("任務收割者", "完成 60 個待辦事項。", 60, "Todo", "TodoDone");
        Add("待辦百鍊", "完成 100 個待辦事項。", 100, "Todo", "TodoDone");
        Add("一年任務達人", "完成 180 個待辦事項。", 180, "Todo", "TodoDone");
        Add("任務啟動員", "建立 5 個待辦事項。", 5, "Todo", "TodoTotal");
        Add("任務企劃師", "建立 20 個待辦事項。", 20, "Todo", "TodoTotal");
        Add("清單整理師", "建立 50 個待辦事項。", 50, "Todo", "TodoTotal");
        Add("任務資料庫", "建立 100 個待辦事項。", 100, "Todo", "TodoTotal");
        Add("任務藍圖家", "建立 150 個待辦事項。", 150, "Todo", "TodoTotal");
        Add("準時達人", "完成 5 個未逾期待辦。", 5, "Todo", "TodoOnTime");
        Add("準時穩定者", "完成 20 個未逾期待辦。", 20, "Todo", "TodoOnTime");
        Add("準時守護者", "完成 50 個未逾期待辦。", 50, "Todo", "TodoOnTime");
        Add("準時專家", "完成 100 個未逾期待辦。", 100, "Todo", "TodoOnTime");
        Add("今日事今日畢", "完成 3 個今天到期的待辦。", 3, "Todo", "TodayDone");
        Add("今天也完成", "完成 10 個今天到期的待辦。", 10, "Todo", "TodayDone");
        Add("每日任務感", "完成 30 個今天到期的待辦。", 30, "Todo", "TodayDone");
        Add("高優先守門員", "完成 5 個高優先待辦。", 5, "Todo", "HighDone");
        Add("重要任務處理者", "完成 15 個高優先待辦。", 15, "Todo", "HighDone");
        Add("高優先突破者", "完成 30 個高優先待辦。", 30, "Todo", "HighDone");
        Add("高優先專家", "完成 60 個高優先待辦。", 60, "Todo", "HighDone");
        Add("待辦連續 3 次", "累積待辦完成連續計數達 3。", 3, "Todo", "TodoStreak");
        Add("待辦連續 7 次", "累積待辦完成連續計數達 7。", 7, "Todo", "TodoStreak");
        Add("待辦連續 14 次", "累積待辦完成連續計數達 14。", 14, "Todo", "TodoStreak");
        Add("時間管理起步", "新增 1 門課程。", 1, "Course", "CourseCount");
        Add("學期準備者", "新增 3 門課程。", 3, "Course", "CourseCount");
        Add("課表規劃師", "新增 5 門課程。", 5, "Course", "CourseCount");
        Add("課程收藏家", "新增 8 門課程。", 8, "Course", "CourseCount");
        Add("滿滿學期", "新增 12 門課程。", 12, "Course", "CourseCount");
        Add("課表大師", "新增 16 門課程。", 16, "Course", "CourseCount");
        Add("教室不迷路", "課程資料中填入 3 個教室。", 3, "Course", "CourseRooms");
        Add("教室熟悉者", "課程資料中填入 6 個教室。", 6, "Course", "CourseRooms");
        Add("校園導航員", "課程資料中填入 10 個教室。", 10, "Course", "CourseRooms");
        Add("老師記得住", "課程資料中填入 3 位老師。", 3, "Course", "CourseTeachers");
        Add("教師資訊整理", "課程資料中填入 6 位老師。", 6, "Course", "CourseTeachers");
        Add("課程人脈簿", "課程資料中填入 10 位老師。", 10, "Course", "CourseTeachers");
        Add("課表初心者", "課程數量累積達 1 門。", 1, "Course", "CourseCount");
        Add("課程穩定者", "課程數量累積達 6 門。", 6, "Course", "CourseCount");
        Add("課程長期整理", "課程數量累積達 12 門。", 12, "Course", "CourseCount");
        Add("預算起步", "設定預算累積 1 次。", 1, "Budget", "BudgetSetCount");
        Add("三個月預算感", "設定預算累積 3 次。", 3, "Budget", "BudgetSetCount");
        Add("半年預算感", "設定預算累積 6 次。", 6, "Budget", "BudgetSetCount");
        Add("一年預算感", "設定預算累積 12 次。", 12, "Budget", "BudgetSetCount");
        Add("預算守門員", "支出未超過預算累積 1 次。", 1, "Budget", "BudgetOkCount");
        Add("預算穩定者", "支出未超過預算累積 3 次。", 3, "Budget", "BudgetOkCount");
        Add("半年預算守護", "支出未超過預算累積 6 次。", 6, "Budget", "BudgetOkCount");
        Add("年度預算守護", "支出未超過預算累積 12 次。", 12, "Budget", "BudgetOkCount");
        Add("餐飲觀察家", "本月有對應分類的支出紀錄。", 1, "Budget", "FoodThisMonth");
        Add("學習投資者", "本月有對應分類的支出紀錄。", 1, "Budget", "StudyThisMonth");
        Add("交通規劃者", "本月有對應分類的支出紀錄。", 1, "Budget", "TrafficThisMonth");
        Add("月報表專家", "累積 1 次報表 / 分析相關獎勵。", 1, "Report", "ReportCount");
        Add("報表觀察員", "累積 3 次報表 / 分析相關獎勵。", 3, "Report", "ReportCount");
        Add("報表整理師", "累積 5 次報表 / 分析相關獎勵。", 5, "Report", "ReportCount");
        Add("報表研究員", "累積 10 次報表 / 分析相關獎勵。", 10, "Report", "ReportCount");
        Add("季報表達人", "累積 12 次報表 / 分析相關獎勵。", 12, "Report", "ReportCount");
        Add("預算狐預備", "累積 400 點，用來支援預算與長期規劃。", 400, "Budget", "Points");
        Add("預算狐衝刺", "累積 500 點，用來支援預算與長期規劃。", 500, "Budget", "Points");
        Add("財務策略家", "累積 800 點，用來支援預算與長期規劃。", 800, "Budget", "Points");
        Add("年度財務眼", "累積 1200 點，用來支援預算與長期規劃。", 1200, "Budget", "Points");
        Add("家庭協作", "家庭共同事項、行程或訊息累積 1 件。", 1, "Family", "FamilyAll");
        Add("家庭默契", "家庭共同事項、行程或訊息累積 3 件。", 3, "Family", "FamilyAll");
        Add("共同計畫者", "家庭共同事項、行程或訊息累積 5 件。", 5, "Family", "FamilyAll");
        Add("家庭同行者", "家庭共同事項、行程或訊息累積 10 件。", 10, "Family", "FamilyAll");
        Add("家庭任務長", "家庭共同事項、行程或訊息累積 20 件。", 20, "Family", "FamilyAll");
        Add("家庭佈告欄", "家庭留言板累積 1 則訊息。", 1, "Family", "FamilyMessages");
        Add("溫馨提醒者", "家庭留言板累積 5 則訊息。", 5, "Family", "FamilyMessages");
        Add("家庭紙條收藏", "家庭留言板累積 10 則訊息。", 10, "Family", "FamilyMessages");
        Add("家庭關心日常", "家庭留言板累積 20 則訊息。", 20, "Family", "FamilyMessages");
        Add("家庭訊息長跑", "家庭留言板累積 50 則訊息。", 50, "Family", "FamilyMessages");
        Add("共同待辦起步", "家庭共同待辦或行程累積 1 件。", 1, "Family", "FamilyItemsEvents");
        Add("共同待辦推進", "家庭共同待辦或行程累積 5 件。", 5, "Family", "FamilyItemsEvents");
        Add("共同待辦穩定", "家庭共同待辦或行程累積 10 件。", 10, "Family", "FamilyItemsEvents");
        Add("家庭行動派", "家庭共同待辦或行程累積 20 件。", 20, "Family", "FamilyItemsEvents");
        Add("家庭年度協作", "家庭共同待辦或行程累積 50 件。", 50, "Family", "FamilyItemsEvents");
        Add("行事曆起步", "新增 1 個行事曆事件。", 1, "Calendar", "CalendarCount");
        Add("提醒不漏接", "新增 3 個行事曆事件。", 3, "Calendar", "CalendarCount");
        Add("行事曆達人", "新增 5 個行事曆事件。", 5, "Calendar", "CalendarCount");
        Add("排程收藏家", "新增 10 個行事曆事件。", 10, "Calendar", "CalendarCount");
        Add("月度排程師", "新增 20 個行事曆事件。", 20, "Calendar", "CalendarCount");
        Add("季度排程師", "新增 50 個行事曆事件。", 50, "Calendar", "CalendarCount");
        Add("年度排程師", "新增 100 個行事曆事件。", 100, "Calendar", "CalendarCount");
        Add("提醒小幫手", "新增 3 個提醒類行程。", 3, "Calendar", "ReminderCount");
        Add("提醒管理員", "新增 10 個提醒類行程。", 10, "Calendar", "ReminderCount");
        Add("提醒專家", "新增 30 個提醒類行程。", 30, "Calendar", "ReminderCount");
        Add("提醒守護者", "新增 60 個提醒類行程。", 60, "Calendar", "ReminderCount");
        Add("家庭行程規劃", "家庭行程累積 1 個。", 1, "Calendar", "FamilyCalendar");
        Add("家庭行程穩定", "家庭行程累積 5 個。", 5, "Calendar", "FamilyCalendar");
        Add("家庭行程專家", "家庭行程累積 15 個。", 15, "Calendar", "FamilyCalendar");
        Add("家庭年度行程", "家庭行程累積 30 個。", 30, "Calendar", "FamilyCalendar");
        Add("寵物初相遇", "解鎖第一隻寵物。", 1, "Pet", "PetCount");
        Add("任務企鵝飼主", "累積 250 點，解鎖對應寵物。", 250, "Pet", "Points");
        Add("預算狐夥伴", "累積 500 點，解鎖對應寵物。", 500, "Pet", "Points");
        Add("專題小龍守護者", "累積 800 點，解鎖對應寵物。", 800, "Pet", "Points");
        Add("星河鯨魚收藏家", "累積 1200 點，解鎖對應寵物。", 1200, "Pet", "Points");
        Add("金幣貓傳說", "累積 1800 點，解鎖對應寵物。", 1800, "Pet", "Points");
        Add("寵物照顧員", "照顧寵物 10 次。", 10, "Pet", "PetCareCount");
        Add("寵物好朋友", "照顧寵物 30 次。", 30, "Pet", "PetCareCount");
        Add("寵物守護者", "照顧寵物 60 次。", 60, "Pet", "PetCareCount");
        Add("寵物日常家", "照顧寵物 100 次。", 100, "Pet", "PetCareCount");
        Add("寵物保母", "照顧寵物 180 次。", 180, "Pet", "PetCareCount");
        Add("寵物生活家", "照顧寵物 365 次。", 365, "Pet", "PetCareCount");
        Add("三隻寵物收藏", "解鎖 3 隻寵物。", 3, "Pet", "PetCount");
        Add("五隻寵物收藏", "解鎖 5 隻寵物。", 5, "Pet", "PetCount");
        Add("全寵物收藏", "解鎖 6 隻寵物。", 6, "Pet", "PetCount");
        Add("點數起步", "累積 100 點獎勵點數。", 100, "Reward", "Points");
        Add("生活整理家", "累積 500 點獎勵點數。", 500, "Reward", "Points");
        Add("獎勵累積者", "累積 800 點獎勵點數。", 800, "Reward", "Points");
        Add("點數達人", "累積 1200 點獎勵點數。", 1200, "Reward", "Points");
        Add("獎勵長跑者", "累積 1800 點獎勵點數。", 1800, "Reward", "Points");
        Add("生活成就王", "累積 2500 點獎勵點數。", 2500, "Reward", "Points");
        Add("積分收藏家", "累積 3500 點獎勵點數。", 3500, "Reward", "Points");
        Add("努力可視化", "累積 5000 點獎勵點數。", 5000, "Reward", "Points");
        Add("堅持累積者", "累積 7500 點獎勵點數。", 7500, "Reward", "Points");
        Add("一年點數傳說", "累積 10000 點獎勵點數。", 10000, "Reward", "Points");
        Add("一個月生活整理者", "生活紀錄橫跨 1 個月份。", 1, "LongTerm", "ActiveMonths");
        Add("三個月生活整理者", "生活紀錄橫跨 3 個月份。", 3, "LongTerm", "ActiveMonths");
        Add("六個月生活整理者", "生活紀錄橫跨 6 個月份。", 6, "LongTerm", "ActiveMonths");
        Add("一年生活整理者", "生活紀錄橫跨 12 個月份。", 12, "LongTerm", "ActiveMonths");
        Add("連續登入 3 天", "連續登入達 3 天。", 3, "LongTerm", "LoginStreak");
        Add("連續登入 7 天", "連續登入達 7 天。", 7, "LongTerm", "LoginStreak");
        Add("連續登入 30 天", "連續登入達 30 天。", 30, "LongTerm", "LoginStreak");
        Add("連續登入 90 天", "連續登入達 90 天。", 90, "LongTerm", "LoginStreak");
        Add("連續登入半年", "連續登入達 180 天。", 180, "LongTerm", "LoginStreak");
        Add("連續登入一年", "連續登入達 365 天。", 365, "LongTerm", "LoginStreak");

        return list.ToArray();
    }

    public static void CreateDefaults(int userId)
    {
        RemoveDuplicateAchievements(userId);
        foreach (var seed in Seeds)
        {
            var affected = DatabaseHelper.ExecuteNonQuery(
                "UPDATE Achievements SET Description=@d, Target=@t, Category=@c WHERE UserId=@u AND Name=@n",
                DatabaseHelper.P("@u", userId, "@n", seed.Name, "@d", seed.Description, "@t", seed.Target, "@c", seed.Category));
            if (affected == 0)
            {
                DatabaseHelper.ExecuteNonQuery(
                    "INSERT INTO Achievements(UserId,Name,Description,Target,Category,Progress) VALUES(@u,@n,@d,@t,@c,0)",
                    DatabaseHelper.P("@u", userId, "@n", seed.Name, "@d", seed.Description, "@t", seed.Target, "@c", seed.Category));
            }
        }
        RemoveDuplicateAchievements(userId);
    }

    public static void CheckAchievements(int userId)
    {
        CreateDefaults(userId);
        RewardService.EnsurePetTables();
        RewardService.MaybeUnlockPetsForPoints(userId);

        var month = DateTime.Today.ToString("yyyy-MM");
        var familyId = FamilyService.GetFamilyId(userId);

        var totalExpenses = Count("Expenses", "UserId=@u", userId);
        var incomeCount = Count("Expenses", "UserId=@u AND Type='Income'", userId);
        var expenseCount = Count("Expenses", "UserId=@u AND Type='Expense'", userId);
        var smallExpenseCount = Count("Expenses", "UserId=@u AND Amount<200", userId);
        var distinctCategories = ScalarInt("SELECT COUNT(DISTINCT Category) FROM Expenses WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var monthExpenses = Count("Expenses", "UserId=@u AND substr(Date,1,7)=@m", userId, month);
        var foodThisMonth = Count("Expenses", "UserId=@u AND Type='Expense' AND Category='餐飲' AND substr(Date,1,7)=@m", userId, month);
        var studyThisMonth = Count("Expenses", "UserId=@u AND Type='Expense' AND Category='學習' AND substr(Date,1,7)=@m", userId, month);
        var trafficThisMonth = Count("Expenses", "UserId=@u AND Type='Expense' AND Category='交通' AND substr(Date,1,7)=@m", userId, month);
        var activeMonths = ScalarInt("SELECT COUNT(DISTINCT substr(Date,1,7)) FROM Expenses WHERE UserId=@u", DatabaseHelper.P("@u", userId));

        var todoTotal = Count("Todos", "UserId=@u", userId);
        var todoDone = Count("Todos", "UserId=@u AND Status LIKE '%完成%' AND Status NOT LIKE '%未完成%'", userId);
        var todoOnTime = Count("Todos", "UserId=@u AND Status LIKE '%完成%' AND Status NOT LIKE '%未完成%' AND (CompletedAt IS NULL OR date(CompletedAt)<=date(DueDate))", userId);
        var todayDone = Count("Todos", "UserId=@u AND Status LIKE '%完成%' AND Status NOT LIKE '%未完成%' AND date(DueDate)=date('now','localtime')", userId);
        var highDone = Count("Todos", "UserId=@u AND Priority='High' AND Status LIKE '%完成%' AND Status NOT LIKE '%未完成%'", userId);

        var courseCount = Count("Courses", "UserId=@u", userId);
        var courseRooms = ScalarInt("SELECT COUNT(*) FROM Courses WHERE UserId=@u AND IFNULL(Classroom,'')<>''", DatabaseHelper.P("@u", userId));
        var courseTeachers = ScalarInt("SELECT COUNT(*) FROM Courses WHERE UserId=@u AND IFNULL(Teacher,'')<>''", DatabaseHelper.P("@u", userId));

        var budgetSetCount = Count("Budgets", "UserId=@u AND Scope='Personal'", userId);
        var budgetOkCount = CountBudgetOkMonths(userId);
        var budgetSetThisMonth = Count("Budgets", "UserId=@u AND Scope='Personal' AND Month=@m", userId, month);
        var budgetOkThisMonth = IsBudgetOk(userId, month) ? 1 : 0;

        var familyMessages = ScalarInt("SELECT COUNT(*) FROM ParentMessages WHERE ParentUserId=@u OR StudentUserId=@u", DatabaseHelper.P("@u", userId));
        var familyItems = familyId == null ? 0 : ScalarInt("SELECT COUNT(*) FROM Todos WHERE FamilyId=@f AND Scope='Family'", DatabaseHelper.P("@f", familyId));
        var familyEvents = familyId == null ? 0 : ScalarInt("SELECT COUNT(*) FROM CalendarEvents WHERE FamilyId=@f AND Scope='Family'", DatabaseHelper.P("@f", familyId));

        var calendarCount = Count("CalendarEvents", "UserId=@u", userId);
        var reminderCount = Count("CalendarEvents", "UserId=@u AND EventType='Reminder'", userId);
        var familyCalendarCount = familyId == null ? 0 : ScalarInt("SELECT COUNT(*) FROM CalendarEvents WHERE FamilyId=@f AND Scope='Family'", DatabaseHelper.P("@f", familyId));

        var petCount = ScalarInt("SELECT COUNT(*) FROM UserPets WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var petCareCount = ScalarInt("SELECT COUNT(*) FROM PetCareLogs WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var points = ScalarInt("SELECT IFNULL(TotalPoints,0) FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var loginStreak = ScalarInt("SELECT IFNULL(LoginStreak,0) FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var accountingStreak = ScalarInt("SELECT IFNULL(AccountingStreak,0) FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var todoStreak = ScalarInt("SELECT IFNULL(TodoStreak,0) FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", userId));
        var reportCount = Count("RewardLogs", "UserId=@u AND ActionType LIKE '%報表%'", userId);

        var metrics = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["FinanceTotal"] = totalExpenses,
            ["IncomeCount"] = incomeCount,
            ["ExpenseCount"] = expenseCount,
            ["SmallExpenseCount"] = smallExpenseCount,
            ["DistinctCategories"] = distinctCategories,
            ["MonthExpenses"] = monthExpenses,
            ["FoodThisMonth"] = foodThisMonth,
            ["StudyThisMonth"] = studyThisMonth,
            ["TrafficThisMonth"] = trafficThisMonth,
            ["ActiveMonths"] = activeMonths,
            ["TodoDone"] = todoDone,
            ["TodoTotal"] = todoTotal,
            ["TodoOnTime"] = todoOnTime,
            ["TodayDone"] = todayDone,
            ["HighDone"] = highDone,
            ["TodoStreak"] = todoStreak,
            ["CourseCount"] = courseCount,
            ["CourseRooms"] = courseRooms,
            ["CourseTeachers"] = courseTeachers,
            ["BudgetSetCount"] = Math.Max(budgetSetCount, budgetSetThisMonth),
            ["BudgetOkCount"] = Math.Max(budgetOkCount, budgetOkThisMonth),
            ["ReportCount"] = reportCount,
            ["FamilyMessages"] = familyMessages,
            ["FamilyItemsEvents"] = familyItems + familyEvents,
            ["FamilyAll"] = familyItems + familyEvents + familyMessages,
            ["CalendarCount"] = calendarCount,
            ["ReminderCount"] = reminderCount,
            ["FamilyCalendar"] = familyCalendarCount,
            ["PetCount"] = petCount,
            ["PetCareCount"] = petCareCount,
            ["Points"] = points,
            ["LoginStreak"] = loginStreak,
            ["AccountingStreak"] = accountingStreak
        };

        foreach (var seed in Seeds)
        {
            SetProgress(userId, seed.Name, metrics.TryGetValue(seed.Metric, out var value) ? value : 0);
        }
    }

    private static void RemoveDuplicateAchievements(int userId)
    {
        DatabaseHelper.ExecuteNonQuery(
            "DELETE FROM Achievements WHERE UserId=@u AND AchievementId NOT IN (" +
            "SELECT MIN(AchievementId) FROM Achievements WHERE UserId=@u GROUP BY Name)",
            DatabaseHelper.P("@u", userId));
    }

    private static int Count(string table, string where, int userId, string? month = null)
    {
        var p = DatabaseHelper.P("@u", userId);
        if (month != null) p["@m"] = month;
        return ScalarInt($"SELECT COUNT(*) FROM {table} WHERE {where}", p);
    }

    private static int ScalarInt(string sql, Dictionary<string, object?> parameters)
    {
        var obj = DatabaseHelper.ExecuteScalar(sql, parameters);
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt32(obj);
    }

    private static int CountBudgetOkMonths(int userId)
    {
        var months = DatabaseHelper.ExecuteQuery(
            "SELECT Month FROM Budgets WHERE UserId=@u AND Scope='Personal' ORDER BY Month",
            DatabaseHelper.P("@u", userId));
        var count = 0;
        foreach (DataRow row in months.Rows)
        {
            var m = Convert.ToString(row["Month"]) ?? "";
            if (!string.IsNullOrWhiteSpace(m) && IsBudgetOk(userId, m)) count++;
        }
        return count;
    }

    private static bool IsBudgetOk(int userId, string month)
    {
        var budget = ScalarInt(
            "SELECT IFNULL(TotalBudget,0) FROM Budgets WHERE UserId=@u AND Scope='Personal' AND Month=@m LIMIT 1",
            DatabaseHelper.P("@u", userId, "@m", month));
        if (budget <= 0) return false;
        var expense = ScalarInt(
            "SELECT IFNULL(SUM(Amount),0) FROM Expenses WHERE UserId=@u AND Scope='Personal' AND Type='Expense' AND substr(Date,1,7)=@m",
            DatabaseHelper.P("@u", userId, "@m", month));
        return expense <= budget;
    }

    private static void SetProgress(int userId, string name, int progress)
    {
        var row = DatabaseHelper.ExecuteQuery(
            "SELECT Target, IsUnlocked FROM Achievements WHERE UserId=@u AND Name=@n LIMIT 1",
            DatabaseHelper.P("@u", userId, "@n", name));
        if (row.Rows.Count == 0) return;
        var target = Math.Max(1, Convert.ToInt32(row.Rows[0]["Target"]));
        var safeProgress = Math.Max(0, Math.Min(progress, target));
        var unlocked = safeProgress >= target ? 1 : 0;
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Achievements SET Progress=@p, IsUnlocked=CASE WHEN @done=1 THEN 1 ELSE IsUnlocked END, " +
            "UnlockDate=CASE WHEN @done=1 AND (UnlockDate IS NULL OR UnlockDate='') THEN @d ELSE UnlockDate END " +
            "WHERE UserId=@u AND Name=@n",
            DatabaseHelper.P(
                "@p", safeProgress,
                "@done", unlocked,
                "@d", DateTime.Today.ToString("yyyy-MM-dd"),
                "@u", userId,
                "@n", name));
    }
}

public static class ReportService
{
    public static string ExportMonthly(AppSession s)
    {
        if (!QueryService.CanEdit(s)) throw new InvalidOperationException(QueryService.ReadOnlyMessage);
        var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"CampusLifePlus_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        var data = ExpenseService.GetExpenses(s, DateTime.Today.ToString("yyyy-MM"));
        using var writer = new StreamWriter(file, false, System.Text.Encoding.UTF8);
        writer.WriteLine("日期,類型,分類,金額,範圍,備註");
        foreach (DataRow row in data.Rows) writer.WriteLine($"{row["日期"]},{row["類型"]},{row["分類"]},{row["金額"]},{row["範圍"]},{row["備註"]}");
        RewardService.AddPoints(s.CurrentUser.UserId, "匯出月報表", 20, "月報表已匯出。");
        return file;
    }
}

public static class ParentService
{
    public static void EnsureMessageTableUpgrade()
    {
        DatabaseHelper.ExecuteNonQuery("CREATE TABLE IF NOT EXISTS ParentMessages (MessageId INTEGER PRIMARY KEY AUTOINCREMENT, ParentUserId INTEGER NOT NULL, StudentUserId INTEGER NOT NULL, Title TEXT NOT NULL, Content TEXT NOT NULL, IsRead INTEGER DEFAULT 0, CreatedAt TEXT NOT NULL)");
        try { DatabaseHelper.ExecuteNonQuery("ALTER TABLE ParentMessages ADD COLUMN SenderRole TEXT DEFAULT 'Parent'"); } catch { }
        try { DatabaseHelper.ExecuteNonQuery("ALTER TABLE ParentMessages ADD COLUMN PinColor TEXT DEFAULT 'Cream'"); } catch { }
        try { DatabaseHelper.ExecuteNonQuery("ALTER TABLE ParentMessages ADD COLUMN ExpiresAt TEXT NULL"); } catch { }
        try { DatabaseHelper.ExecuteNonQuery("UPDATE ParentMessages SET ExpiresAt=datetime(CreatedAt, '+1 day') WHERE ExpiresAt IS NULL OR ExpiresAt=''"); } catch { }
    }

    public static void SendMessage(int parentId, int studentId, string title, string content) => SendMessageFrom(parentId, studentId, title, content, "Parent", "Cream", 24);

    public static void SendMessageFrom(int parentId, int studentId, string title, string content, string senderRole) => SendMessageFrom(parentId, studentId, title, content, senderRole, "Cream", 24);

    public static void SendMessageFrom(int parentId, int studentId, string title, string content, string senderRole, string pinColor) => SendMessageFrom(parentId, studentId, title, content, senderRole, pinColor, 24);

    public static void SendMessageFrom(int parentId, int studentId, string title, string content, string senderRole, string pinColor, int expireHours)
    {
        EnsureMessageTableUpgrade();
        var role = string.Equals(senderRole, "Student", StringComparison.OrdinalIgnoreCase) ? "Student" : "Parent";
        var safeColor = NormalizePinColor(pinColor);
        var createdAt = DateTime.Now;
        var expiresAt = expireHours <= 0 ? "9999-12-31 23:59:59" : createdAt.AddHours(expireHours).ToString("yyyy-MM-dd HH:mm:ss");
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO ParentMessages(ParentUserId,StudentUserId,Title,Content,IsRead,CreatedAt,SenderRole,PinColor,ExpiresAt) VALUES(@p,@s,@t,@c,0,@n,@role,@color,@expires)",
            DatabaseHelper.P("@p", parentId, "@s", studentId, "@t", title, "@c", content, "@n", createdAt.ToString("yyyy-MM-dd HH:mm:ss"), "@role", role, "@color", safeColor, "@expires", expiresAt));
    }

    private static string NormalizePinColor(string? pinColor)
    {
        return pinColor switch
        {
            "Peach" or "Sky" or "Mint" or "Pink" or "Lavender" or "Yellow" or "Cream" => pinColor,
            _ => "Cream"
        };
    }
}

public static class AdminService
{
    public static DataTable Users() => DatabaseHelper.ExecuteQuery("SELECT UserId AS 編號, Username AS 帳號, Role AS 角色, IsActive AS 啟用, CreatedAt AS 建立時間 FROM Users ORDER BY UserId");
    public static void SetActive(int id, bool active) => DatabaseHelper.ExecuteNonQuery("UPDATE Users SET IsActive=@a WHERE UserId=@u", DatabaseHelper.P("@a", active ? 1 : 0, "@u", id));
    public static void ResetPassword(int id) => DatabaseHelper.ExecuteNonQuery("UPDATE Users SET PasswordHash=@p WHERE UserId=@u", DatabaseHelper.P("@p", DatabaseHelper.Sha256("1234"), "@u", id));
}

public static class UserService { public static DataTable GetUsers() => AdminService.Users(); }
public static class ParentRuleService { }
