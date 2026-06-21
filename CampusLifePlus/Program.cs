namespace CampusLifePlus;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Data.DatabaseHelper.InitializeDatabase();
        Application.Run(new Forms.LoginForm());
    }    
}
