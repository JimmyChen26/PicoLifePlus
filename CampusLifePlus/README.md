# CampusLifePlus

## 專案簡介
CampusLifePlus 是「家庭整合式學生理財、課業、行事曆與成就管理系統」。系統使用 C# Windows Forms 與 SQLite，不需要伺服器或雲端資料庫，適合作為視窗程式設計期末專題。

## 功能特色
- 三種角色：Student、Parent、Admin
- 四種模式：學生個人、家長個人、查看學生、家庭整合
- SQLite 自動建庫與 DEMO 測試資料
- Login / Register / ModeSelect
- Dashboard 卡片統計與簡易圖表
- 記帳、待辦、行事曆、課表、預算基本 CRUD
- 甘特圖自訂繪圖
- 積分、等級、成就、獎勵紀錄
- 家長留言與提醒資料
- Admin 帳號管理、公告、操作紀錄、資料備份

## 使用技術
- C#
- Windows Forms
- .NET 9 Windows Desktop
- Microsoft.Data.Sqlite
- SQLite local database

## 預設帳號
| 角色 | 帳號 | 密碼 |
|---|---|---|
| Admin | admin | 1234 |
| Student | student | 1234 |
| Parent | parent | 1234 |

初始化時會自動建立 `parent` 與 `student` 的 Approved 綁定關係，並加入「測試家庭」。

## 專案架構
- `Forms/`：LoginForm、RegisterForm、ModeSelectForm、MainShellForm、AdminMainForm
- `Controls/`：Dashboard、Calendar、Expense、Budget、Todo、Course、Gantt、Achievement、RewardLog、Message、Settings
- `Services/`：Auth、Family、Expense、Budget、Todo、Course、Calendar、Reward、Achievement、Parent、Admin、Report、AuditLog
- `Data/DatabaseHelper.cs`：SQLite 建庫、初始化、ExecuteNonQuery、ExecuteScalar、ExecuteQuery
- `Models/Models.cs`：主要資料模型
- `Reports/`：匯出月報表輸出位置

## 安裝與執行
1. 使用 Visual Studio 開啟 `CampusLifePlus.csproj`。
2. 還原 NuGet 套件。
3. 編譯並執行。
4. 第一次執行會在輸出目錄建立 `campus_life_plus.db`。
5. 登入後依角色選擇模式。

## 資料庫摘要
系統建立 Users、Families、FamilyMembers、ParentStudentLinks、Expenses、Budgets、Courses、Todos、CalendarEvents、UserStats、Achievements、RewardLogs、ParentMessages、Announcements、ParentRules、AuditLogs 共 16 張資料表。

## 截圖放置說明
建議建立 `Screenshots/`，放入 Login、ModeSelect、Dashboard、Expense、Todo、Calendar、Gantt、Admin 頁面截圖，用於期末報告。

## 注意事項
- 密碼以 SHA256 儲存。
- 所有 SQL 皆使用參數化查詢。
- 家長查看學生模式預設為唯讀，家長可留言但不直接修改學生私人資料。
- 進階圖表採用自訂 Panel 繪圖與 DataGridView，避免依賴複雜 UI 套件。
