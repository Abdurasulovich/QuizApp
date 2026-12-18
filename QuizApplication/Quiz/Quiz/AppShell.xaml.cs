using Quiz.Views;

namespace Quiz
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("setup", typeof(QuizSetupPage));
            Routing.RegisterRoute("quiz", typeof(QuizPage));
            Routing.RegisterRoute("result", typeof(ResultPage));
            Routing.RegisterRoute("history", typeof(HistoryPage));
        }
    }
}
