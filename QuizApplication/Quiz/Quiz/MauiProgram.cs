using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Quiz.Data;
using Quiz.Services;
using Quiz.ViewModels;
using Quiz.Views;

namespace Quiz
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
            builder.Services.AddDbContextFactory<QuizDbContext>();
            builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(60) });

            builder.Services.AddSingleton<IDriveService, GoogleDriveService>();
            builder.Services.AddSingleton<ISubjectSyncService, SubjectSyncService>();
            builder.Services.AddSingleton<IQuizService, QuizService>();
            builder.Services.AddSingleton<IResultService, ResultService>();

            builder.Services.AddTransient<StartupViewModel>();
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<QuizSetupViewModel>();
            builder.Services.AddTransient<QuizViewModel>();
            builder.Services.AddTransient<ResultViewModel>();
            builder.Services.AddTransient<HistoryViewModel>();

            builder.Services.AddTransient<StartupPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<QuizSetupPage>();
            builder.Services.AddTransient<QuizPage>();
            builder.Services.AddTransient<ResultPage>();
            builder.Services.AddTransient<HistoryPage>();
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
