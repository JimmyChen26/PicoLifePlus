using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace CampusLifePlus.Data;

public static class DatabaseHelper
{
    public static string DatabasePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "campus_life_plus.db");
    private static string ConnectionString => $"Data Source={DatabasePath}";

    public static void InitializeDatabase()
    {
        Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports"));
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        foreach (var sql in SchemaSql()) ExecuteNonQuery(sql);
        EnsureSchemaUpgrades();
        SeedData();
        EnsureBuiltinDemoData();
    }

    public static int ExecuteNonQuery(string sql, Dictionary<string, object?>? parameters = null)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    public static object? ExecuteScalar(string sql, Dictionary<string, object?>? parameters = null)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteScalar();
    }

    public static DataTable ExecuteQuery(string sql, Dictionary<string, object?>? parameters = null)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = CreateCommand(connection, sql, parameters);
        using var reader = command.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string sql, Dictionary<string, object?>? parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters != null)
        {
            foreach (var item in parameters)
                command.Parameters.AddWithValue(item.Key, item.Value ?? DBNull.Value);
        }
        return command;
    }

    public static string Sha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    private static IEnumerable<string> SchemaSql()
    {
        yield return "CREATE TABLE IF NOT EXISTS Users (UserId INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT NOT NULL UNIQUE, PasswordHash TEXT NOT NULL, Role TEXT NOT NULL, IsActive INTEGER DEFAULT 1, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Families (FamilyId INTEGER PRIMARY KEY AUTOINCREMENT, FamilyName TEXT NOT NULL, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS FamilyMembers (FamilyMemberId INTEGER PRIMARY KEY AUTOINCREMENT, FamilyId INTEGER NOT NULL, UserId INTEGER NOT NULL, MemberRole TEXT NOT NULL, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS FamilyRelations (RelationId INTEGER PRIMARY KEY AUTOINCREMENT, UserId1 INTEGER NOT NULL, UserId2 INTEGER NOT NULL, RelationType TEXT NOT NULL, Status TEXT NOT NULL DEFAULT 'Active', CreatedAt TEXT NOT NULL, UpdatedAt TEXT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS PartnerLinks (PartnerLinkId INTEGER PRIMARY KEY AUTOINCREMENT, UserId1 INTEGER NOT NULL, UserId2 INTEGER NOT NULL, CoupleFamilyId INTEGER NOT NULL, Status TEXT NOT NULL DEFAULT 'Active', CreatedAt TEXT NOT NULL, UpdatedAt TEXT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS ParentStudentLinks (LinkId INTEGER PRIMARY KEY AUTOINCREMENT, ParentUserId INTEGER NOT NULL, StudentUserId INTEGER NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Expenses (ExpenseId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, FamilyId INTEGER NULL, Scope TEXT NOT NULL, Date TEXT NOT NULL, Type TEXT NOT NULL, Category TEXT NOT NULL, Amount INTEGER NOT NULL, CourseId INTEGER NULL, TodoId INTEGER NULL, CalendarEventId INTEGER NULL, Note TEXT, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Budgets (BudgetId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NULL, FamilyId INTEGER NULL, Scope TEXT NOT NULL, Month TEXT NOT NULL, TotalBudget INTEGER NOT NULL, FoodBudget INTEGER DEFAULT 0, TrafficBudget INTEGER DEFAULT 0, StudyBudget INTEGER DEFAULT 0, EntertainmentBudget INTEGER DEFAULT 0, FamilyBudget INTEGER DEFAULT 0, OtherBudget INTEGER DEFAULT 0, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Courses (CourseId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, CourseName TEXT NOT NULL, Teacher TEXT, Classroom TEXT, Weekday TEXT NOT NULL, StartTime TEXT NOT NULL, EndTime TEXT NOT NULL, Color TEXT, Note TEXT, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Todos (TodoId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, FamilyId INTEGER NULL, Scope TEXT NOT NULL, CourseId INTEGER NULL, Title TEXT NOT NULL, StartDate TEXT NULL, DueDate TEXT NOT NULL, Priority TEXT NOT NULL, Status TEXT NOT NULL, EstimatedCost INTEGER DEFAULT 0, Note TEXT, CreatedAt TEXT NOT NULL, CompletedAt TEXT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS CalendarEvents (EventId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NULL, FamilyId INTEGER NULL, Scope TEXT NOT NULL, Title TEXT NOT NULL, Description TEXT, EventType TEXT NOT NULL, StartDateTime TEXT NOT NULL, EndDateTime TEXT NOT NULL, Color TEXT, RelatedExpenseId INTEGER NULL, RelatedTodoId INTEGER NULL, RelatedCourseId INTEGER NULL, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS UserStats (UserId INTEGER PRIMARY KEY, TotalPoints INTEGER DEFAULT 0, Level INTEGER DEFAULT 1, LoginStreak INTEGER DEFAULT 0, AccountingStreak INTEGER DEFAULT 0, TodoStreak INTEGER DEFAULT 0, LastLoginDate TEXT NULL, LastAccountingDate TEXT NULL, LastTodoCompleteDate TEXT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS Achievements (AchievementId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, Name TEXT NOT NULL, Description TEXT NOT NULL, IsUnlocked INTEGER DEFAULT 0, UnlockDate TEXT NULL, Progress INTEGER DEFAULT 0, Target INTEGER DEFAULT 1, Category TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS RewardLogs (RewardId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, Date TEXT NOT NULL, ActionType TEXT NOT NULL, Points INTEGER NOT NULL, Message TEXT)";
        yield return "CREATE TABLE IF NOT EXISTS ParentMessages (MessageId INTEGER PRIMARY KEY AUTOINCREMENT, ParentUserId INTEGER NOT NULL, StudentUserId INTEGER NOT NULL, Title TEXT NOT NULL, Content TEXT NOT NULL, IsRead INTEGER DEFAULT 0, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS CoupleMessages (MessageId INTEGER PRIMARY KEY AUTOINCREMENT, CoupleFamilyId INTEGER NOT NULL, SenderUserId INTEGER NOT NULL, Title TEXT NOT NULL, Content TEXT NOT NULL, IsRead INTEGER DEFAULT 0, CreatedAt TEXT NOT NULL, PinColor TEXT DEFAULT 'Pink', ExpiresAt TEXT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS CoupleMessageReads (ReadId INTEGER PRIMARY KEY AUTOINCREMENT, MessageId INTEGER NOT NULL, UserId INTEGER NOT NULL, ReadAt TEXT NOT NULL, UNIQUE(MessageId,UserId))";
        yield return "CREATE TABLE IF NOT EXISTS ParentMessageReads (ReadId INTEGER PRIMARY KEY AUTOINCREMENT, MessageId INTEGER NOT NULL, UserId INTEGER NOT NULL, ReadAt TEXT NOT NULL, UNIQUE(MessageId,UserId))";
        yield return "CREATE TABLE IF NOT EXISTS Announcements (AnnouncementId INTEGER PRIMARY KEY AUTOINCREMENT, AdminUserId INTEGER NOT NULL, Title TEXT NOT NULL, Content TEXT NOT NULL, CreatedAt TEXT NOT NULL, IsActive INTEGER DEFAULT 1)";
        yield return "CREATE TABLE IF NOT EXISTS ParentRules (RuleId INTEGER PRIMARY KEY AUTOINCREMENT, ParentUserId INTEGER NOT NULL, StudentUserId INTEGER NOT NULL, RuleType TEXT NOT NULL, LimitValue INTEGER, Message TEXT, IsActive INTEGER DEFAULT 1, CreatedAt TEXT NOT NULL)";
        yield return "CREATE TABLE IF NOT EXISTS AuditLogs (LogId INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, ActionType TEXT NOT NULL, Description TEXT, CreatedAt TEXT NOT NULL)";
    }

    private static void EnsureSchemaUpgrades()
    {
        // 這裡處理舊版資料庫升級。CREATE TABLE IF NOT EXISTS 只會建立新表，
        // 不會幫舊資料庫補欄位，所以新增欄位用 try/catch 保持相容。
        TryExecute("ALTER TABLE FamilyRelations ADD COLUMN UpdatedAt TEXT NULL");
        TryExecute("ALTER TABLE PartnerLinks ADD COLUMN UpdatedAt TEXT NULL");

        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_FamilyMembers_UserId ON FamilyMembers(UserId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_FamilyMembers_FamilyId ON FamilyMembers(FamilyId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentStudentLinks_Parent ON ParentStudentLinks(ParentUserId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentStudentLinks_Student ON ParentStudentLinks(StudentUserId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_FamilyRelations_UserPair ON FamilyRelations(UserId1, UserId2, RelationType, Status)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_PartnerLinks_User1 ON PartnerLinks(UserId1)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_PartnerLinks_User2 ON PartnerLinks(UserId2)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_PartnerLinks_CoupleFamilyId ON PartnerLinks(CoupleFamilyId)");
        ExecuteNonQuery("CREATE TABLE IF NOT EXISTS CoupleMessages (MessageId INTEGER PRIMARY KEY AUTOINCREMENT, CoupleFamilyId INTEGER NOT NULL, SenderUserId INTEGER NOT NULL, Title TEXT NOT NULL, Content TEXT NOT NULL, IsRead INTEGER DEFAULT 0, CreatedAt TEXT NOT NULL, PinColor TEXT DEFAULT 'Pink', ExpiresAt TEXT NULL)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessages_CoupleFamilyId ON CoupleMessages(CoupleFamilyId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessages_SenderUserId ON CoupleMessages(SenderUserId)");
        ExecuteNonQuery("CREATE TABLE IF NOT EXISTS CoupleMessageReads (ReadId INTEGER PRIMARY KEY AUTOINCREMENT, MessageId INTEGER NOT NULL, UserId INTEGER NOT NULL, ReadAt TEXT NOT NULL, UNIQUE(MessageId,UserId))");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessageReads_MessageId ON CoupleMessageReads(MessageId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessageReads_UserId ON CoupleMessageReads(UserId)");
        ExecuteNonQuery("CREATE TABLE IF NOT EXISTS ParentMessageReads (ReadId INTEGER PRIMARY KEY AUTOINCREMENT, MessageId INTEGER NOT NULL, UserId INTEGER NOT NULL, ReadAt TEXT NOT NULL, UNIQUE(MessageId,UserId))");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentMessageReads_MessageId ON ParentMessageReads(MessageId)");
        ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentMessageReads_UserId ON ParentMessageReads(UserId)");

        // 將舊版 ParentStudentLinks 補成 FamilyRelations，讓新的「關係管理」畫面能看見原本親子關係。
        ExecuteNonQuery(
            "INSERT INTO FamilyRelations(UserId1, UserId2, RelationType, Status, CreatedAt) " +
            "SELECT l.ParentUserId, l.StudentUserId, " +
            "CASE WHEN l.Status='AdultChild' THEN 'ParentAdultChild' ELSE 'ParentChild' END, " +
            "CASE WHEN l.Status IN ('Approved','AdultChild') THEN 'Active' ELSE l.Status END, " +
            "IFNULL(l.CreatedAt, datetime('now','localtime')) " +
            "FROM ParentStudentLinks l " +
            "WHERE NOT EXISTS (" +
            "  SELECT 1 FROM FamilyRelations r " +
            "  WHERE ((r.UserId1=l.ParentUserId AND r.UserId2=l.StudentUserId) OR (r.UserId1=l.StudentUserId AND r.UserId2=l.ParentUserId)) " +
            "    AND r.RelationType IN ('ParentChild','ParentAdultChild')" +
            ")");
    }

    private static void TryExecute(string sql)
    {
        try
        {
            ExecuteNonQuery(sql);
        }
        catch
        {
            // SQLite 在欄位已存在時會丟例外；升級流程忽略即可。
        }
    }

    private static void SeedData()
    {
        if (Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM Users")) > 0) return;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        AddUser("admin", "1234", "Admin", now);
        AddUser("student", "1234", "Student", now);
        AddUser("parent", "1234", "Parent", now);
        var admin = Id("admin"); var student = Id("student"); var parent = Id("parent");
        ExecuteNonQuery("INSERT INTO Families(FamilyName, CreatedAt) VALUES('測試家庭', @now)", P("@now", now));
        var family = Convert.ToInt32(ExecuteScalar("SELECT FamilyId FROM Families LIMIT 1"));
        ExecuteNonQuery("INSERT INTO FamilyMembers(FamilyId, UserId, MemberRole, CreatedAt) VALUES(@f,@u,'Parent',@n),(@f,@s,'Student',@n)", P("@f", family, "@u", parent, "@s", student, "@n", now));
        ExecuteNonQuery("INSERT INTO ParentStudentLinks(ParentUserId, StudentUserId, Status, CreatedAt) VALUES(@p,@s,'Approved',@n)", P("@p", parent, "@s", student, "@n", now));
        ExecuteNonQuery("INSERT INTO FamilyRelations(UserId1, UserId2, RelationType, Status, CreatedAt) VALUES(@p,@s,'ParentChild','Active',@n)", P("@p", parent, "@s", student, "@n", now));
        SeedAchievements(student); SeedAchievements(parent); SeedAchievements(admin);
        var today = DateTime.Today; var month = today.ToString("yyyy-MM");
        ExecuteNonQuery("INSERT INTO Courses(UserId,CourseName,Teacher,Classroom,Weekday,StartTime,EndTime,Color,Note,CreatedAt) VALUES (@u,'視窗程式設計','王老師','A101','Monday','09:00','12:00','#2563eb','期末專題課',@n),(@u,'資料結構','李老師','B202','Tuesday','13:00','15:00','#16a34a','',@n),(@u,'機率統計','陳老師','C303','Wednesday','10:00','12:00','#f97316','',@n)", P("@u", student, "@n", now));
        AddExpense(student, null, "Personal", "Expense", "餐飲", 120, "午餐");
        AddExpense(student, null, "Personal", "Expense", "交通", 60, "捷運");
        AddExpense(student, null, "Personal", "Expense", "學習", 850, "買資料結構課本");
        AddExpense(student, null, "Personal", "Expense", "娛樂", 300, "電影");
        AddExpense(student, null, "Personal", "Income", "生活費", 10000, "月生活費");
        AddExpense(parent, null, "Personal", "Income", "薪水", 50000, "薪資");
        AddExpense(parent, null, "Personal", "Expense", "家庭", 3000, "家庭支出");
        AddExpense(parent, null, "Personal", "Expense", "孩子教育", 2000, "補習教材");
        AddExpense(parent, family, "Family", "Expense", "家庭", 1200, "家庭聚餐");
        AddExpense(parent, family, "Family", "Expense", "生活用品", 600, "生活用品");
        ExecuteNonQuery("INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,FoodBudget,TrafficBudget,StudyBudget,EntertainmentBudget,OtherBudget,CreatedAt) VALUES(@u,NULL,'Personal',@m,10000,4000,1500,2000,2000,500,@n),(@p,NULL,'Personal',@m,30000,0,0,0,0,0,@n),(NULL,@f,'Family',@m,15000,0,0,0,0,0,@n)", P("@u", student, "@p", parent, "@f", family, "@m", month, "@n", now));
        AddTodo(student, null, "Personal", "視窗程式設計期末專題", today, today.AddDays(7), "High", "進行中", 0, "完成 CampusLifePlus");
        AddTodo(student, null, "Personal", "資料結構作業", today, today.AddDays(3), "Medium", "未完成", 0, "");
        AddTodo(student, null, "Personal", "機率統計複習", today, today.AddDays(5), "High", "未完成", 0, "");
        AddTodo(student, null, "Personal", "買課本", today.AddDays(-2), today, "Low", "已完成", 850, "");
        AddTodo(parent, null, "Personal", "繳水電費", today, today.AddDays(2), "Medium", "未完成", 0, "");
        AddTodo(parent, null, "Personal", "查看孩子本週待辦", today, today.AddDays(1), "High", "進行中", 0, "");
        AddTodo(parent, null, "Personal", "規劃家庭聚餐", today, today.AddDays(4), "Low", "未完成", 0, "");
        AddTodo(parent, family, "Family", "週末家庭整理", today, today.AddDays(6), "Medium", "未完成", 0, "");
        AddTodo(parent, family, "Family", "期末週關心孩子讀書進度", today, today.AddDays(5), "High", "進行中", 0, "");
        AddEvent(parent, family, "Family", "家庭聚餐", "FamilyEvent", today.AddDays(2).AddHours(18), today.AddDays(2).AddHours(20));
        AddEvent(student, family, "Family", "期末專題 DEMO", "StudentEvent", today.AddDays(7).AddHours(10), today.AddDays(7).AddHours(11));
        AddEvent(parent, family, "Family", "繳費提醒", "Reminder", today.AddDays(3).AddHours(9), today.AddDays(3).AddHours(9.5));
        ExecuteNonQuery("INSERT INTO ParentMessages(ParentUserId,StudentUserId,Title,Content,CreatedAt) VALUES(@p,@s,'繼續保持','這週有記帳也有安排作業，很棒，繼續保持！',@n)", P("@p", parent, "@s", student, "@n", now));
        ExecuteNonQuery("INSERT INTO Announcements(AdminUserId,Title,Content,CreatedAt,IsActive) VALUES(@a,'期末週提醒','記得安排讀書計畫並控制預算。',@n,1)", P("@a", admin, "@n", now));
        ExecuteNonQuery("INSERT INTO ParentRules(ParentUserId,StudentUserId,RuleType,LimitValue,Message,CreatedAt) VALUES(@p,@s,'單筆支出上限',1000,'單筆支出超過 1000 元時提醒',@n),(@p,@s,'待辦完成率提醒',70,'待辦完成率低於 70% 時提醒',@n)", P("@p", parent, "@s", student, "@n", now));
    }

    private static void EnsureBuiltinDemoData()
    {
        try
        {
            var student = TryUserId("student");
            var parent = TryUserId("parent");
            var demoPartner = EnsureDemoUser("partner", "1234", "Student");
            var family = TryFirstFamilyId();
            if (student == null || parent == null) return;

            var today = DateTime.Today;
            var month = today.ToString("yyyy-MM");

            // 只補內建 student / parent / partner 測試帳號，使用者後續新增的帳號仍然保持空白。
            // partner 是示範用伴侶帳號，讓 student 一登入就能示範伴侶模式。
            EnsureCourse(student.Value, "作業系統", "周老師", "D404", "Thursday", "14:00", "16:00", "期末考重點：排程、同步、記憶體管理");
            EnsureCourse(student.Value, "英文簡報訓練", "林老師", "E205", "Friday", "10:00", "12:00", "練習期末專題英文介紹");

            EnsureTodo(student.Value, null, "Personal", "整理視窗程式簡報", today, today.AddDays(2), "High", "進行中", 0, "準備 Demo 流程與功能截圖");
            EnsureTodo(student.Value, null, "Personal", "複習資料結構樹與圖", today, today.AddDays(4), "Medium", "未完成", 0, "考前整理 AVL、BFS、DFS");
            EnsureTodo(student.Value, null, "Personal", "上傳期末報告 PDF", today.AddDays(1), today.AddDays(6), "High", "未完成", 0, "確認格式與檔名");

            EnsureEvent(student.Value, null, "Personal", "讀書會", "Study", today.AddDays(1).AddHours(19), today.AddDays(1).AddHours(21), "準備資料結構與作業系統");
            EnsureEvent(student.Value, null, "Personal", "期末報告練習", "StudentEvent", today.AddDays(4).AddHours(15), today.AddDays(4).AddHours(17), "練習 PicoLife+ 操作展示");

            EnsureExpense(student.Value, null, "Personal", "Expense", "餐飲", 95, "早餐與咖啡");
            EnsureExpense(student.Value, null, "Personal", "Expense", "學習", 320, "列印期末報告資料");
            EnsureExpense(student.Value, null, "Personal", "Income", "打工", 2500, "校內工讀薪資");

            EnsureBudget(student.Value, null, "Personal", month, 12000, 4500, 1600, 2500, 2200, 0, 1200);

            var coupleFamilyId = EnsureDemoPartnerLink(student.Value, demoPartner);
            EnsureCoupleDemoTodos(student.Value, coupleFamilyId, today);
            EnsureCoupleDemoEvents(student.Value, coupleFamilyId, today);
            EnsureCoupleDemoMessages(student.Value, demoPartner, coupleFamilyId, today);
            EnsureBudget(student.Value, coupleFamilyId, "Couple", month, 8000, 2500, 1200, 0, 2200, 0, 2100);

            if (family != null)
            {
                EnsureExpense(parent.Value, family.Value, "Family", "Expense", "家庭", 1800, "週末家庭聚餐訂位");
                EnsureExpense(parent.Value, family.Value, "Family", "Expense", "交通", 900, "家庭出遊交通費");
                EnsureExpense(parent.Value, family.Value, "Family", "Expense", "孩子教育", 1500, "期末教材與講義");
                EnsureExpense(parent.Value, family.Value, "Family", "Income", "其他", 6000, "家庭共同基金撥款");

                EnsureTodo(parent.Value, family.Value, "Family", "訂家庭聚餐餐廳", today, today.AddDays(3), "Medium", "未完成", 1800, "確認人數與時間");
                EnsureTodo(parent.Value, family.Value, "Family", "規劃暑假家庭旅遊", today, today.AddDays(10), "High", "進行中", 0, "先列景點、住宿與交通預算");
                EnsureTodo(parent.Value, family.Value, "Family", "採買生活用品", today, today.AddDays(5), "Low", "未完成", 800, "衛生紙、洗衣精、文具");
                EnsureTodo(parent.Value, family.Value, "Family", "確認孩子期末週行程", today, today.AddDays(2), "High", "進行中", 0, "整理考試、報告與休息時間");

                EnsureEvent(parent.Value, family.Value, "Family", "家庭旅遊討論", "FamilyEvent", today.AddDays(5).AddHours(20), today.AddDays(5).AddHours(21), "討論暑假旅遊地點與預算");
                EnsureEvent(parent.Value, family.Value, "Family", "親子讀書時間", "FamilyEvent", today.AddDays(1).AddHours(20), today.AddDays(1).AddHours(21), "陪學生整理期末進度");
                EnsureEvent(parent.Value, family.Value, "Family", "採買生活用品", "Reminder", today.AddDays(4).AddHours(10), today.AddDays(4).AddHours(11), "週末前完成家庭採買");
                EnsureEvent(parent.Value, family.Value, "Family", "家庭電影夜", "FamilyEvent", today.AddDays(8).AddHours(19), today.AddDays(8).AddHours(21), "期末週後放鬆活動");

                EnsureBudget(null, family.Value, "Family", month, 22000, 6500, 2500, 4000, 3500, 4500, 1000);
            }
        }
        catch
        {
            // Demo 補資料只是展示用；若使用者資料庫正在被鎖定，不影響主程式啟動。
        }
    }

    private static int EnsureDemoUser(string username, string password, string role)
    {
        var existing = TryUserId(username);
        if (existing != null)
        {
            return existing.Value;
        }

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        AddUser(username, password, role, now);
        var id = Id(username);
        SeedAchievements(id);
        return id;
    }

    private static int EnsureDemoPartnerLink(int userId, int partnerUserId)
    {
        var existing = ExecuteScalar(
            "SELECT CoupleFamilyId FROM PartnerLinks " +
            "WHERE Status='Active' AND ((UserId1=@a AND UserId2=@b) OR (UserId1=@b AND UserId2=@a)) " +
            "ORDER BY PartnerLinkId DESC LIMIT 1",
            P("@a", userId, "@b", partnerUserId));

        if (existing != null && existing != DBNull.Value)
        {
            return Convert.ToInt32(existing);
        }

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var userName = Convert.ToString(ExecuteScalar("SELECT Username FROM Users WHERE UserId=@u", P("@u", userId))) ?? "student";
        var partnerName = Convert.ToString(ExecuteScalar("SELECT Username FROM Users WHERE UserId=@u", P("@u", partnerUserId))) ?? "partner";
        var coupleName = $"{userName} 與 {partnerName} 的伴侶空間";

        ExecuteNonQuery(
            "INSERT INTO Families(FamilyName, CreatedAt) VALUES(@name, @now)",
            P("@name", coupleName, "@now", now));

        var coupleFamilyId = Convert.ToInt32(ExecuteScalar(
            "SELECT FamilyId FROM Families WHERE FamilyName=@name ORDER BY FamilyId DESC LIMIT 1",
            P("@name", coupleName)));

        ExecuteNonQuery(
            "INSERT INTO PartnerLinks(UserId1, UserId2, CoupleFamilyId, Status, CreatedAt) " +
            "VALUES(@a, @b, @f, 'Active', @now)",
            P("@a", userId, "@b", partnerUserId, "@f", coupleFamilyId, "@now", now));

        return coupleFamilyId;
    }

    private static void EnsureCoupleDemoTodos(int userId, int coupleFamilyId, DateTime today)
    {
        // 這些是 student 預設伴侶模式的展示待辦，甘特圖會直接使用同一批 Couple 待辦。
        EnsureTodo(userId, coupleFamilyId, "Couple", "討論週末約會地點", today, today.AddDays(1), "Medium", "進行中", 0, "各自列 3 個想去的地方，晚上一起決定");
        EnsureTodo(userId, coupleFamilyId, "Couple", "訂電影票與晚餐", today.AddDays(1), today.AddDays(3), "High", "未完成", 1200, "先看場次，再決定附近餐廳");
        EnsureTodo(userId, coupleFamilyId, "Couple", "準備交往紀念日小卡", today.AddDays(2), today.AddDays(5), "High", "未完成", 200, "寫一段想對對方說的話");
        EnsureTodo(userId, coupleFamilyId, "Couple", "一起存兩人小旅行基金", today, today.AddDays(14), "Medium", "進行中", 3000, "先設定目標金額與各自負擔比例");
        EnsureTodo(userId, coupleFamilyId, "Couple", "分工準備野餐用品", today.AddDays(3), today.AddDays(7), "Low", "未完成", 600, "一人負責飲料，一人負責點心與墊子");
        EnsureTodo(userId, coupleFamilyId, "Couple", "整理兩人願望清單", today.AddDays(4), today.AddDays(10), "Low", "未完成", 0, "想去的地方、想吃的店、想一起完成的小事");
    }

    private static void EnsureCoupleDemoEvents(int userId, int coupleFamilyId, DateTime today)
    {
        EnsureEvent(userId, coupleFamilyId, "Couple", "週末約會討論", "CoupleEvent", today.AddDays(1).AddHours(21), today.AddDays(1).AddHours(21.5), "一起決定週末約會地點");
        EnsureEvent(userId, coupleFamilyId, "Couple", "電影與晚餐約會", "CoupleEvent", today.AddDays(3).AddHours(18), today.AddDays(3).AddHours(22), "看電影後一起吃晚餐");
        EnsureEvent(userId, coupleFamilyId, "Couple", "紀念日小驚喜", "CoupleEvent", today.AddDays(5).AddHours(19), today.AddDays(5).AddHours(20), "準備小卡與小禮物");
    }

    private static void EnsureCoupleDemoMessages(int studentId, int partnerId, int coupleFamilyId, DateTime today)
    {
        EnsureCoupleMessage(coupleFamilyId, studentId, "週末約會小提醒", "我先查幾間想吃的餐廳，晚上一起選好不好？", "Pink", today.AddHours(9));
        EnsureCoupleMessage(coupleFamilyId, partnerId, "記得休息一下", "期末專題辛苦了，今天也要記得吃飯和喝水。", "Sky", today.AddHours(11));
        EnsureCoupleMessage(coupleFamilyId, studentId, "小旅行基金", "這週我們各自先存一點，月底再看要去哪裡玩。", "Lavender", today.AddDays(1).AddHours(20));

        // Demo 已讀名單：讓情侶佈告欄一開始就能展示「誰已讀」。
        EnsureCoupleMessageRead(coupleFamilyId, "週末約會小提醒", partnerId, today.AddHours(10));
        EnsureCoupleMessageRead(coupleFamilyId, "記得休息一下", studentId, today.AddHours(12));
    }

    private static void EnsureCoupleMessage(int coupleFamilyId, int senderUserId, string title, string content, string pinColor, DateTime createdAt)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM CoupleMessages WHERE CoupleFamilyId=@c AND SenderUserId=@u AND Title=@title",
            P("@c", coupleFamilyId, "@u", senderUserId, "@title", title)));
        if (exists > 0) return;

        ExecuteNonQuery(
            "INSERT INTO CoupleMessages(CoupleFamilyId,SenderUserId,Title,Content,IsRead,CreatedAt,PinColor,ExpiresAt) " +
            "VALUES(@c,@u,@title,@content,0,@created,@color,@expires)",
            P("@c", coupleFamilyId, "@u", senderUserId, "@title", title, "@content", content, "@created", createdAt.ToString("yyyy-MM-dd HH:mm:ss"), "@color", pinColor, "@expires", createdAt.AddDays(7).ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static void EnsureCoupleMessageRead(int coupleFamilyId, string title, int readerUserId, DateTime readAt)
    {
        ExecuteNonQuery("CREATE TABLE IF NOT EXISTS CoupleMessageReads (ReadId INTEGER PRIMARY KEY AUTOINCREMENT, MessageId INTEGER NOT NULL, UserId INTEGER NOT NULL, ReadAt TEXT NOT NULL, UNIQUE(MessageId,UserId))");

        var messageId = ExecuteScalar(
            "SELECT MessageId FROM CoupleMessages WHERE CoupleFamilyId=@c AND Title=@title ORDER BY MessageId DESC LIMIT 1",
            P("@c", coupleFamilyId, "@title", title));
        if (messageId == null || messageId == DBNull.Value) return;

        ExecuteNonQuery(
            "INSERT OR IGNORE INTO CoupleMessageReads(MessageId,UserId,ReadAt) VALUES(@m,@u,@r)",
            P("@m", Convert.ToInt32(messageId), "@u", readerUserId, "@r", readAt.ToString("yyyy-MM-dd HH:mm:ss")));
        ExecuteNonQuery(
            "UPDATE CoupleMessages SET IsRead=1 WHERE MessageId=@m",
            P("@m", Convert.ToInt32(messageId)));
    }

    private static int? TryUserId(string username)
    {
        var value = ExecuteScalar("SELECT UserId FROM Users WHERE Username=@u AND IsActive=1 LIMIT 1", P("@u", username));
        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    private static int? TryFirstFamilyId()
    {
        var value = ExecuteScalar("SELECT FamilyId FROM Families ORDER BY FamilyId LIMIT 1");
        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    private static void EnsureCourse(int userId, string name, string teacher, string room, string weekday, string start, string end, string note)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM Courses WHERE UserId=@u AND CourseName=@name",
            P("@u", userId, "@name", name)));
        if (exists > 0) return;

        ExecuteNonQuery(
            "INSERT INTO Courses(UserId,CourseName,Teacher,Classroom,Weekday,StartTime,EndTime,Color,Note,CreatedAt) " +
            "VALUES(@u,@name,@teacher,@room,@weekday,@start,@end,'#2563eb',@note,@now)",
            P("@u", userId, "@name", name, "@teacher", teacher, "@room", room, "@weekday", weekday, "@start", start, "@end", end, "@note", note, "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static void EnsureTodo(int userId, int? familyId, string scope, string title, DateTime start, DateTime due, string priority, string status, int cost, string note)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM Todos WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Title=@title",
            P("@u", userId, "@f", familyId, "@scope", scope, "@title", title)));
        if (exists > 0) return;

        AddTodo(userId, familyId, scope, title, start, due, priority, status, cost, note);
    }

    private static void EnsureEvent(int userId, int? familyId, string scope, string title, string type, DateTime start, DateTime end, string description)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM CalendarEvents WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Title=@title",
            P("@u", userId, "@f", familyId, "@scope", scope, "@title", title)));
        if (exists > 0) return;

        ExecuteNonQuery(
            "INSERT INTO CalendarEvents(UserId,FamilyId,Scope,Title,Description,EventType,StartDateTime,EndDateTime,Color,CreatedAt) " +
            "VALUES(@u,@f,@scope,@title,@description,@type,@start,@end,'#2563eb',@now)",
            P("@u", userId, "@f", familyId, "@scope", scope, "@title", title, "@description", description, "@type", type, "@start", start.ToString("yyyy-MM-dd HH:mm:ss"), "@end", end.ToString("yyyy-MM-dd HH:mm:ss"), "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static void EnsureExpense(int userId, int? familyId, string scope, string type, string category, int amount, string note)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM Expenses WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Type=@type AND Category=@category AND Amount=@amount AND Note=@note",
            P("@u", userId, "@f", familyId, "@scope", scope, "@type", type, "@category", category, "@amount", amount, "@note", note)));
        if (exists > 0) return;

        AddExpense(userId, familyId, scope, type, category, amount, note);
    }

    private static void EnsureBudget(int? userId, int? familyId, string scope, string month, int total, int food, int traffic, int study, int entertainment, int familyBudget, int other)
    {
        var exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM Budgets WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Month=@month",
            P("@u", userId, "@f", familyId, "@scope", scope, "@month", month)));

        if (exists > 0)
        {
            ExecuteNonQuery(
                "UPDATE Budgets SET TotalBudget=@total, FoodBudget=@food, TrafficBudget=@traffic, StudyBudget=@study, EntertainmentBudget=@ent, FamilyBudget=@familyBudget, OtherBudget=@other " +
                "WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Month=@month",
                P("@u", userId, "@f", familyId, "@scope", scope, "@month", month, "@total", total, "@food", food, "@traffic", traffic, "@study", study, "@ent", entertainment, "@familyBudget", familyBudget, "@other", other));
            return;
        }

        ExecuteNonQuery(
            "INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,FoodBudget,TrafficBudget,StudyBudget,EntertainmentBudget,FamilyBudget,OtherBudget,CreatedAt) " +
            "VALUES(@u,@f,@scope,@month,@total,@food,@traffic,@study,@ent,@familyBudget,@other,@now)",
            P("@u", userId, "@f", familyId, "@scope", scope, "@month", month, "@total", total, "@food", food, "@traffic", traffic, "@study", study, "@ent", entertainment, "@familyBudget", familyBudget, "@other", other, "@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static void AddUser(string username, string password, string role, string now)
    {
        ExecuteNonQuery("INSERT INTO Users(Username,PasswordHash,Role,IsActive,CreatedAt) VALUES(@u,@p,@r,1,@n)", P("@u", username, "@p", Sha256(password), "@r", role, "@n", now));
        var id = Id(username);
        ExecuteNonQuery("INSERT INTO UserStats(UserId) VALUES(@id)", P("@id", id));
    }

    private static int Id(string username) => Convert.ToInt32(ExecuteScalar("SELECT UserId FROM Users WHERE Username=@u", P("@u", username)));
    private static void SeedAchievements(int userId)
    {
        string[,] rows = { { "記帳起步", "完成第一筆記帳", "1", "Finance" }, { "連續記帳 3 天", "連續 3 天有記帳", "3", "Finance" }, { "連續記帳 7 天", "連續 7 天有記帳", "7", "Finance" }, { "作業終結者", "完成 10 個待辦事項", "10", "Todo" }, { "準時達人", "完成 5 個未逾期待辦", "5", "Todo" }, { "課表規劃師", "新增 5 門課程", "5", "Course" }, { "預算守門員", "本月支出未超過預算", "1", "Budget" }, { "月報表專家", "匯出一次月報表", "1", "Report" }, { "家庭協作", "建立第一個家庭共同事項", "1", "Family" }, { "行事曆達人", "新增 5 個行事曆事件", "5", "Calendar" } };
        for (var i = 0; i < rows.GetLength(0); i++) ExecuteNonQuery("INSERT INTO Achievements(UserId,Name,Description,Target,Category) VALUES(@u,@n,@d,@t,@c)", P("@u", userId, "@n", rows[i, 0], "@d", rows[i, 1], "@t", int.Parse(rows[i, 2]), "@c", rows[i, 3]));
    }

    private static void AddExpense(int userId, int? familyId, string scope, string type, string category, int amount, string note) => ExecuteNonQuery("INSERT INTO Expenses(UserId,FamilyId,Scope,Date,Type,Category,Amount,Note,CreatedAt) VALUES(@u,@f,@s,@d,@t,@c,@a,@note,@n)", P("@u", userId, "@f", familyId, "@s", scope, "@d", DateTime.Today.ToString("yyyy-MM-dd"), "@t", type, "@c", category, "@a", amount, "@note", note, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    private static void AddTodo(int userId, int? familyId, string scope, string title, DateTime start, DateTime due, string priority, string status, int cost, string note) => ExecuteNonQuery("INSERT INTO Todos(UserId,FamilyId,Scope,Title,StartDate,DueDate,Priority,Status,EstimatedCost,Note,CreatedAt,CompletedAt) VALUES(@u,@f,@s,@title,@st,@due,@p,@status,@cost,@note,@n,@done)", P("@u", userId, "@f", familyId, "@s", scope, "@title", title, "@st", start.ToString("yyyy-MM-dd"), "@due", due.ToString("yyyy-MM-dd"), "@p", priority, "@status", status, "@cost", cost, "@note", note, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), "@done", status == "已完成" ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : null));
    private static void AddEvent(int userId, int? familyId, string scope, string title, string type, DateTime start, DateTime end) => ExecuteNonQuery("INSERT INTO CalendarEvents(UserId,FamilyId,Scope,Title,Description,EventType,StartDateTime,EndDateTime,Color,CreatedAt) VALUES(@u,@f,@s,@title,'',@type,@st,@en,'#2563eb',@n)", P("@u", userId, "@f", familyId, "@s", scope, "@title", title, "@type", type, "@st", start.ToString("yyyy-MM-dd HH:mm:ss"), "@en", end.ToString("yyyy-MM-dd HH:mm:ss"), "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

    public static Dictionary<string, object?> P(params object?[] values)
    {
        var p = new Dictionary<string, object?>();
        for (var i = 0; i < values.Length; i += 2) p[(string)values[i]!] = values[i + 1];
        return p;
    }
}
