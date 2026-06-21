# PicoLife+ 小日通

<img width="520" height="127" alt="picolife_logo_full" src="https://github.com/user-attachments/assets/f4cc7d01-2329-4a65-bb2d-79fe1a3c5f5f" />


PicoLife+ 是一套以 **學生生活管理** 為核心，並延伸支援 **家長查看、家庭共享、伴侶共享** 的 Windows Forms 生活管理系統。
系統透過「模式切換」與「資料範圍」設計，讓同一個使用者可以在不同生活情境中切換資料視角，避免個人、家庭與伴侶資料混在一起。

---

## 專案特色

* **多角色登入**：支援 Student、Parent、Admin。
* **多模式切換**：學生個人模式、家長個人模式、查看學生模式、家庭模式、伴侶模式。
* **個人生活管理**：行事曆、記帳、預算、待辦、課表、甘特圖、成就與獎勵。
* **家庭共享管理**：家庭行事曆、家庭記帳、家庭預算、家庭待辦、家庭甘特圖與家庭佈告欄。
* **伴侶共享管理**：情侶行事曆、情侶記帳、情侶預算、情侶待辦、情侶甘特圖與情侶佈告欄。
* **關係管理**：可新增孩子、共同家長、伴侶，也可解除關係。
* **已讀便利貼**：佈告欄支援已讀名單，可以確認誰已讀。
* **新帳號乾淨資料**：新建立帳號預設行事曆、課表、記帳、待辦皆為空；內建 Demo 帳號才會預載展示資料。
* **品牌化介面**：視窗左上角、登入入口與主畫面皆套用 PicoLife+ Logo 與 App Icon。

---

## 開發環境

| 項目    | 說明                    |
| ----- | --------------------- |
| 開發語言  | C#                    |
| UI 框架 | Windows Forms         |
| 目標框架  | .NET 9.0 Windows      |
| 資料庫   | SQLite                |
| 主要套件  | Microsoft.Data.Sqlite |
| 開發工具  | Visual Studio         |

---

## 快速開始

### 1. 開啟專案

使用 Visual Studio 開啟專案資料夾中的 `.sln` 或 `.csproj`。

### 2. 還原套件

若 Visual Studio 沒有自動還原 NuGet 套件，可手動執行：

```powershell
dotnet restore
```

### 3. 建置與執行

```powershell
dotnet build
dotnet run
```

也可以直接在 Visual Studio 中按下 `F5` 執行。

---

## 內建 Demo 帳號

| 帳號        | 密碼     | 角色      | 用途             |
| --------- | ------ | ------- | -------------- |
| `student` | `1234` | Student | 展示學生個人、家庭、伴侶功能 |
| `parent`  | `1234` | Parent  | 展示家長查看學生、家庭功能  |
| `partner` | `1234` | Student | 展示伴侶共享功能       |
| `admin`   | `1234` | Admin   | 展示管理者功能        |

> 新增帳號預設不會自動產生課表、行事曆、記帳或待辦資料，方便測試資料隔離。

---

## 系統模式說明

| 模式     | 資料範圍                              | 主要用途        |
| ------ | --------------------------------- | ----------- |
| 學生個人模式 | Personal + 可見 Family / Couple 行事曆 | 管理學生自己的生活資料 |
| 家長個人模式 | Personal + 可見 Family / Couple 行事曆 | 管理家長自己的資料   |
| 查看學生模式 | 被選學生 Personal，唯讀                  | 家長查看孩子資料    |
| 家庭模式   | Family                            | 家庭共同管理      |
| 伴侶模式   | Couple                            | 情侶共同管理      |

---

## 圖片放置說明

README 中的展示圖預設放在：

```text
docs/images/
```

建議將截圖依照下列檔名放入資料夾：

```text
docs/images/login.png
docs/images/mode-select-student.png
docs/images/mode-select-relationship.png
docs/images/dashboard.png
docs/images/calendar.png
docs/images/expense.png
docs/images/budget.png
docs/images/todo.png
docs/images/course.png
docs/images/gantt.png
docs/images/achievement.png
docs/images/reward.png
docs/images/family-board.png
```

Logo 圖片與 App Icon 則放在：

```text
Assets/PicoLife.ico
Assets/picolife_app_icon.png
Assets/picolife_logo_full.png
```

---

## 功能展示

### 1. 登入入口

登入入口提供角色選擇、帳號密碼登入、顯示密碼與註冊新帳號功能。左側以深色品牌區塊展示 PicoLife+ 小日通的定位、使用流程與預設體驗帳號，右側則是主要登入表單。

<img width="596" height="374" alt="螢幕擷取畫面 2026-06-21 171654" src="https://github.com/user-attachments/assets/db1b9158-6295-416f-97b5-4e58def6a893" />


主要功能：

* 可選擇 Student、Parent、Admin 角色登入。
* 支援顯示密碼，方便 Demo 時確認輸入內容。
* 提供註冊新帳號入口。
* 內建預設體驗帳號提示。
* 視窗左上角套用 PicoLife+ App Icon。
* 登出後會回到登入畫面，而不是直接關閉整個程式。

---

### 2. 模式選擇

登入成功後，系統會根據目前使用者角色與已建立的關係，顯示可進入的功能模式。學生可以進入學生模式、家庭模式、伴侶模式與關係管理；家長則可以進入家長模式、查看學生模式、家庭模式、伴侶模式與關係管理。

<img width="1279" height="648" alt="螢幕擷取畫面 2026-06-21 171749" src="https://github.com/user-attachments/assets/7b5a6554-6710-4036-97fa-dbfa618943af" />
這是學生模式會看到的

<img width="1279" height="615" alt="螢幕擷取畫面 2026-06-21 171821" src="https://github.com/user-attachments/assets/8258ea90-1aeb-441b-815a-73f3a0639d87" />
這是家長模式會看到的

主要功能：

* 依角色顯示不同模式卡片。
* 依是否有家庭或伴侶關係，自動顯示家庭模式與伴侶模式。
* 每張卡片提供清楚的模式說明。
* 點擊「進入」後會建立對應的 AppSession，並切換資料範圍。
* 視窗左上角同樣套用 PicoLife+ App Icon。

---

### 3. 關係管理

關係管理可以新增或解除家庭與伴侶關係。學生可以新增伴侶，並在成年後將帳號轉成家長帳號；家長可以管理孩子、共同家長與伴侶關係。

<img width="465" height="277" alt="螢幕擷取畫面 2026-06-21 172023" src="https://github.com/user-attachments/assets/0a0a08da-5186-463e-be18-ae07b9290abc" />


主要功能：

* 顯示目前家庭共享空間與伴侶共享空間。
* 可新增孩子、共同家長或伴侶。
* 可解除已建立的關係。
* 學生帳號可轉成家長帳號。
* 關係清單會排除目前使用者自己，避免出現自己綁定自己的誤解。
* 新增或解除關係後，模式選擇頁會重新整理，立即反映可使用的模式。

---

### 4. Dashboard 總覽

Dashboard 會整合當月收支、預算使用率、今日行程、支出分類與近期記帳明細，讓使用者一進入系統就能掌握目前生活狀態。

<img width="1279" height="758" alt="螢幕擷取畫面 2026-06-21 172053" src="https://github.com/user-attachments/assets/7e0de66d-0bbe-47cd-b9ee-ffd7546582c0" />


主要功能：

* 顯示本月收入、支出、結餘與預算。
* 顯示本月預算使用率。
* 顯示今日行程。
* 顯示支出分類圖與近期記帳明細。
* 依目前模式與資料範圍自動切換內容。

---

### 5. 行事曆

行事曆支援月曆檢視、年份與月份切換、事件新增、生日提醒、生理期預測與多事件日期展開。

<img width="1279" height="766" alt="螢幕擷取畫面 2026-06-21 172125" src="https://github.com/user-attachments/assets/e4102c20-0469-49ae-b0f3-505a0cd42b7b" />


主要功能：

* 可新增 `Personal`、`Family`、`Couple` 事件。
* 可新增 `生理期` 事件。
* 支援家庭聚餐、讀書會、紀念日、繳費提醒等事件。
* 多事件日期會顯示「還有 N 件」，可點選查看完整清單。
* 右側顯示選取日期的完整當日行程。
* 事件顯示以「時間 + 事件名稱」呈現，不顯示內部類型名稱。

---

### 6. 記帳管理

記帳管理提供快速記帳、收入 / 支出切換、分類、幣別匯率、常用金額、常用分類與明細分析。

<img width="1279" height="745" alt="螢幕擷取畫面 2026-06-21 172236" src="https://github.com/user-attachments/assets/c4ae9557-eb8a-4b6f-b054-2cdce29b600c" />
總覽的樣子


<img width="1276" height="749" alt="螢幕擷取畫面 2026-06-21 172322" src="https://github.com/user-attachments/assets/d6e98b7a-38c4-4a37-ac49-21b045995ecb" />
明細的樣子，每個月有主題色

<img width="1279" height="761" alt="螢幕擷取畫面 2026-06-21 172410" src="https://github.com/user-attachments/assets/25067d26-565d-40cc-8aa3-bf9520f9a0d9" />
年度分析的樣子

<img width="1278" height="737" alt="螢幕擷取畫面 2026-06-21 172511" src="https://github.com/user-attachments/assets/ad4cf66d-5436-4e4d-858f-57804f7cfe0b" />
存款分析的樣子

主要功能：

* 可新增收入與支出。
* 支援分類管理。
* 支援幣別與匯率換算。
* 可切換總覽、明細、年度分析與存款分析。
* 資料依模式分流，個人、家庭、伴侶資料不混用。

---

### 7. 預算分析

預算分析提供本月預算設定、使用率、支出分類圓餅圖與預算分析重點。

<img width="1275" height="764" alt="螢幕擷取畫面 2026-06-21 172605" src="https://github.com/user-attachments/assets/a73cb7bf-96a3-418e-9ae6-1f57ce597a60" />


主要功能：

* 設定本月總預算。
* 顯示已支出、剩餘預算、使用率與本月收入。
* 依支出分類產生圖表。
* 提供預算分析建議。
* 可匯出報表。

---

### 8. 待辦任務中心

待辦任務中心支援新增、編輯、刪除、狀態切換、提醒與預估費用。

<img width="1279" height="748" alt="螢幕擷取畫面 2026-06-21 172634" src="https://github.com/user-attachments/assets/c199a120-b024-499d-8bea-09d602e7daeb" />


主要功能：

* 顯示全部、未完成、進行中、已完成、逾期任務數。
* 可設定開始日、到期日、優先度、狀態與預估費用。
* 可同步到行事曆。
* 支援快速狀態切換。
* 家庭模式與伴侶模式會顯示各自共享的待辦資料。

---

### 9. 課表管理

課表管理以週課表方式呈現學生課程，支援學期切換、週次切換、日期選擇與課程新增 / 修改。

<img width="1279" height="763" alt="螢幕擷取畫面 2026-06-21 172713" src="https://github.com/user-attachments/assets/584434c2-528d-407a-950a-84c7e17010cc" />


主要功能：

* 顯示週一到週五課表。
* 支援課程名稱、老師、教室、星期與時間。
* 可切換學期與週次。
* 學生個人模式可管理自己的課表。
* 家長查看學生模式可查看孩子課表。

---

### 10. 甘特圖

甘特圖會根據待辦任務的開始日與到期日，以時間軸方式呈現任務進度。

<img width="1277" height="758" alt="螢幕擷取畫面 2026-06-21 172743" src="https://github.com/user-attachments/assets/eefe3800-305d-4efe-bd80-0c9e7ff385a9" />


主要功能：

* 依日期範圍顯示任務。
* 顯示未完成、進行中、已完成與逾期狀態。
* 可直接在甘特圖上切換任務狀態。
* 個人、家庭、伴侶模式會各自顯示對應範圍的任務。

---

### 11. 成就中心

成就中心會根據使用者的操作紀錄與生活管理成果，自動解鎖成就。

<img width="1279" height="760" alt="螢幕擷取畫面 2026-06-21 172808" src="https://github.com/user-attachments/assets/b85582c0-c50e-48ed-a56f-e6cd57544713" />


主要功能：

* 顯示解鎖數、完成率、目前等級與累積點數。
* 提供下一個目標。
* 成就類型包含預算、行事曆、記帳、待辦、課表與報表。
* 可搜尋與篩選成就。

---

### 12. 獎勵訊息中心

獎勵訊息中心透過點數與寵物互動，增加使用者持續記錄生活的動機。

<img width="1279" height="759" alt="螢幕擷取畫面 2026-06-21 172837" src="https://github.com/user-attachments/assets/27f23186-8e9c-4fdd-91a2-f7e00a37c94f" />


主要功能：

* 顯示目前照顧的寵物。
* 可餵食、補水、陪玩。
* 完成操作後獲得點數與鼓勵訊息。
* 顯示完整獎勵紀錄。
* 可切換已解鎖寵物。

---

### 13. 家庭佈告欄

家庭佈告欄可以讓家庭成員張貼便利貼，例如提醒、鼓勵、關心、考試提醒或生活小事項。

<img width="1277" height="754" alt="螢幕擷取畫面 2026-06-21 172908" src="https://github.com/user-attachments/assets/78f3f735-7451-47e9-849a-326708622c30" />


主要功能：

* 新增家庭便利貼。
* 支援不同底色與失效時間。
* 顯示便利貼作者與內容。
* 支援已讀名單，可知道誰已讀。
* 不會一打開自動已讀，必須手動按下已讀。

---

## 家庭與伴侶資料隔離設計

系統資料使用 `Scope` 區分資料範圍：

| Scope      | 說明     |
| ---------- | ------ |
| `Personal` | 個人資料   |
| `Family`   | 家庭共享資料 |
| `Couple`   | 伴侶共享資料 |

因此：

* 學生的個人資料不會被其他人看到。
* 家庭事件只會出現在家庭模式與家庭成員可見範圍中。
* 伴侶事件只會出現在伴侶模式與伴侶雙方可見範圍中。
* 家長查看學生模式為唯讀，不會直接修改學生資料。
* 孩子長大轉成家長後，原親子關係會保留為成年子女關係。

---

## 關係管理設計

關係管理支援：

* 新增孩子。
* 新增共同家長。
* 新增伴侶。
* 解除關係。
* 學生成年後轉成家長。
* 顯示家庭與伴侶共享空間狀態。

資料關係包含：

| 關係               | 說明        |
| ---------------- | --------- |
| ParentChild      | 家長與孩子     |
| ParentAdultChild | 家長與成年子女   |
| Spouse           | 共同家長 / 配偶 |
| Partner          | 伴侶        |

---

## 專案資料夾結構

```text
CampusLifePlus/
├─ Assets/
│  ├─ PicoLife.ico
│  ├─ picolife_app_icon.png
│  └─ picolife_logo_full.png
├─ Controls/
│  ├─ AppControls.cs
│  ├─ DashboardControl.cs
│  ├─ CalendarControl.cs
│  ├─ ExpenseControl.cs
│  ├─ BudgetAnalysisControl.cs
│  ├─ TodoControl.cs
│  ├─ CourseControl.cs
│  ├─ GanttChartControl.cs
│  ├─ AchievementControl.cs
│  ├─ RewardLogControl.cs
│  ├─ FamilyMessageControl.cs
│  └─ SettingsControl.cs
├─ Data/
│  └─ DatabaseHelper.cs
├─ Forms/
│  ├─ LoginForm.cs
│  ├─ ModeSelectForm.cs
│  ├─ MainShellForm.cs
│  └─ AdminMainForm.cs
├─ Models/
│  └─ Models.cs
├─ Services/
│  └─ Services.cs
├─ docs/
│  └─ images/
└─ CampusLifePlus.csproj
```

---

## 建議 Demo 流程

1. 使用 `student / 1234 / Student` 登入。
2. 展示登入頁的品牌 Logo、體驗帳號與角色選擇。
3. 進入模式選擇頁，展示學生模式、家庭模式、伴侶模式與關係管理。
4. 打開關係管理，展示家庭空間、伴侶空間與已建立關係清單。
5. 進入學生個人模式，展示 Dashboard。
6. 展示行事曆，新增 Personal / Family / Couple 事件。
7. 展示記帳、預算與待辦。
8. 展示課表與甘特圖。
9. 切換到家庭模式，展示家庭行事曆與家庭佈告欄。
10. 切換到伴侶模式，展示情侶待辦、情侶甘特圖與情侶佈告欄。
11. 展示已讀便利貼名單。
12. 登出回到登入畫面。

---

## 設計理念

PicoLife+ 的核心目標不是只做一個單人的行事曆或記帳工具，而是將學生生活、家庭互動與伴侶共享整合在同一套系統中。

透過模式切換與資料範圍分流，使用者可以在不同生活角色中切換：

* 一個人時，管理自己的生活。
* 在家庭中，和家人共同安排事情。
* 在伴侶關係中，和另一半共同規劃生活。
* 作為家長時，可以適度查看孩子資料，但不混入自己的個人資料。

這樣可以達到「共享但不混亂」的生活管理體驗。

---

## 注意事項

* Demo 帳號會預載資料，新建立帳號預設資料為空。
* 若修改資料庫結構後遇到舊資料問題，可重新建立 SQLite 資料庫。
* 行事曆、生理期預測等提醒功能僅作生活管理用途，不代表醫療或專業建議。
* 伴侶資料與家庭資料使用不同 Scope 儲存，不會互相混入。
  ::: 
