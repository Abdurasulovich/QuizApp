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

            builder.Services.AddSingleton<ISeedingService, SeedingService>();
            builder.Services.AddSingleton<IQuizService, QuizService>();
            builder.Services.AddSingleton<IProgressService, ProgressService>();

            builder.Services.AddTransient<SeedingViewModel>();
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<QuizViewModel>();
            builder.Services.AddTransient<ResultViewModel>();

            builder.Services.AddTransient<SeedingPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<QuizPage>();
            builder.Services.AddTransient<ResultPage>();
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
