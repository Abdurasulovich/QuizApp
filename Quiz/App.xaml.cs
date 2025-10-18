using Quiz.Services;

namespace Quiz
{
    public partial class App : Application
    {
        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            try
            {
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

                MainPage = new AppShell();

                // Database ni initialize qilish
                InitializeDatabaseAsync(serviceProvider).ConfigureAwait(false);

                System.Diagnostics.Debug.WriteLine("App started successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"App Constructor Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            }
        }

        private async Task InitializeDatabaseAsync(IServiceProvider serviceProvider)
        {
            try
            {
                var initService = serviceProvider.GetService<QuizInitializationService>();

                if (initService != null)
                {
                    System.Diagnostics.Debug.WriteLine("Initializing database...");
                    await initService.InitializeQuestionsAsync();
                    System.Diagnostics.Debug.WriteLine("Database initialization completed");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            }
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            System.Diagnostics.Debug.WriteLine($"FATAL: {exception?.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {exception?.StackTrace}");
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"Unobserved Task Exception: {e.Exception?.Message}");
            e.SetObserved();
        }
    }
}